using System.Threading;
using System.Threading.Tasks;
using FileVault.Data.Models;

namespace FileVault.Core.Services;

/// <summary>
/// Abstraction for downloading cloud-backed files to a local temporary copy.
/// Implementations should download the file content into a local path and return
/// whether the file was actually downloaded by this call.
/// </summary>
public interface ICloudFileService
{
    /// <summary>
    /// Download the provided cloud-backed file to a temporary local path.
    /// Returns a result containing the local path (if available) and a flag indicating
    /// whether the file was downloaded by this call (DownloadedNow = true) or already
    /// existed locally (DownloadedNow = false).
    /// </summary>
    Task<CloudDownloadResult> DownloadToTempAsync(FileEntry file, string tempDirectory, CancellationToken cancellationToken = default);

    /// <summary>
    /// Attempts to delete a local temporary copy. Returns true when deletion succeeded.
    /// </summary>
    Task<bool> TryDeleteLocalCopyAsync(string localPath, CancellationToken cancellationToken = default);
}

/// <summary>
/// Result returned from cloud download operations.
/// </summary>
public sealed record CloudDownloadResult(string? LocalPath, bool DownloadedNow);
