using AutoMapper;
using RaffleService.Models;
using RaffleService.Models.DTO;
using RaffleService.Repositories;

namespace RaffleService.Services
{
    public class RaffleServiceManager : IRaffleService
    {
        private readonly IGiftRepository _giftRepository;
        private readonly IPurchaseRepository _purchaseRepository;
        private readonly IMapper _mapper;
        private readonly Random _random = new();

        public RaffleServiceManager(
            IGiftRepository giftRepository,
            IPurchaseRepository purchaseRepository,
            IMapper mapper)
        {
            _giftRepository = giftRepository;
            _purchaseRepository = purchaseRepository;
            _mapper = mapper;
        }

        public async Task<int> AddPurchaseAsync(PurchaseDTO purchaseDto, int userId)
        {
            if (purchaseDto.Quantity <= 0)
                throw new ArgumentException("Quantity must be greater than zero.");

            var gift = await _giftRepository.GetAsync(purchaseDto.GiftId);
            if (gift == null)
                throw new KeyNotFoundException("Gift not found.");

            if (gift.IsRaffleDone)
                throw new InvalidOperationException("Cannot add purchase because raffle is already completed for this gift.");

            var existingDraft = await _purchaseRepository.GetDraftByUserAndGiftAsync(userId, purchaseDto.GiftId);
            if (existingDraft != null)
            {
                existingDraft.Quantity += purchaseDto.Quantity;
                await _purchaseRepository.UpdateIfNotConfirmedAsync(existingDraft);
                return existingDraft.Id;
            }

            var purchase = _mapper.Map<Models.Purchase>(purchaseDto);
            purchase.UserId = userId;
            purchase.GiftId = purchaseDto.GiftId;
            purchase.IsConfirmed = false;
            purchase.ConfirmedDate = null;

            return await _purchaseRepository.AddAsync(purchase);
        }

        public async Task UpdatePurchaseAsync(int id, PurchaseDTO purchaseDto, int userId)
        {
            if (purchaseDto.Quantity < 0)
                throw new ArgumentException("Quantity cannot be negative.");

            var existing = await _purchaseRepository.GetByIdAsync(id);
            if (existing == null)
                throw new KeyNotFoundException("Purchase not found.");

            if (existing.UserId != userId)
                throw new UnauthorizedAccessException("Cannot update a purchase that is not yours.");

            if (existing.IsConfirmed)
                throw new InvalidOperationException("Cannot update a confirmed purchase.");

            var gift = await _giftRepository.GetAsync(purchaseDto.GiftId);
            if (gift == null)
                throw new KeyNotFoundException("Gift not found.");

            if (gift.IsRaffleDone)
                throw new InvalidOperationException("Cannot update purchase because raffle is already completed for this gift.");

            if (purchaseDto.Quantity == 0)
            {
                await DeletePurchaseAsync(id, userId);
                return;
            }

            var purchase = _mapper.Map<Models.Purchase>(purchaseDto);
            purchase.Id = id;
            purchase.UserId = userId;

            await _purchaseRepository.UpdateIfNotConfirmedAsync(purchase);
        }

        public async Task DeletePurchaseAsync(int id, int userId)
        {
            var existing = await _purchaseRepository.GetByIdAsync(id);
            if (existing == null)
                throw new KeyNotFoundException("Purchase not found.");

            if (existing.UserId != userId)
                throw new UnauthorizedAccessException("Cannot delete a purchase that is not yours.");

            if (existing.IsConfirmed)
                throw new InvalidOperationException("Cannot delete a confirmed purchase.");

            await _purchaseRepository.DeleteAsync(id);
        }

        public async Task ConfirmPurchaseAsync(int id, int userId)
        {
            var purchase = await _purchaseRepository.GetByIdAsync(id);
            if (purchase == null)
                throw new KeyNotFoundException("Purchase not found.");

            if (purchase.UserId != userId)
                throw new UnauthorizedAccessException("Cannot confirm a purchase that is not yours.");

            var gift = await _giftRepository.GetAsync(purchase.GiftId);
            if (gift == null)
                throw new KeyNotFoundException("Gift not found.");

            if (gift.IsRaffleDone)
                throw new InvalidOperationException("Cannot confirm purchase because the raffle has already been conducted for this gift.");

            await _purchaseRepository.ConfirmPurchaseAsync(id);
        }

        public async Task<PurchaseDTO?> GetPurchaseByIdAsync(int id)
        {
            var purchase = await _purchaseRepository.GetByIdAsync(id);
            return purchase == null ? null : _mapper.Map<PurchaseDTO>(purchase);
        }

        public async Task<List<PurchaseDTO>> GetUserDraftPurchasesAsync(int userId)
        {
            var purchases = await _purchaseRepository.GetDraftsByUserAsync(userId);
            return _mapper.Map<List<PurchaseDTO>>(purchases);
        }

        public async Task<List<PurchaseDTO>> GetUserConfirmedPurchasesAsync(int userId)
        {
            var purchases = await _purchaseRepository.GetConfirmedByUserAsync(userId);
            return _mapper.Map<List<PurchaseDTO>>(purchases);
        }

        public async Task<List<PurchaseDTO>> GetAllConfirmedPurchasesAsync()
        {
            var purchases = await _purchaseRepository.GetAllConfirmedAsync();
            return _mapper.Map<List<PurchaseDTO>>(purchases);
        }

        public async Task<GiftDTO> AddGiftAsync(GiftDTO giftDto)
        {
            if (giftDto.Price < 0)
                throw new ArgumentException("Gift price must be non-negative.");

            if (string.IsNullOrWhiteSpace(giftDto.Name))
                throw new ArgumentException("Gift name is required.");

            if (await _giftRepository.NameExistsAsync(giftDto.Name))
                throw new InvalidOperationException("A gift with the same name already exists.");

            var gift = _mapper.Map<Gift>(giftDto);
            var id = await _giftRepository.AddAsync(gift);
            gift.Id = id;
            return _mapper.Map<GiftDTO>(gift);
        }

        public async Task<GiftDTO> UpdateGiftAsync(int id, GiftDTO giftDto)
        {
            var existing = await _giftRepository.GetAsync(id);
            if (existing == null)
                throw new KeyNotFoundException("Gift not found.");

            if (existing.IsRaffleDone)
                throw new InvalidOperationException("Cannot update a gift after its raffle has completed.");

            if (string.IsNullOrWhiteSpace(giftDto.Name))
                throw new ArgumentException("Gift name is required.");

            if (await _giftRepository.NameExistsAsync(giftDto.Name, id))
                throw new InvalidOperationException("A gift with the same name already exists.");

            existing.Name = giftDto.Name;
            existing.Description = giftDto.Description;
            existing.Price = giftDto.Price;

            await _giftRepository.UpdateAsync(existing);
            return _mapper.Map<GiftDTO>(existing);
        }

        public async Task DeleteGiftAsync(int id)
        {
            var existing = await _giftRepository.GetAsync(id);
            if (existing == null)
                throw new KeyNotFoundException("Gift not found.");

            if (existing.IsRaffleDone)
                throw new InvalidOperationException("Cannot delete a gift after its raffle has completed.");

            await _giftRepository.DeleteAsync(id);
        }

        public async Task<GiftDTO?> GetGiftByIdAsync(int id)
        {
            var gift = await _giftRepository.GetAsync(id);
            return gift == null ? null : _mapper.Map<GiftDTO>(gift);
        }

        public async Task<List<GiftDTO>> GetAllGiftsAsync()
        {
            var gifts = await _giftRepository.GetAllAsync();
            return _mapper.Map<List<GiftDTO>>(gifts);
        }

        public async Task<decimal> CalculateTotalRevenueAsync()
        {
            var purchases = await _purchaseRepository.GetAllConfirmedAsync();
            return purchases.Sum(p => p.Quantity * p.Gift.Price);
        }

        public async Task<List<GiftPurchasesDTO>> GetAllConfirmedPurchasesGroupedByGiftAsync()
        {
            var purchases = await _purchaseRepository.GetAllConfirmedAsync();
            return GroupByGift(purchases);
        }

        public async Task<List<GiftPurchasesDTO>> GetMostExpensiveGiftsWithPurchasesAsync()
        {
            var purchases = await _purchaseRepository.GetConfirmedPurchasesForMostExpensiveGiftsAsync();
            return GroupByGift(purchases);
        }

        public async Task<List<GiftPurchasesDTO>> GetMostPurchasedGiftsGroupedByQuantityAsync()
        {
            var purchases = await _purchaseRepository.GetConfirmedPurchasesForMostPurchasedGiftsAsync();
            return GroupByGift(purchases);
        }

        public async Task<GiftWinnerReportDTO> DrawWinnerForGiftAsync(int giftId)
        {
            var gift = await _giftRepository.GetAsync(giftId);
            if (gift == null)
                throw new KeyNotFoundException("Gift not found.");

            if (gift.IsRaffleDone)
                throw new InvalidOperationException("Raffle already done for this gift.");

            var confirmedPurchases = await _purchaseRepository.GetConfirmedPurchasesByGiftIdAsync(giftId);
            if (confirmedPurchases == null || !confirmedPurchases.Any())
                throw new InvalidOperationException("No confirmed purchases for this gift.");

            var totalTickets = confirmedPurchases.Sum(p => p.Quantity);
            if (totalTickets <= 0)
                throw new InvalidOperationException("No valid tickets for raffle.");

            var winnerTicket = _random.Next(totalTickets);
            var cumulative = 0;
            var winnerPurchase = confirmedPurchases.FirstOrDefault(p =>
            {
                cumulative += p.Quantity;
                return winnerTicket < cumulative;
            });

            if (winnerPurchase == null)
                throw new InvalidOperationException("Failed to determine raffle winner.");

            gift.WinnerUserId = winnerPurchase.UserId;
            gift.IsRaffleDone = true;

            var saved = await _giftRepository.SaveGiftWinnerAsync(gift);
            if (!saved)
                throw new InvalidOperationException("Failed to persist raffle result.");

            return new GiftWinnerReportDTO
            {
                GiftId = gift.Id,
                GiftName = gift.Name,
                WinnerUserId = gift.WinnerUserId ?? throw new InvalidOperationException("Winner user id not set.")
            };
        }

        public async Task<List<GiftWinnerReportDTO>> GetGiftWinnerReportAsync()
        {
            var gifts = await _giftRepository.GetAllAsync();
            return gifts
                .Where(g => g.IsRaffleDone && g.WinnerUserId.HasValue)
                .Select(g => new GiftWinnerReportDTO
                {
                    GiftId = g.Id,
                    GiftName = g.Name,
                    WinnerUserId = g.WinnerUserId.Value
                })
                .ToList();
        }

        private List<GiftPurchasesDTO> GroupByGift(List<Models.Purchase> purchases)
        {
            return purchases
                .GroupBy(p => p.GiftId)
                .Select(group => new GiftPurchasesDTO
                {
                    GiftId = group.Key,
                    GiftName = group.First().Gift?.Name ?? string.Empty,
                    Purchases = _mapper.Map<List<PurchaseDTO>>(group.ToList())
                })
                .ToList();
        }
    }
}
