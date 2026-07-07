using System.ComponentModel.DataAnnotations;

namespace RaffleService.Models.DTO
{
    public class PurchaseDTO
    {
        public int Id { get; set; }

        [Required]
        [Range(1, int.MaxValue)]
        public int UserId { get; set; }

        [Required]
        [Range(1, int.MaxValue)]
        public int GiftId { get; set; }

        [Required]
        [Range(1, int.MaxValue)]
        public int Quantity { get; set; }

        public bool IsConfirmed { get; set; }
        public DateTime? ConfirmedDate { get; set; }
    }
}
