namespace ApplicantPortal.Services;

/// <summary>
/// Handles secure storage of citizenship documents outside wwwroot.
/// Files are saved under PrivateUploads/Citizenship with GUID-based names.
/// </summary>
public class FileStorageService
{
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<FileStorageService> _logger;

    // 5 MB maximum file size
    private const long MaxFileSizeBytes = 5 * 1024 * 1024;

    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".pdf"
    };

    public FileStorageService(IWebHostEnvironment environment, ILogger<FileStorageService> logger)
    {
        _environment = environment;
        _logger = logger;
    }

    /// <summary>
    /// Validates and saves an uploaded file. Returns the relative storage path.
    /// Throws InvalidOperationException when validation fails.
    /// </summary>
    public async Task<string> SaveCitizenshipDocumentAsync(IFormFile file, string documentLabel)
    {
        if (file == null || file.Length == 0)
        {
            throw new InvalidOperationException($"{documentLabel} is required.");
        }

        if (file.Length > MaxFileSizeBytes)
        {
            throw new InvalidOperationException($"{documentLabel} must be 5 MB or smaller.");
        }

        // Get and validate extension from the original file name
        var extension = Path.GetExtension(file.FileName);
        if (string.IsNullOrWhiteSpace(extension) || !AllowedExtensions.Contains(extension))
        {
            throw new InvalidOperationException(
                $"{documentLabel} must be a JPG, JPEG, PNG, or PDF file.");
        }

        // Validate file signature (magic bytes) where practical
        await using var readStream = file.OpenReadStream();
        if (!await HasValidFileSignatureAsync(readStream, extension))
        {
            throw new InvalidOperationException(
                $"{documentLabel} content does not match the expected file type.");
        }

        // Reset stream position before copying
        readStream.Position = 0;

        // Build a safe storage folder outside wwwroot
        var uploadFolder = Path.Combine(_environment.ContentRootPath, "PrivateUploads", "Citizenship");
        Directory.CreateDirectory(uploadFolder);

        // Use a GUID filename — never trust the original name for storage
        var uniqueFileName = $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}";
        var fullPath = Path.Combine(uploadFolder, uniqueFileName);

        // Extra safety: ensure the resolved path stays inside the upload folder
        var resolvedPath = Path.GetFullPath(fullPath);
        var resolvedFolder = Path.GetFullPath(uploadFolder);
        if (!resolvedPath.StartsWith(resolvedFolder, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Invalid file path detected.");
        }

        await using (var fileStream = new FileStream(resolvedPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
        {
            await readStream.CopyToAsync(fileStream);
        }

        _logger.LogInformation("Citizenship document saved successfully.");

        // Store a relative path in the database (not a full absolute path)
        return Path.Combine("PrivateUploads", "Citizenship", uniqueFileName);
    }

    /// <summary>
    /// Resolves a stored relative path to a full path under PrivateUploads/Citizenship.
    /// Returns null when the path is invalid or the file does not exist.
    /// </summary>
    public string? ResolveSecureFilePath(string? relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
        {
            return null;
        }

        var normalized = relativePath.Replace('\\', '/').TrimStart('/');
        if (!normalized.StartsWith("PrivateUploads/Citizenship/", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var fileName = Path.GetFileName(normalized);
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return null;
        }

        var uploadFolder = Path.Combine(_environment.ContentRootPath, "PrivateUploads", "Citizenship");
        var fullPath = Path.GetFullPath(Path.Combine(uploadFolder, fileName));
        var resolvedFolder = Path.GetFullPath(uploadFolder);

        if (!fullPath.StartsWith(resolvedFolder, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return File.Exists(fullPath) ? fullPath : null;
    }

    public string GetContentType(string filePath)
    {
        return Path.GetExtension(filePath).ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => "image/jpeg",
            ".png" => "image/png",
            ".pdf" => "application/pdf",
            _ => "application/octet-stream"
        };
    }

    /// <summary>
    /// Deletes a previously saved file. Safe to call even if the file is missing.
    /// </summary>
    public void DeleteFile(string? relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
        {
            return;
        }

        try
        {
            // Prevent path traversal — only allow files under PrivateUploads/Citizenship
            var normalized = relativePath.Replace('\\', '/').TrimStart('/');
            if (!normalized.StartsWith("PrivateUploads/Citizenship/", StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogWarning("Refused to delete a file outside the citizenship upload folder.");
                return;
            }

            var fileName = Path.GetFileName(normalized);
            if (string.IsNullOrWhiteSpace(fileName))
            {
                return;
            }

            var uploadFolder = Path.Combine(_environment.ContentRootPath, "PrivateUploads", "Citizenship");
            var fullPath = Path.GetFullPath(Path.Combine(uploadFolder, fileName));
            var resolvedFolder = Path.GetFullPath(uploadFolder);

            if (!fullPath.StartsWith(resolvedFolder, StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogWarning("Path traversal attempt blocked during file delete.");
                return;
            }

            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
                _logger.LogInformation("Uploaded document cleaned up after a failed save.");
            }
        }
        catch (Exception ex)
        {
            // Never log file contents or applicant details — only the exception type/message
            _logger.LogError(ex, "Failed to delete an uploaded document during cleanup.");
        }
    }

    /// <summary>
    /// Checks common file signatures for JPG, PNG, and PDF.
    /// </summary>
    private static async Task<bool> HasValidFileSignatureAsync(Stream stream, string extension)
    {
        // Read enough bytes for the signatures we check
        var header = new byte[8];
        var bytesRead = await stream.ReadAsync(header.AsMemory(0, header.Length));
        if (bytesRead < 4)
        {
            return false;
        }

        extension = extension.ToLowerInvariant();

        // JPEG: FF D8 FF
        if (extension is ".jpg" or ".jpeg")
        {
            return header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF;
        }

        // PNG: 89 50 4E 47 0D 0A 1A 0A
        if (extension == ".png")
        {
            return bytesRead >= 8
                   && header[0] == 0x89
                   && header[1] == 0x50
                   && header[2] == 0x4E
                   && header[3] == 0x47
                   && header[4] == 0x0D
                   && header[5] == 0x0A
                   && header[6] == 0x1A
                   && header[7] == 0x0A;
        }

        // PDF: starts with "%PDF"
        if (extension == ".pdf")
        {
            return header[0] == 0x25
                   && header[1] == 0x50
                   && header[2] == 0x44
                   && header[3] == 0x46;
        }

        return false;
    }
}
