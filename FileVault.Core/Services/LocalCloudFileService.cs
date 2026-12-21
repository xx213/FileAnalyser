using FileVault.Data.Models;
namespace FileVault.Core.Services;

/// <summary>
/// Safety fallback. A provider-specific authenticated ICloudFileService must be
/// registered to retrieve genuine cloud-only content. Never fabricates bytes.
/// </summary>
public class LocalCloudFileService : ICloudFileService
{
    public LocalCloudFileService(string? tempRoot = null) { }
    public Task<CloudDownloadResult> DownloadToTempAsync(FileEntry file, string tempDirectory,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        // An online-only placeholder can exist on disk. Do not open it here:
        // opening it can hydrate into the provider cache on C:.
        if (!file.IsCloudFile && file.IsOnDisk && File.Exists(file.FullPath))
            return Task.FromResult(new CloudDownloadResult(file.FullPath, false));
        throw new NotSupportedException(
            $"No authenticated download adapter registered for cloud file: {file.FullPath}. " +
            "Configure a provider-specific OneDrive/SharePoint, Google Drive, Dropbox, iCloud or Nextcloud adapter.");
    }
    public Task<bool> TryDeleteLocalCopyAsync(string localPath,
        CancellationToken cancellationToken = default)
    {
        // Never delete paths we cannot prove this operation created.
        return Task.FromResult(false);
    }
}