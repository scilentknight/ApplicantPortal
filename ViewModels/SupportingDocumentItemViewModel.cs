using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace ApplicantPortal.ViewModels;

/// <summary>
/// One optional supporting document row on the application form.
/// </summary>
public class SupportingDocumentItemViewModel
{
    [Display(Name = "Document Name")]
    [StringLength(150, ErrorMessage = "Document name cannot exceed 150 characters.")]
    public string? DocumentName { get; set; }

    [Display(Name = "Document File")]
    [ValidateNever]
    public IFormFile? File { get; set; }
}
