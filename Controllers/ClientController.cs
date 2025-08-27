using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using SiteInspectionManagement11.Data.SiteInspectionManagement.Data;
using SiteInspectionManagement11.Dtos;
using SiteInspectionManagement11.Enums;
using SiteInspectionManagement11.Models;
using SiteInspectionManagement11.Services;
using System.Composition;
using System.Linq; 
using System.Security.Claims;
using System.Text;


[Authorize(Roles = nameof(UserRole.Client))]
public class ClientController : Controller
{
    private readonly AppDbContext _context;
    private readonly IPasswordHasher<Client> _passwordHasher;
    private readonly IWebHostEnvironment _env;
    private readonly ISiteService _siteService;
    private readonly IUserService _userService;
    private readonly IEmailService _emailService;



    public ClientController(AppDbContext context, IPasswordHasher<Client> passwordHasher, IWebHostEnvironment env,  ISiteService siteService , IUserService userService , IEmailService emailService)
    {
        _context = context;
        _passwordHasher = passwordHasher;
        _siteService = siteService;
          _env = env;
        _userService = userService;
        _emailService  = emailService;
      
    }
    // Dashboard
    public async Task<IActionResult> Index()
    {
        int clientId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));


        var user = await _userService.GetByIdAsync(clientId);

        ViewBag.ProfileImage = user.ProfileImage ?? "default.png";

        var totalSites = await _context.Sites.CountAsync(s => s.ClientId == clientId);

        var assignedSites = await _context.Sites
            .CountAsync(s => s.ClientId == clientId && s.InspectorId != null);

        var reassessmentCount = await _context.ReassessmentRequests
            .Where(r => _context.InspectionReports
                .Any(ir => ir.Id == r.ReportId && ir.Site.ClientId == clientId))
            .CountAsync();

        // If CriticalityLevel doesn't exist, replace with correct property
        var averageCriticality = await _context.InspectionReports
     .Where(r => r.Site.ClientId == clientId && r.Criticality != null)
     .AverageAsync(r => (double?)r.Criticality) ?? 0;

        ViewBag.TotalSites = totalSites;
        ViewBag.AssignedSites = assignedSites;
        ViewBag.ReassessmentCount = reassessmentCount;
        ViewBag.AverageCriticality = Math.Round(averageCriticality, 2);
        return View();
    }

    // GET: Client/Register
    [HttpGet]
    public IActionResult Register()
    {
        return View();
    }

    // POST: Client/Register
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(ClientRegisterDto model)
    {
        if (!ModelState.IsValid)
            return View(model);

        if (await _context.Clients.AnyAsync(c => c.Email == model.Email))
        {
            ModelState.AddModelError("Email", "Email is already taken.");
            return View(model);
        }

        var client = new Client
        {
            FirstName = model.FirstName,
            Email = model.Email
        };

        client.PasswordHash = _passwordHasher.HashPassword(client, model.Password);

        _context.Clients.Add(client);
        await _context.SaveChangesAsync();

        return RedirectToAction("Login");
    }

    // GET: Client/Login
    [HttpGet]
    public IActionResult Login() => View();

    // POST: Client/Login
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(string email, string password)
    {
        var client = await _context.Clients.FirstOrDefaultAsync(c => c.Email == email);
        if (client == null)
        {
            ModelState.AddModelError("", "Invalid credentials.");
            return View();
        }

        var result = _passwordHasher.VerifyHashedPassword(client, client.PasswordHash, password);
        if (result != PasswordVerificationResult.Success)
        {
            ModelState.AddModelError("", "Invalid credentials.");
            return View();
        }

        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, client.Id.ToString()),
            new Claim(ClaimTypes.Name, client.FirstName),
            new Claim(ClaimTypes.Email, client.Email),
            new Claim(ClaimTypes.Role, "Client")
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal);

        return RedirectToAction("Assignments");
    }

    // GET: Client/Logout
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Login");
    }

    // GET: Client/Profile
    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        int clientId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value!);
        var client = await _context.Clients.FindAsync(clientId);

        if (client == null)
            return NotFound();

        return View(client);
    }

    // POST: Client/Profile
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(Client updated)
    {
        int clientId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value!);
        var client = await _context.Clients.FindAsync(clientId);

        if (client == null)
            return NotFound();
        
        client.FirstName = updated.FirstName;
       

        _context.Update(client);
        await _context.SaveChangesAsync();

        ViewBag.Message = "Profile updated successfully.";
        return View(client);
    }


    [HttpGet]
    public async Task<IActionResult> InspectionReportDetails(int siteId)
    {
        var report = await _context.InspectionReports
            .Include(r => r.Site)
           //.Include(r => r.Inspector)
            .Include(r => r.ImagePath)
            .FirstOrDefaultAsync(r => r.SiteId == siteId);

        if (report == null)
            return NotFound();

        return View(report);
    }

   
    //----------Show Inspection Report-------------------------
    [HttpGet]
    public async Task<IActionResult> MyReports()
    {
        var clientId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));

        var reports = await _context.InspectionReports
            .Include(r => r.Site)
            .Include(r => r.Inspector)
            .Where(r => r.Site.ClientId == clientId)
              .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        return View(reports);
    }



    // ---------------- Sites ----------------
    [HttpGet]
    public async Task<IActionResult> Sites()
    {
        var sites = await _siteService.GetAllSitesAsync();
        return View(sites);
    }

    [HttpPost]
    public async Task<IActionResult> CreateSite(Site dto)
    {
        await _siteService.CreateSiteAsync(dto);
        return RedirectToAction("Sites");
    }

    [HttpPost]
    public async Task<IActionResult> DeleteSite(int id)
    {
        await _siteService.DeleteSiteAsync(id);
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
    public async Task<IActionResult> EditSite(Site site)
    {
        if (ModelState.IsValid)
        {
            _context.Update(site);
            await _context.SaveChangesAsync();
            return RedirectToAction("Sites");
        }
        return View(site);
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
            worksheet.Cells[2, 9].Value = site.StartDate.Value.ToString("yyyy-MM-dd");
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
    //---------------------------RequestReassessment---------------------------
    //-----------------Show Reassessment form-----------

    [HttpGet("RequestReassessment")]
    public async Task<IActionResult> RequestReassessment(int reportId)
    {
        var report = await _context.InspectionReports
            .Include(r => r.Inspector)                    // Include related Inspector data
            .FirstOrDefaultAsync(r => r.Id == reportId);

        if (report == null)
            return NotFound();

        var viewModel = new ReassessmentRequest
        {
            ReportId = report.Id,
            ClientId  = report.ClientId,    //---------After add client Id
            InspectorId = report.InspectorId,
            Inspector = report.Inspector    //---------- Assign inspector to populate in view
        };

        return View(viewModel);
    }
    //--------------Submit Reassessment Request-----------------------
    [HttpPost("SubmitReassessmentRequest")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitReassessmentRequest(ReassessmentRequest model)
    {

        int clientId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));



        if (!ModelState.IsValid)
        {
            return View("RequestReassessment" , model);
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();  // Begin transaction

        try
        {
            var report = await _context.InspectionReports
                .Include(r => r.Inspector)
                
                .FirstOrDefaultAsync(r => r.ClientId == clientId);

            if (report == null)
            {
                TempData["ErrorMessage"] = "Inspection report not found.";
                return RedirectToAction("ReassessmentList");
            }

            int? inspectorId = report.InspectorId;
          

            var reassessment = new ReassessmentRequest
            {
                ReportId = report.Id,
                Reason = model.Reason,
                InspectorId = inspectorId,
                ClientId = clientId,            //---------After add Client Id--------
                RequestedAt = DateTime.Now
            };

            _context.ReassessmentRequests.Add(reassessment);
            await _context.SaveChangesAsync();


            // Fetch inspector and client including their User (to access Email & FirstName)
            var inspector = await _context.Users
                .FirstOrDefaultAsync(i => i.Id == inspectorId);

            var client = await _context.Users
                .FirstOrDefaultAsync(c => c.Id == clientId);

            // Send emails
            if (inspector != null && !string.IsNullOrEmpty(inspector.Email))
            {
              
                    await _emailService.SendReassessmentRequestEmailAsync(
                    inspector.Email,
                    inspector.FirstName ?? "Inspector",
                    model.ReportId,
                    model.Reason
                );
            }

            await transaction.CommitAsync(); //Commit transaction if all steps succeed

            //if (client != null && !string.IsNullOrEmpty(client.Email))
            //{
            //    await _emailService.SendReassessmentRequestEmailAsync(
            //        client.Email,
            //        client.FirstName ?? "Client",
            //        model.ReportId,
            //        model.Reason
            //    );
            //}

            TempData["SuccessMessage"] = "Reassessment request submitted successfully.";
            return RedirectToAction("ReassessmentList");
        }
        catch (NullReferenceException)
        {
            await transaction.RollbackAsync();   //Rollback transaction
            TempData["ErrorMessage"] = "A required value was missing. Please ensure all fields are filled.";
            return RedirectToAction("RequestReassessment", new { reportId = model.ReportId });
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync();   //Rollback on DB error
            TempData["ErrorMessage"] = "A database error occurred while saving the reassessment request.";
            return RedirectToAction("ReassessmentList");
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync(); //Rollback on general error
            TempData["ErrorMessage"] = $"An unexpected error occurred: {ex.Message}";
            return RedirectToAction("ReassessmentList");
        }
    }

    //[HttpGet("RequestReassessment")]
    //public IActionResult RequestReassessment()
    //{
    //    return View(); // Keep this one if you want a blank form
    //}

    //-------------View in RequestReassessment ---------------------
    [HttpGet]
    public async Task<IActionResult> ReassessmentList()
    {
        var clientId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));

        var requests = await _context.ReassessmentRequests
            .Include(r => r.Inspector)                  //This line is required
            .Include(r => r.Client)
            .Where(r => r.ClientId == clientId && r.InspectorId != null)
            .OrderByDescending(r => r.RequestedAt)      //or by Id
            .ToListAsync();

        return View(requests);
    }
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteReassessmentRequest(int id)
    {

        // Begin transaction
        await using var transaction = await _context.Database.BeginTransactionAsync();


        try
        {
            var request = await _context.ReassessmentRequests.FindAsync(id);


        if (request == null)
        {
            return NotFound();
        }

        _context.ReassessmentRequests.Remove(request);
        await _context.SaveChangesAsync();

            // Commit transaction
            await transaction.CommitAsync();

            TempData["SuccessMessage"] = "Reassessment request deleted successfully.";
             //  return RedirectToAction("ReassessmentList");
           }
           catch (DbUpdateException dbEx)
           {
            await transaction.RollbackAsync();
            TempData["ErrorMessage"] = "A database error occurred while deleting the reassessment request: " + dbEx.Message;
            }
           catch (Exception ex)
           {
            await transaction.RollbackAsync();
            TempData["ErrorMessage"] = "An unexpected error occurred: " + ex.Message;
            }

           return RedirectToAction("ReassessmentList");
         }
    //---------------Assign Site to Inspector-------
    [HttpGet]
    public async Task<IActionResult> AssignmentList()
    {
        var clientId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));

        var assignments = await _context.Sites
            .Include(s => s.Client)
            .Include(s => s.Inspector)
            .Where(s => s.ClientId == clientId && s.InspectorId != null)
            .Select(s => new CreateAssignmentDto
            {
                SiteId = s.Id,
                ClientId = s.ClientId,
                ClientPhone = s.Client.Phone,
                InspectorId = s.InspectorId,
                InspectorPhone = s.Inspector.Phone,
                StartDate = s.StartDate.Value,
                EndDate = s.EndDate,
                SiteName = s.Name,
                Location = s.Location,
                InspectorName = s.Inspector.FirstName,
                ClientName = s.Client.FirstName,
            })
             .OrderByDescending(r => r.StartDate)
            .ToListAsync();

        ViewBag.AssignmentCount = assignments.Count;

        return View(assignments);
    }

}

