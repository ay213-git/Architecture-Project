using System.Text.Json.Serialization;

namespace SharedKernel.Events;

public abstract record TicketPurchaseEvent
{
    public string EventId { get; init; } = Guid.NewGuid().ToString();
    public DateTime OccurredAtUtc { get; init; } = DateTime.UtcNow;
    public string CorrelationId { get; init; } = string.Empty;
}

public record TicketPurchaseRequestedEvent : TicketPurchaseEvent
{
    public int OrderId { get; init; }
    public int UserId { get; init; }
    public string ProductId { get; init; } = string.Empty;
    public int Quantity { get; init; }
    public decimal TotalPrice { get; init; }
}

public record TicketReservedEvent : TicketPurchaseEvent
{
    public int OrderId { get; init; }
    public string ProductId { get; init; } = string.Empty;
    public int Quantity { get; init; }
}

public record TicketReservationRejectedEvent : TicketPurchaseEvent
{
    public int OrderId { get; init; }
    public string ProductId { get; init; } = string.Empty;
    public int Quantity { get; init; }
    public string Reason { get; init; } = "Insufficient stock";
}

public record TicketPurchaseConfirmedEvent : TicketPurchaseEvent
{
    public int OrderId { get; init; }
    public string ProductId { get; init; } = string.Empty;
    public int Quantity { get; init; }
}

public record TicketPurchaseCancelledEvent : TicketPurchaseEvent
{
    public int OrderId { get; init; }
    public string ProductId { get; init; } = string.Empty;
    public int Quantity { get; init; }
    public string Reason { get; init; } = "Purchase was cancelled";
}
