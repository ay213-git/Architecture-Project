using RaffleService.Models.DTO;

namespace RaffleService.Services
{
    public interface IRaffleService
    {
        Task<int> AddPurchaseAsync(PurchaseDTO purchase, int userId);
        Task UpdatePurchaseAsync(int id, PurchaseDTO purchase, int userId);
        Task DeletePurchaseAsync(int id, int userId);
        Task ConfirmPurchaseAsync(int id, int userId);
        Task<PurchaseDTO?> GetPurchaseByIdAsync(int id);
        Task<List<PurchaseDTO>> GetUserDraftPurchasesAsync(int userId);
        Task<List<PurchaseDTO>> GetUserConfirmedPurchasesAsync(int userId);
        Task<List<PurchaseDTO>> GetAllConfirmedPurchasesAsync();
        Task<GiftDTO> AddGiftAsync(GiftDTO giftDto);
        Task<GiftDTO> UpdateGiftAsync(int id, GiftDTO giftDto);
        Task DeleteGiftAsync(int id);
        Task<GiftDTO?> GetGiftByIdAsync(int id);
        Task<List<GiftDTO>> GetAllGiftsAsync();
        Task<decimal> CalculateTotalRevenueAsync();
        Task<List<GiftPurchasesDTO>> GetAllConfirmedPurchasesGroupedByGiftAsync();
        Task<List<GiftPurchasesDTO>> GetMostExpensiveGiftsWithPurchasesAsync();
        Task<List<GiftPurchasesDTO>> GetMostPurchasedGiftsGroupedByQuantityAsync();
        Task<GiftWinnerReportDTO> DrawWinnerForGiftAsync(int giftId);
        Task<List<GiftWinnerReportDTO>> GetGiftWinnerReportAsync();
    }
}
