using System.ComponentModel.DataAnnotations;

namespace ApplicantPortal.ViewModels;

public class RejectApplicationViewModel
{
    [Required]
    public int Id { get; set; }

    [Required(ErrorMessage = "Rejection reason is required.")]
    [Display(Name = "Rejection Reason")]
    [StringLength(1000, MinimumLength = 5, ErrorMessage = "Please provide a clear rejection reason (at least 5 characters).")]
    public string Reason { get; set; } = string.Empty;
}
