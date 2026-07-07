using System.Text;
using System.Text.Json;
using InventoryService.Repositories;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Serilog.Context;
using SharedKernel.Events;
using StackExchange.Redis;

namespace InventoryService.Services;

public class InventorySagaConsumer : BackgroundService
{
    private readonly IInventoryRepository _repository;
    private readonly ILogger<InventorySagaConsumer> _logger;
    private readonly IDatabase _dedupDatabase;
    private readonly IConnection _connection;
    private readonly IModel _channel;
    private readonly string _exchangeName = "ticket-purchase";

    public InventorySagaConsumer(IInventoryRepository repository, IConnectionMultiplexer connectionMultiplexer, ILogger<InventorySagaConsumer> logger, IConfiguration configuration)
    {
        _repository = repository;
        _dedupDatabase = connectionMultiplexer.GetDatabase();
        _logger = logger;

        var factory = new ConnectionFactory
        {
            HostName = configuration["RabbitMQ:HostName"] ?? "rabbitmq",
            Port = int.TryParse(configuration["RabbitMQ:Port"], out var port) ? port : 5672,
            UserName = configuration["RabbitMQ:UserName"] ?? "guest",
            Password = configuration["RabbitMQ:Password"] ?? "guest"
        };

        _connection = factory.CreateConnection();
        _channel = _connection.CreateModel();
        _channel.ExchangeDeclare(_exchangeName, ExchangeType.Topic, durable: true);
        _channel.QueueDeclare("inventory.reserve", durable: true, exclusive: false, autoDelete: false);
        _channel.QueueBind("inventory.reserve", _exchangeName, "ticket.purchase.requested");
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var consumer = new EventingBasicConsumer(_channel);
        consumer.Received += async (_, ea) =>
        {
            try
            {
                var body = ea.Body.ToArray();
                var message = Encoding.UTF8.GetString(body);
                var request = JsonSerializer.Deserialize<TicketPurchaseRequestedEvent>(message);
                var brokerCorrelationId = ea.BasicProperties?.CorrelationId;

                if (request is null)
                {
                    _logger.LogWarning("Received malformed purchase request event.");
                    _channel.BasicAck(ea.DeliveryTag, multiple: false);
                    return;
                }

                var correlationId = string.IsNullOrWhiteSpace(brokerCorrelationId) ? request.CorrelationId : brokerCorrelationId;
                request = request with { CorrelationId = correlationId };

                using (LogContext.PushProperty("CorrelationId", correlationId))
                {
                    _logger.LogInformation("Inventory processing purchase {OrderId} for product {ProductId} with correlation {CorrelationId}", request.OrderId, request.ProductId, request.CorrelationId);

                    var processedKey = $"saga:inventory:processed:{request.OrderId}";
                    var lockAcquired = await _dedupDatabase.StringSetAsync(
                        processedKey,
                        "in-progress",
                        expiry: TimeSpan.FromHours(1),
                        when: When.NotExists);

                    // Redis-based dedup guard for at-least-once delivery.
                    if (!lockAcquired)
                    {
                        _logger.LogInformation("Duplicate inventory message for order {OrderId} ignored.", request.OrderId);
                        _channel.BasicAck(ea.DeliveryTag, multiple: false);
                        return;
                    }

                    var currentStock = await _repository.GetStockAsync(request.ProductId);
                    if (currentStock is null || currentStock < request.Quantity)
                    {
                        var rejected = new TicketReservationRejectedEvent
                        {
                            OrderId = request.OrderId,
                            ProductId = request.ProductId,
                            Quantity = request.Quantity,
                            Reason = "Insufficient stock",
                            CorrelationId = request.CorrelationId
                        };
                        Publish(rejected);
                        _channel.BasicAck(ea.DeliveryTag, multiple: false);
                        return;
                    }

                    var reserved = await _repository.TryReserveStockAsync(request.ProductId, request.Quantity);
                    if (!reserved)
                    {
                        var rejected = new TicketReservationRejectedEvent
                        {
                            OrderId = request.OrderId,
                            ProductId = request.ProductId,
                            Quantity = request.Quantity,
                            Reason = "Reservation failed",
                            CorrelationId = request.CorrelationId
                        };
                        Publish(rejected);
                        _channel.BasicAck(ea.DeliveryTag, multiple: false);
                        return;
                    }

                    var confirmed = new TicketReservedEvent
                    {
                        OrderId = request.OrderId,
                        ProductId = request.ProductId,
                        Quantity = request.Quantity,
                        CorrelationId = request.CorrelationId
                    };
                    Publish(confirmed);

                    // Mark dedup key as finalized with a longer TTL for duplicate suppression.
                    await _dedupDatabase.StringSetAsync(processedKey, "done", TimeSpan.FromDays(1));
                    _channel.BasicAck(ea.DeliveryTag, multiple: false);
                }
            }
            catch (Exception ex)
            {
                try
                {
                    var failedRequest = JsonSerializer.Deserialize<TicketPurchaseRequestedEvent>(Encoding.UTF8.GetString(ea.Body.ToArray()));
                    if (failedRequest is not null)
                    {
                        await _dedupDatabase.KeyDeleteAsync($"saga:inventory:processed:{failedRequest.OrderId}");
                    }
                }
                catch
                {
                    // Best-effort cleanup for dedup key on failure.
                }

                _logger.LogError(ex, "Inventory saga consumer failed while processing message.");
                _channel.BasicNack(ea.DeliveryTag, multiple: false, requeue: true);
            }
        };

        _channel.BasicConsume("inventory.reserve", autoAck: false, consumer);
        return Task.CompletedTask;
    }

    private void Publish<TEvent>(TEvent evt) where TEvent : TicketPurchaseEvent
    {
        var routingKey = evt switch
        {
            TicketReservedEvent => "ticket.purchase.reserved",
            TicketReservationRejectedEvent => "ticket.purchase.rejected",
            _ => "ticket.purchase.unknown"
        };

        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(evt));
        var properties = _channel.CreateBasicProperties();
        properties.CorrelationId = string.IsNullOrWhiteSpace(evt.CorrelationId) ? Guid.NewGuid().ToString("N") : evt.CorrelationId;
        properties.ContentType = "application/json";
        properties.DeliveryMode = 2;

        _channel.BasicPublish(_exchangeName, routingKey, properties, body);
    }
}
