using InventoryService.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace InventoryService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class InventoryController : ControllerBase
    {
        private readonly IInventoryRepository _repository;

        public InventoryController(IInventoryRepository repository)
        {
            _repository = repository;
        }

        [HttpGet("{productId}")]
        public async Task<IActionResult> GetStock(string productId)
        {
            var stock = await _repository.GetStockAsync(productId);
            return stock is null ? NotFound() : Ok(new { productId, stock });
        }

        [HttpPost("{productId}/reserve")]
        public async Task<IActionResult> ReserveStock(string productId, [FromBody] int quantity)
        {
            var success = await _repository.TryReserveStockAsync(productId, quantity);
            return success ? Ok(new { productId, reserved = quantity }) : BadRequest(new { Message = "Insufficient stock" });
        }

        [HttpPost("{productId}/stock")]
        public async Task<IActionResult> SetStock(string productId, [FromBody] int quantity)
        {
            await _repository.SetStockAsync(productId, quantity);
            return NoContent();
        }
    }
}
