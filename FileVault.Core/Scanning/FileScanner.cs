using FileVault.Data.Models;
using Microsoft.Extensions.Logging;

namespace FileVault.Core.Scanning;

/// <summary>
/// Service for scanning file systems recursively.
/// Discovers files matching configured criteria and reports progress.
/// </summary>
public class FileScanner : IFileScanner
{
    private readonly ILogger<FileScanner>? _logger;
    private volatile bool _isCancelled = false;

    /// <summary>
    /// Initializes a new instance of the FileScanner class.
    /// </summary>
    public FileScanner(ILogger<FileScanner>? logger = null)
    {
        _logger = logger;
    }

    /// <summary>
    /// Scans a directory recursively and discovers all files matching the configured options.
    /// </summary>
    public async Task<List<FileEntry>> ScanAsync(
        string rootPath,
        FileScannerOptions? options = null,
        IProgress<ScanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        // Validate input
        if (string.IsNullOrWhiteSpace(rootPath))
            throw new ArgumentNullException(nameof(rootPath));

        if (!Directory.Exists(rootPath))
            throw new DirectoryNotFoundException($"Directory not found: {rootPath}");

        options ??= new FileScannerOptions();
        _isCancelled = false;

        var results = new List<FileEntry>();
        var scanProgress = new ScanProgress
        {
            CurrentPath = rootPath,
            Elapsed = TimeSpan.Zero
        };

        var startTime = DateTime.UtcNow;
        int depth = 0;

        try
        {
            _logger?.LogInformation($"Starting scan: {rootPath}");

            // Recursively scan directories
            await ScanDirectoryAsync(rootPath, results, options, progress, scanProgress, startTime, depth, cancellationToken);

            scanProgress.IsComplete = true;
            scanProgress.Elapsed = DateTime.UtcNow - startTime;
            progress?.Report(scanProgress);

            _logger?.LogInformation($"Scan completed: {results.Count} files found in {scanProgress.Elapsed.TotalSeconds:F2}s");

            return results;
        }
        catch (OperationCanceledException)
        {
            _logger?.LogWarning("Scan cancelled by user");
            scanProgress.ErrorMessage = "Scan was cancelled";
            progress?.Report(scanProgress);
            throw;
        }
        catch (UnauthorizedAccessException ex)
        {
            _logger?.LogWarning($"Access denied during scan: {ex.Message}");
            scanProgress.ErrorMessage = $"Access denied: {ex.Message}";
            progress?.Report(scanProgress);
            throw;
        }
        catch (Exception ex)
        {
            _logger?.LogError($"Error during scan: {ex.Message}", ex);
            scanProgress.ErrorMessage = $"Scan failed: {ex.Message}";
            progress?.Report(scanProgress);
            throw;
        }
    }

    /// <summary>
    /// Estimates the directory count for progress calculation.
    /// </summary>
    public async Task<int> EstimateDirectoryCountAsync(
        string rootPath,
        int maxDepth = 0,
        CancellationToken cancellationToken = default)
    {
        if (!Directory.Exists(rootPath))
            return 0;

        try
        {
            return await CountDirectoriesAsync(rootPath, maxDepth, 0, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger?.LogWarning($"Error estimating directory count: {ex.Message}");
            return 0;
        }
    }

    /// <summary>
    /// Recursively counts directories and returns the total count.
    /// </summary>
    private async Task<int> CountDirectoriesAsync(
        string path,
        int maxDepth,
        int currentDepth,
        CancellationToken cancellationToken)
    {
        await Task.Yield(); // Allow cancellation check

        if (maxDepth > 0 && currentDepth >= maxDepth)
            return 0;

        int count = 0;

        try
        {
            var directories = Directory.GetDirectories(path);
            count += directories.Length;

            foreach (var dir in directories)
            {
                if (cancellationToken.IsCancellationRequested)
                    break;

                var subCount = await CountDirectoriesAsync(dir, maxDepth, currentDepth + 1, cancellationToken);
                count += subCount;
            }
        }
        catch (UnauthorizedAccessException)
        {
            // Skip directories we can't access
        }

        return count;
    }

    /// <summary>
    /// Recursively scans a directory and its subdirectories.
    /// </summary>
    private async Task ScanDirectoryAsync(
        string directoryPath,
        List<FileEntry> results,
        FileScannerOptions options,
        IProgress<ScanProgress>? progress,
        ScanProgress scanProgress,
        DateTime startTime,
        int depth,
        CancellationToken cancellationToken)
    {
        // Check cancellation
        if (cancellationToken.IsCancellationRequested || _isCancelled)
            throw new OperationCanceledException();

        // Check depth limit
        if (options.MaxDepth > 0 && depth >= options.MaxDepth)
            return;

        try
        {
            // Get files in current directory
            var files = Directory.GetFiles(directoryPath);

            foreach (var filePath in files)
            {
                if (cancellationToken.IsCancellationRequested || _isCancelled)
                    throw new OperationCanceledException();

                try
                {
                    var fileInfo = new FileInfo(filePath);

                    // Apply filters
                    if (!ShouldIncludeFile(fileInfo, options))
                        continue;

                    // Create file entry
                    var entry = new FileEntry
                    {
                        FileName = fileInfo.Name,
                        FullPath = fileInfo.FullName,
                        DirectoryPath = fileInfo.DirectoryName ?? string.Empty,
                        FileType = fileInfo.Extension,
                        SizeBytes = fileInfo.Length,
                        LastModified = fileInfo.LastWriteTimeUtc,
                        DiscoveredAt = DateTime.UtcNow,
                        IsOnDisk = true,
                        IsCloudFile = options.DetectCloudFiles && IsCloudFile(fileInfo)
                    };

                    results.Add(entry);
                    scanProgress.FilesScanned++;
                    scanProgress.TotalBytes += fileInfo.Length;
                    scanProgress.CurrentPath = directoryPath;

                    // Report progress every 50 files
                    if (scanProgress.FilesScanned % 50 == 0)
                    {
                        scanProgress.Elapsed = DateTime.UtcNow - startTime;
                        progress?.Report(scanProgress);
                    }
                }
                catch (UnauthorizedAccessException ex)
                {
                    _logger?.LogWarning($"Access denied to file {filePath}: {ex.Message}");
                }
                catch (IOException ex)
                {
                    _logger?.LogWarning($"Error reading file {filePath}: {ex.Message}");
                }
            }

            // Recursively scan subdirectories
            if (options.IsRecursive)
            {
                var directories = Directory.GetDirectories(directoryPath);

                foreach (var subDir in directories)
                {
                    if (cancellationToken.IsCancellationRequested || _isCancelled)
                        throw new OperationCanceledException();

                    // Check if should exclude this folder
                    var dirName = Path.GetFileName(subDir);
                    if (options.ExcludeFolders.Contains(dirName))
                    {
                        _logger?.LogDebug($"Skipping excluded folder: {subDir}");
                        continue;
                    }

                    // Check for symbolic link if configured
                    if (!options.FollowSymbolicLinks && IsSymbolicLink(subDir))
                    {
                        _logger?.LogDebug($"Skipping symbolic link: {subDir}");
                        continue;
                    }

                    scanProgress.FoldersScanned++;

                    await ScanDirectoryAsync(subDir, results, options, progress, scanProgress, startTime, depth + 1, cancellationToken);
                }
            }
        }
        catch (UnauthorizedAccessException ex)
        {
            _logger?.LogWarning($"Access denied to directory {directoryPath}: {ex.Message}");
        }
    }

    /// <summary>
    /// Determines if a file should be included based on configured filters.
    /// </summary>
    private bool ShouldIncludeFile(FileInfo fileInfo, FileScannerOptions options)
    {
        // Check hidden file filter
        if (options.SkipHiddenFiles && (fileInfo.Attributes & FileAttributes.Hidden) != 0)
            return false;

        // Check read-only filter
        if (options.SkipReadOnlyFiles && (fileInfo.Attributes & FileAttributes.ReadOnly) != 0)
            return false;

        // Check size filters
        if (options.MinFileSizeBytes > 0 && fileInfo.Length < options.MinFileSizeBytes)
            return false;

        if (options.MaxFileSizeBytes > 0 && fileInfo.Length > options.MaxFileSizeBytes)
            return false;

        // Check exclusion list first (takes precedence)
        if (options.ExcludeExtensions.Count > 0)
        {
            var extension = fileInfo.Extension.ToLowerInvariant();
            if (options.ExcludeExtensions.Contains(extension))
                return false;
        }

        // Check inclusion list
        if (options.IncludeExtensions.Count > 0)
        {
            var extension = fileInfo.Extension.ToLowerInvariant();
            if (!options.IncludeExtensions.Contains(extension))
                return false;
        }

        return true;
    }

    /// <summary>
    /// Detects if a file is cloud-based (OneDrive, Google Drive, Dropbox, etc).
    /// </summary>
    private bool IsCloudFile(FileInfo fileInfo)
    {
        // Check for OneDrive attributes
        if ((fileInfo.Attributes & (FileAttributes)0x00001000) != 0) // FILE_ATTRIBUTE_RECALL_ON_OPEN
            return true;

        // Check for known cloud storage paths
        var path = fileInfo.FullName.ToLowerInvariant();
        var cloudProviders = new[] { "onedrive", "dropbox", "gdrive", "icloud", "sharepoint", "nextcloud" };

        return cloudProviders.Any(provider => path.Contains($"\\{provider}\\") || path.Contains($"/{provider}/"));
    }

    /// <summary>
    /// Checks if a path is a symbolic link.
    /// </summary>
    private bool IsSymbolicLink(string path)
    {
        try
        {
            var info = new DirectoryInfo(path);
            return info.LinkTarget != null;
        }
        catch
        {
            return false;
        }
    }
}
