using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrderService.Data;
using OrderService.Models;
using OrderService.Services;
using Serilog.Context;
using SharedKernel.Events;

namespace OrderService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class OrdersController : ControllerBase
    {
        private readonly OrderDbContext _db;
        private readonly ITicketPurchasePublisher _publisher;

        public OrdersController(OrderDbContext db, ITicketPurchasePublisher publisher)
        {
            _db = db;
            _publisher = publisher;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll() => Ok(await _db.Orders.ToListAsync());

        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var order = await _db.Orders.FindAsync(id);
            return order is null ? NotFound() : Ok(order);
        }

        [HttpPost]
        public async Task<IActionResult> Create(Order order)
        {
            if (!IsValidProductId(order.ProductId))
            {
                return BadRequest(new { Message = "Invalid productId format." });
            }

            var correlationId = Request.Headers["X-Correlation-Id"].FirstOrDefault() ?? Guid.NewGuid().ToString("N");
            Response.Headers["X-Correlation-Id"] = correlationId;

            using (LogContext.PushProperty("CorrelationId", correlationId))
            {
                _db.Orders.Add(order);
                await _db.SaveChangesAsync();

                var evt = new TicketPurchaseRequestedEvent
                {
                    OrderId = order.Id,
                    UserId = order.UserId,
                    ProductId = order.ProductId,
                    Quantity = order.Quantity,
                    TotalPrice = order.TotalPrice,
                    CorrelationId = correlationId
                };

                await _publisher.PublishAsync(evt);
            }
            return CreatedAtAction(nameof(GetById), new { id = order.Id }, order);
        }

        private static bool IsValidProductId(string productId)
        {
            if (string.IsNullOrWhiteSpace(productId))
            {
                return false;
            }

            return System.Text.RegularExpressions.Regex.IsMatch(productId, "^[a-fA-F0-9]{24}$");
        }

        [HttpPut("{id}/confirm")]
        public async Task<IActionResult> Confirm(int id)
        {
            var order = await _db.Orders.FindAsync(id);
            if (order is null) return NotFound();
            if (order.IsConfirmed) return BadRequest(new { Message = "Order is already confirmed" });

            order.IsConfirmed = true;
            order.Status = "Confirmed";
            await _db.SaveChangesAsync();
            return NoContent();
        }

        [HttpPut("{id}/cancel")]
        public async Task<IActionResult> Cancel(int id)
        {
            var order = await _db.Orders.FindAsync(id);
            if (order is null) return NotFound();
            if (order.IsConfirmed || order.IsCancelled) return BadRequest(new { Message = "Order is already final" });

            order.IsCancelled = true;
            order.Status = "Cancelled";
            await _db.SaveChangesAsync();
            return NoContent();
        }
    }
}
