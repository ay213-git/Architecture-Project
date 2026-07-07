namespace RaffleService.Models.DTO
{
    public class GiftWinnerReportDTO
    {
        public int GiftId { get; set; }
        public string GiftName { get; set; } = string.Empty;
        public int WinnerUserId { get; set; }
    }
}
