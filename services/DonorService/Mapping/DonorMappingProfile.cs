using AutoMapper;
using DonorService.Models;
using DonorService.Models.DTO;

namespace DonorService.Mapping
{
    public class DonorMappingProfile : Profile
    {
        public DonorMappingProfile()
        {
            CreateMap<Donor, DonorDTO>().ReverseMap();
        }
    }
}
