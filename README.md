# ApplicantPortal

A beginner-friendly **Applicant Information and Citizenship Submission System** built with ASP.NET Core MVC 8.

Applicants can submit personal details, citizenship information, and front/back citizenship documents. Data is stored in SQL Server. Uploaded files are saved outside `wwwroot` for safety.

---

## Technologies Used

- ASP.NET Core MVC 8
- C# / .NET 8
- Entity Framework Core 8
- Microsoft SQL Server (LocalDB by default)
- Razor Views
- HTML5, custom CSS (inline in views), vanilla JavaScript

---

## Folder Structure

```text
ApplicantPortal/
├── Controllers/
│   ├── HomeController.cs
│   └── ApplicantController.cs
├── Models/
│   └── Applicant.cs
├── ViewModels/
│   └── ApplicantApplicationViewModel.cs
├── Views/
│   ├── Home/Index.cshtml
│   ├── Applicant/Apply.cshtml
│   ├── Applicant/Success.cshtml
│   └── Shared/ (_Layout, _ValidationScriptsPartial, Error)
├── Services/
│   ├── ApplicantService.cs
│   ├── EmailService.cs
│   ├── FileStorageService.cs
│   └── SmtpSettings.cs
├── Data/
│   └── ApplicationDbContext.cs
├── wwwroot/js/site.js
├── PrivateUploads/Citizenship/
├── appsettings.json
├── Program.cs
├── ApplicantPortal.csproj
└── README.md
```

---

## Prerequisites

1. [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
2. SQL Server LocalDB (included with Visual Studio) **or** any SQL Server instance
3. (Optional) EF Core tools for migrations:

```powershell
dotnet tool install --global dotnet-ef
```

If the tool is already installed but outdated:

```powershell
dotnet tool update --global dotnet-ef
```

---

## SQL Server Configuration

Open `appsettings.json` and confirm the connection string:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=ApplicantPortalDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
  }
}
```

To use a full SQL Server instance instead of LocalDB, replace it with something like:

```text
Server=YOUR_SERVER_NAME;Database=ApplicantPortalDb;User Id=YOUR_USER;Password=YOUR_PASSWORD;TrustServerCertificate=True;MultipleActiveResultSets=true
```

---

## Required NuGet Packages

These are already referenced in `ApplicantPortal.csproj`:

| Package | Version |
|---|---|
| Microsoft.EntityFrameworkCore.SqlServer | 8.0.11 |
| Microsoft.EntityFrameworkCore.Tools | 8.0.11 |
| Microsoft.EntityFrameworkCore.Design | 8.0.11 |

Restore packages with:

```powershell
dotnet restore
```

---

## Database Migration Commands

From the `ApplicantPortal` project folder:

```powershell
dotnet ef migrations add InitialCreate
dotnet ef database update
```

This creates the `ApplicantPortalDb` database and the `Applicants` table.

---

## How to Run the Application

```powershell
cd ApplicantPortal
dotnet restore
dotnet build
dotnet ef migrations add InitialCreate
dotnet ef database update
dotnet run
```

Then open the URL shown in the terminal (usually `https://localhost:7xxx` or `http://localhost:5xxx`).

---

## Main Application Features

- Home page with portal overview and application steps
- Header links: Home, Apply, Check Status, Admin Login
- Application form for personal and citizenship information
- Auto-generated 12-digit Application ID (`YYYYMMDD` + 4 digits), shown on success and emailed
- Application statuses: Pending, Accepted, Rejected
- Check Status page for applicants
- Prefill/resubmit using previous Application ID
- Admin panel (Dashboard, Applications, Settings) with toggleable sidebar
- Admin can view, accept, or reject applications (rejection requires a reason)
- Admin settings for profile and password changes
- Cookie authentication — admin panel is protected; logged-in admins stay in the panel until logout
- Citizenship front and back document upload (JPG, JPEG, PNG, PDF — max 5 MB each)
- Secure file storage under `PrivateUploads/Citizenship` (outside `wwwroot`)
- Confirmation email sent to the applicant email using SMTP (Gmail)

### Default Admin Login

After first run (migration + seed):

- **Username:** `admin`
- **Password:** `Admin@123`

Change this password from **Admin → Settings** after login.

---

## SMTP Email Configuration

Confirmation emails are configured in `appsettings.json` under the `Smtp` section:

```json
"Smtp": {
  "Host": "smtp.gmail.com",
  "Port": 587,
  "AppName": "ApplicationPortal",
  "FromEmail": "your-gmail@gmail.com",
  "Password": "your-gmail-app-password"
}
```

Use a Gmail **App Password** (not your normal Gmail login password).  
After a successful submission, `EmailService` sends a confirmation email to the email address entered in the form.

---

## Notes for Beginners

- Controllers handle HTTP requests.
- `ApplicantService` contains the main business logic.
- `FileStorageService` validates and stores documents.
- `EmailService` sends the confirmation email through SMTP.
- `ApplicationDbContext` maps the `Applicant` entity to SQL Server.
- Styles are written inside each `.cshtml` file using `<style>` tags (no Bootstrap / Tailwind).
