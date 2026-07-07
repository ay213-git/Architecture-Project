using RaffleService.Models;

namespace RaffleService.Repositories
{
    public interface IGiftRepository
    {
        Task<int> AddAsync(Gift gift);
        Task<Gift?> GetAsync(int id);
        Task<List<Gift>> GetAllAsync();
        Task UpdateAsync(Gift gift);
        Task DeleteAsync(int id);
        Task<bool> NameExistsAsync(string name, int? excludeId = null);
        Task<bool> SaveGiftWinnerAsync(Gift gift);
    }
}
