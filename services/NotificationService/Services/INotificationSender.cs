namespace NotificationService.Services
{
    public interface INotificationSender
    {
        Task SendEmailAsync(string to, string subject, string body);
    }
}
