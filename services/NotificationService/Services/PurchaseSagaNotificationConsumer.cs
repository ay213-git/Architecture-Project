using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Serilog.Context;
using SharedKernel.Events;

namespace NotificationService.Services;

public class PurchaseSagaNotificationConsumer : BackgroundService
{
    private readonly INotificationSender _sender;
    private readonly ILogger<PurchaseSagaNotificationConsumer> _logger;
    private readonly IConnection _connection;
    private readonly IModel _channel;
    private readonly string _exchangeName = "ticket-purchase";

    public PurchaseSagaNotificationConsumer(INotificationSender sender, ILogger<PurchaseSagaNotificationConsumer> logger, IConfiguration configuration)
    {
        _sender = sender;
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
        _channel.QueueDeclare("notification.final", durable: true, exclusive: false, autoDelete: false);
        _channel.QueueBind("notification.final", _exchangeName, "ticket.purchase.confirmed");
        _channel.QueueBind("notification.final", _exchangeName, "ticket.purchase.cancelled");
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
                var brokerCorrelationId = ea.BasicProperties?.CorrelationId;
                object? evt;

                if (ea.RoutingKey == "ticket.purchase.confirmed")
                {
                    var confirmed = JsonSerializer.Deserialize<TicketPurchaseConfirmedEvent>(message);
                    evt = confirmed is null
                        ? null
                        : confirmed with { CorrelationId = string.IsNullOrWhiteSpace(brokerCorrelationId) ? confirmed.CorrelationId : brokerCorrelationId };
                }
                else if (ea.RoutingKey == "ticket.purchase.cancelled")
                {
                    var cancelled = JsonSerializer.Deserialize<TicketPurchaseCancelledEvent>(message);
                    evt = cancelled is null
                        ? null
                        : cancelled with { CorrelationId = string.IsNullOrWhiteSpace(brokerCorrelationId) ? cancelled.CorrelationId : brokerCorrelationId };
                }
                else
                {
                    evt = null;
                }

                if (evt is null)
                {
                    _logger.LogWarning("Received unknown ticket purchase event: {RoutingKey}", ea.RoutingKey);
                    _channel.BasicAck(ea.DeliveryTag, multiple: false);
                    return;
                }

                var correlationId = evt switch
                {
                    TicketPurchaseConfirmedEvent confirmedEvent => confirmedEvent.CorrelationId,
                    TicketPurchaseCancelledEvent cancelledEvent => cancelledEvent.CorrelationId,
                    _ => string.Empty
                };

                using (LogContext.PushProperty("CorrelationId", correlationId))
                {
                    var subject = evt is TicketPurchaseConfirmedEvent ? "Ticket purchase confirmed" : "Ticket purchase cancelled";
                    var bodyText = evt is TicketPurchaseConfirmedEvent confirmed
                        ? $"Your ticket purchase for product {confirmed.ProductId} was confirmed."
                        : $"Your ticket purchase for product {((TicketPurchaseCancelledEvent)evt).ProductId} was cancelled.";

                    await _sender.SendEmailAsync("customer@example.com", subject, bodyText);
                    _logger.LogInformation("Notification sent for {EventType} of order {OrderId} with correlation {CorrelationId}", evt.GetType().Name, evt switch
                    {
                        TicketPurchaseConfirmedEvent confirmedEvent => confirmedEvent.OrderId,
                        TicketPurchaseCancelledEvent cancelledEvent => cancelledEvent.OrderId,
                        _ => 0
                    }, correlationId);
                }

                _channel.BasicAck(ea.DeliveryTag, multiple: false);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Notification saga consumer failed while processing message.");
                _channel.BasicNack(ea.DeliveryTag, multiple: false, requeue: true);
            }
        };

        _channel.BasicConsume("notification.final", autoAck: false, consumer);
        return Task.CompletedTask;
    }
}
