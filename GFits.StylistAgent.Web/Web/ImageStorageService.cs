using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;

namespace GFits.StylistAgent.Web;

public sealed class ImageStorageService
{
    private readonly string _imagesDirectory;
    private readonly IWebHostEnvironment _environment;

    public ImageStorageService(IWebHostEnvironment environment)
    {
        _environment = environment ?? throw new ArgumentNullException(nameof(environment));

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

        if (!Directory.Exists(_imagesDirectory))
        {
            Directory.CreateDirectory(_imagesDirectory);
        }
    }

    public async Task<string> SaveImageAsync(Stream imageStream, string fileName, CancellationToken cancellationToken = default)
    {
        try
        {
            Console.WriteLine($"[IMAGE STORAGE] SaveImageAsync called. FileName: {fileName}");

            if (imageStream == null) throw new ArgumentNullException(nameof(imageStream));
            if (string.IsNullOrWhiteSpace(fileName)) throw new ArgumentException("FileName is required.", nameof(fileName));

            Console.WriteLine($"[IMAGE STORAGE] Images directory: {_imagesDirectory}");
            Console.WriteLine($"[IMAGE STORAGE] Directory exists: {Directory.Exists(_imagesDirectory)}");

            var fileExtension = Path.GetExtension(fileName);
            if (string.IsNullOrWhiteSpace(fileExtension))
            {
                fileExtension = ".jpg";
            }

            var uniqueFileName = $"{Guid.NewGuid()}{fileExtension}";
            Console.WriteLine($"[IMAGE STORAGE] Unique filename: {uniqueFileName}");

            var fullPath = Path.Combine(_imagesDirectory, uniqueFileName);
            Console.WriteLine($"[IMAGE STORAGE] Full path: {fullPath}");

            var directory = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Console.WriteLine($"[IMAGE STORAGE] Creating directory: {directory}");
                Directory.CreateDirectory(directory);
            }

            if (imageStream.CanSeek && imageStream.Position > 0)
            {
                Console.WriteLine($"[IMAGE STORAGE] Resetting stream position from {imageStream.Position} to 0");
                imageStream.Position = 0;
            }

            Console.WriteLine($"[IMAGE STORAGE] Creating file stream...");

            await using var fileStream = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None);
            Console.WriteLine($"[IMAGE STORAGE] Copying stream to file...");
            await imageStream.CopyToAsync(fileStream, cancellationToken).ConfigureAwait(false);
            await fileStream.FlushAsync(cancellationToken).ConfigureAwait(false);
            Console.WriteLine($"[IMAGE STORAGE] File saved successfully. Size: {fileStream.Length} bytes");

            var relativePath = Path.Combine("images", "uploads", uniqueFileName);
            var url = $"/{relativePath.Replace('\\', '/')}";
            Console.WriteLine($"[IMAGE STORAGE] Returning URL: {url}");
            return url;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[IMAGE STORAGE] ERROR in SaveImageAsync: {ex.Message}");
            Console.WriteLine($"[IMAGE STORAGE] Error type: {ex.GetType().Name}");
            Console.WriteLine($"[IMAGE STORAGE] Stack trace: {ex.StackTrace}");
            if (ex.InnerException != null)
            {
                Console.WriteLine($"[IMAGE STORAGE] Inner exception: {ex.InnerException.Message}");
            }
            throw;
        }
    }

    public Task DeleteImageAsync(string imageUrl, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(imageUrl)) return Task.CompletedTask;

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

            }
        }

        return Task.CompletedTask;
    }
}
