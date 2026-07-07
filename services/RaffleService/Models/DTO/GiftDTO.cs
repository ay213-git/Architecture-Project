using System.ComponentModel.DataAnnotations;

namespace RaffleService.Models.DTO
{
    public class GiftDTO
    {
        public int Id { get; set; }

        [Required]
        public string Name { get; set; } = string.Empty;

        public string? Description { get; set; }

        [Required]
        [Range(0, double.MaxValue)]
        public decimal Price { get; set; }

        public bool IsRaffleDone { get; set; }
        public int? WinnerUserId { get; set; }
    }
}
