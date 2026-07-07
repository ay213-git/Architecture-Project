using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Net;
using System.Net.Mail;

namespace NotificationService.Services
{
    public class NotificationSender : INotificationSender
    {
        private readonly string _smtpServer;
        private readonly int _smtpPort;
        private readonly string _smtpUser;
        private readonly string _smtpPassword;
        private readonly ILogger<NotificationSender> _logger;

        public NotificationSender(IConfiguration configuration, ILogger<NotificationSender> logger)
        {
            _logger = logger;

            _smtpServer = configuration["Email:SmtpServer"] ?? throw new ArgumentNullException("SMTP server is not configured.");
            _smtpPort = int.TryParse(configuration["Email:SmtpPort"], out var port) ? port : 587;
            _smtpUser = configuration["Email:SmtpUser"] ?? throw new ArgumentNullException("SMTP user is not configured.");
            _smtpPassword = configuration["Email:SmtpPassword"] ?? throw new ArgumentNullException("SMTP password is not configured.");
        }

        public async Task SendEmailAsync(string to, string subject, string body)
        {
            if (string.IsNullOrWhiteSpace(to))
            {
                throw new ArgumentException("Destination email address is required.", nameof(to));
            }

            _logger.LogInformation("Sending notification email to {To} with subject {Subject}", to, subject);

            using var smtpClient = new SmtpClient(_smtpServer)
            {
                Port = _smtpPort,
                Credentials = new NetworkCredential(_smtpUser, _smtpPassword),
                EnableSsl = true,
                DeliveryMethod = SmtpDeliveryMethod.Network,
                UseDefaultCredentials = false
            };

            using var message = new MailMessage
            {
                From = new MailAddress(_smtpUser),
                Subject = subject,
                Body = body,
                IsBodyHtml = true
            };

            message.To.Add(to);

            await smtpClient.SendMailAsync(message);

            _logger.LogInformation("Notification email sent to {To}.", to);
        }
    }
}
