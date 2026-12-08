using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ApplicantPortal.Models;

/// <summary>
/// Represents an applicant record stored in the database.
/// Document binary content is NOT stored here — only file paths.
/// </summary>
public class Applicant
{
    [Key]
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string LastName { get; set; } = string.Empty;

    [Required]
    [MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [MaxLength(30)]
    public string ContactNumber { get; set; } = string.Empty;

    [Required]
    [MaxLength(500)]
    public string TemporaryAddress { get; set; } = string.Empty;

    [Required]
    [MaxLength(500)]
    public string PermanentAddress { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string CitizenshipNumber { get; set; } = string.Empty;

    [Required]
    [Column(TypeName = "date")]
    public DateTime CitizenshipIssuedDate { get; set; }

    [Required]
    [MaxLength(100)]
    public string IssuedDistrict { get; set; } = string.Empty;

    [Required]
    [MaxLength(500)]
    public string CitizenshipFrontPath { get; set; } = string.Empty;

    [Required]
    [MaxLength(500)]
    public string CitizenshipBackPath { get; set; } = string.Empty;

    /// <summary>
    /// 12-digit application number: YYYYMMDD + 4 digits (e.g. 202612085265).
    /// </summary>
    [Required]
    [MaxLength(12)]
    public string ApplicationNumber { get; set; } = string.Empty;

    [Required]
    public ApplicationStatus Status { get; set; } = ApplicationStatus.Pending;

    [MaxLength(1000)]
    public string? RejectionReason { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    public ICollection<SupportingDocument> SupportingDocuments { get; set; } = new List<SupportingDocument>();

    [NotMapped]
    public string FullName => $"{FirstName} {LastName}".Trim();
}
