using Microsoft.EntityFrameworkCore;
using RaffleService.Data;
using RaffleService.Models;

namespace RaffleService.Repositories
{
    public class PurchaseRepository : IPurchaseRepository
    {
        private readonly RaffleDbContext _context;

        public PurchaseRepository(RaffleDbContext context)
        {
            _context = context;
        }

        public async Task<int> AddAsync(Purchase purchase)
        {
            purchase.IsConfirmed = false;
            purchase.ConfirmedDate = null;

            await _context.Purchases.AddAsync(purchase);
            await _context.SaveChangesAsync();
            return purchase.Id;
        }

        public async Task UpdateIfNotConfirmedAsync(Purchase purchase)
        {
            var existing = await _context.Purchases.FindAsync(purchase.Id);
            if (existing == null) throw new InvalidOperationException("Purchase not found");
            if (existing.IsConfirmed) throw new InvalidOperationException("Cannot update confirmed purchase");

            if (purchase.GiftId != 0) existing.GiftId = purchase.GiftId;
            if (purchase.UserId != 0) existing.UserId = purchase.UserId;
            if (purchase.Quantity > 0) existing.Quantity = purchase.Quantity;

            await _context.SaveChangesAsync();
        }

        public async Task<List<Purchase>> GetDraftsByUserAsync(int userId) =>
            await _context.Purchases
                .Where(p => p.UserId == userId && !p.IsConfirmed)
                .Include(p => p.Gift)
                .AsNoTracking()
                .ToListAsync();

        public async Task<List<Purchase>> GetConfirmedByUserAsync(int userId) =>
            await _context.Purchases
                .Where(p => p.UserId == userId && p.IsConfirmed)
                .Include(p => p.Gift)
                .AsNoTracking()
                .ToListAsync();

        public async Task<List<Purchase>> GetAllConfirmedAsync() =>
            await _context.Purchases
                .Where(p => p.IsConfirmed)
                .Include(p => p.Gift)
                .AsNoTracking()
                .ToListAsync();

        public async Task<Purchase?> GetByIdAsync(int id) =>
            await _context.Purchases
                .Include(p => p.Gift)
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == id);

        public async Task<Purchase?> GetDraftByUserAndGiftAsync(int userId, int giftId) =>
            await _context.Purchases
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.UserId == userId && p.GiftId == giftId && !p.IsConfirmed);

        public async Task ConfirmPurchaseAsync(int id)
        {
            var purchase = await _context.Purchases.FindAsync(id);
            if (purchase == null) throw new InvalidOperationException("Purchase not found");
            if (purchase.IsConfirmed) throw new InvalidOperationException("Purchase already confirmed");

            purchase.IsConfirmed = true;
            purchase.ConfirmedDate = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var existing = await _context.Purchases.FindAsync(id);
            if (existing == null) throw new InvalidOperationException("Purchase not found");
            if (existing.IsConfirmed) throw new InvalidOperationException("Cannot delete confirmed purchase");

            _context.Purchases.Remove(existing);
            await _context.SaveChangesAsync();
        }

        public async Task<List<Purchase>> GetConfirmedPurchasesByGiftIdAsync(int giftId) =>
            await _context.Purchases
                .Where(p => p.GiftId == giftId && p.IsConfirmed)
                .Include(p => p.Gift)
                .AsNoTracking()
                .ToListAsync();

        public async Task<List<Purchase>> GetConfirmedPurchasesAsync(int? giftId = null)
        {
            var query = _context.Purchases
                .Where(p => p.IsConfirmed)
                .Include(p => p.Gift)
                .AsNoTracking();

            if (giftId.HasValue)
                query = query.Where(p => p.GiftId == giftId.Value);

            return await query.ToListAsync();
        }

        public async Task<List<Purchase>> GetAllConfirmedGroupedByGiftEfficientAsync() =>
            await _context.Purchases
                .Where(p => p.IsConfirmed)
                .Include(p => p.Gift)
                .AsNoTracking()
                .ToListAsync();

        public async Task<List<Purchase>> GetConfirmedPurchasesForMostExpensiveGiftsAsync()
        {
            var maxPrice = await _context.Purchases
                .Where(p => p.IsConfirmed)
                .MaxAsync(p => p.Gift.Price);

            return await _context.Purchases
                .Where(p => p.IsConfirmed && p.Gift.Price == maxPrice)
                .Include(p => p.Gift)
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<List<Purchase>> GetConfirmedPurchasesForMostPurchasedGiftsAsync()
        {
            var topGiftIds = await _context.Purchases
                .Where(p => p.IsConfirmed)
                .GroupBy(p => p.GiftId)
                .Select(g => new { GiftId = g.Key, TotalQuantity = g.Sum(p => p.Quantity) })
                .OrderByDescending(g => g.TotalQuantity)
                .ToListAsync();

            var maxQuantity = topGiftIds.Select(g => g.TotalQuantity).DefaultIfEmpty(0).Max();
            var mostPurchasedIds = topGiftIds.Where(g => g.TotalQuantity == maxQuantity).Select(g => g.GiftId).ToList();

            return await _context.Purchases
                .Where(p => p.IsConfirmed && mostPurchasedIds.Contains(p.GiftId))
                .Include(p => p.Gift)
                .AsNoTracking()
                .ToListAsync();
        }
    }
}
