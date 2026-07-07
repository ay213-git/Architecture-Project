using Microsoft.EntityFrameworkCore;
using RaffleService.Data;
using RaffleService.Models;

namespace RaffleService.Repositories
{
    public class GiftRepository : IGiftRepository
    {
        private readonly RaffleDbContext _context;

        public GiftRepository(RaffleDbContext context)
        {
            _context = context;
        }

        public async Task<int> AddAsync(Gift gift)
        {
            await _context.Gifts.AddAsync(gift);
            await _context.SaveChangesAsync();
            return gift.Id;
        }

        public async Task<Gift?> GetAsync(int id)
        {
            return await _context.Gifts
                .Include(g => g.Purchases)
                .FirstOrDefaultAsync(g => g.Id == id);
        }

        public async Task<List<Gift>> GetAllAsync()
        {
            return await _context.Gifts
                .Include(g => g.Purchases)
                .ToListAsync();
        }

        public async Task UpdateAsync(Gift gift)
        {
            var existing = await _context.Gifts.FindAsync(gift.Id);
            if (existing == null)
                throw new InvalidOperationException("Gift not found");

            existing.Name = gift.Name;
            existing.Description = gift.Description;
            existing.Price = gift.Price;
            existing.IsRaffleDone = gift.IsRaffleDone;
            existing.WinnerUserId = gift.WinnerUserId;

            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var gift = await GetAsync(id);
            if (gift != null)
            {
                _context.Gifts.Remove(gift);
                await _context.SaveChangesAsync();
            }
        }

        public async Task<bool> NameExistsAsync(string name, int? excludeId = null)
        {
            return await _context.Gifts.AnyAsync(g => g.Name == name && (!excludeId.HasValue || g.Id != excludeId.Value));
        }

        public async Task<bool> SaveGiftWinnerAsync(Gift gift)
        {
            var existing = await _context.Gifts.FindAsync(gift.Id);
            if (existing == null)
                return false;

            existing.WinnerUserId = gift.WinnerUserId;
            existing.IsRaffleDone = gift.IsRaffleDone;
            await _context.SaveChangesAsync();
            return true;
        }
    }
}
