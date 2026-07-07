using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using OrderService.Data;
using OrderService.Models;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Serilog.Context;
using SharedKernel.Events;

namespace OrderService.Services;

public class OrderSagaConsumer : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ITicketPurchasePublisher _publisher;
    private readonly ILogger<OrderSagaConsumer> _logger;
    private readonly IConnection _connection;
    private readonly IModel _channel;
    private readonly string _exchangeName = "ticket-purchase";

    public OrderSagaConsumer(IServiceScopeFactory scopeFactory, ITicketPurchasePublisher publisher, ILogger<OrderSagaConsumer> logger, IConfiguration configuration)
    {
        _scopeFactory = scopeFactory;
        _publisher = publisher;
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
        _channel.QueueDeclare("order.saga", durable: true, exclusive: false, autoDelete: false);
        _channel.QueueBind("order.saga", _exchangeName, "ticket.purchase.reserved");
        _channel.QueueBind("order.saga", _exchangeName, "ticket.purchase.rejected");
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var consumer = new EventingBasicConsumer(_channel);
        consumer.Received += async (_, ea) =>
        {
            try
            {
                var payload = Encoding.UTF8.GetString(ea.Body.ToArray());
                var brokerCorrelationId = ea.BasicProperties?.CorrelationId;

                if (ea.RoutingKey == "ticket.purchase.reserved")
                {
                    var evt = JsonSerializer.Deserialize<TicketReservedEvent>(payload);
                    if (evt is null)
                    {
                        _logger.LogWarning("Received invalid TicketReservedEvent payload.");
                        _channel.BasicAck(ea.DeliveryTag, multiple: false);
                        return;
                    }

                    evt = evt with { CorrelationId = string.IsNullOrWhiteSpace(brokerCorrelationId) ? evt.CorrelationId : brokerCorrelationId };

                    using (LogContext.PushProperty("CorrelationId", evt.CorrelationId))
                    {
                        await HandleReservationConfirmed(evt);
                    }

                    _channel.BasicAck(ea.DeliveryTag, multiple: false);
                    return;
                }

                if (ea.RoutingKey == "ticket.purchase.rejected")
                {
                    var evt = JsonSerializer.Deserialize<TicketReservationRejectedEvent>(payload);
                    if (evt is null)
                    {
                        _logger.LogWarning("Received invalid TicketReservationRejectedEvent payload.");
                        _channel.BasicAck(ea.DeliveryTag, multiple: false);
                        return;
                    }

                    evt = evt with { CorrelationId = string.IsNullOrWhiteSpace(brokerCorrelationId) ? evt.CorrelationId : brokerCorrelationId };

                    using (LogContext.PushProperty("CorrelationId", evt.CorrelationId))
                    {
                        await HandleReservationRejected(evt);
                    }

                    _channel.BasicAck(ea.DeliveryTag, multiple: false);
                    return;
                }

                _logger.LogWarning("Received unexpected routing key {RoutingKey}", ea.RoutingKey);
                _channel.BasicAck(ea.DeliveryTag, multiple: false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Order saga consumer failed while processing message.");
                _channel.BasicNack(ea.DeliveryTag, multiple: false, requeue: true);
            }
        };

        _channel.BasicConsume("order.saga", autoAck: false, consumer);
        return Task.CompletedTask;
    }

    private async Task HandleReservationConfirmed(TicketReservedEvent evt)
    {
        using var scope = _scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<OrderDbContext>();

        var order = await dbContext.Orders.FindAsync(evt.OrderId);
        if (order is null)
        {
            _logger.LogWarning("Order {OrderId} not found for reservation confirmation.", evt.OrderId);
            return;
        }

        if (order.IsConfirmed || order.IsCancelled)
        {
            _logger.LogInformation("Order {OrderId} already finalized as {Status}.", evt.OrderId, order.Status);
            return;
        }

        order.IsConfirmed = true;
        order.Status = "Confirmed";
        await dbContext.SaveChangesAsync();

        var confirmedEvent = new TicketPurchaseConfirmedEvent
        {
            OrderId = order.Id,
            ProductId = order.ProductId,
            Quantity = order.Quantity,
            CorrelationId = evt.CorrelationId
        };

        await _publisher.PublishAsync(confirmedEvent);
        _logger.LogInformation("Order {OrderId} confirmed and confirmed event published.", order.Id);
    }

    private async Task HandleReservationRejected(TicketReservationRejectedEvent evt)
    {
        using var scope = _scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<OrderDbContext>();

        var order = await dbContext.Orders.FindAsync(evt.OrderId);
        if (order is null)
        {
            _logger.LogWarning("Order {OrderId} not found for reservation rejection.", evt.OrderId);
            return;
        }

        if (order.IsConfirmed || order.IsCancelled)
        {
            _logger.LogInformation("Order {OrderId} already finalized as {Status}.", evt.OrderId, order.Status);
            return;
        }

        order.IsCancelled = true;
        order.Status = "Cancelled";
        await dbContext.SaveChangesAsync();

        var cancelledEvent = new TicketPurchaseCancelledEvent
        {
            OrderId = order.Id,
            ProductId = order.ProductId,
            Quantity = order.Quantity,
            Reason = evt.Reason,
            CorrelationId = evt.CorrelationId
        };

        await _publisher.PublishAsync(cancelledEvent);
        _logger.LogInformation("Order {OrderId} cancelled for correlation {CorrelationId} and cancelled event published.", order.Id, evt.CorrelationId);
    }
}
