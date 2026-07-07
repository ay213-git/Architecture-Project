using SharedKernel.Events;

namespace OrderService.Services;

public interface ITicketPurchasePublisher
{
    Task PublishAsync<TEvent>(TEvent evt) where TEvent : TicketPurchaseEvent;
}
