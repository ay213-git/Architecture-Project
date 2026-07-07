namespace RaffleService.Models
{
    public class Purchase
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public int GiftId { get; set; }
        public Gift Gift { get; set; } = null!;
        public int Quantity { get; set; }
        public bool IsConfirmed { get; set; } = false;
        public DateTime? ConfirmedDate { get; set; }
    }
}
