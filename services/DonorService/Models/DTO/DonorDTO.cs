using System.ComponentModel.DataAnnotations;

namespace DonorService.Models.DTO
{
    public class DonorDTO
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Donor name is required")]
        [RegularExpression(@"^[a-zA-Zא-ת ]+$", ErrorMessage = "Donor name must contain letters only")]
        [MinLength(2, ErrorMessage = "Donor name must be at least 2 characters")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid email address format")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Phone is required")]
        [RegularExpression(@"^05\d{8}$", ErrorMessage = "Phone number must be a valid Israeli mobile number (10 digits, starts with 05)")]
        [StringLength(10, ErrorMessage = "Phone number must be exactly 10 digits")]
        public string Phone { get; set; } = string.Empty;
    }
}
