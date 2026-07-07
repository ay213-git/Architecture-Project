namespace DonorService.Models
{
    public class Gift
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int DonorId { get; set; }
        public Donor Donor { get; set; } = null!;
    }
}
