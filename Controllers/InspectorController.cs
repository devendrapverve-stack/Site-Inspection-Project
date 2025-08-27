using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using SiteInspectionManagement11.Data.SiteInspectionManagement.Data;
using SiteInspectionManagement11.Dtos;
using SiteInspectionManagement11.Enums;
using SiteInspectionManagement11.Models;
using SiteInspectionManagement11.Services;
using System.Globalization;
using System.Security.Claims;
using System.Text;

namespace SiteInspectionManagement11.Controllers
{
    [Authorize(Roles = nameof(UserRole.Inspector))]
    public class InspectorController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _env;
        private readonly ISiteService _siteService;
        private readonly IUserService _userService;
        private readonly IEmailService _emailService;



        public InspectorController(AppDbContext context, IWebHostEnvironment env, ISiteService siteService , IUserService userService, IEmailService emailService)
        {
            _context = context;
            _env = env;
            _siteService = siteService;
            _userService = userService;
            _emailService  = emailService;

        }

        public async Task<IActionResult> Index()
        {
            var   inspectorId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));

            var user = await _userService.GetByIdAsync(inspectorId);

            ViewBag.ProfileImage = user.ProfileImage ?? "default.png";

            // Total sites in the system
            var totalSites = _context.Sites.Count();

            // Sites assigned to this inspector
            var assignedSites = _context.Sites.Count(s => s.InspectorId == inspectorId);

            // Completed reports by this inspector
            var completedReports = _context.InspectionReports.Count(r => r.InspectorId == inspectorId);

            //  Add reassessment count
               var reassessmentCount = await (
              from r in _context.ReassessmentRequests
              join ir in _context.InspectionReports on r.ReportId equals ir.Id
              where ir.InspectorId == inspectorId
              select r
               ).CountAsync();
            
               ViewBag.ReassessmentCount = reassessmentCount;

            // Prepare date labels for current month
            var today = DateTime.Today;
            var daysInMonth = DateTime.DaysInMonth(today.Year, today.Month);
            var dateLabels = Enumerable.Range(1, daysInMonth)
                .Select(day => new DateTime(today.Year, today.Month, day).ToString("dd MMM"))
                .ToList();

            // Assignments per day (for dot chart and assignment trend)
             var thisMonthAssignments = dateLabels.Select(label => {
                var date = DateTime.ParseExact(label, "dd MMM", CultureInfo.InvariantCulture);
                return _context.Sites.Count(s =>
                    s.InspectorId == inspectorId &&
                  s.StartDate.HasValue && s.StartDate.Value.Date == date.Date);
              }).ToList();

            // Completed reports per day
                var thisMonthCompleted = dateLabels.Select(label => {
                var date = DateTime.ParseExact(label, "dd MMM", CultureInfo.InvariantCulture);
                return _context.InspectionReports.Count(r =>
                    r.InspectorId == inspectorId &&
                    r.CreatedAt.Date == date.Date);
               }).ToList();

            // Pass to View
            ViewBag.TotalSites = totalSites;
            ViewBag.AssignedSites = assignedSites;
            ViewBag.CompletedReports = completedReports;
            ViewBag.DateLabels = dateLabels;
            ViewBag.DotChartData = thisMonthAssignments;
            ViewBag.ThisMonthAssignments = thisMonthAssignments;
            ViewBag.ThisMonthCompletedReports = thisMonthCompleted;


            return View();
        }


        [HttpGet]
        public async Task<IActionResult> CreateInspection()
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userId)) return Unauthorized();

            int inspectorId = int.Parse(userId);

            // Get assigned sites
            var assignedSites = await _context.Sites
                .Where(s => s.InspectorId == inspectorId && s.ClientId != null)
                .ToListAsync();

            // Get Inspector's Name
            var inspector = await _context.Users.FindAsync(inspectorId);
            if (inspector == null) return NotFound("Inspector not found");

            var dto = new CreateInspectionReportDto
            {
                InspectorId = inspectorId,
             
                Sites = assignedSites.Select(s => new SelectListItem
                {
                    Value = s.Id.ToString(),
                    Text = $"{s.Name}"
                }).ToList()
            };

            return View(dto);
        }



        //Inspectors = _context.Users
        //    .Where(u => u.Role == UserRole.Inspector) // Assuming you have a Role enum
        //    .Select(i => new SelectListItem
        //    {
        //        Text = $"{i.FirstName}", // Or use i.UserName
        //        Value = i.Id.ToString()
        //    }).ToList()


        //};

        //        return View(model);
        //    }



        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateInspection(CreateInspectionReportDto dto)
        {
          

            // Repopulate dropdowns if validation fails
                dto.Sites = _context.Sites
                .Select(s => new SelectListItem
                {
                    Text = s.Name,
                    Value = s.Id.ToString(),
                    Selected = s.Id == dto.SiteId // Preselect if returning with errors
                }).ToList();



            // Add "please select" manually as first item
            //dto.Sites.Insert(0, new SelectListItem
            //{
            //    Text = "-- Please select assignment --",
            //    Value = "",
            //    Selected = dto.SiteId == 0
            //});



            dto.Inspectors = _context.Users
                .Where(u => u.Role == UserRole.Inspector)
                .Select(i => new SelectListItem
                {
                    Text = $"{i.FirstName}",
                    Value = i.Id.ToString(),
                    Selected = i.Id == dto.InspectorId
                       }).ToList();

            //-------------------Model error start------------------------

            if (!ModelState.IsValid)
            {
                // Collect affected keys into a temp list
                var keysToFix = new List<string>();

                foreach (var state in ModelState)
                {
                    foreach (var error in state.Value.Errors)
                    {
                        if (error.ErrorMessage.Contains("The value '' is invalid and valid value."))
                        {
                            keysToFix.Add(state.Key);
                        }
                    }
                }

                // Now modify ModelState safely
                foreach (var key in keysToFix)
                {
                    ModelState.AddModelError(key, "This field is required or the input is invalid.");
                }

                return View(dto); // Return form with updated errors
            }

            //-------------Model start End--------------------

            var siteExists = await _context.Sites.AnyAsync(s => s.Id == dto.SiteId);
           

            if (!siteExists)
            {
                ModelState.AddModelError("SiteId", "The selected site does not exist.");
                return View(dto);
            }

            // File upload logic (unchanged)
            string imagePath = null;
            if (dto.Image != null && dto.Image.Length > 0)
            {
                var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif" };
                var extension = Path.GetExtension(dto.Image.FileName).ToLower();

                if (!allowedExtensions.Contains(extension))
                {
                    ModelState.AddModelError("Image", "Invalid file type. Only JPG, PNG, and GIF are allowed.");
                    return View(dto);
                }

                var uploadsFolder = Path.Combine(_env.WebRootPath, "uploads");
                Directory.CreateDirectory(uploadsFolder);

                var fileName = Guid.NewGuid() + extension;
                var filePath = Path.Combine(uploadsFolder, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await dto.Image.CopyToAsync(stream);
                }

                imagePath = "/uploads/" + fileName;
            }

        

            var site = await _context.Sites
             .Include(s => s.Client)
             .Include(s => s.Inspector)
             .FirstOrDefaultAsync(s => s.Id == dto.SiteId);

       

            var report = new InspectionReport
            {
                SiteId = dto.SiteId.Value,
                DamageDescription = dto.DamageDescription,
                InspectorId = (int)site.InspectorId,
                ClientId = (int)site.ClientId,
                Criticality = dto.Criticality.Value,
                ImagePath = imagePath,
                ProposedSolution = dto.ProposedSolution,
                CreatedAt = DateTime.UtcNow
            };

            try
            {
                _context.InspectionReports.Add(report);
                 await _context.SaveChangesAsync();

            }
            catch (FormatException ex)
            {
                // This may catch parsing issues (e.g., int.Parse fails)
                ModelState.AddModelError(string.Empty, "Please enter valid data in the form.");
                return View(dto);
            }
            catch (Exception ex)
            {
                // General fallback for any unhandled exception
                ModelState.AddModelError(string.Empty, $"Unexpected error: {ex.Message}");
                return View(dto);
            }

            // Fetch inspector and client emails



            if (site != null)
            {
                // Send email to inspector
                //if (site.Inspector != null)
                //{
                //    await _emailService.SendInspectionCreatedEmailAsync(
                //        site.Inspector.Email,
                //        site.Inspector.FirstName ?? "Inspector",
                //        site.Name
                //    );
                //}

                // Send email to client
                if (site.Client != null)
                {
                    await _emailService.SendInspectionCreatedEmailAsync(
                        site.Client.Email,
                        site.Client.FirstName ?? "Client",
                        site.Name
                    );
                }
            }

            return RedirectToAction(nameof(MyReports));
        }

        // View my inspection reports
        [HttpGet]
        public async Task<IActionResult> MyReports()
        {
            var inspectorId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
            var clientId =    int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));

            var reports = await _context.InspectionReports
                     .Include(r => r.Site)
                     .ThenInclude(s => s.Client)
                     .Where(r => r.InspectorId == inspectorId)
                     .OrderByDescending(r => r.CreatedAt)
                     .ToListAsync();

            return View(reports);
        }

        //----------------Edit Inspection Report Start-----------------
        // GET: InspectionReport/Edit/5
        public IActionResult Edit(int id)
        {
            var report = _context.InspectionReports.FirstOrDefault(r => r.Id == id);
            if (report == null)
            {
                return NotFound();
            }
            return View(report);
        }

        // POST: InspectionReport/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, InspectionReport report, IFormFile NewImage)
        {
            if (id != report.Id)
                return NotFound();

            if (ModelState.IsValid)
            {
                var existingReport = await _context.InspectionReports.FindAsync(id);
                if (existingReport == null)
                    return NotFound();
                
                // Update editable fields
                existingReport.DamageDescription = report.DamageDescription;
                existingReport.Criticality = report.Criticality;
                existingReport.ProposedSolution = report.ProposedSolution;

                // Handle image
                if (NewImage != null && NewImage.Length > 0)
                {
                    var fileName = Path.GetFileName(NewImage.FileName);
                    var filePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot/uploads", fileName);

                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await NewImage.CopyToAsync(stream);
                    }

                    existingReport.ImagePath = "/uploads/" + fileName;
                }

                await _context.SaveChangesAsync();
                return RedirectToAction("MyReports");
            }

            return View(report); // Return the view if model is invalid
        }

        //---------Edit Inspection Report End --------------------------
        //Delete Inspection Report start
        // GET: Confirm Delete
        [HttpGet]
        public async Task<IActionResult> DeleteInspection(int id)
        {
            var report = await _context.InspectionReports
                .Include(r => r.Site)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (report == null)
            {
                return NotFound();
            }

            return View(report); // View shows delete confirmation
        }

        // POST: Actually delete the report
        [HttpPost, ActionName("DeleteConfirmed")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            // Start EF Core transaction
            await using var transaction = await _context.Database.BeginTransactionAsync();

            try
            {

                var report = await _context.InspectionReports.FindAsync(id);
            if (report == null)
            {
                return NotFound();
            }

            // Delete image if exists
            if (!string.IsNullOrEmpty(report.ImagePath))
            {
                var fullPath = Path.Combine(_env.WebRootPath, report.ImagePath.TrimStart('/'));
                if (System.IO.File.Exists(fullPath))
                {
                    System.IO.File.Delete(fullPath);
                }
            }

                 _context.InspectionReports.Remove(report);
                 await _context.SaveChangesAsync();


                // Commit transaction
                await transaction.CommitAsync();

                TempData["SuccessMessage"] = "Inspection report deleted successfully.";

                return RedirectToAction(nameof(MyReports));
                }

               catch (DbUpdateException dbEx)
               {
                await transaction.RollbackAsync();
                TempData["ErrorMessage"] = "A database error occurred while deleting the report: " + dbEx.Message;
                return RedirectToAction(nameof(MyReports));
               }
               catch (Exception ex)
               {
                await transaction.RollbackAsync();
                TempData["ErrorMessage"] = "An unexpected error occurred while deleting the report: " + ex.Message;
                return RedirectToAction(nameof(MyReports));
               }
               }

        //Delete Inspection Report End


        // Profile view
        public async Task<IActionResult> Profile()
        {
            var id = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
            var inspector = await _context.Users.FirstOrDefaultAsync(u => u.Id == id);

            if (inspector == null)
            {
                TempData["Error"] = "Inspector not found.";
                return RedirectToAction("Index");
            }

            return View(inspector);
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


        //------------------Edit Site -------------------------------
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
        //---------------Assign Site to Inspector-------
        [HttpGet]
        public async Task<IActionResult> AssignmentList()
        {
            var inspectorId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));

            var assignments = await _context.Sites
                .Include(s => s.Client)
                .Include(s => s.Inspector)
                .Where(s => s.InspectorId == inspectorId && s.ClientId != null)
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
                    ImagePath = s.ImagePath,
                    InspectorName = s.Inspector.FirstName,
                    ClientName = s.Client.FirstName,
                })
                .OrderByDescending(r => r.StartDate)
                .ToListAsync();
            
            ViewBag.AssignmentCount = assignments.Count;

            return View(assignments);
        }

        //---------------Submit ReassessmentList--------------------------
        [HttpGet]
        public async Task<IActionResult> ReassessmentList()
        {
            var inspectorId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));
            var requests = await _context.ReassessmentRequests
                .Include(r => r.Client)                                             //include Client navigation property
                .Include(r => r.Inspector)
                .Where(r => r.InspectorId == inspectorId && r.ClientId != null)
                .OrderByDescending(r => r.RequestedAt)                            //Optional: if you also want Inspector names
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

                // TempData["SuccessMessage"] = "Reassessment request deleted successfully.";
              //return RedirectToAction("ReassessmentList");
            
               }
               catch (DbUpdateException dbEx)
               {
                await transaction.RollbackAsync();
                TempData["ErrorMessage"] = "A database error occurred while deleting the reassessment request: " + dbEx.Message;
               }
               catch (Exception ex)
               {
                await transaction.RollbackAsync();
                TempData["ErrorMessage"] = "An unexpected error occurred while deleting the reassessment request: " + ex.Message;
               }

               return RedirectToAction("ReassessmentList");
        }
    }
}
    
