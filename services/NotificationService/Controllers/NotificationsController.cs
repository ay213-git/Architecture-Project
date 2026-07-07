using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NotificationService.Models;
using NotificationService.Services;

namespace NotificationService.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/[controller]")]
    public class NotificationsController : ControllerBase
    {
        private readonly INotificationSender _sender;

        public NotificationsController(INotificationSender sender)
        {
            _sender = sender;
        }

        [HttpPost("email")]
        public async Task<IActionResult> SendEmail([FromBody] EmailNotificationRequest request)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            await _sender.SendEmailAsync(request.To, request.Subject, request.Body);
            return Accepted(new { request.To, request.Subject });
        }
    }
}
