using DonorService.Data;
using DonorService.Models;
using Microsoft.EntityFrameworkCore;

namespace DonorService.Repositories
{
    public class DonorRepository : IDonorRepository
    {
        private readonly DonorDbContext _context;

        public DonorRepository(DonorDbContext context)
        {
            _context = context;
        }

        public async Task<int> AddAsync(Donor donor)
        {
            await _context.Donors.AddAsync(donor);
            await _context.SaveChangesAsync();
            return donor.Id;
        }

        public async Task<Donor?> GetByEmailAsync(string email)
        {
            return await _context.Donors
                .FirstOrDefaultAsync(d => d.Email == email);
        }

        public async Task<Donor?> GetAsync(int id)
        {
            return await _context.Donors
                .Include(d => d.Gifts)
                .FirstOrDefaultAsync(d => d.Id == id);
        }

        public async Task<List<Donor>> GetAllAsync()
        {
            return await _context.Donors
                .Include(d => d.Gifts)
                .ToListAsync();
        }

        public async Task UpdateAsync(Donor donor)
        {
            var existing = await _context.Donors
                .Include(d => d.Gifts)
                .FirstOrDefaultAsync(d => d.Id == donor.Id);

            if (existing == null)
                throw new InvalidOperationException("Donor not found");

            existing.Name = donor.Name;
            existing.Email = donor.Email;
            existing.Phone = donor.Phone;
            await _context.SaveChangesAsync();
        }

        public async Task DeleteAsync(int id)
        {
            var donor = await GetAsync(id);
            if (donor != null)
            {
                _context.Donors.Remove(donor);
                await _context.SaveChangesAsync();
            }
        }

        public async Task<List<Donor>> FilterByNameAsync(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return new List<Donor>();

            return await _context.Donors
                .Include(d => d.Gifts)
                .Where(d => EF.Functions.Like(d.Name, $"%{name}%"))
                .ToListAsync();
        }

        public async Task<List<Donor>> FilterByEmailAsync(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return new List<Donor>();

            return await _context.Donors
                .Include(d => d.Gifts)
                .Where(d => EF.Functions.Like(d.Email, $"%{email}%"))
                .ToListAsync();
        }

        public async Task<List<Donor>> FilterByGiftNameAsync(string giftName)
        {
            if (string.IsNullOrWhiteSpace(giftName))
                return new List<Donor>();

            return await _context.Donors
                .Include(d => d.Gifts)
                .Where(d => d.Gifts.Any(g => EF.Functions.Like(g.Name, $"%{giftName}%")))
                .ToListAsync();
        }
    }
}
