using RaffleService.Models;

namespace RaffleService.Repositories
{
    public interface IPurchaseRepository
    {
        Task<int> AddAsync(Purchase purchase);
        Task UpdateIfNotConfirmedAsync(Purchase purchase);
        Task<List<Purchase>> GetDraftsByUserAsync(int userId);
        Task<List<Purchase>> GetConfirmedByUserAsync(int userId);
        Task<List<Purchase>> GetAllConfirmedAsync();
        Task<Purchase?> GetByIdAsync(int id);
        Task<Purchase?> GetDraftByUserAndGiftAsync(int userId, int giftId);
        Task ConfirmPurchaseAsync(int id);
        Task DeleteAsync(int id);
        Task<List<Purchase>> GetConfirmedPurchasesByGiftIdAsync(int giftId);
        Task<List<Purchase>> GetConfirmedPurchasesAsync(int? giftId = null);
        Task<List<Purchase>> GetAllConfirmedGroupedByGiftEfficientAsync();
        Task<List<Purchase>> GetConfirmedPurchasesForMostExpensiveGiftsAsync();
        Task<List<Purchase>> GetConfirmedPurchasesForMostPurchasedGiftsAsync();
    }
}
