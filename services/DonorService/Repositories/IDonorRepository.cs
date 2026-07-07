using DonorService.Models;

namespace DonorService.Repositories
{
    public interface IDonorRepository
    {
        Task<int> AddAsync(Donor donor);
        Task<Donor?> GetByEmailAsync(string email);
        Task<Donor?> GetAsync(int id);
        Task<List<Donor>> GetAllAsync();
        Task UpdateAsync(Donor donor);
        Task DeleteAsync(int id);
        Task<List<Donor>> FilterByNameAsync(string name);
        Task<List<Donor>> FilterByEmailAsync(string email);
        Task<List<Donor>> FilterByGiftNameAsync(string giftName);
    }
}
