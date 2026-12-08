using ApplicantPortal.Data;
using ApplicantPortal.Models;
using ApplicantPortal.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ApplicantPortal.Services;

public class AdminService
{
    private readonly ApplicationDbContext _dbContext;
    private readonly PasswordHasher<Admin> _passwordHasher = new();
    private readonly ILogger<AdminService> _logger;

    public AdminService(ApplicationDbContext dbContext, ILogger<AdminService> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task EnsureDefaultAdminAsync()
    {
        if (await _dbContext.Admins.AnyAsync())
        {
            return;
        }

        var admin = new Admin
        {
            FirstName = "System",
            LastName = "Admin",
            Email = "admin@applicantportal.local",
            Phone = "9800000000",
            Username = "admin",
            CreatedAt = DateTime.UtcNow
        };

        admin.PasswordHash = _passwordHasher.HashPassword(admin, "Admin@123");

        _dbContext.Admins.Add(admin);
        await _dbContext.SaveChangesAsync();

        _logger.LogInformation("Default admin account created (username: admin).");
    }

    public async Task<Admin?> AuthenticateAsync(string username, string password)
    {
        var admin = await _dbContext.Admins
            .FirstOrDefaultAsync(a => a.Username == username.Trim());

        if (admin == null)
        {
            return null;
        }

        var result = _passwordHasher.VerifyHashedPassword(admin, admin.PasswordHash, password);
        return result == PasswordVerificationResult.Failed ? null : admin;
    }

    public async Task<Admin?> GetByIdAsync(int id)
    {
        return await _dbContext.Admins.FindAsync(id);
    }

    public async Task<(bool Success, string? Error)> UpdateProfileAsync(int adminId, AdminSettingsViewModel model)
    {
        var admin = await _dbContext.Admins.FindAsync(adminId);
        if (admin == null)
        {
            return (false, "Admin account was not found.");
        }

        var usernameTaken = await _dbContext.Admins
            .AnyAsync(a => a.Id != adminId && a.Username == model.Username.Trim());
        if (usernameTaken)
        {
            return (false, "That username is already in use.");
        }

        var emailTaken = await _dbContext.Admins
            .AnyAsync(a => a.Id != adminId && a.Email == model.Email.Trim());
        if (emailTaken)
        {
            return (false, "That email is already in use.");
        }

        var changingPassword = !string.IsNullOrWhiteSpace(model.NewPassword);
        if (changingPassword)
        {
            if (string.IsNullOrWhiteSpace(model.CurrentPassword))
            {
                return (false, "Current password is required to set a new password.");
            }

            var verify = _passwordHasher.VerifyHashedPassword(admin, admin.PasswordHash, model.CurrentPassword);
            if (verify == PasswordVerificationResult.Failed)
            {
                return (false, "Current password is incorrect.");
            }

            admin.PasswordHash = _passwordHasher.HashPassword(admin, model.NewPassword!);
        }

        admin.FirstName = model.FirstName.Trim();
        admin.LastName = model.LastName.Trim();
        admin.Email = model.Email.Trim();
        admin.Phone = model.Phone.Trim();
        admin.Username = model.Username.Trim();
        admin.UpdatedAt = DateTime.UtcNow;

        await _dbContext.SaveChangesAsync();
        return (true, null);
    }
}
