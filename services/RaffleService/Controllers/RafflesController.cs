using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RaffleService.Models.DTO;
using RaffleService.Services;
using System.Security.Claims;

namespace RaffleService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class RafflesController : ControllerBase
    {
        private readonly IRaffleService _raffleService;

        public RafflesController(IRaffleService raffleService)
        {
            _raffleService = raffleService;
        }

        [HttpPost]
        [Authorize(Roles = "user")]
        public async Task<IActionResult> Add([FromBody] PurchaseDTO dto)
        {
            var userId = GetCurrentUserId();
            var id = await _raffleService.AddPurchaseAsync(dto, userId);
            return CreatedAtAction(nameof(GetById), new { id }, dto);
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "user")]
        public async Task<IActionResult> Update(int id, [FromBody] PurchaseDTO dto)
        {
            var userId = GetCurrentUserId();
            await _raffleService.UpdatePurchaseAsync(id, dto, userId);
            return Ok(dto);
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "user")]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = GetCurrentUserId();
            await _raffleService.DeletePurchaseAsync(id, userId);
            return NoContent();
        }

        [HttpGet("my/drafts")]
        [Authorize(Roles = "user")]
        public async Task<IActionResult> GetDrafts()
        {
            var userId = GetCurrentUserId();
            var drafts = await _raffleService.GetUserDraftPurchasesAsync(userId);
            return Ok(drafts);
        }

        [HttpGet("my/confirmed")]
        [Authorize(Roles = "user")]
        public async Task<IActionResult> GetConfirmed()
        {
            var userId = GetCurrentUserId();
            var confirmed = await _raffleService.GetUserConfirmedPurchasesAsync(userId);
            return Ok(confirmed);
        }

        [HttpGet("admin/confirmed")]
        [Authorize(Roles = "manager")]
        public async Task<IActionResult> GetAllConfirmed()
        {
            var confirmed = await _raffleService.GetAllConfirmedPurchasesAsync();
            return Ok(confirmed);
        }

        [HttpGet("gifts")]
        [Authorize]
        public async Task<IActionResult> GetAllGifts()
        {
            var gifts = await _raffleService.GetAllGiftsAsync();
            return Ok(gifts);
        }

        [HttpGet("gifts/{id}")]
        [Authorize]
        public async Task<IActionResult> GetGiftById(int id)
        {
            var gift = await _raffleService.GetGiftByIdAsync(id);
            if (gift == null)
                return NotFound(new { message = "Gift not found" });

            return Ok(gift);
        }

        [HttpPost("gifts")]
        [Authorize(Roles = "manager")]
        public async Task<IActionResult> AddGift([FromBody] GiftDTO dto)
        {
            var created = await _raffleService.AddGiftAsync(dto);
            return CreatedAtAction(nameof(GetGiftById), new { id = created.Id }, created);
        }

        [HttpPut("gifts/{id}")]
        [Authorize(Roles = "manager")]
        public async Task<IActionResult> UpdateGift(int id, [FromBody] GiftDTO dto)
        {
            var updated = await _raffleService.UpdateGiftAsync(id, dto);
            return Ok(updated);
        }

        [HttpDelete("gifts/{id}")]
        [Authorize(Roles = "manager")]
        public async Task<IActionResult> DeleteGift(int id)
        {
            await _raffleService.DeleteGiftAsync(id);
            return NoContent();
        }

        [HttpGet("{id}")]
        [Authorize(Roles = "manager")]
        public async Task<IActionResult> GetById(int id)
        {
            var purchase = await _raffleService.GetPurchaseByIdAsync(id);
            if (purchase == null)
            {
                return NotFound(new { message = "Purchase not found" });
            }
            return Ok(purchase);
        }

        [HttpPost("{id}/confirm")]
        [Authorize(Roles = "user")]
        public async Task<IActionResult> Confirm(int id)
        {
            var userId = GetCurrentUserId();
            await _raffleService.ConfirmPurchaseAsync(id, userId);
            return Ok(new { message = "Purchase confirmed successfully." });
        }

        [HttpGet("admin/revenue-report")]
        [Authorize(Roles = "manager")]
        public async Task<IActionResult> GetRevenueReport()
        {
            var totalRevenue = await _raffleService.CalculateTotalRevenueAsync();
            return Ok(new { TotalRevenue = totalRevenue });
        }

        [HttpGet("grouped-by-gift")]
        [Authorize(Roles = "manager")]
        public async Task<IActionResult> GetAllConfirmedGroupedByGift()
        {
            var result = await _raffleService.GetAllConfirmedPurchasesGroupedByGiftAsync();
            return Ok(result);
        }

        [HttpGet("most-expensive-gifts")]
        [Authorize(Roles = "manager")]
        public async Task<IActionResult> GetMostExpensiveGifts()
        {
            var result = await _raffleService.GetMostExpensiveGiftsWithPurchasesAsync();
            return Ok(result);
        }

        [HttpGet("most-purchased")]
        [Authorize(Roles = "manager")]
        public async Task<IActionResult> GetMostPurchasedGifts()
        {
            var result = await _raffleService.GetMostPurchasedGiftsGroupedByQuantityAsync();
            return Ok(result);
        }

        [HttpPost("draw/{giftId}")]
        [Authorize(Roles = "manager")]
        public async Task<IActionResult> DrawWinner(int giftId)
        {
            var report = await _raffleService.DrawWinnerForGiftAsync(giftId);
            return Ok(report);
        }

        [HttpGet("gift-winners-report")]
        [Authorize(Roles = "manager")]
        public async Task<IActionResult> GetGiftWinnersReport()
        {
            var report = await _raffleService.GetGiftWinnerReportAsync();
            return Ok(report);
        }

        private int GetCurrentUserId()
        {
            var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (!int.TryParse(claim, out var id))
            {
                throw new UnauthorizedAccessException("User id was not found in token.");
            }

            return id;
        }
    }
}
