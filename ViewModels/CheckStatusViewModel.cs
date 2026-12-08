using System.ComponentModel.DataAnnotations;
using ApplicantPortal.Models;

namespace ApplicantPortal.ViewModels;

public class CheckStatusViewModel
{
    [Required(ErrorMessage = "Application ID is required.")]
    [Display(Name = "Application ID")]
    [StringLength(12, MinimumLength = 12, ErrorMessage = "Application ID must be 12 digits.")]
    [RegularExpression(@"^\d{12}$", ErrorMessage = "Application ID must be exactly 12 digits.")]
    public string ApplicationNumber { get; set; } = string.Empty;

    public bool Searched { get; set; }

    public bool Found { get; set; }

    public string? ApplicantName { get; set; }

    public string? Email { get; set; }

    public ApplicationStatus? Status { get; set; }

    public string? RejectionReason { get; set; }

    public DateTime? SubmittedOn { get; set; }

    public DateTime? UpdatedOn { get; set; }
}
