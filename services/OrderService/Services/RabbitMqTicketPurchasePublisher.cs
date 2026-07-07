using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using Serilog.Context;
using SharedKernel.Events;

namespace OrderService.Services;

public class RabbitMqTicketPurchasePublisher : ITicketPurchasePublisher, IAsyncDisposable
{
    private readonly IConnection _connection;
    private readonly IModel _channel;
    private readonly string _exchangeName = "ticket-purchase";

    public RabbitMqTicketPurchasePublisher(IConfiguration configuration)
    {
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
    }

    public Task PublishAsync<TEvent>(TEvent evt) where TEvent : TicketPurchaseEvent
    {
        var routingKey = evt switch
        {
            TicketPurchaseRequestedEvent => "ticket.purchase.requested",
            TicketReservedEvent => "ticket.purchase.reserved",
            TicketReservationRejectedEvent => "ticket.purchase.rejected",
            TicketPurchaseConfirmedEvent => "ticket.purchase.confirmed",
            TicketPurchaseCancelledEvent => "ticket.purchase.cancelled",
            _ => "ticket.purchase.unknown"
        };

        var body = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(evt));
        var properties = _channel.CreateBasicProperties();
        properties.CorrelationId = string.IsNullOrWhiteSpace(evt.CorrelationId) ? Guid.NewGuid().ToString("N") : evt.CorrelationId;
        properties.ContentType = "application/json";
        properties.DeliveryMode = 2;

        using (LogContext.PushProperty("CorrelationId", properties.CorrelationId))
        {
            _channel.BasicPublish(_exchangeName, routingKey, properties, body);
        }
        return Task.CompletedTask;
    }

    public ValueTask DisposeAsync()
    {
        _channel.Dispose();
        _connection.Dispose();
        return ValueTask.CompletedTask;
    }
}
