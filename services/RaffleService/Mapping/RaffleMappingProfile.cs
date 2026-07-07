using AutoMapper;
using RaffleService.Models;
using RaffleService.Models.DTO;

namespace RaffleService.Mapping
{
    public class RaffleMappingProfile : Profile
    {
        public RaffleMappingProfile()
        {
            CreateMap<Gift, GiftDTO>().ReverseMap();
            CreateMap<Purchase, PurchaseDTO>().ReverseMap();
        }
    }
}
