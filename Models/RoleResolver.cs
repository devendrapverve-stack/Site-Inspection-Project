using AutoMapper;
using SiteInspectionManagement11.Dtos;
using SiteInspectionManagement11.Enums;
using SiteInspectionManagement11.Models;

public class RoleResolver : IValueResolver<RegisterDto, User, UserRole>
{
    public UserRole Resolve(RegisterDto source, User destination, UserRole destMember, ResolutionContext context)
    {
        return Enum.TryParse<UserRole>(source.Role, true, out var role) ? role : UserRole.Client;
    }
}
