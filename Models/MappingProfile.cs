using AutoMapper;
using SiteInspectionManagement11.Dtos;
using SiteInspectionManagement11.Models;
using SiteInspectionManagement11.Enums;

public class MappingProfile : Profile
{
    public MappingProfile()
    {
        CreateMap<RegisterDto, User>()
            .ForMember(dest => dest.PasswordHash, opt => opt.Ignore())   // handled elsewhere
            .ForMember(dest => dest.PasswordHash, opt => opt.Ignore())  // Don't map password
            .ForMember(dest => dest.Role, opt => opt.Ignore())         // Ignore navigation properties if needed
            .AfterMap((src, dest) =>
            {
                if (Enum.TryParse<UserRole>(src.Role, true, out var parsedRole))
                {
                    dest.Role = parsedRole;
                }
                else
                {
                    dest.Role = UserRole.Client; // default fallback
                }
            });
        {
            CreateMap<RegisterDto, User>();
            CreateMap<User, UserDto>();
            CreateMap<User, ProfileUpdateDto>();
            CreateMap<ProfileUpdateDto, User>();
        }
    }
}
