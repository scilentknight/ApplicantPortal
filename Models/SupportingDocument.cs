using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ApplicantPortal.Models;

/// <summary>
/// Optional supporting document uploaded with an applicant submission.
/// </summary>
public class SupportingDocument
{
    [Key]
    public int Id { get; set; }

    [Required]
    public int ApplicantId { get; set; }

    [ForeignKey(nameof(ApplicantId))]
    public Applicant? Applicant { get; set; }

    [Required]
    [MaxLength(150)]
    public string DocumentName { get; set; } = string.Empty;

    [Required]
    [MaxLength(500)]
    public string FilePath { get; set; } = string.Empty;
}
