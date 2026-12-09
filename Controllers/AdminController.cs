using System.Security.Claims;
using ApplicantPortal.Services;
using ApplicantPortal.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ApplicantPortal.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly ApplicantService _applicantService;
    private readonly AdminService _adminService;
    private readonly FileStorageService _fileStorageService;
    private readonly ILogger<AdminController> _logger;

    public AdminController(
        ApplicantService applicantService,
        AdminService adminService,
        FileStorageService fileStorageService,
        ILogger<AdminController> logger)
    {
        _applicantService = applicantService;
        _adminService = adminService;
        _fileStorageService = fileStorageService;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Dashboard()
    {
        ViewData["Title"] = "Dashboard";
        ViewData["ActiveMenu"] = "Dashboard";

        var stats = await _applicantService.GetDashboardStatsAsync();
        ViewBag.Total = stats.Total;
        ViewBag.Pending = stats.Pending;
        ViewBag.Accepted = stats.Accepted;
        ViewBag.Rejected = stats.Rejected;

        return View();
    }

    [HttpGet]
    public async Task<IActionResult> Applications()
    {
        ViewData["Title"] = "Applications";
        ViewData["ActiveMenu"] = "Applications";

        var list = await _applicantService.GetAllApplicationsAsync();
        return View(list);
    }

    /// <summary>
    /// Returns pending count and recent applications for the header notification panel.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Notifications()
    {
        var data = await _applicantService.GetNotificationDataAsync(8);

        var items = data.Recent.Select(a => new
        {
            id = a.Id,
            fullName = a.FullName,
            applicationNumber = a.ApplicationNumber,
            status = a.Status.ToString(),
            email = a.Email,
            createdAt = a.CreatedAt.ToLocalTime().ToString("MMM dd, yyyy h:mm tt"),
            createdAtIso = a.CreatedAt.ToUniversalTime().ToString("o")
        });

        return Json(new
        {
            pendingCount = data.PendingCount,
            items
        });
    }

    [HttpGet]
    public async Task<IActionResult> ApplicationDetails(int id)
    {
        var applicant = await _applicantService.GetApplicationDetailsAsync(id);
        if (applicant == null)
        {
            return NotFound();
        }

        return PartialView("_ApplicationDetails", applicant);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Accept(int id)
    {
        var result = await _applicantService.AcceptApplicationAsync(id);
        if (!result.Success)
        {
            TempData["Error"] = result.Error;
        }
        else
        {
            TempData["Success"] = "Application accepted successfully.";
        }

        return RedirectToAction(nameof(Applications));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(RejectApplicationViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Rejection reason is required.";
            return RedirectToAction(nameof(Applications));
        }

        var result = await _applicantService.RejectApplicationAsync(model.Id, model.Reason);
        if (!result.Success)
        {
            TempData["Error"] = result.Error;
        }
        else
        {
            TempData["Success"] = "Application rejected.";
        }

        return RedirectToAction(nameof(Applications));
    }

    [HttpGet]
    public async Task<IActionResult> Document(int applicantId, string type, int? docId = null)
    {
        var applicant = await _applicantService.GetApplicationDetailsAsync(applicantId);
        if (applicant == null)
        {
            return NotFound();
        }

        string? relativePath = type?.ToLowerInvariant() switch
        {
            "front" => applicant.CitizenshipFrontPath,
            "back" => applicant.CitizenshipBackPath,
            "support" => applicant.SupportingDocuments
                .FirstOrDefault(d => d.Id == docId)?.FilePath,
            _ => null
        };

        var fullPath = _fileStorageService.ResolveSecureFilePath(relativePath);
        if (fullPath == null)
        {
            return NotFound();
        }

        var contentType = _fileStorageService.GetContentType(fullPath);
        return PhysicalFile(fullPath, contentType);
    }

    [HttpGet]
    public async Task<IActionResult> Settings()
    {
        ViewData["Title"] = "Settings";
        ViewData["ActiveMenu"] = "Settings";

        var adminId = GetCurrentAdminId();
        var admin = await _adminService.GetByIdAsync(adminId);
        if (admin == null)
        {
            return RedirectToAction("LogoutGet", "AdminAccount");
        }

        var model = new AdminSettingsViewModel
        {
            FirstName = admin.FirstName,
            LastName = admin.LastName,
            Email = admin.Email,
            Phone = admin.Phone,
            Username = admin.Username
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Settings(AdminSettingsViewModel model)
    {
        ViewData["Title"] = "Settings";
        ViewData["ActiveMenu"] = "Settings";

        var changingPassword = !string.IsNullOrWhiteSpace(model.NewPassword)
            || !string.IsNullOrWhiteSpace(model.ConfirmNewPassword)
            || !string.IsNullOrWhiteSpace(model.CurrentPassword);

        if (!changingPassword)
        {
            ModelState.Remove(nameof(model.CurrentPassword));
            ModelState.Remove(nameof(model.NewPassword));
            ModelState.Remove(nameof(model.ConfirmNewPassword));
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var adminId = GetCurrentAdminId();
        var result = await _adminService.UpdateProfileAsync(adminId, model);
        if (!result.Success)
        {
            ModelState.AddModelError(string.Empty, result.Error ?? "Unable to update settings.");
            return View(model);
        }

        TempData["Success"] = changingPassword
            ? "Profile and password updated successfully."
            : "Profile updated successfully.";

        return RedirectToAction(nameof(Settings));
    }

    private int GetCurrentAdminId()
    {
        var idValue = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(idValue, out var id) ? id : 0;
    }
}
