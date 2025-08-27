using Microsoft.AspNetCore.Mvc;
using SiteInspectionManagement11.Dtos;
using SiteInspectionManagement11.Services;
using SiteInspectionManagementSystem.Helpers;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using AutoMapper;
using Microsoft.EntityFrameworkCore;
using SiteInspectionManagement11.Data.SiteInspectionManagement.Data;
using Microsoft.EntityFrameworkCore.Metadata.Internal;

namespace SiteInspectionManagement11.Controllers
{
    public class AuthController : Controller
    {
        private readonly IUserService _userService;
        private readonly JwtTokenGenerator _jwtTokenGenerator;
        private readonly IMapper _mapper;
        private readonly IEmailService _emailService;
        private readonly AppDbContext _context;

        public AuthController(IUserService userService, JwtTokenGenerator jwtTokenGenerator, IMapper mapper, IEmailService emailService , AppDbContext context)
        {
            _userService = userService;
            _jwtTokenGenerator = jwtTokenGenerator;
            _mapper = mapper;
            _emailService = emailService;
            _context = context;
        }
        
        // Show login form
        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        // Handle login POST
        [HttpPost]
        public async Task<IActionResult> Login(LoginDto loginDto)
        {

           if (!ModelState.IsValid)
             return View(loginDto);

            try
            {
                var user = await _userService.Authenticate(loginDto);

               // var token = _jwtTokenGenerator.GenerateToken(user);

                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                    new Claim(ClaimTypes.Name, user.FirstName),
                    new Claim(ClaimTypes.Email, user.Email),
                    new Claim(ClaimTypes.Role, user.Role.ToString())
                };

                var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                var principal = new ClaimsPrincipal(identity);

                await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

               // return RedirectToAction("Index", "Home");
                return RedirectToAction("Index", user.Role.ToString());
            }
            catch (Exception ex)
            {
                if (ex.Message.Contains("Value cannot be null") && ex.Message.Contains("Parameter 's'"))
                {
                    ViewBag.Error = "Password is not set. Please set your password using the link sent to your email.";
                }
                else
                {
                    ViewBag.Error = ex.Message;
                }

                return View(loginDto);
            }
        }

        // Show register form
        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }
        //-------------------------------Register(POST)-------------------
        [HttpPost]
        public async Task<IActionResult> Register([FromForm] RegisterDto registerDto)
        {
            if (!ModelState.IsValid)
                return View(registerDto);
            
            string? savedFileName = null;


            // Handle profile image upload
            if (registerDto.ProfileImage != null && registerDto.ProfileImage.Length > 0)
            {
                var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/uploads");
                Directory.CreateDirectory(uploadsFolder); // Ensure it exists

                savedFileName = Guid.NewGuid().ToString() + Path.GetExtension(registerDto.ProfileImage.FileName);
                var filePath = Path.Combine(uploadsFolder, savedFileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await registerDto.ProfileImage.CopyToAsync(stream);
                }
            }

            try
            {
                var user = await _userService.RegisterAsync(registerDto , savedFileName);

                var encodedToken = Uri.EscapeDataString(user.EmailVerificationToken);
                var setPasswordLink = Url.Action("SetPassword", "Auth", new
                {
                    email = user.Email,
                    token = encodedToken
                }, Request.Scheme);

                await _emailService.SendEmailAsync(
                    user.Email,
                    "Verify your email",
                    $"<p>Thank you for registering, {user.FirstName}!</p>" +
                    $"<p><a href='{setPasswordLink}'>Click here to verify your email and set your password</a></p>" +
                    $"<p>This link will expire in 1 hours.</p>"
                );

                TempData["Success"] = "Registration successful. Please check your email to verify and set your password.";
                return RedirectToAction("Login");
            }
            catch (Exception ex)
            {
                ViewBag.Error = ex.Message;
                return View(registerDto);
            }
        }

        //[HttpGet]
        //public async Task<IActionResult> VerifyEmail(string email, string token)
        //{
        //    if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(token))
        //    {
        //        ViewBag.Error = "Invalid verification link.";
        //        return View("VerifyEmail"); // or Login view
        //    }

        //    var decodedToken = System.Web.HttpUtility.UrlDecode(token);
        //    var user = await _userService.VerifyEmailAsync(email, decodedToken);

        //    if (user == null)
        //    {
        //        ViewBag.Error = "Invalid or expired token.";
        //        return View("VerifyEmail"); // or Login view
        //    }

        //    TempData["Success"] = "Email verified successfully. Please login.";
        //    return RedirectToAction("Login");
        //}


        // Handle register POST
        //[HttpPost]
        //public async Task<IActionResult> Register(RegisterDto registerDto)
        //{
        //    if (!ModelState.IsValid)
        //        return View(registerDto);

        //    if (registerDto.Password != registerDto.ConfirmPassword)
        //    {
        //        ModelState.AddModelError("", "Passwords do not match");
        //        return View(registerDto);
        //    }

        //    try
        //    {
        //        var user = await _userService.RegisterAsync(registerDto);

        //        // Generate OTP
        //        var otp = new Random().Next(100000, 999999).ToString();

        //        // Store OTP (TempData or better: DB/Redis with expiration)
        //        TempData["OTP"] = otp;
        //        TempData["Email"] = user.Email;

        //        // Send OTP via Email
        //        await _emailService.SendVerificationEmailAsync(user.Email, otp);

        //        return RedirectToAction("VerifyOtp");
        //    }
        //    catch (Exception ex)
        //    {
        //        ViewBag.Error = ex.Message; // For popup to work
        //        return View(registerDto);
        //    }
        //}
        // Veryfication Otp Get
        //[HttpGet]
        //public IActionResult VerifyOtp()
        //{
        //    return View();
        //}

        //[HttpPost]
        //public async Task<IActionResult> VerifyOtp(string otp)
        //{
        //    var storedOtp = TempData["OTP"] as string;
        //    var email = TempData["Email"] as string;

        //    if (storedOtp == null || email == null)
        //    {
        //        ViewBag.Error = "Session expired. Please register again.";
        //        return RedirectToAction("Register");
        //    }

        //    if (otp == storedOtp)
        //    {
        //        await _userService.ConfirmEmailAsync(email);
        //        TempData["Success"] = "Email verified successfully. Please login.";
        //        return RedirectToAction("Login");
        //    }
        //    else
        //    {
        //        ViewBag.Error = "Invalid OTP.";
        //        TempData["OTP"] = storedOtp; // Persist again for retry
        //        TempData["Email"] = email;
        //        return View();
        //    }
        //}
        //Resend Otp 
        //[HttpPost]
        //public async Task<IActionResult> ResendOtp()
        //{
        //    var email = TempData["Email"] as string;
        //    if (string.IsNullOrEmpty(email))
        //    {
        //        TempData["Error"] = "Session expired. Please register again.";
        //        return RedirectToAction("Register");
        //    }

        //    var newOtp = new Random().Next(100000, 999999).ToString();

        //    // Re-store for verification
        //    TempData["OTP"] = newOtp;
        //    TempData["Email"] = email;

        //    await _emailService.SendVerificationEmailAsync(email, newOtp);
        //    TempData.Keep(); // Keep for redirect

        //    return RedirectToAction("VerifyOtp"); H
        //}
        //---------------------Set Password-----------------
        [HttpGet]
        public async Task<IActionResult> SetPassword(string email, string token)
        {
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(token))
            {
                TempData["ErrorMessage"] = "Invalid password setup link.";
                return RedirectToAction("LinkExpired");
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);

            if (user == null)
            {
                TempData["ErrorMessage"] = "User not found.";
                return RedirectToAction("LinkExpired");
            }

            if (user.EmailVerificationToken == null || user.EmailVerificationToken != token || user.EmailVerificationTokenExpiry < DateTime.UtcNow)
            {
                TempData["ErrorMessage"] = "This link has expired or has already been used.";
                return RedirectToAction("LinkExpired");
            }

            // Everything is valid — allow the user to set password
            return View(new SetPasswordDto { Email = email, Token = token });
        }

        [HttpGet]
        public IActionResult LinkExpired()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> SetPassword(SetPasswordDto dto)
        {
            if (!ModelState.IsValid)
                return View(dto);

            try
            {
                await _userService.SetPasswordAsync(dto);

                await _emailService.SendPasswordSetSuccessEmailAsync(dto.Email);

                TempData["Success"] = "Password has been created. You can now log in.";
                return RedirectToAction("Login");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
                return View(dto);
            }
        }

       [HttpPost]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login");
        }

        // Profile view (GET)
        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
                return RedirectToAction("Login");

            var user = await _userService.GetByIdAsync(userId);
            if (user == null)
            {
                return NotFound("User not found.");
            }

            var profileDto = new ProfileUpdateDto
            {
                FullName = user.FirstName,    
               
                Email = user.Email,
                ProfileImage = user.ProfileImage,
               
                // Add more fields if needed
            };

            return View(profileDto);
        }


        // Profile update (POST)
        [HttpPost]
        public async Task<IActionResult> UpdateProfile(ProfileUpdateDto profileDto)
        {
            if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
                return RedirectToAction("Login");

            try
            {
                await _userService.UpdateProfileAsync(userId, profileDto);
                TempData["Success"] = "Profile updated successfully.";
                return RedirectToAction("Profile");
            }
            catch (Exception ex)
            {
                ViewBag.Error = ex.Message;
                return View("Profile", profileDto);
            }
        }     
    }
}
