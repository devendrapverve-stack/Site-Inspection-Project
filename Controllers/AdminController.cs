using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SiteInspectionManagement11.Data.SiteInspectionManagement.Data;
using SiteInspectionManagement11.Dtos;
using SiteInspectionManagement11.Enums;
using SiteInspectionManagement11.Models;
using SiteInspectionManagement11.Services;
using OfficeOpenXml;
using System.Security.Claims;
using Humanizer;
using Microsoft.Data.SqlClient;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Data.SqlTypes;

namespace SiteInspectionManagement11.Controllers
{
    [Authorize(Roles = nameof(UserRole.Admin))]
    public class AdminController : Controller
    {
        private readonly IUserService _userService;
        private readonly ISiteService _siteService;
        private readonly AppDbContext _context;
        private readonly IEmailService _emailService;


        public AdminController(IUserService userService, ISiteService siteService , AppDbContext context , IEmailService emailService)

        {
            _userService = userService;
            _siteService = siteService;
            _context = context;
            _emailService = emailService;


        }


        // ---------------- Dashboard ----------------

        public async Task<IActionResult> Index()
        {
            var Id  = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));

            var user = await _userService.GetByIdAsync(Id);

            ViewBag.ProfileImage = user.ProfileImage ?? "default.png";


            ViewBag.ClientCount = _context.Users.Count(u => u.Role == UserRole.Client);
            ViewBag.InspectorCount = _context.Users.Count(u => u.Role == UserRole.Inspector);
            ViewBag.SiteCount = _context.Sites.Count();
            ViewBag.AssignmentCount = _context.Sites.Count(s => s.InspectorId != null && s.ClientId != null);
            ViewBag.RequestCount = _context.ReassessmentRequests.Count();
         
            return View();
        }
        
        // ---------------- Inspectors ----------------
        
        [HttpGet]
        public IActionResult CreateInspector()
        {
            return View();
        }



        [HttpGet]
        public async Task<IActionResult> Inspectors()
        {
            var inspectors = await _userService.GetUsersByRoleAsync(UserRole.Inspector);
            return View(inspectors);
        }

        [HttpPost]
        public async Task<IActionResult> CreateInspector(RegisterDto dto, IFormFile ProfileImageFile)
        {
            dto.Role = UserRole.Inspector.ToString();
            string? profileImageFileName = null;

            if (ProfileImageFile != null && ProfileImageFile.Length > 0)
            {
                profileImageFileName = Guid.NewGuid() + Path.GetExtension(ProfileImageFile.FileName);
                var savePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/uploads", profileImageFileName);

                Directory.CreateDirectory(Path.GetDirectoryName(savePath)!);

                using (var stream = new FileStream(savePath, FileMode.Create))
                {
                    await ProfileImageFile.CopyToAsync(stream);
                }
            }

            await using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                var user = await _userService.RegisterAsync(dto, profileImageFileName);

                // Check if user is null or SaveChangesAsync likely failed
                if (user == null || string.IsNullOrEmpty(user.Email))
                    throw new Exception("Inspector not created. Please try again.");

                var encodedToken = Uri.EscapeDataString(user.EmailVerificationToken);
                var setPasswordLink = Url.Action("SetPassword", "Auth", new
                {
                    email = user.Email,
                    token = encodedToken
                }, Request.Scheme);

                await _emailService.SendVerificationEmailAsync(user.Email, setPasswordLink);
                await transaction.CommitAsync();

                TempData["Message"] = "Inspector created. Please check the email to set password.";
                return RedirectToAction("Inspectors");
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();

                if (ex.Message.Contains("An exception was thrown while attempting to evaluate a LINQ query"))
                {
                    TempData["Message"] = "Please fill the inspector form carefully after save inspector.";
                }
                else if (ex.Message.Contains("Inspector not created"))
                {
                    TempData["Message"] = "Inspector not created. Please try again.";
                }
                else
                {
                    TempData["Message"] = ex.Message;
                }

                return View(dto);
            }
        }



        // GET: Admin/EditInspector
        [HttpGet]
        public async Task<IActionResult> EditInspector(int id)
        {
            var inspector = await _context.Users.FindAsync(id);
            if (inspector == null)
            {
                return NotFound();
            }
            return View(inspector);
        }

        // POST: Admin/EditInspector
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditInspector(User model, string? NewPassword, IFormFile? ProfileImageFile)
        {

            if (ModelState.IsValid)
            {

                var inspector = await _context.Users.FindAsync(model.Id);
                string olderInspectorEmail = string.Empty;
                if (inspector == null)
                {
                    TempData["Message"] = "Inspector not found.";
                    return RedirectToAction("Inspectors");
                }

                await using var transaction = await _context.Database.BeginTransactionAsync(); // Begin transaction

                try
                {
                    // Save the uploaded image if provided
                    if (ProfileImageFile != null && ProfileImageFile.Length > 0)
                    {
                        var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
                        Directory.CreateDirectory(uploadsFolder);

                        var uniqueFileName = $"{Guid.NewGuid()}_{Path.GetFileName(ProfileImageFile.FileName)}";
                        var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                        using (var fileStream = new FileStream(filePath, FileMode.Create))
                        {
                            await ProfileImageFile.CopyToAsync(fileStream);
                        }

                        // Delete old image if exists
                        if (!string.IsNullOrEmpty(inspector.ProfileImage))
                        {
                            var oldFilePath = Path.Combine(uploadsFolder, inspector.ProfileImage);
                            if (System.IO.File.Exists(oldFilePath))
                            {
                                System.IO.File.Delete(oldFilePath);
                            }
                        }

                        inspector.ProfileImage = uniqueFileName;
                    }

                    // If email is changed
                    if (!string.Equals(inspector.Email, model.Email, StringComparison.OrdinalIgnoreCase))
                    {
                        var duplicateEmail = await _context.Users.AnyAsync(u => u.Email == model.Email && u.Id != model.Id);
                        if (duplicateEmail)
                        {
                            TempData["Error"] = "This email is already in use.";
                            return View(model);
                        }

                        olderInspectorEmail = inspector.Email;
                        inspector.EmailVerificationToken = Guid.NewGuid().ToString();
                        inspector.EmailVerificationTokenExpiry = DateTime.UtcNow.AddHours(24);
                        inspector.EmailConfirmed = false;

                        inspector.Email = model.Email;
                    }

                    // Update other fields
                    inspector.FirstName = model.FirstName;
                    inspector.LastName = model.LastName;
                    inspector.Address = model.Address;
                    inspector.Phone = model.Phone;

                    if (!string.IsNullOrWhiteSpace(NewPassword))
                    {
                        inspector.PasswordHash = BCrypt.Net.BCrypt.HashPassword(NewPassword);
                    }

                    // Save changes
                    _context.Users.Update(inspector);
                    await _context.SaveChangesAsync();

                    await transaction.CommitAsync();    // Commit the transaction
                                                    

                    // If email changed, send verification
                    if (!string.IsNullOrEmpty(olderInspectorEmail) && !string.Equals(inspector.Email, olderInspectorEmail, StringComparison.OrdinalIgnoreCase))
                    {
                        var encodedToken = Uri.EscapeDataString(inspector.EmailVerificationToken);
                        var setPasswordLink = Url.Action("SetPassword", "Auth", new
                        {
                            email = inspector.Email,
                            token = encodedToken
                        }, Request.Scheme);

                        await _emailService.SendVerificationEmailAsync(inspector.Email, setPasswordLink);

                        TempData["Message"] = "Email changed. Please verify the new email and set password.";
                    }
                    else
                    {
                        TempData["Message"] = "Inspector updated successfully.";
                    }

                    return RedirectToAction("Inspectors");
                }
                catch (DbUpdateException dbEx)
                {
                    await transaction.RollbackAsync();     // Rollback transaction
                    string error = dbEx.InnerException?.Message ?? dbEx.Message;

                    if (error.Contains("Cannot insert the value NULL into column 'Email'"))
                    {
                        TempData["Message"] = "Please fill the form carefully. Email is required.";
                    }
                    else if (error.Contains("UNIQUE") || error.Contains("duplicate"))
                    {
                        TempData["Message"] = "This email is already associated with another user.";
                    }
                    else
                    {
                        TempData["Message"] = "A database error occurred while saving the inspector.";
                    }

                    return RedirectToAction("Inspectors");
                }
                catch (Exception ex)
                {
                    await transaction.RollbackAsync();    // Rollback transaction
                    TempData["Message"] = "An unexpected error occurred: " + ex.Message;
                    return RedirectToAction("Inspectors");
                }
            }

            return View(model);

        }


        //--------Verify otp edit Inspector

        //[HttpGet]
        //public IActionResult VerifyOtp
        //()
        //{
        //    return View();
        //}

        //[HttpPost]
        //public async Task<IActionResult> VerifyOtpEditInspector(string otp)
        //{
        //    var storedOtp = TempData["OTP"] as string;
        //    var email = TempData["Email"] as string;
        //    var userIdStr = TempData["UserId"] as string;

        //    if (storedOtp == null || email == null || userIdStr == null)
        //    {
        //        TempData["Error"] = "Session expired. Please retry.";
        //        return RedirectToAction("Inspectors");
        //    }

        //    if (otp != storedOtp)
        //    {
        //        TempData["OTP"] = storedOtp;
        //        TempData["Email"] = email;
        //        TempData["UserId"] = userIdStr;
        //        TempData.Keep();
        //        ViewBag.Error = "Invalid OTP.";
        //        return View();
        //    }

        //    int userId = int.Parse(userIdStr);
        //    var user = await _context.Users.FindAsync(userId);
        //    if (user == null)
        //        return NotFound();

        //    user.Email = email;
        //    user.FirstName = TempData["FirstName"]?.ToString();
        //    user.LastName = TempData["LastName"]?.ToString();
        //    user.Address = TempData["Address"]?.ToString();
        //    user.Phone = TempData["Phone"]?.ToString();

        //    string newPassword = TempData["NewPassword"]?.ToString();
        //    if (!string.IsNullOrWhiteSpace(newPassword))
        //    {
        //        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
        //    }

        //    _context.Users.Update(user);
        //    await _context.SaveChangesAsync();

        //    TempData["Message"] = "Inspector updated successfully after OTP verification.";
        //    return RedirectToAction("Inspectors");
        //}

        //---------Resend Otp------------------- 

        //[HttpPost]
        //public async Task<IActionResult> ResendOtpEditInspector()
        //{
        //    var email = TempData["Email"] as string;
        //    var userId = TempData["UserId"] as string;

        //    if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(userId))
        //    {
        //        TempData["Error"] = "Session expired. Please try again.";
        //        return RedirectToAction("Inspectors");
        //    }

        //    var newOtp = new Random().Next(100000, 999999).ToString();
        //    TempData["OTP"] = newOtp;
        //    TempData.Keep(); // Keeps all keys for the next request

        //    await _emailService.SendVerificationEmailAsync(email, newOtp);

        //    TempData["Message"] = "OTP resent successfully.";
        //    return RedirectToAction("VerifyOtpEditInspector");
        //}


        [HttpPost]
        public async Task<IActionResult> DeleteInspector(int id)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();
          

            try
            {
                // Step 1: Check if the inspector exists
                var inspector = await _context.Users.FindAsync(id);
                if (inspector == null)
                {
                    TempData["Error"] = "Inspector not found.";
                    return RedirectToAction("Inspectors");
                }

                // Step 2: Check if inspector is assigned to any sites
                bool isAssigned = await _context.Sites.AnyAsync(s => s.InspectorId == id);
                if (isAssigned)
                {
                    TempData["Error"] = "Cannot delete this inspector because they are assigned to one or more sites.";
                    return RedirectToAction("Inspectors");
                }

                // Step 3: Proceed with deletion

                   await _userService.DeleteUserAsync(id);


                // Commit if successful

                await transaction.CommitAsync();

                TempData["SuccessInspector"] = "Inspector deleted successfully.";

               

                  
            }
            catch (DbUpdateException ex)
            {
                await transaction.RollbackAsync();  //Rollback on DB failure

                // Step 4: Handle DB-level foreign key constraint exceptions
                if (ex.InnerException != null && ex.InnerException.Message.Contains("FK_Sites_Users_InspectorId"))
                {
                    TempData["Error"] = "Cannot delete this inspector because they are assigned to one or more sites.";
                }
                else
                {
                    TempData["Error"] = "A database error occurred while deleting the inspector.";
                }
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();   //Rollback on unexpected error

                TempData["Error"] = "An unexpected error occurred while deleting the inspector.";
            }         

            return RedirectToAction("Inspectors");
        }



        // ---------------- Clients ----------------

        [HttpGet]
        public IActionResult CreateClient()
        {
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> Clients()
        {
            var clients = await _userService.GetUsersByRoleAsync(UserRole.Client);
            return View(clients);
        }


        [HttpPost]
        public async Task<IActionResult> CreateClient(RegisterDto dto , IFormFile ProfileImageFile)
        {
            dto.Role = UserRole.Client.ToString();

            string? profileImageFileName = null;

            if (ProfileImageFile != null && ProfileImageFile.Length > 0)
            {
                // Generate unique filename
                profileImageFileName = Guid.NewGuid().ToString() + Path.GetExtension(ProfileImageFile.FileName);

                var imagePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/uploads", profileImageFileName);

                // Ensure directory exists
                Directory.CreateDirectory(Path.GetDirectoryName(imagePath)!);

                using (var stream = new FileStream(imagePath, FileMode.Create))
                {
                    await ProfileImageFile.CopyToAsync(stream);
                }
            }

            await using var transaction = await _context.Database.BeginTransactionAsync(); // Begin transaction

            try
            {
                var user = await _userService.RegisterAsync(dto, profileImageFileName);

                var encodedToken = Uri.EscapeDataString(user.EmailVerificationToken);
                var setPasswordLink = Url.Action("SetPassword", "Auth", new
                {
                    email = user.Email,
                    token = encodedToken
                }, Request.Scheme);

                //  Send the Set Password email
                await _emailService.SendVerificationEmailAsync(user.Email, setPasswordLink);

                await transaction.CommitAsync(); // Commit the transaction


                TempData["Message"] = "Client created. Please check the email to set password.";
                return RedirectToAction("Clients");
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync(); // Rollback if any error occurs

                if (ex.Message.Contains("An exception was thrown while attempting to evaluate a LINQ query"))
                {
                    TempData["Message"] = "Please fill the client form carefully after save client.";
                }

                else if (ex.Message.Contains("Connection") || ex.InnerException?.Message.Contains("Connection") == true)
                {
                    TempData["Message"] = "Connection failed. Please try again.";
                }

                else
                {
                    TempData["Message"] = /*"An unexpected error occurred: "*/ ex.Message;
                }

                return View(dto);
            }
        }


        [HttpPost]
        public async Task<IActionResult> DeleteClient(int id)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                // Step 1: Check if the client exists
                var client = await _context.Users.FindAsync(id);
                if (client == null)
                {
                    TempData["Error"] = "Client not found.";
                    return RedirectToAction("Clients");
                }

                // Step 2: Check if client is assigned to any sites
                bool isAssigned = await _context.Sites.AnyAsync(s => s.ClientId == id);
                if (isAssigned)
                {
                    TempData["Error"] = "Cannot delete this client because they are assigned to one or more sites.";
                    return RedirectToAction("Clients");
                }

                // Step 3: Proceed with deletion
                await _userService.DeleteUserAsync(id);

                await transaction.CommitAsync(); //Commit if deletion successful

                TempData["Success"] = "Client deleted successfully.";
            }
            catch (DbUpdateException ex)
            {
                await transaction.RollbackAsync();    //Rollback on DB update exception

                // Step 4: Handle DB-level foreign key constraint exceptions
                if (ex.InnerException != null && ex.InnerException.Message.Contains("FK_Sites_Users_ClientId"))
                {
                    TempData["Error"] = "Cannot delete this client because they are assigned to one or more sites.";
                }
                else
                {
                    TempData["Error"] = "A database error occurred while deleting the client before request reassessment.";
                }
            }
            catch (Exception)
            {
                await transaction.RollbackAsync();   //Rollback on unexpected error
                TempData["Error"] = "An unexpected error occurred while deleting the client.";
            }

            return RedirectToAction("Clients");
        }


        // GET: Show the Edit form
        // GET: Show the Edit Client Form

        [HttpGet]
        public async Task<IActionResult> EditClient(int id)
        {
            var client = await _context.Users.FindAsync(id);
            if (client == null)
            {
                return NotFound();
            }
            return View(client);
        }

        // POST: Save updated client data
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditClient(User model, string? NewPassword, IFormFile? ProfileImageFile)
        {

            if (ModelState.IsValid)
            {

                var existingUser = await _context.Users.FindAsync(model.Id);


                if (existingUser == null)

                {

                    TempData["Message"] = "User not found.";
                    return RedirectToAction("Clients");

                }


                try
                {
                    // Save the uploaded image if provided
                    if (ProfileImageFile != null && ProfileImageFile.Length > 0)
                    {
                        var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
                        Directory.CreateDirectory(uploadsFolder);

                        var uniqueFileName = $"{Guid.NewGuid()}_{Path.GetFileName(ProfileImageFile.FileName)}";
                        var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                        using (var fileStream = new FileStream(filePath, FileMode.Create))
                        {
                            await ProfileImageFile.CopyToAsync(fileStream);
                        }

                        // Delete old image if exists
                        if (!string.IsNullOrEmpty(existingUser.ProfileImage))
                        {
                            var oldFilePath = Path.Combine(uploadsFolder, existingUser.ProfileImage);
                            if (System.IO.File.Exists(oldFilePath))
                            {
                                System.IO.File.Delete(oldFilePath);
                            }
                        }

                        existingUser.ProfileImage = uniqueFileName;

                    }

                    //  await using var transaction = await _context.Database.BeginTransactionAsync();


                    // If email changed
                    if (!string.Equals(existingUser.Email, model.Email, StringComparison.OrdinalIgnoreCase))
                    {
                        var duplicateEmail = await _context.Users.AnyAsync(u => u.Email == model.Email && u.Id != model.Id);
                        if (duplicateEmail)
                        {
                            TempData["Error"] = "This email is already in use.";
                            return View(model);
                        }

                        existingUser.EmailVerificationToken = Guid.NewGuid().ToString();
                        existingUser.EmailVerificationTokenExpiry = DateTime.UtcNow.AddHours(24);
                        existingUser.EmailConfirmed = false;

                        existingUser.FirstName = model.FirstName;
                        existingUser.LastName = model.LastName;
                        existingUser.Address = model.Address;
                        existingUser.Phone = model.Phone;


                        if (!string.IsNullOrWhiteSpace(NewPassword))
                        {
                            existingUser.PasswordHash = BCrypt.Net.BCrypt.HashPassword(NewPassword);
                        }

                        existingUser.Email = model.Email;
                    
                        _context.Users.Update(existingUser);
                        await _context.SaveChangesAsync();

                        // await transaction.CommitAsync();

                        // Send verification link
                        var encodedToken = Uri.EscapeDataString(existingUser.EmailVerificationToken);
                        var setPasswordLink = Url.Action("SetPassword", "Auth", new
                        {
                            email = existingUser.Email,
                            token = encodedToken
                        }, Request.Scheme);

                        await _emailService.SendVerificationEmailAsync(existingUser.Email, setPasswordLink);

                        TempData["Message"] = "Email changed. Please check your new email to verify and set password.";
                        return RedirectToAction("Clients");
                    }

                    // No email change
                    existingUser.FirstName = model.FirstName;
                    existingUser.LastName = model.LastName;
                    existingUser.Address = model.Address;
                    existingUser.Phone = model.Phone;

                    if (!string.IsNullOrWhiteSpace(NewPassword))
                    {
                        existingUser.PasswordHash = BCrypt.Net.BCrypt.HashPassword(NewPassword);
                    }

                    _context.Users.Update(existingUser);
                    await _context.SaveChangesAsync();

                    TempData["Message"] = "Client updated successfully.";
                    return RedirectToAction("Clients");
                }
                catch (DbUpdateException dbEx)
                {
                    string innerMessage = dbEx.InnerException?.Message ?? "";

                    if (innerMessage.Contains("Cannot insert the value NULL into column 'Email'"))
                    {
                        TempData["Message"] = "Please fill the form carefully. Email is required.";
                    }
                    else if (innerMessage.Contains("UNIQUE") || innerMessage.Contains("duplicate"))
                    {
                        TempData["Message"] = "A user with this email already exists.";
                    }
                    else
                    {
                        TempData["Message"] = "A database error occurred while saving the client.";
                    }

                    return RedirectToAction("Clients");
                }
                catch (Exception ex)
                {
                    TempData["Message"] = "An unexpected error occurred: " + ex.Message;
                    return RedirectToAction("Clients");
                }
            }
            return View(model);

        }
        

        //[HttpGet]
        //public IActionResult VerifyOtpEditClient()
        //{
        //    return View();
        //}
        //// -----Verify Otp Edit Client
        //[HttpPost]
        //public async Task<IActionResult> VerifyOtpEditClient(string otp)
        //{
        //    var storedOtp = TempData["OTP"] as string;
        //    var email = TempData["Email"] as string;
        //    var userIdStr = TempData["UserId"] as string;

        //    if (storedOtp == null || email == null || userIdStr == null)
        //    {
        //        TempData["Error"] = "Session expired. Please retry.";
        //        return RedirectToAction("Clients");
        //    }

        //    if (otp != storedOtp)
        //    {
        //        ViewBag.Error = "Invalid OTP.";
        //        TempData.Keep(); // keep data for retry
        //        return View();
        //    }

        //    int userId = int.Parse(userIdStr);
        //    var user = await _context.Users.FindAsync(userId);
        //    if (user == null)
        //        return NotFound();

        //    // Check again if email is duplicate (someone might've registered during this delay)
        //    var emailExists = await _context.Users.AnyAsync(u => u.Email == email && u.Id != user.Id);
        //    if (emailExists)
        //    {
        //        TempData["Error"] = "This email is already taken.";
        //        return RedirectToAction("EditClient", new { id = user.Id });
        //    }

        //    user.Email = email;
        //    user.FirstName = TempData["FirstName"]?.ToString();
        //    user.LastName = TempData["LastName"]?.ToString();
        //    user.Address = TempData["Address"]?.ToString();
        //    user.Phone = TempData["Phone"]?.ToString();

        //    var newPassword = TempData["NewPassword"]?.ToString();
        //    if (!string.IsNullOrWhiteSpace(newPassword))
        //    {
        //        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
        //    }

        //    _context.Users.Update(user);
        //    await _context.SaveChangesAsync();

        //    TempData["Message"] = "Client updated successfully after email verification.";
        //    return RedirectToAction("Clients");
        //}
        //---------------Confirm Email------------------
        //--------Resend otp edit client
        //[HttpPost]
        //public async Task<IActionResult> ResendOtpEditClient()
        //{
        //    var email = TempData["Email"] as string;
        //    var userId = TempData["UserId"] as string;

        //    if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(userId))
        //    {
        //        TempData["Error"] = "Session expired. Please try again.";
        //        return RedirectToAction("Clients");
        //    }

        //    var newOtp = new Random().Next(100000, 999999).ToString();
        //    TempData["OTP"] = newOtp;
        //    TempData.Keep();

        //    await _emailService.SendVerificationEmailAsync(email, newOtp);

        //    TempData["Message"] = "OTP resent successfully.";
        //    return RedirectToAction("VerifyOtpEditClient");
        //}

        // ---------------- Sites ----------------
        [HttpGet]
        public async Task<IActionResult> Sites()
        {
            try
            {
                var sites = await _siteService.GetAllSitesAsync();
                return View(sites);
            }
            catch (SqlNullValueException ex)
            {
                // Log the exception (optional)
                Console.WriteLine("SQL Null Value Exception: " + ex.Message);

                // Optionally show a friendly error message to the user
                TempData["Error"] = "Some site data could not be loaded due to missing values.";
                return View("Error"); // Or redirect to a generic error view
            }
            catch (Exception ex)
            {
                // Log other types of exceptions
                Console.WriteLine("General Exception: " + ex.Message);

                TempData["Error"] = "An unexpected error occurred while loading the sites.";
                return View("Error");
            }
        }




        // GET: Show the form
        //[HttpGet]
        // public IActionResult CreateSite()
        // {
        //     return View();
        // }
        //   GET: Show CreateSite form


        [HttpGet]
        public async Task<IActionResult> CreateSite()
        {
            // Inspectors Dropdown
            //ViewBag.Inspectors = new SelectList(
            //    await _context.Users
            //        .Where(u => u.Role == UserRole.Inspector)
            //        .ToListAsync(),
            //    "Id", "FirstName"
            //);
            
            //// Clients Dropdown
            //   ViewBag.Clients = new SelectList(
            //    await _context.Users
            //        .Where(u => u.Role == UserRole.Client)
            //        .ToListAsync(),
            //    "Id", "FirstName"
            //);

            var model = new Site

            {
                StartDate = DateTime.UtcNow
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateSite(Site dto)
        {

            try
            {
                if (dto.EndDate <= dto.StartDate)
                {
                    TempData["ErrorMessage"] = "End Date must be greater than Start Date.";
                    return View(dto);
                }

                var duplicateSite = await _context.Sites
                 .AnyAsync(s => s.Name.Trim().ToLower() == dto.Name.Trim().ToLower());

                if (duplicateSite)
                {
                    TempData["ErrorMessage"] = "A site with the same name already exists.";

                    // Repopulate dropdowns
                    //ViewBag.Inspectors = new SelectList(
                    //    await _context.Users.Where(u => u.Role == UserRole.Inspector).ToListAsync(), "Id", "FirstName");

                    //ViewBag.Clients = new SelectList(
                    //    await _context.Users.Where(u => u.Role == UserRole.Client).ToListAsync(), "Id", "FirstName");

                    return View(dto);
                }

                if (!ModelState.IsValid)
                {
                    TempData["ErrorMessage"] = "Please fill all required fields correctly.";

                    // Repopulate dropdowns
                    //ViewBag.Inspectors = new SelectList(
                    //    await _context.Users.Where(u => u.Role == UserRole.Inspector).ToListAsync(),
                    //    "Id", "FirstName");

                    //ViewBag.Clients = new SelectList(
                    //    await _context.Users.Where(u => u.Role == UserRole.Client).ToListAsync(),
                    //    "Id", "FirstName");

                    return View(dto);
                }

                // Handle image upload
                if (dto.ImageFile != null && dto.ImageFile.Length > 0)
                {
                    string uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/images/sites");
                    Directory.CreateDirectory(uploadsFolder); // Ensure folder exists

                    string uniqueFileName = Guid.NewGuid().ToString() + "_" + dto.ImageFile.FileName;
                    string filePath = Path.Combine(uploadsFolder, uniqueFileName);

                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await dto.ImageFile.CopyToAsync(fileStream);
                    }

                    dto.ImagePath = "/images/sites/" + uniqueFileName; // Save relative path for use in <img> src
                }

                await _siteService.CreateSiteAsync(dto);

                TempData["SuccessMessageSite"] = "Site created successfully!";
                return RedirectToAction("Sites");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "before creating the site after  click add site: ";  /*ex.Message*/

                // Repopulate dropdowns again if error
                //ViewBag.Inspectors = new SelectList(
                //    await _context.Users.Where(u => u.Role == UserRole.Inspector).ToListAsync(),
                //    "Id", "FirstName");

                //ViewBag.Clients = new SelectList(
                //    await _context.Users.Where(u => u.Role == UserRole.Client).ToListAsync(),
                //    "Id", "FirstName");

                return View(dto);
            }
        }


        [HttpPost]
        public async Task<IActionResult> DeleteSite(int id)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                // Step 1: Check if the site exists
                var site = await _context.Sites.FindAsync(id);
                if (site == null)
                {
                    TempData["Error"] = "Site not found.";
                    return RedirectToAction("Sites");
                }

                // Step 2: Proceed with deletionh
                await _siteService.DeleteSiteAsync(id);

                // Step 3: Commit transaction
                await transaction.CommitAsync();

                TempData["DeleteSiteSuccess"] = "Site deleted successfully.";
            }
            catch (DbUpdateException ex)
            {
                await transaction.RollbackAsync();

                // Step 3: Handle DB-level foreign key constraint exceptions
                if (ex.InnerException != null && (
                        ex.InnerException.Message.Contains("FK_InspectionReports_Sites_SiteId") ||
                        ex.InnerException.Message.Contains("FK_Assignments_Sites_SiteId")
                    ))
                {
                    TempData["Error"] = "Cannot delete this site because it is linked to inspection reports or assignments.";
                }
                else
                {
                    TempData["Error"] = "A database error occurred while deleting the site.";
                }
            }
            catch (Exception)
            {
                TempData["Error"] = "An unexpected error occurred while deleting the site.";
            }

            return RedirectToAction("Sites");
        }



        //------------------Edit Site --------------------------------
        [HttpGet]
        public async Task<IActionResult> EditSite(int id)
        {
            var site = await _context.Sites.FindAsync(id);
            if (site == null)
            {
                return NotFound();
            }

            return View(site);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditSite(Site model)
        {
            if (model.EndDate <= model.StartDate)
            {
                ModelState.AddModelError("", "End Date must be greater than Start Date.");
                return View(model);
            }
            if (!ModelState.IsValid)
                return View(model);

            // Begin transaction
            await using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {

                var existingSite = await _context.Sites.FindAsync(model.Id);
            if (existingSite == null)
                return NotFound();

            //Check for duplicate site name (excluding current site)
            bool isDuplicateName = await _context.Sites
                .AnyAsync(s => s.Name == model.Name && s.Id != model.Id);

            if (isDuplicateName)
            {
                ModelState.AddModelError("Name", "A site with this name already exists.");
                return View(model);
            }

            // Update basic fields
            existingSite.Name = model.Name;
            existingSite.Location = model.Location;
            existingSite.Description = model.Description;
            existingSite.StartDate = model.StartDate;
            existingSite.EndDate = model.EndDate;

            // Handle new image upload
            if (model.ImageFile != null && model.ImageFile.Length > 0)
            {
                string uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/images/sites");
                Directory.CreateDirectory(uploadsFolder); // Ensure folder exists

                string uniqueFileName = Guid.NewGuid() + Path.GetExtension(model.ImageFile.FileName);
                string filePath = Path.Combine(uploadsFolder, uniqueFileName);

                // Save new image file
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await model.ImageFile.CopyToAsync(stream);
                }

                // Optionally delete old image from disk (optional)
                /*
                if (!string.IsNullOrEmpty(existingSite.ImagePath))
                {
                    string oldPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", existingSite.ImagePath.TrimStart('/'));
                    if (System.IO.File.Exists(oldPath))
                    {
                        System.IO.File.Delete(oldPath);
                    }
                }
                */

                // Save relative path to DB
                existingSite.ImagePath = "/images/sites/" + uniqueFileName;
               }

              _context.Sites.Update(existingSite);
              await _context.SaveChangesAsync();

                // Commit transaction
                await transaction.CommitAsync();

                TempData["SuccessMessageSite"] = "Site updated successfully!";
                return RedirectToAction("Sites");
               }
               catch (DbUpdateException dbEx)
               {
                await transaction.RollbackAsync();
                ModelState.AddModelError("", "Database update error occurred: " + dbEx.Message);
                return View(model);
                }
                catch (Exception ex)
               {
                await transaction.RollbackAsync();
                ModelState.AddModelError("", "An unexpected error occurred: " + ex.Message);
                return View(model);
                }
              }


        //--------------------Download file -------------------------------
        // DOWNLOAD ACTION
        [HttpGet]
        public IActionResult DownloadSite(int id)
        {
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

            var site = _context.Sites
                .Include(s => s.Client)
                .Include(s => s.Inspector)
                .FirstOrDefault(s => s.Id == id);

            if (site == null)
            {
                return NotFound();
            }

            using (var package = new ExcelPackage())
            {
                var worksheet = package.Workbook.Worksheets.Add("Site Report");

                // Set headers (first row)
                worksheet.Cells[1, 1].Value = "SiteID";
                worksheet.Cells[1, 2].Value = "Name";
                worksheet.Cells[1, 3].Value = "Client Name";
                worksheet.Cells[1, 4].Value = "PhonNo.(Client)";
                worksheet.Cells[1, 5].Value = "Inspector Name";
                worksheet.Cells[1, 6].Value = "PhoneNo.(Inspector)";
                worksheet.Cells[1, 7].Value = "Location";
                worksheet.Cells[1, 8].Value = "Description";
                worksheet.Cells[1, 9].Value = "Start Date";
                worksheet.Cells[1, 10].Value = "End Date";

                // Bold headers
                worksheet.Cells[1, 1, 1, 10].Style.Font.Bold = true;

                // Set values (second row) - FOLLOW HEADER ORDER
                worksheet.Cells[2, 1].Value = site.Id;
                worksheet.Cells[2, 2].Value = site.Name;
                worksheet.Cells[2, 3].Value = site.Client != null
                    ? $"{site.Client.FirstName} {site.Client.LastName}"
                    : "N/A";
                worksheet.Cells[2, 4].Value = site.Client?.Phone ?? "N/A";
                worksheet.Cells[2, 5].Value = site.Inspector != null
                    ? $"{site.Inspector.FirstName} {site.Inspector.LastName}"
                    : "N/A";
                worksheet.Cells[2, 6].Value = site.Inspector?.Phone ?? "N/A";
                worksheet.Cells[2, 7].Value = site.Location;
                worksheet.Cells[2, 8].Value = site.Description;
                worksheet.Cells[2, 9].Value = site.StartDate.Value.ToString("yyyy-MM-dd") ?? "N/A" ;
                worksheet.Cells[2, 10].Value = site.EndDate?.ToString("yyyy-MM-dd") ?? "N/A";

                // Auto fit columns
                worksheet.Cells[worksheet.Dimension.Address].AutoFitColumns();

                // Return file stream
                var stream = new MemoryStream(package.GetAsByteArray());
                var fileName = $"Site_{site.Id}_Report.xlsx";

                return File(stream.ToArray(),
                            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                            fileName);
            }
        }

        //---------------Submit ReassessmentList--------------------------

        [HttpGet]
        public async Task<IActionResult> ReassessmentList()
        {
            var requests = await _context.ReassessmentRequests
                 //.Include(r => r.ReportId) // Optional: if you want report data
              
                .ToListAsync();

            return View(requests);
        }
        //[HttpPost]
        //[ValidateAntiForgeryToken]
        //public async Task<IActionResult> DeleteReassessmentRequest(int id)
        //{
        //    var request = await _context.ReassessmentRequests.FindAsync(id);
        //    if (request == null)
        //    {
        //        return NotFound();
        //    }

        //    _context.ReassessmentRequests.Remove(request);
        //    await _context.SaveChangesAsync();

        //    TempData["SuccessMessage"] = "Reassessment request deleted successfully.";
        //    return RedirectToAction("ReassessmentList");
        //}
        //  --------------  Verify Otp ---------------- 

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
        //    var redirectTo = TempData["RedirectTo"] as string;

        //    if (storedOtp == null || email == null)
        //    {
        //        TempData["Error"] = "Session expired. Please try again.";
        //        return RedirectToAction(redirectTo ?? "Index");
        //    }

        //    if (otp == storedOtp)
        //    {
        //        await _userService.ConfirmEmailAsync(email);
        //        TempData["Message"] = "User verified successfully.";
        //        return RedirectToAction(redirectTo ?? "Index");
        //    }

        //    TempData["OTP"] = storedOtp;
        //    TempData["Email"] = email;
        //    TempData["RedirectTo"] = redirectTo;
        //    ViewBag.Error = "Invalid OTP.";
        //    return View();
        //}

        //---------------Create Assignment------------
        [HttpGet]
        public async Task<IActionResult> CreateAssignment()
        {
            ViewBag.Sites = new SelectList(await _context.Sites.ToListAsync(), "Id", "Name");
            ViewBag.Inspectors = new SelectList(await _context.Users.Where(u => u.Role == UserRole.Inspector).ToListAsync(), "Id", "FirstName");
            ViewBag.Clients = new SelectList(await _context.Users.Where(u => u.Role == UserRole.Client).ToListAsync(), "Id", "FirstName");

            return View();
        }
        [HttpGet("AssignmentList")]
        public async Task<IActionResult> AssignmentList()
        {
            var assignments = await _context.Sites
             .Include(s => s.Client)
             .Include(s => s.Inspector)
             .Where(s => s.ClientId != null && s.InspectorId != null)
             .Select(s => new CreateAssignmentDto
         {
             SiteId = s.Id,
            // Name = s.Name,
             ClientId = s.ClientId,
             ClientPhone = s.Client.Phone,
             InspectorId = s.InspectorId,
             InspectorPhone = s.Inspector.Phone,
             StartDate = s.StartDate.Value,
             EndDate = s.EndDate,
             SiteName = s.Name,
             ImagePath = s.ImagePath,
             Location = s.Location,
             InspectorName = s.Inspector.FirstName,
             ClientName = s.Client.FirstName,
                
             })
          .OrderByDescending(r => r.StartDate)
         .ToListAsync();
            //-----------------------Assignment Count ---------------

            ViewBag.AssignmentCount = assignments.Count;

            return View(assignments);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateAssignment(CreateAssignmentDto dto)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Please select all fields.";
                return RedirectToAction("CreateAssignment");
            }

            try
            {
               
                if (dto.EndDate <= dto.StartDate)
                {
                    TempData["ErrorMessage"] = "End Date must be greater than Start Date.";
                    return View(dto);
                }
                var site = await _context.Sites.FindAsync(dto.SiteId);
                if (site == null)
                {
                    TempData["ErrorMessage"] = "Site not found.";
                    return RedirectToAction("CreateAssignment");
                }

                //----------------------------date range ----------------------------
                if (site.StartDate == default || site.EndDate == default)
                {
                    TempData["ErrorMessage"] = "Site does not have a valid date range.";
                    return View(dto);
                }

                // Validate Assignment EndDate is not after Site.EndDate
                if (dto.StartDate < site.StartDate || dto.EndDate > site.EndDate.Value)
                {
                    TempData["ErrorMessage"] = $"Assignment must be fall within site date range: {site.StartDate:dd-MM-yyyy} to {site.EndDate:dd-MM-yyyy}.";
                    return View(dto);
                }
                //-----------------------------------date range ------------------------

                site.InspectorId = dto.InspectorId;
                site.ClientId = dto.ClientId;
                site.StartDate = dto.StartDate;
                site.EndDate = dto.EndDate;
                
                _context.Sites.Update(site);
                await _context.SaveChangesAsync();

                // Send email to client and inspector
                var client = await _context.Users.FindAsync(dto.ClientId);
                var inspector = await _context.Users.FindAsync(dto.InspectorId);

                if (client != null)
                {
                    await _emailService.SendAssignmentNotificationAsync(
                        client.Email,
                        client.FirstName ?? "Client",
                        site.Name,
                        dto.StartDate,
                        (DateTime)dto.EndDate
                    );
                }

                if (inspector != null)
                {
                    await _emailService.SendAssignmentNotificationAsync(
                        inspector.Email,
                        inspector.FirstName ?? "Inspector",
                        site.Name,
                        dto.StartDate,
                        (DateTime)dto.EndDate
                    );
                }

                TempData["SuccessMessageAssignmentList"] = "Assignment created successfully.";
                return RedirectToAction("AssignmentList");
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Error creating assignment: " + ex.Message;
                return RedirectToAction("CreateAssignment");
            }
        }

        //----------------Edit Assignment-----------------
        [HttpGet("EditAssignment")]
        public async Task<IActionResult> EditAssignment(int id)
        {
            var site = await _context.Sites
                .Include(s => s.Client)
                .Include(s => s.Inspector)          
                .FirstOrDefaultAsync(s => s.Id == id);

            if (site == null)
                return NotFound();

            var dto = new CreateAssignmentDto
            {
                SiteId = site.Id,
                ClientId = site.ClientId,
                InspectorId = site.InspectorId,
                StartDate = site.StartDate.Value,
                EndDate = site.EndDate,
                SiteName = site.Name,
                Location = site.Location,
                ClientName = site.Client?.FirstName,
                InspectorName = site.Inspector?.FirstName
            };

            // Load dropdowns
            ViewBag.Sites = new SelectList(await _context.Sites.ToListAsync(), "Id", "Name");
            ViewBag.Inspectors = new SelectList(await _context.Users.Where(u => u.Role == UserRole.Inspector).ToListAsync(), "Id", "FirstName");
            ViewBag.Clients = new SelectList(await _context.Users.Where(u => u.Role == UserRole.Client).ToListAsync(), "Id", "FirstName");

            return View(dto);
        }
        [HttpPost("EditAssignment")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditAssignment(CreateAssignmentDto dto)
        {
            if (dto.EndDate <= dto.StartDate)
            {
                ModelState.AddModelError("", "End Date must be greater than Start Date.");
                return View(dto);
            }
            
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessageEditAssignment"] = "Please select all fields.";
                return RedirectToAction("EditAssignment", new { id = dto.SiteId });
            }
            // Begin transaction
            await using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {

                var site = await _context.Sites.FindAsync(dto.SiteId);
            if (site == null) return NotFound();

            site.Id = dto.SiteId;
            site.ClientId = dto.ClientId;          
            site.InspectorId = dto.InspectorId;
            site.StartDate = dto.StartDate;
            site.EndDate = dto.EndDate; 

                _context.Sites.Update(site);
               await _context.SaveChangesAsync();

                // Commit transaction
                await transaction.CommitAsync();

                //  TempData["SuccessMessage"] = "Assignment updated successfully.";

                return RedirectToAction("AssignmentList");
                 }
                catch (DbUpdateException dbEx)
                {
                await transaction.RollbackAsync();
                TempData["ErrorMessage"] = "A database error occurred: " + dbEx.Message;
                return RedirectToAction("EditAssignment", new { id = dto.SiteId });
                }
                catch (Exception ex)
                {
                await transaction.RollbackAsync();
                TempData["ErrorMessage"] = "An unexpected error occurred: " + ex.Message;
                return RedirectToAction("EditAssignment", new { id = dto.SiteId });
                }
                }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteAssignment(int id)
        {
               // Begin transaction
              await using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {
                var site = await _context.Sites.FindAsync(id);
                if (site == null)
                {
                    TempData["ErrorMessage"] = "Assignment not found.";
                    await transaction.RollbackAsync();
                    return RedirectToAction("AssignmentList");
                }

                // Unassign inspector and client
                site.InspectorId = null;
                site.ClientId = null;

                // Option 1: If nullable
                site.EndDate = null;

                // Option 2: If not nullable, use fallback
                 site.EndDate = DateTime.Today;

                _context.Sites.Update(site);
                await _context.SaveChangesAsync();

                // Commit transaction
                await transaction.CommitAsync();

                TempData["SuccessMessageAssignmentList"] = "Assignment deleted successfully.";
            }
            catch (DbUpdateException dbEx)
            {
                await transaction.RollbackAsync();
                TempData["ErrorMessage"] = "Database error while deleting assignment: " + dbEx.Message;
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                TempData["ErrorMessage"] = "An unexpected error occurred while deleting the assignment: " + ex.Message;
            }

            return RedirectToAction("AssignmentList");
        }

    }

    //----------------Deleted Assignment-----------

}
