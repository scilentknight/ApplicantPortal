using ApplicantPortal.Models;
using Microsoft.EntityFrameworkCore;

namespace ApplicantPortal.Data;

/// <summary>
/// Entity Framework Core database context for ApplicantPortal.
/// </summary>
public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Applicant> Applicants { get; set; }
    public DbSet<SupportingDocument> SupportingDocuments { get; set; }
    public DbSet<Admin> Admins { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Applicant>(entity =>
        {
            entity.ToTable("Applicants");

            entity.HasKey(a => a.Id);

            entity.Property(a => a.FirstName)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(a => a.LastName)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(a => a.Email)
                .IsRequired()
                .HasMaxLength(256);

            entity.Property(a => a.ContactNumber)
                .IsRequired()
                .HasMaxLength(30);

            entity.Property(a => a.TemporaryAddress)
                .IsRequired()
                .HasMaxLength(500);

            entity.Property(a => a.PermanentAddress)
                .IsRequired()
                .HasMaxLength(500);

            entity.Property(a => a.CitizenshipNumber)
                .IsRequired()
                .HasMaxLength(50);

            entity.Property(a => a.CitizenshipIssuedDate)
                .IsRequired()
                .HasColumnType("date");

            entity.Property(a => a.IssuedDistrict)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(a => a.CitizenshipFrontPath)
                .IsRequired()
                .HasMaxLength(500);

            entity.Property(a => a.CitizenshipBackPath)
                .IsRequired()
                .HasMaxLength(500);

            entity.Property(a => a.ApplicationNumber)
                .IsRequired()
                .HasMaxLength(12);

            entity.Property(a => a.Status)
                .IsRequired()
                .HasConversion<int>();

            entity.Property(a => a.RejectionReason)
                .HasMaxLength(1000);

            entity.Property(a => a.CreatedAt)
                .IsRequired();

            entity.HasIndex(a => a.Email);
            entity.HasIndex(a => a.ApplicationNumber).IsUnique();
            entity.HasIndex(a => a.Status);

            entity.HasMany(a => a.SupportingDocuments)
                .WithOne(d => d.Applicant!)
                .HasForeignKey(d => d.ApplicantId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<SupportingDocument>(entity =>
        {
            entity.ToTable("SupportingDocuments");

            entity.HasKey(d => d.Id);

            entity.Property(d => d.DocumentName)
                .IsRequired()
                .HasMaxLength(150);

            entity.Property(d => d.FilePath)
                .IsRequired()
                .HasMaxLength(500);
        });

        modelBuilder.Entity<Admin>(entity =>
        {
            entity.ToTable("Admins");

            entity.HasKey(a => a.Id);

            entity.Property(a => a.FirstName)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(a => a.LastName)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(a => a.Email)
                .IsRequired()
                .HasMaxLength(256);

            entity.Property(a => a.Phone)
                .IsRequired()
                .HasMaxLength(30);

            entity.Property(a => a.Username)
                .IsRequired()
                .HasMaxLength(50);

            entity.Property(a => a.PasswordHash)
                .IsRequired()
                .HasMaxLength(500);

            entity.HasIndex(a => a.Username).IsUnique();
            entity.HasIndex(a => a.Email).IsUnique();
        });
    }
}
