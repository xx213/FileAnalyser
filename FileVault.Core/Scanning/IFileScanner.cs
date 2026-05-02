using FileVault.Data.Models;

namespace FileVault.Core.Scanning;

/// <summary>
/// Interface for file scanning service.
/// Provides methods to recursively scan directories and discover files.
/// </summary>
public interface IFileScanner
{
    /// <summary>
    /// Scans a directory recursively and discovers all files matching the configured options.
    /// Reports progress via IProgress callback.
    /// </summary>
    /// <param name="rootPath">The root directory path to scan.</param>
    /// <param name="options">Configuration options for the scan.</param>
    /// <param name="progress">Progress callback for real-time updates (optional).</param>
    /// <param name="cancellationToken">Token to cancel the scanning operation.</param>
    /// <returns>A list of FileEntry objects representing discovered files.</returns>
    /// <exception cref="ArgumentNullException">Thrown when rootPath is null or empty.</exception>
    /// <exception cref="System.IO.DirectoryNotFoundException">Thrown when the directory does not exist.</exception>
    /// <exception cref="UnauthorizedAccessException">Thrown when access to a directory is denied.</exception>
    Task<List<FileEntry>> ScanAsync(
        string rootPath,
        FileScannerOptions? options = null,
        IProgress<ScanProgress>? progress = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the estimated number of directories under a path (for progress estimation).
    /// This is useful for showing realistic progress percentages.
    /// </summary>
    /// <param name="rootPath">The root directory path.</param>
    /// <param name="maxDepth">Maximum recursion depth. 0 = unlimited.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns>The estimated directory count.</returns>
    Task<int> EstimateDirectoryCountAsync(
        string rootPath,
        int maxDepth = 0,
        CancellationToken cancellationToken = default);
}
