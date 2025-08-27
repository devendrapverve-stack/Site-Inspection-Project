using AutoMapper;
using Microsoft.EntityFrameworkCore;
using SiteInspectionManagement11.Data.SiteInspectionManagement.Data;
using SiteInspectionManagement11.Dtos;
using SiteInspectionManagement11.Enums;
using SiteInspectionManagement11.Models;
using SiteInspectionManagement11.Services;

namespace SiteInspectionManagement11.Repository

{
    public class UserRepository : IUserRepository
    {
        private readonly AppDbContext _context;
        private readonly IMapper _mapper;
        private readonly IEmailService _emailService;

        public UserRepository(AppDbContext context, IMapper mapper, IEmailService emailService)
        {
            _context = context;
            _mapper = mapper;
            _emailService = emailService;
        }

        public async Task<UserDto> RegisterAsync(RegisterDto registerDto)
        {
            // Check if email already exists
            if (await _context.Users.AnyAsync(u => u.Email.ToLower() == registerDto.Email.ToLower()))
                throw new Exception("Email already registered");

            var user = _mapper.Map<User>(registerDto);

            // Hash password and set verification fields
            //user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(registerDto.Password);
            //user.EmailConfirmed = false

            user.EmailVerificationToken = Guid.NewGuid().ToString();
            user.EmailVerificationTokenExpiry = DateTime.UtcNow.AddHours(24);

            // Save user to database
            await _context.Users.AddAsync(user);
            await _context.SaveChangesAsync();

            try
            {

                // Prepare email verification link

                string setPasswordLink = $"https://localhost:7077/Auth/VerifyEmail?email={user.Email}&token={user.EmailVerificationToken}";

                // Attempt to send email
                await _emailService.SendEmailAsync(
                    user.Email,
                    "Verify your email",
                   $"<p>Thank you for registering! {user.FirstName} </p><p><a href='{setPasswordLink}'>Click here to Set your Password</a></p>" +
                    $"<p>This link will expire in 24 hours.</p>"
                );
            }
            catch (Exception ex)
            {
                // Roll back: remove the newly created user if email sending fails
                _context.Users.Remove(user);
                await _context.SaveChangesAsync();

                // Rethrow with user-friendly message
                throw new Exception("Registration failed while sending verification email. Please try again.");
            }

            // Return mapped DTO
            return _mapper.Map<UserDto>(user);
        }


        //Verify Email Start
        public async Task<User?> VerifyEmailAsync(string email, string token)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email && u.EmailVerificationToken == token);

            if (user == null || user.EmailVerificationTokenExpiry < DateTime.UtcNow)
                return null;

            user.EmailConfirmed = true;
            user.EmailVerificationToken = null;
            user.EmailVerificationTokenExpiry = null;

            await _context.SaveChangesAsync();
            return user;
        }
        //Verify Email End

        public async Task<UserDto> Authenticate(LoginDto loginDto)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == loginDto.Email);

            if (user == null || !BCrypt.Net.BCrypt.Verify(loginDto.Password, user.PasswordHash))
                throw new Exception("Invalid email or password.");

            if (!user.EmailConfirmed)
                throw new Exception("Email not confirmed. Please verify your email before logging in.");

            return new UserDto
            {
                Id = user.Id,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Address = user.Address,
                Phone = user.Phone,
                Email = user.Email,
                Role = user.Role.ToString()  // Convert enum/int to string
            };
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
            var user = await _context.Users.FindAsync(id);
            if (user == null)
                throw new Exception("User not found");
            return user;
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
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);
            if (user == null)
                throw new Exception("User not found.");

            user.EmailConfirmed = true;
            await _context.SaveChangesAsync();
        }
        // -------------------Set Password Async -------------------
        public async Task<bool> SetPasswordAsync(SetPasswordDto dto)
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
            return true;
        }

    }
}
