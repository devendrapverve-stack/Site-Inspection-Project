using AutoMapper;
using Microsoft.EntityFrameworkCore;
using SiteInspectionManagement11.Data.SiteInspectionManagement.Data;
using SiteInspectionManagement11.Dtos;
using SiteInspectionManagement11.Enums;
using SiteInspectionManagement11.Models;
using UserDto = SiteInspectionManagement11.Dtos.UserDto;

namespace SiteInspectionManagement11.Services
{
    public class UserService : IUserService
    {
        private readonly AppDbContext _context;
        private readonly IMapper _mapper;
        private readonly IEmailService _emailService;

        public UserService(AppDbContext context, IMapper mapper, IEmailService emailService)
        {
            _context = context;
            _mapper = mapper;
            _emailService = emailService;
        }

        public async Task<UserDto> RegisterAsync(RegisterDto registerDto, string? profileImageFileName)
        {
            if (await _context.Users.AnyAsync(u => u.Email.ToLower() == registerDto.Email.ToLower()))
                throw new Exception("Email already registered");

            var user = _mapper.Map<User>(registerDto);

            user.EmailVerificationToken = Guid.NewGuid().ToString();
            user.EmailVerificationTokenExpiry = DateTime.UtcNow.AddHours(24);
            user.ProfileImage = profileImageFileName;

            await _context.Users.AddAsync(user);

            try
            {
                await _context.SaveChangesAsync();

            }
            catch (DbUpdateException dbEx)
            {
                throw new Exception("Database error: " + dbEx.InnerException?.Message ?? dbEx.Message);
            }

            return _mapper.Map<UserDto>(user);
        }


        //Verify Email Start
        public async Task<User?> VerifyEmailAsync(string email, string token)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email && u.EmailVerificationToken == token);

                if (user == null || user.EmailVerificationTokenExpiry < DateTime.UtcNow)
                    return null;

                user.EmailConfirmed = true;
                user.EmailVerificationToken = null;
                user.EmailVerificationTokenExpiry = null;

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return user;
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                // Log the error here if needed
                throw new Exception("An error occurred while verifying the email. Please try again.", ex);
            }
        }


        //Verify Email End

        public async Task<UserDto> Authenticate(LoginDto loginDto)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == loginDto.Email);

                if (user == null || !BCrypt.Net.BCrypt.Verify(loginDto.Password, user.PasswordHash))
                    throw new Exception("Invalid email or password.");

                if (!user.EmailConfirmed)
                    throw new Exception("Email not confirmed. Please verify your email before logging in.");

                // No DB changes, but commit just for consistency
                await transaction.CommitAsync();

                return new UserDto
                {
                    Id = user.Id,
                    FirstName = user.FirstName,
                    LastName = user.LastName,
                    Address = user.Address,
                    Phone = user.Phone,
                    Email = user.Email,
                    Role = user.Role.ToString(),
                    ProfileImage = user.ProfileImage
                };
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                throw new Exception("An error occurred during authentication. Please try again.", ex);
            }
        }



        //Verify Email End



        private string HashPassword(string password)
        {
            using var sha256 = System.Security.Cryptography.SHA256.Create();
            var hashedBytes = sha256.ComputeHash(System.Text.Encoding.UTF8.GetBytes(password));
            return Convert.ToBase64String(hashedBytes);
        }


        public async Task<User> GetByIdAsync(int id)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                var user = await _context.Users.FindAsync(id);
                if (user == null)
                    throw new Exception("User not found");

                await transaction.CommitAsync();
                return user;
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();
                throw; // rethrow the original exception
            }
        }


        public async Task UpdateProfileAsync(int userId, ProfileUpdateDto profileUpdateDto)
        {
            var user = await _context.Users.FindAsync(userId);
            if (user == null)
                throw new Exception("User not found.");

            _mapper.Map(profileUpdateDto, user);
            await _context.SaveChangesAsync();
        }

        public async Task<IEnumerable<User>> GetUsersByRoleAsync(UserRole role)
        {
            return await _context.Users
                .Where(u => u.Role == role)              
                .ToListAsync();
        }

        public async Task DeleteUserAsync(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user == null)
                throw new Exception("User not found");

            _context.Users.Remove(user);
            await _context.SaveChangesAsync();
        }

        public async Task<User> GetUserByIdAsync(int userId)
        {
            var user = await _context.Users.FindAsync(userId);
            if (user == null)
                throw new Exception("User not found.");
            return user;
        }

        // Confirm Email verication
        public async Task ConfirmEmailAsync(string email)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);
                if (user == null)
                    throw new Exception("User not found.");

                user.EmailConfirmed = true;
                await _context.SaveChangesAsync();

                await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                throw new Exception("Email confirmation failed. Please try again.", ex);
            }
        }

        // -------------------Set Password Async -------------------
        public async Task<bool> SetPasswordAsync(SetPasswordDto dto)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == dto.Email);

                if (user == null || user.EmailVerificationToken != dto.Token || user.EmailVerificationTokenExpiry < DateTime.UtcNow)
                    throw new Exception("Invalid or expired token.");

                if (dto.NewPassword != dto.ConfirmPassword)
                    throw new Exception("Passwords do not match.");

                user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.NewPassword);
                user.EmailConfirmed = true;
                user.EmailVerificationToken = null;
                user.EmailVerificationTokenExpiry = null;

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return true;
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                throw new Exception("Failed to set password. Please try again.", ex);
            }
        }


    }
}
