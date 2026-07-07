using DonorService.Models.DTO;

namespace DonorService.Services
{
    public interface IDonorService
    {
        Task<int> CreateAsync(DonorDTO donorDTO);
        Task<DonorDTO?> GetByIdAsync(int id);
        Task<List<DonorDTO>> GetAllAsync();
        Task<bool> UpdateAsync(int id, DonorDTO donorDTO);
        Task<bool> DeleteAsync(int id);
        Task<List<DonorDTO>> FilterByNameAsync(string name);
        Task<List<DonorDTO>> FilterByEmailAsync(string email);
        Task<List<DonorDTO>> FilterByGiftNameAsync(string giftName);
    }
}
