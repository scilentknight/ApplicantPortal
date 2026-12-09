using ApplicantPortal.Data;
using ApplicantPortal.Models;
using ApplicantPortal.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace ApplicantPortal.Services;

/// <summary>
/// Handles applicant submission logic:
/// validation, document storage, database save, and confirmation email.
/// </summary>
public class ApplicantService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly FileStorageService _fileStorageService;
    private readonly EmailService _emailService;
    private readonly ILogger<ApplicantService> _logger;

    public ApplicantService(
        ApplicationDbContext dbContext,
        FileStorageService fileStorageService,
        EmailService emailService,
        ILogger<ApplicantService> logger)
    {
        _dbContext = dbContext;
        _fileStorageService = fileStorageService;
        _emailService = emailService;
        _logger = logger;
    }

    public async Task<Applicant?> GetByApplicationNumberAsync(string applicationNumber)
    {
        if (string.IsNullOrWhiteSpace(applicationNumber))
        {
            return null;
        }

        var normalized = applicationNumber.Trim();

        return await _dbContext.Applicants
            .Include(a => a.SupportingDocuments)
            .FirstOrDefaultAsync(a => a.ApplicationNumber == normalized);
    }

    public async Task<object?> GetPrefillDataAsync(string applicationNumber)
    {
        var applicant = await GetByApplicationNumberAsync(applicationNumber);
        if (applicant == null)
        {
            return null;
        }

        static string GetExtension(string? path)
        {
            return Path.GetExtension(path ?? string.Empty).TrimStart('.').ToLowerInvariant();
        }

        var supporting = (applicant.SupportingDocuments ?? new List<SupportingDocument>())
            .OrderBy(d => d.Id)
            .Select(d => new
            {
                id = d.Id,
                documentName = d.DocumentName,
                extension = GetExtension(d.FilePath),
                isPdf = GetExtension(d.FilePath) == "pdf"
            })
            .ToList();

        return new
        {
            found = true,
            applicationNumber = applicant.ApplicationNumber,
            status = applicant.Status.ToString(),
            rejectionReason = applicant.RejectionReason,
            firstName = applicant.FirstName,
            lastName = applicant.LastName,
            email = applicant.Email,
            contactNumber = applicant.ContactNumber,
            temporaryAddress = applicant.TemporaryAddress,
            permanentAddress = applicant.PermanentAddress,
            sameAsTemporaryAddress = string.Equals(
                applicant.TemporaryAddress?.Trim(),
                applicant.PermanentAddress?.Trim(),
                StringComparison.OrdinalIgnoreCase),
            citizenshipNumber = applicant.CitizenshipNumber,
            citizenshipIssuedDate = applicant.CitizenshipIssuedDate.ToString("yyyy-MM-dd"),
            issuedDistrict = applicant.IssuedDistrict,
            hasExistingDocuments = true,
            documents = new
            {
                front = new
                {
                    exists = !string.IsNullOrWhiteSpace(applicant.CitizenshipFrontPath),
                    extension = GetExtension(applicant.CitizenshipFrontPath),
                    isPdf = GetExtension(applicant.CitizenshipFrontPath) == "pdf"
                },
                back = new
                {
                    exists = !string.IsNullOrWhiteSpace(applicant.CitizenshipBackPath),
                    extension = GetExtension(applicant.CitizenshipBackPath),
                    isPdf = GetExtension(applicant.CitizenshipBackPath) == "pdf"
                },
                supporting
            }
        };
    }

    public async Task<(int Total, int Pending, int Accepted, int Rejected)> GetDashboardStatsAsync()
    {
        var total = await _dbContext.Applicants.CountAsync();
        var pending = await _dbContext.Applicants.CountAsync(a => a.Status == ApplicationStatus.Pending);
        var accepted = await _dbContext.Applicants.CountAsync(a => a.Status == ApplicationStatus.Accepted);
        var rejected = await _dbContext.Applicants.CountAsync(a => a.Status == ApplicationStatus.Rejected);
        return (total, pending, accepted, rejected);
    }

    public async Task<(int PendingCount, List<Applicant> Recent)> GetNotificationDataAsync(int recentCount = 8)
    {
        var pendingQuery = _dbContext.Applicants
            .AsNoTracking()
            .Where(a => a.Status == ApplicationStatus.Pending);

        var pendingCount = await pendingQuery.CountAsync();

        var recent = await pendingQuery
            .OrderByDescending(a => a.CreatedAt)
            .Take(Math.Clamp(recentCount, 1, 20))
            .ToListAsync();

        return (pendingCount, recent);
    }

    public async Task<List<Applicant>> GetAllApplicationsAsync()
    {
        return await _dbContext.Applicants
            .AsNoTracking()
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();
    }

    public async Task<Applicant?> GetApplicationDetailsAsync(int id)
    {
        return await _dbContext.Applicants
            .Include(a => a.SupportingDocuments)
            .FirstOrDefaultAsync(a => a.Id == id);
    }

    public async Task<(bool Success, string? Error)> AcceptApplicationAsync(int id)
    {
        var applicant = await _dbContext.Applicants.FindAsync(id);
        if (applicant == null)
        {
            return (false, "Application was not found.");
        }

        applicant.Status = ApplicationStatus.Accepted;
        applicant.RejectionReason = null;
        applicant.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync();
        return (true, null);
    }

    public async Task<(bool Success, string? Error)> RejectApplicationAsync(int id, string reason)
    {
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 5)
        {
            return (false, "Please provide a clear rejection reason.");
        }

        var applicant = await _dbContext.Applicants.FindAsync(id);
        if (applicant == null)
        {
            return (false, "Application was not found.");
        }

        applicant.Status = ApplicationStatus.Rejected;
        applicant.RejectionReason = reason.Trim();
        applicant.UpdatedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync();
        return (true, null);
    }

    /// <summary>
    /// Processes a complete applicant submission (new or resubmission).
    /// </summary>
    public async Task<Applicant> SubmitApplicationAsync(ApplicantApplicationViewModel model)
    {
        if (!model.CitizenshipIssuedDate.HasValue)
        {
            throw new InvalidOperationException("Citizenship issued date is required.");
        }

        if (model.CitizenshipIssuedDate.Value.Date > DateTime.Today)
        {
            throw new InvalidOperationException("Citizenship issued date cannot be in the future.");
        }

        Applicant? existing = null;
        if (!string.IsNullOrWhiteSpace(model.PreviousApplicationNumber))
        {
            existing = await GetByApplicationNumberAsync(model.PreviousApplicationNumber);
            if (existing == null)
            {
                throw new InvalidOperationException(
                    "The previous Application ID was not found. Please check and try again.");
            }

            if (existing.Status == ApplicationStatus.Accepted)
            {
                throw new InvalidOperationException(
                    "This application is already Accepted and cannot be resubmitted.");
            }
        }

        var hasNewFront = model.CitizenshipFrontImage != null && model.CitizenshipFrontImage.Length > 0;
        var hasNewBack = model.CitizenshipBackImage != null && model.CitizenshipBackImage.Length > 0;

        if (existing == null)
        {
            if (!hasNewFront)
            {
                throw new InvalidOperationException("Citizenship front image is required.");
            }

            if (!hasNewBack)
            {
                throw new InvalidOperationException("Citizenship back image is required.");
            }
        }
        else
        {
            // On resubmit, keep previous documents unless new ones are uploaded.
            if (!hasNewFront && string.IsNullOrWhiteSpace(existing.CitizenshipFrontPath))
            {
                throw new InvalidOperationException("Citizenship front image is required.");
            }

            if (!hasNewBack && string.IsNullOrWhiteSpace(existing.CitizenshipBackPath))
            {
                throw new InvalidOperationException("Citizenship back image is required.");
            }
        }

        var supportingItems = (model.SupportingDocuments ?? new List<SupportingDocumentItemViewModel>())
            .Where(d => d != null)
            .Where(d => !string.IsNullOrWhiteSpace(d.DocumentName) || (d.File != null && d.File.Length > 0))
            .ToList();

        foreach (var item in supportingItems)
        {
            if (string.IsNullOrWhiteSpace(item.DocumentName))
            {
                throw new InvalidOperationException("Each supporting document must have a document name.");
            }

            if (item.File == null || item.File.Length == 0)
            {
                throw new InvalidOperationException(
                    $"Please upload a file for supporting document \"{item.DocumentName.Trim()}\".");
            }
        }

        var permanentAddress = model.SameAsTemporaryAddress
            ? model.TemporaryAddress
            : model.PermanentAddress;

        var savedPaths = new List<string>();
        var oldPathsToDelete = new List<string>();

        try
        {
            string frontPath;
            string backPath;

            if (hasNewFront)
            {
                frontPath = await _fileStorageService.SaveCitizenshipDocumentAsync(
                    model.CitizenshipFrontImage!, "Citizenship front image");
                savedPaths.Add(frontPath);
                if (existing != null && !string.IsNullOrWhiteSpace(existing.CitizenshipFrontPath))
                {
                    oldPathsToDelete.Add(existing.CitizenshipFrontPath);
                }
            }
            else
            {
                frontPath = existing!.CitizenshipFrontPath;
            }

            if (hasNewBack)
            {
                backPath = await _fileStorageService.SaveCitizenshipDocumentAsync(
                    model.CitizenshipBackImage!, "Citizenship back image");
                savedPaths.Add(backPath);
                if (existing != null && !string.IsNullOrWhiteSpace(existing.CitizenshipBackPath))
                {
                    oldPathsToDelete.Add(existing.CitizenshipBackPath);
                }
            }
            else
            {
                backPath = existing!.CitizenshipBackPath;
            }

            var newSupportingEntities = new List<SupportingDocument>();
            foreach (var item in supportingItems)
            {
                var path = await _fileStorageService.SaveCitizenshipDocumentAsync(
                    item.File!, $"Supporting document \"{item.DocumentName!.Trim()}\"");
                savedPaths.Add(path);

                newSupportingEntities.Add(new SupportingDocument
                {
                    DocumentName = item.DocumentName.Trim(),
                    FilePath = path
                });
            }

            Applicant applicant;

            if (existing == null)
            {
                applicant = new Applicant
                {
                    FirstName = model.FirstName.Trim(),
                    LastName = model.LastName.Trim(),
                    Email = model.Email.Trim(),
                    ContactNumber = model.ContactNumber.Trim(),
                    TemporaryAddress = model.TemporaryAddress.Trim(),
                    PermanentAddress = permanentAddress.Trim(),
                    CitizenshipNumber = model.CitizenshipNumber.Trim(),
                    CitizenshipIssuedDate = model.CitizenshipIssuedDate.Value.Date,
                    IssuedDistrict = model.IssuedDistrict.Trim(),
                    CitizenshipFrontPath = frontPath,
                    CitizenshipBackPath = backPath,
                    ApplicationNumber = await GenerateUniqueApplicationNumberAsync(),
                    Status = ApplicationStatus.Pending,
                    RejectionReason = null,
                    CreatedAt = DateTime.UtcNow,
                    SupportingDocuments = newSupportingEntities
                };

                _dbContext.Applicants.Add(applicant);
            }
            else
            {
                // Keep previous supporting docs and append any newly uploaded ones.
                existing.FirstName = model.FirstName.Trim();
                existing.LastName = model.LastName.Trim();
                existing.Email = model.Email.Trim();
                existing.ContactNumber = model.ContactNumber.Trim();
                existing.TemporaryAddress = model.TemporaryAddress.Trim();
                existing.PermanentAddress = permanentAddress.Trim();
                existing.CitizenshipNumber = model.CitizenshipNumber.Trim();
                existing.CitizenshipIssuedDate = model.CitizenshipIssuedDate.Value.Date;
                existing.IssuedDistrict = model.IssuedDistrict.Trim();
                existing.CitizenshipFrontPath = frontPath;
                existing.CitizenshipBackPath = backPath;
                existing.Status = ApplicationStatus.Pending;
                existing.RejectionReason = null;
                existing.UpdatedAt = DateTime.UtcNow;

                foreach (var doc in newSupportingEntities)
                {
                    existing.SupportingDocuments.Add(doc);
                }

                applicant = existing;
            }

            await _dbContext.SaveChangesAsync();

            foreach (var oldPath in oldPathsToDelete)
            {
                _fileStorageService.DeleteFile(oldPath);
            }

            _logger.LogInformation(
                "Applicant application saved. ApplicationNumber={ApplicationNumber}, Id={ApplicantId}.",
                applicant.ApplicationNumber,
                applicant.Id);

            try
            {
                await _emailService.SendApplicationConfirmationAsync(applicant);
            }
            catch (Exception emailEx)
            {
                _logger.LogError(emailEx, "Application was saved, but the confirmation email could not be sent.");
            }

            return applicant;
        }
        catch (Exception ex)
        {
            foreach (var path in savedPaths)
            {
                _fileStorageService.DeleteFile(path);
            }

            _logger.LogError(ex, "Failed to save applicant application. Uploaded documents were cleaned up.");

            if (ex is InvalidOperationException)
            {
                throw;
            }

            throw new InvalidOperationException(
                "An unexpected error occurred while saving your application. Please try again.", ex);
        }
    }

    private async Task<string> GenerateUniqueApplicationNumberAsync()
    {
        var datePrefix = DateTime.Now.ToString("yyyyMMdd");
        var random = Random.Shared;

        for (var attempt = 0; attempt < 40; attempt++)
        {
            var suffix = random.Next(0, 10000).ToString("D4");
            var candidate = datePrefix + suffix;

            var exists = await _dbContext.Applicants
                .AnyAsync(a => a.ApplicationNumber == candidate);

            if (!exists)
            {
                return candidate;
            }
        }

        // Extremely unlikely fallback using ticks-derived digits
        var fallback = datePrefix + (DateTime.UtcNow.Ticks % 10000).ToString("D4");
        if (!await _dbContext.Applicants.AnyAsync(a => a.ApplicationNumber == fallback))
        {
            return fallback;
        }

        throw new InvalidOperationException("Unable to generate a unique application number. Please try again.");
    }
}
