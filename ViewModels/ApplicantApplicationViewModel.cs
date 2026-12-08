using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace ApplicantPortal.ViewModels;

/// <summary>
/// Form model used by the application page.
/// Contains validation attributes for personal info, citizenship info, and document uploads.
/// </summary>
public class ApplicantApplicationViewModel
{
    // ── Resubmission / Prefill ────────────────────────────────────────────

    [Display(Name = "Already have Application Id?")]
    public bool HasPreviousApplicationId { get; set; }

    [Display(Name = "Previous Application ID")]
    [StringLength(12)]
    [RegularExpression(@"^$|^\d{12}$", ErrorMessage = "Application ID must be exactly 12 digits.")]
    public string? PreviousApplicationNumber { get; set; }

    /// <summary>
    /// When true (set after a successful fetch), citizenship uploads are optional
    /// because prior documents already exist on the application.
    /// </summary>
    public bool KeepExistingDocuments { get; set; }

    // ── Personal Information ──────────────────────────────────────────────

    [Required(ErrorMessage = "First name is required.")]
    [Display(Name = "Applicant First Name")]
    [StringLength(100, ErrorMessage = "First name cannot exceed 100 characters.")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Last name is required.")]
    [Display(Name = "Applicant Last Name")]
    [StringLength(100, ErrorMessage = "Last name cannot exceed 100 characters.")]
    public string LastName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email address is required.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    [Display(Name = "Email Address")]
    [StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Contact number is required.")]
    [Display(Name = "Contact Number")]
    [StringLength(30, ErrorMessage = "Contact number cannot exceed 30 characters.")]
    public string ContactNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Temporary address is required.")]
    [Display(Name = "Temporary Address")]
    [StringLength(500, ErrorMessage = "Temporary address cannot exceed 500 characters.")]
    public string TemporaryAddress { get; set; } = string.Empty;

    [Required(ErrorMessage = "Permanent address is required.")]
    [Display(Name = "Permanent Address")]
    [StringLength(500, ErrorMessage = "Permanent address cannot exceed 500 characters.")]
    public string PermanentAddress { get; set; } = string.Empty;

    [Display(Name = "Permanent address is the same as temporary address.")]
    public bool SameAsTemporaryAddress { get; set; }

    // ── Citizenship Information ───────────────────────────────────────────

    [Required(ErrorMessage = "Citizenship number is required.")]
    [Display(Name = "Citizenship Number")]
    [StringLength(50, ErrorMessage = "Citizenship number cannot exceed 50 characters.")]
    public string CitizenshipNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Citizenship issued date is required.")]
    [DataType(DataType.Date)]
    [Display(Name = "Citizenship Issued Date")]
    public DateTime? CitizenshipIssuedDate { get; set; }

    [Required(ErrorMessage = "Issued district is required.")]
    [Display(Name = "Issued District")]
    [StringLength(100, ErrorMessage = "Issued district cannot exceed 100 characters.")]
    public string IssuedDistrict { get; set; } = string.Empty;

    // ── Document Uploads ──────────────────────────────────────────────────
    // Requiredness is enforced in the controller/service (optional on resubmit).

    [Display(Name = "Citizenship Front Image")]
    [ValidateNever]
    public IFormFile? CitizenshipFrontImage { get; set; }

    [Display(Name = "Citizenship Back Image")]
    [ValidateNever]
    public IFormFile? CitizenshipBackImage { get; set; }

    // ── Supporting Documents (optional) ───────────────────────────────────

    public List<SupportingDocumentItemViewModel> SupportingDocuments { get; set; } = new();
}
