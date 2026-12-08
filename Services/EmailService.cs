using System.Net;
using System.Net.Mail;
using ApplicantPortal.Models;
using Microsoft.Extensions.Options;

namespace ApplicantPortal.Services;

/// <summary>
/// Sends emails using the SMTP settings from appsettings.json.
/// </summary>
public class EmailService
{
    private readonly SmtpSettings _smtpSettings;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IOptions<SmtpSettings> smtpSettings, ILogger<EmailService> logger)
    {
        _smtpSettings = smtpSettings.Value;
        _logger = logger;
    }

    /// <summary>
    /// Sends a simple confirmation email to the applicant.
    /// Does not include sensitive citizenship details.
    /// </summary>
    public async Task SendApplicationConfirmationAsync(Applicant applicant)
    {
        if (string.IsNullOrWhiteSpace(applicant.Email))
        {
            throw new InvalidOperationException("Applicant email is missing.");
        }

        if (string.IsNullOrWhiteSpace(_smtpSettings.Host)
            || string.IsNullOrWhiteSpace(_smtpSettings.FromEmail)
            || string.IsNullOrWhiteSpace(_smtpSettings.Password))
        {
            throw new InvalidOperationException("SMTP settings are not configured correctly.");
        }

        var appName = string.IsNullOrWhiteSpace(_smtpSettings.AppName)
            ? "ApplicantPortal"
            : _smtpSettings.AppName.Trim();

        var applicantName = $"{applicant.FirstName} {applicant.LastName}".Trim();
        var submittedOn = applicant.CreatedAt.ToLocalTime().ToString("MMMM dd, yyyy h:mm tt");

        var subject = $"{appName} - Application Received";
        var body =
            $"Dear {applicantName},{Environment.NewLine}{Environment.NewLine}" +
            $"Thank you for submitting your application through {appName}.{Environment.NewLine}{Environment.NewLine}" +
            $"Your Application ID: {applicant.ApplicationNumber}{Environment.NewLine}" +
            $"Status: {applicant.Status}{Environment.NewLine}" +
            $"Received on: {submittedOn}.{Environment.NewLine}{Environment.NewLine}" +
            "Please keep your Application ID safe. You can use it to check your application status " +
            "or to prefill the form if you need to resubmit after a rejection." +
            $"{Environment.NewLine}{Environment.NewLine}" +
            "We have received your personal information and uploaded documents. " +
            "If further information is required, we will contact you using this email address." +
            $"{Environment.NewLine}{Environment.NewLine}" +
            $"Regards,{Environment.NewLine}" +
            $"{appName}";

        using var message = new MailMessage
        {
            From = new MailAddress(_smtpSettings.FromEmail.Trim(), appName),
            Subject = subject,
            Body = body,
            IsBodyHtml = false
        };

        message.To.Add(applicant.Email.Trim());

        // Gmail app passwords can include spaces; remove them for authentication.
        var password = _smtpSettings.Password.Replace(" ", string.Empty);

        using var client = new SmtpClient(_smtpSettings.Host.Trim(), _smtpSettings.Port)
        {
            EnableSsl = true,
            DeliveryMethod = SmtpDeliveryMethod.Network,
            UseDefaultCredentials = false,
            Credentials = new NetworkCredential(_smtpSettings.FromEmail.Trim(), password)
        };

        await client.SendMailAsync(message);

        _logger.LogInformation("Application confirmation email sent successfully.");
    }
}
