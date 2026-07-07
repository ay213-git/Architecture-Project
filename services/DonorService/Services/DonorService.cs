using AutoMapper;
using DonorService.Models;
using DonorService.Models.DTO;
using DonorService.Repositories;

namespace DonorService.Services
{
    public class DonorServiceManager : IDonorService
    {
        private readonly IDonorRepository _donorRepository;
        private readonly IMapper _mapper;
        private readonly ILogger<DonorServiceManager> _logger;

        public DonorServiceManager(IDonorRepository donorRepository, IMapper mapper, ILogger<DonorServiceManager> logger)
        {
            _donorRepository = donorRepository;
            _mapper = mapper;
            _logger = logger;
        }

        public async Task<int> CreateAsync(DonorDTO donorDTO)
        {
            var existing = await _donorRepository.GetByEmailAsync(donorDTO.Email);
            if (existing != null)
            {
                _logger.LogWarning("Donor with email {Email} already exists.", donorDTO.Email);
                throw new InvalidOperationException("Email already exists.");
            }

            var donor = _mapper.Map<Donor>(donorDTO);
            return await _donorRepository.AddAsync(donor);
        }

        public async Task<DonorDTO?> GetByIdAsync(int id)
        {
            var donor = await _donorRepository.GetAsync(id);
            return donor == null ? null : _mapper.Map<DonorDTO>(donor);
        }

        public async Task<List<DonorDTO>> GetAllAsync()
        {
            var donors = await _donorRepository.GetAllAsync();
            return _mapper.Map<List<DonorDTO>>(donors);
        }

        public async Task<bool> UpdateAsync(int id, DonorDTO donorDTO)
        {
            var existing = await _donorRepository.GetAsync(id);
            if (existing == null)
                return false;

            var donor = _mapper.Map<Donor>(donorDTO);
            donor.Id = id;
            await _donorRepository.UpdateAsync(donor);
            return true;
        }

        public async Task<bool> DeleteAsync(int id)
        {
            var existing = await _donorRepository.GetAsync(id);
            if (existing == null)
                return false;

            await _donorRepository.DeleteAsync(id);
            return true;
        }

        public async Task<List<DonorDTO>> FilterByNameAsync(string name)
        {
            var donors = await _donorRepository.FilterByNameAsync(name);
            return _mapper.Map<List<DonorDTO>>(donors);
        }

        public async Task<List<DonorDTO>> FilterByEmailAsync(string email)
        {
            var donors = await _donorRepository.FilterByEmailAsync(email);
            return _mapper.Map<List<DonorDTO>>(donors);
        }

        public async Task<List<DonorDTO>> FilterByGiftNameAsync(string giftName)
        {
            var donors = await _donorRepository.FilterByGiftNameAsync(giftName);
            return _mapper.Map<List<DonorDTO>>(donors);
        }
    }
}
