using ApplicantPortal.Services;
using ApplicantPortal.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace ApplicantPortal.Controllers;

public class ApplicantController : Controller
{
    private readonly ApplicantService _applicantService;
    private readonly FileStorageService _fileStorageService;
    private readonly ILogger<ApplicantController> _logger;

    public ApplicantController(
        ApplicantService applicantService,
        FileStorageService fileStorageService,
        ILogger<ApplicantController> logger)
    {
        _applicantService = applicantService;
        _fileStorageService = fileStorageService;
        _logger = logger;
    }

    // GET: /Applicant/Apply
    [HttpGet]
    public IActionResult Apply()
    {
        return View(new ApplicantApplicationViewModel());
    }

    // POST: /Applicant/Apply
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(40 * 1024 * 1024)]
    public async Task<IActionResult> Apply(ApplicantApplicationViewModel model)
    {
        model.SupportingDocuments ??= new List<SupportingDocumentItemViewModel>();

        if (!model.HasPreviousApplicationId)
        {
            model.PreviousApplicationNumber = null;
            model.KeepExistingDocuments = false;
        }
        else if (string.IsNullOrWhiteSpace(model.PreviousApplicationNumber))
        {
            ModelState.AddModelError(
                nameof(model.PreviousApplicationNumber),
                "Please enter your previous Application ID or uncheck the option.");
        }
        else
        {
            var existingApp = await _applicantService.GetByApplicationNumberAsync(model.PreviousApplicationNumber);
            if (existingApp != null && existingApp.Status == Models.ApplicationStatus.Accepted)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "This application is already Accepted and cannot be resubmitted.");
            }
        }

        if (model.CitizenshipIssuedDate.HasValue
            && model.CitizenshipIssuedDate.Value.Date > DateTime.Today)
        {
            ModelState.AddModelError(
                nameof(model.CitizenshipIssuedDate),
                "Citizenship issued date cannot be in the future.");
        }

        var isResubmit = model.HasPreviousApplicationId
            && !string.IsNullOrWhiteSpace(model.PreviousApplicationNumber)
            && model.KeepExistingDocuments;

        if (!isResubmit)
        {
            if (model.CitizenshipFrontImage == null || model.CitizenshipFrontImage.Length == 0)
            {
                ModelState.AddModelError(
                    nameof(model.CitizenshipFrontImage),
                    "Citizenship front image is required.");
            }

            if (model.CitizenshipBackImage == null || model.CitizenshipBackImage.Length == 0)
            {
                ModelState.AddModelError(
                    nameof(model.CitizenshipBackImage),
                    "Citizenship back image is required.");
            }
        }

        for (var i = 0; i < model.SupportingDocuments.Count; i++)
        {
            var item = model.SupportingDocuments[i];
            var hasName = !string.IsNullOrWhiteSpace(item.DocumentName);
            var hasFile = item.File != null && item.File.Length > 0;

            if (!hasName && !hasFile)
            {
                continue;
            }

            if (!hasName)
            {
                ModelState.AddModelError(
                    $"SupportingDocuments[{i}].DocumentName",
                    "Document name is required for each supporting document.");
            }

            if (!hasFile)
            {
                ModelState.AddModelError(
                    $"SupportingDocuments[{i}].File",
                    "Please upload a file for this supporting document.");
            }
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        try
        {
            var applicant = await _applicantService.SubmitApplicationAsync(model);

            TempData["ApplicantName"] = $"{applicant.FirstName} {applicant.LastName}";
            TempData["SubmissionDate"] = applicant.CreatedAt.ToLocalTime().ToString("MMMM dd, yyyy h:mm tt");
            TempData["ApplicationNumber"] = applicant.ApplicationNumber;
            TempData["ApplicationStatus"] = applicant.Status.ToString();

            return RedirectToAction(nameof(Success));
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            _logger.LogWarning("Application submission rejected due to a validation or business rule error.");
            return View(model);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error while submitting an application.");
            ModelState.AddModelError(string.Empty,
                "An unexpected error occurred. Please try again later.");
            return View(model);
        }
    }

    // GET: /Applicant/Success
    [HttpGet]
    public IActionResult Success()
    {
        if (TempData["ApplicantName"] == null || TempData["ApplicationNumber"] == null)
        {
            return RedirectToAction(nameof(Apply));
        }

        ViewData["ApplicantName"] = TempData["ApplicantName"];
        ViewData["SubmissionDate"] = TempData["SubmissionDate"];
        ViewData["ApplicationNumber"] = TempData["ApplicationNumber"];
        ViewData["ApplicationStatus"] = TempData["ApplicationStatus"];

        return View();
    }

    // GET / POST: /Applicant/CheckStatus
    [HttpGet]
    public IActionResult CheckStatus()
    {
        return View(new CheckStatusViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CheckStatus(CheckStatusViewModel model)
    {
        model.Searched = true;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var applicant = await _applicantService.GetByApplicationNumberAsync(model.ApplicationNumber);
        if (applicant == null)
        {
            model.Found = false;
            return View(model);
        }

        model.Found = true;
        model.ApplicantName = applicant.FullName;
        model.Email = applicant.Email;
        model.Status = applicant.Status;
        model.RejectionReason = applicant.RejectionReason;
        model.SubmittedOn = applicant.CreatedAt.ToLocalTime();
        model.UpdatedOn = applicant.UpdatedAt?.ToLocalTime();

        return View(model);
    }

    // GET: /Applicant/FetchApplication?applicationNumber=...
    [HttpGet]
    public async Task<IActionResult> FetchApplication(string applicationNumber)
    {
        if (string.IsNullOrWhiteSpace(applicationNumber)
            || applicationNumber.Trim().Length != 12
            || !applicationNumber.Trim().All(char.IsDigit))
        {
            return Json(new { found = false, message = "Application ID must be exactly 12 digits." });
        }

        var data = await _applicantService.GetPrefillDataAsync(applicationNumber.Trim());
        if (data == null)
        {
            return Json(new { found = false, message = "No application found for that Application ID." });
        }

        return Json(data);
    }

    /// <summary>
    /// Serves an existing document during Apply-form prefill.
    /// Requires a valid Application ID so only someone who knows the ID can view it.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> PrefillDocument(string applicationNumber, string type, int? docId = null)
    {
        if (string.IsNullOrWhiteSpace(applicationNumber)
            || applicationNumber.Trim().Length != 12
            || !applicationNumber.Trim().All(char.IsDigit))
        {
            return NotFound();
        }

        var applicant = await _applicantService.GetByApplicationNumberAsync(applicationNumber.Trim());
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
}
