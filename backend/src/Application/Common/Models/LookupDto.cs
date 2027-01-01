using backend.Domain.Entities;

namespace backend.Application.Common.Models;

public class LookupDto
{
    public Guid Id { get; init; }

    public string? Title { get; init; }

    private class Mapping : Profile
    {
        public Mapping()
        {
            CreateMap<Service, LookupDto>()
                .ForMember(dto => dto.Title, options => options.MapFrom(service => service.name));
            CreateMap<ServiceCategory, LookupDto>()
                .ForMember(dto => dto.Title, options => options.MapFrom(category => category.name));
            CreateMap<SalonPosition, LookupDto>()
                .ForMember(dto => dto.Title, options => options.MapFrom(position => position.name));
        }
    }
}
