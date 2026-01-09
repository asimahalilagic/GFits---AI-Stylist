using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace GFits.StylistAgent.Infrastructure;

/// <summary>
/// Minimal helper for storing model files or other static assets on disk.
/// </summary>
public sealed class FileStorageHelper
{
    private readonly string _rootDirectory;

    public FileStorageHelper(string rootDirectory)
    {
        if (string.IsNullOrWhiteSpace(rootDirectory))
        {
            throw new ArgumentException("Root directory is required.", nameof(rootDirectory));
        }

        _rootDirectory = rootDirectory;
    }

    public async Task SaveFileAsync(string relativePath, string content, CancellationToken cancellationToken = default)
    {
        if (relativePath is null) throw new ArgumentNullException(nameof(relativePath));
        if (content is null) throw new ArgumentNullException(nameof(content));

        var fullPath = GetFullPath(relativePath);
        var directory = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        await using var stream = new FileStream(fullPath, FileMode.Create, FileAccess.Write, FileShare.None);
        var buffer = Encoding.UTF8.GetBytes(content);
        await stream.WriteAsync(buffer.AsMemory(0, buffer.Length), cancellationToken).ConfigureAwait(false);
    }

    public async Task<string?> LoadFileAsync(string relativePath, CancellationToken cancellationToken = default)
    {
        if (relativePath is null) throw new ArgumentNullException(nameof(relativePath));

        var fullPath = GetFullPath(relativePath);
        if (!File.Exists(fullPath))
        {
            return null;
        }

        await using var stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return await reader.ReadToEndAsync(cancellationToken).ConfigureAwait(false);
    }

    private string GetFullPath(string relativePath) =>
        Path.Combine(_rootDirectory, relativePath);
}


