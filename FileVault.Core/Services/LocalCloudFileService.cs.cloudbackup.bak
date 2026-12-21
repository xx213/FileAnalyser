using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using FileVault.Data.Models;

namespace FileVault.Core.Services;

public class LocalCloudFileService : ICloudFileService
{
    private readonly string _tempRoot;

    public LocalCloudFileService(string? tempRoot = null)
    {
        _tempRoot = tempRoot ?? Path.Combine(Path.GetTempPath(), "FileVaultCloudDownloads");
        _ = Directory.CreateDirectory(_tempRoot);
    }

    public async Task<CloudDownloadResult> DownloadToTempAsync(FileEntry file, string tempDirectory, CancellationToken cancellationToken = default)
    {
        // If file already exists on disk, return its path and indicate not downloaded now.
        if (!string.IsNullOrWhiteSpace(file.FullPath) && File.Exists(file.FullPath))
        {
            return new CloudDownloadResult(file.FullPath, false);
        }

        // Ensure temp directory exists
        string downloadDir = string.IsNullOrWhiteSpace(tempDirectory) ? _tempRoot : tempDirectory;
        _ = Directory.CreateDirectory(downloadDir);

        // Create a temp file to simulate download. In a real implementation this would stream from cloud provider.
        string fileName = string.IsNullOrWhiteSpace(file.FileName) ? Guid.NewGuid().ToString() : Path.GetFileName(file.FileName);
        string localPath = Path.Combine(downloadDir, $"dl_{Guid.NewGuid():N}_{fileName}");

        // Write a small stub content. If SizeBytes is provided and reasonably small, write that many bytes; otherwise write a short placeholder.
        try
        {
            using FileStream fs = File.Open(localPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            byte[] data;
            if (file.SizeBytes > 0 && file.SizeBytes <= 10 * 1024 * 1024) // up to 10MB write pattern
            {
                data = new byte[Math.Min((long)4096, file.SizeBytes)];
                new Random().NextBytes(data);
            }
            else
            {
                data = System.Text.Encoding.UTF8.GetBytes($"Downloaded:{file.FileName}");
            }

            await fs.WriteAsync(data, 0, data.Length, cancellationToken);
            await fs.FlushAsync(cancellationToken);
        }
        catch
        {
            if (File.Exists(localPath))
            {
                try { File.Delete(localPath); } catch { }
            }
            throw;
        }

        return new CloudDownloadResult(localPath, true);
    }

    public Task<bool> TryDeleteLocalCopyAsync(string localPath, CancellationToken cancellationToken = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(localPath)) return Task.FromResult(false);
            if (!File.Exists(localPath)) return Task.FromResult(true);

            // Only delete files in our temp root for safety
            if (!Path.GetFullPath(localPath).StartsWith(Path.GetFullPath(_tempRoot), StringComparison.OrdinalIgnoreCase))
            {
                return Task.FromResult(false);
            }

            File.Delete(localPath);
            return Task.FromResult(true);
        }
        catch
        {
            return Task.FromResult(false);
        }
    }
}
