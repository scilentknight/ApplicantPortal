using ApplicantPortal.Data;
using ApplicantPortal.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// MVC
builder.Services.AddControllersWithViews();

// SQL Server + Entity Framework Core
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Cookie authentication for admin panel
builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/AdminAccount/Login";
        options.LogoutPath = "/AdminAccount/Logout";
        options.AccessDeniedPath = "/AdminAccount/Login";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
        options.Cookie.Name = "ApplicantPortal.Admin";
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    });

builder.Services.AddAuthorization();

// SMTP settings from appsettings.json
builder.Services.Configure<SmtpSettings>(
    builder.Configuration.GetSection(SmtpSettings.SectionName));

// Application services (constructor dependency injection)
builder.Services.AddScoped<FileStorageService>();
builder.Services.AddScoped<EmailService>();
builder.Services.AddScoped<ApplicantService>();
builder.Services.AddScoped<AdminService>();

var app = builder.Build();

// Ensure the private upload folder exists at startup
var citizenshipUploadPath = Path.Combine(app.Environment.ContentRootPath, "PrivateUploads", "Citizenship");
Directory.CreateDirectory(citizenshipUploadPath);

// Apply pending migrations and seed default admin
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    db.Database.Migrate();

    var adminService = scope.ServiceProvider.GetRequiredService<AdminService>();
    await adminService.EnsureDefaultAdminAsync();
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

// Logged-in admins stay inside the admin panel until logout
app.Use(async (context, next) =>
{
    if (context.User.Identity?.IsAuthenticated == true
        && context.User.IsInRole("Admin"))
    {
        var path = context.Request.Path.Value ?? string.Empty;
        var isAdminArea = path.StartsWith("/Admin", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/AdminAccount", StringComparison.OrdinalIgnoreCase);

        var isStatic = path.StartsWith("/css", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/js", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/lib", StringComparison.OrdinalIgnoreCase)
            || path.StartsWith("/favicon", StringComparison.OrdinalIgnoreCase);

        if (!isAdminArea && !isStatic)
        {
            context.Response.Redirect("/Admin/Dashboard");
            return;
        }
    }

    await next();
});

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
