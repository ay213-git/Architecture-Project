namespace RaffleService.Models.DTO
{
    public class GiftPurchasesDTO
    {
        public int GiftId { get; set; }
        public string GiftName { get; set; } = string.Empty;
        public List<PurchaseDTO> Purchases { get; set; } = new List<PurchaseDTO>();
    }
}
