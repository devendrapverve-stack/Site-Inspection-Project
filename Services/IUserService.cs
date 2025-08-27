using SiteInspectionManagement11.Dtos;
using SiteInspectionManagement11.Enums;
using SiteInspectionManagement11.Models;

namespace SiteInspectionManagement11.Services
{
    public interface IUserService
    {
        Task<UserDto> RegisterAsync(RegisterDto registerDto , string? profileImageFileName);
        Task<UserDto> Authenticate(LoginDto loginDto);

        Task<User> GetByIdAsync(int id);


        Task UpdateProfileAsync(int userId, ProfileUpdateDto profileUpdateDto);

        Task<User?> VerifyEmailAsync(string email, string token);


        Task<IEnumerable<User>> GetUsersByRoleAsync(UserRole role);
        Task DeleteUserAsync(int id);
        Task <User> GetUserByIdAsync(int userId);

        Task ConfirmEmailAsync(string email);

        Task<bool> SetPasswordAsync(SetPasswordDto dto);
    }
}
