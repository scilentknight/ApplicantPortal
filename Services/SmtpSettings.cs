namespace ApplicantPortal.Services;

/// <summary>
/// SMTP settings loaded from appsettings.json.
/// </summary>
public class SmtpSettings
{
    public const string SectionName = "Smtp";

    public string Host { get; set; } = string.Empty;

    public int Port { get; set; } = 587;

    public string AppName { get; set; } = "ApplicantPortal";

    public string FromEmail { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;
}
