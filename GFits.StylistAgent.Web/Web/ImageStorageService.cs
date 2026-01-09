using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;

namespace GFits.StylistAgent.Web;

/// <summary>
/// Service for handling image uploads and storage.
/// </summary>
public sealed class ImageStorageService
{
    private readonly string _imagesDirectory;
    private readonly IWebHostEnvironment _environment;

    public ImageStorageService(IWebHostEnvironment environment)
    {
        _environment = environment ?? throw new ArgumentNullException(nameof(environment));
        
        // Determine web root path - prefer WebRootPath, fallback to ContentRootPath/wwwroot
        var webRoot = _environment.WebRootPath;
        if (string.IsNullOrWhiteSpace(webRoot))
        {
            webRoot = Path.Combine(_environment.ContentRootPath, "wwwroot");
            if (!Directory.Exists(webRoot))
            {
                Directory.CreateDirectory(webRoot);
            }
        }
        
        _imagesDirectory = Path.Combine(webRoot, "images", "uploads");
        
        // Ensure directory exists
        if (!Directory.Exists(_imagesDirectory))
        {
            Directory.CreateDirectory(_imagesDirectory);
        }
    }

    /// <summary>
    /// Saves an uploaded image file and returns the relative URL path.
    /// </summary>
    public async Task<string> SaveImageAsync(Stream imageStream, string fileName, CancellationToken cancellationToken = default)
    {
        if (imageStream == null) throw new ArgumentNullException(nameof(imageStream));
        if (string.IsNullOrWhiteSpace(fileName)) throw new ArgumentException("FileName is required.", nameof(fileName));

        // Generate a unique filename to avoid conflicts
        var fileExtension = Path.GetExtension(fileName);
        if (string.IsNullOrWhiteSpace(fileExtension))
        {
            fileExtension = ".jpg"; // Default extension
        }
        
        var uniqueFileName = $"{Guid.NewGuid()}{fileExtension}";
        
        // Use the pre-calculated images directory
        var fullPath = Path.Combine(_imagesDirectory, uniqueFileName);

        // Ensure directory exists (should already exist from constructor, but double-check)
        var directory = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
        }

        // Reset stream position in case it was already read (e.g., for preview)
        if (imageStream.CanSeek && imageStream.Position > 0)
        {
            imageStream.Position = 0;
        }

        // Save the file
        await using var fileStream = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None);
        await imageStream.CopyToAsync(fileStream, cancellationToken).ConfigureAwait(false);
        await fileStream.FlushAsync(cancellationToken).ConfigureAwait(false);

        // Return relative URL path (e.g., "/images/uploads/guid.jpg")
        var relativePath = Path.Combine("images", "uploads", uniqueFileName);
        return $"/{relativePath.Replace('\\', '/')}";
    }

    /// <summary>
    /// Deletes an image file by its relative URL path.
    /// </summary>
    public Task DeleteImageAsync(string imageUrl, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(imageUrl)) return Task.CompletedTask;

        // Remove leading slash and convert to file path
        var relativePath = imageUrl.TrimStart('/');
        var fullPath = Path.Combine(_environment.WebRootPath ?? _environment.ContentRootPath, relativePath);

        if (File.Exists(fullPath))
        {
            try
            {
                File.Delete(fullPath);
            }
            catch
            {
                // Ignore deletion errors (file might be in use)
            }
        }

        return Task.CompletedTask;
    }
}

