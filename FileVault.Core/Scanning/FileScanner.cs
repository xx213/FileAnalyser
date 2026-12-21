using FileVault.Data.Models;
using Microsoft.Extensions.Logging;
using System.Collections.Concurrent;

namespace FileVault.Core.Scanning;

/// <summary>
/// Helper class to manage parallel scan state (files/folders processed, progress reporting).
/// Avoids ref parameter issues in async methods by encapsulating mutable state.
/// </summary>
internal class ParallelScanState
{
    private int _filesProcessedSinceLastReport = 0;
    private DateTime _lastProgressReport = DateTime.UtcNow;
    private readonly object _syncLock = new();

    public void ReportProgress(
        ParallelFileScannerOptions options,
        ScanProgress scanProgress,
        IProgress<ScanProgress>? progress,
        DateTime startTime,
        string currentPath,
        long fileSize = 0)
    {
        lock (_syncLock)
        {
            scanProgress.FilesScanned++;
            scanProgress.TotalBytes += fileSize;
            scanProgress.CurrentPath = currentPath;
            _filesProcessedSinceLastReport++;

            TimeSpan timeSinceLastReport = DateTime.UtcNow - _lastProgressReport;
            if (_filesProcessedSinceLastReport >= options.ProgressReportBatchSize ||
                timeSinceLastReport.TotalMilliseconds >= options.ProgressReportMinimumIntervalMs)
            {
                scanProgress.Elapsed = DateTime.UtcNow - startTime;
                progress?.Report(scanProgress);
                _filesProcessedSinceLastReport = 0;
                _lastProgressReport = DateTime.UtcNow;
            }
        }
    }

    public void IncrementFoldersScanned()
    {
        lock (_syncLock)
        {
            // FoldersScanned tracking (if needed in future)
        }
    }
}

/// <summary>
/// Service for scanning file systems recursively.
/// Discovers files matching configured criteria and reports progress.
/// </summary>
public class FileScanner : IFileScanner
{
    private readonly ILogger<FileScanner>? _logger;
    private volatile bool _isCancelled = false;
    // FILEVAULT_SCAN_AUDIT_V4: metadata-only scan diagnostics.
    private long _auditFoldersEncountered;
    private long _auditFoldersEntered;
    private long _auditFoldersSkippedLinks;
    private long _auditFoldersExcluded;
    private long _auditFoldersAccessDenied;
    private long _auditFoldersIoErrors;
    private long _auditFilesFiltered;
    private long _auditHiddenFiltered;
    private long _auditReadOnlyFiltered;
    private long _auditFilesAccessDenied;
    private long _auditFilesIoErrors;
    private long _auditCloudOnly;
    private long _auditCloudLocal;
    private readonly List<string> _auditWarnings = new();
    private const int AuditWarningLimit = 100;

    public string LastScanAuditReport { get; private set; } = "No scan audit available.";
    private void AuditWarning(string kind, string path)
    {
        if (_auditWarnings.Count < AuditWarningLimit)
            _auditWarnings.Add($"{kind}: {path}");
    }
    private void ResetScanAudit()
    {
        _auditFoldersEncountered = 1; // selected root
        _auditFoldersEntered = 0;
        _auditFoldersSkippedLinks = 0;
        _auditFoldersExcluded = 0;
        _auditFoldersAccessDenied = 0;
        _auditFoldersIoErrors = 0;
        _auditFilesFiltered = 0;
        _auditHiddenFiltered = 0;
        _auditReadOnlyFiltered = 0;
        _auditFilesAccessDenied = 0;
        _auditFilesIoErrors = 0;
        _auditCloudOnly = 0;
        _auditCloudLocal = 0;
        _auditWarnings.Clear();
        LastScanAuditReport = "Scanning...";
    }
    private void FinishScanAudit(int filesFound)
    {
        LastScanAuditReport =
            $"Files identified: {filesFound:N0}\n" +
            $"Folders encountered (including root): {_auditFoldersEncountered:N0}\n" +
            $"Folders entered: {_auditFoldersEntered:N0}\n" +
            $"Folders skipped (links): {_auditFoldersSkippedLinks:N0}\n" +
            $"Folders excluded by name: {_auditFoldersExcluded:N0}\n" +
            $"Folders inaccessible: {_auditFoldersAccessDenied:N0}\n" +
            $"Folder I/O errors: {_auditFoldersIoErrors:N0}\n" +
            $"Files filtered: {_auditFilesFiltered:N0} (hidden: {_auditHiddenFiltered:N0}, read-only: {_auditReadOnlyFiltered:N0})\n" +
            $"File access errors: {_auditFilesAccessDenied:N0}; file I/O errors: {_auditFilesIoErrors:N0}\n" +
            $"Cloud-only files: {_auditCloudOnly:N0}; cloud locally available: {_auditCloudLocal:N0}\n" +
            "Note: files inside inaccessible or skipped folders cannot be counted. Explorer totals may also differ.\n" +
            (_auditWarnings.Count > 0 ? "\nFirst warnings (up to 100):\n" + string.Join("\n", _auditWarnings) : "No scan warnings recorded.");
    }
    private void AuditFilteredFile(FileInfo info, FileScannerOptions options)
    {
        _auditFilesFiltered++;
        if (options.SkipHiddenFiles && (info.Attributes & FileAttributes.Hidden) != 0) _auditHiddenFiltered++;
        if (options.SkipReadOnlyFiles && (info.Attributes & FileAttributes.ReadOnly) != 0) _auditReadOnlyFiltered++;
    }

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
        {
            throw new ArgumentNullException(nameof(rootPath));
        }

        if (!Directory.Exists(rootPath))
        {
            throw new DirectoryNotFoundException($"Directory not found: {rootPath}");
        }

        options ??= new FileScannerOptions();
        _isCancelled = false;
        ResetScanAudit();

        List<FileEntry> results = [];
        ScanProgress scanProgress = new()
        {
            CurrentPath = rootPath,
            Elapsed = TimeSpan.Zero
        };

        DateTime startTime = DateTime.UtcNow;
        int depth = 0;

        try
        {
            _logger?.LogInformation($"Starting scan: {rootPath}");

            // Recursively scan directories (emits IsComplete report internally at depth 0)
            await ScanDirectoryAsync(rootPath, results, options, progress, scanProgress, startTime, depth, cancellationToken);

            _logger?.LogInformation($"Scan completed: {results.Count} files found in {scanProgress.Elapsed.TotalSeconds:F2}s");

            FinishScanAudit(results.Count);
            return results;
        }
        catch (OperationCanceledException)
        {
            _logger?.LogWarning("Scan cancelled by user");
            FinishScanAudit(results.Count);
            scanProgress.ErrorMessage = "Scan was cancelled";
            progress?.Report(scanProgress);
            throw;
        }
        catch (UnauthorizedAccessException ex)
        {
            _logger?.LogWarning($"Access denied during scan: {ex.Message}");
            FinishScanAudit(results.Count);
            scanProgress.ErrorMessage = $"Access denied: {ex.Message}";
            progress?.Report(scanProgress);
            throw;
        }
        catch (Exception ex)
        {
            _logger?.LogError($"Error during scan: {ex.Message}", ex);
            FinishScanAudit(results.Count);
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
        {
            return 0;
        }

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
        {
            return 0;
        }

        int count = 0;

        try
        {
            string[] directories = Directory.GetDirectories(path);
            count += directories.Length;

            foreach (string dir in directories)
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    break;
                }

                int subCount = await CountDirectoriesAsync(dir, maxDepth, currentDepth + 1, cancellationToken);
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
    /// Skips individual bad directories rather than aborting the whole scan.
    /// Reports a batch to <paramref name="progress"/> every 100 files discovered,
    /// and sends a final IsComplete report when depth returns to 0.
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
        {
            throw new OperationCanceledException();
        }

        _auditFoldersEntered++;
        // Check depth limit
        if (options.MaxDepth > 0 && depth >= options.MaxDepth)
        {
            return;
        }

        // --- enumerate files -------------------------------------------------
        string[] files = [];
        try
        {
            files = Directory.GetFiles(directoryPath);
        }
        catch (OperationCanceledException) { throw; }
        catch (UnauthorizedAccessException ex)
        {
            _auditFoldersAccessDenied++;
            AuditWarning("Cannot list files", directoryPath);
            _logger?.LogWarning($"Access denied listing files in {directoryPath}: {ex.Message}");
            scanProgress.Errors.Add(directoryPath);
        }
        catch (IOException ex)
        {
            _auditFoldersIoErrors++;
            AuditWarning("File listing I/O", directoryPath);
            _logger?.LogWarning($"IO error listing files in {directoryPath}: {ex.Message}");
            scanProgress.Errors.Add(directoryPath);
        }

        foreach (string filePath in files)
        {
            if (cancellationToken.IsCancellationRequested || _isCancelled)
            {
                throw new OperationCanceledException();
            }

            try
            {
                FileInfo fileInfo = new(filePath);

                if (!ShouldIncludeFile(fileInfo, options))
                {
                    AuditFilteredFile(fileInfo, options);
                    continue;
                }

                FileEntry entry = new()
                {
                    FileName = fileInfo.Name,
                    FullPath = fileInfo.FullName,
                    DirectoryPath = fileInfo.DirectoryName ?? string.Empty,
                    FileType = fileInfo.Extension,
                    SizeBytes = fileInfo.Length,
                    LastModified = fileInfo.LastWriteTimeUtc,
                    DiscoveredAt = DateTime.UtcNow,
                    IsOnDisk = !IsCloudPlaceholder(fileInfo),
                    IsCloudFile = options.DetectCloudFiles && IsCloudFile(fileInfo)
                };

                if (entry.IsCloudFile)
                {
                    if (entry.IsOnDisk) _auditCloudLocal++;
                    else _auditCloudOnly++;
                }
                results.Add(entry);
                scanProgress.FilesScanned++;
                scanProgress.TotalBytes += fileInfo.Length;
                scanProgress.CurrentPath = directoryPath;
                scanProgress.LatestFile = entry;
                scanProgress.NewFiles.Add(entry);

                // Batch-report every 100 files discovered
                if (scanProgress.NewFiles.Count >= 100)
                {
                    scanProgress.Elapsed = DateTime.UtcNow - startTime;
                    progress?.Report(scanProgress.Clone());
                    scanProgress.NewFiles.Clear();
                    scanProgress.LatestFile = null;
                }
            }
            catch (UnauthorizedAccessException ex)
            {
                _auditFilesAccessDenied++;
                AuditWarning("File access denied", filePath);
                _logger?.LogWarning($"Access denied to file {filePath}: {ex.Message}");
            }
            catch (IOException ex)
            {
                _auditFilesIoErrors++;
                AuditWarning("File I/O error", filePath);
                _logger?.LogWarning($"Error reading file {filePath}: {ex.Message}");
            }
        }

        // --- enumerate subdirectories ----------------------------------------
        if (options.IsRecursive)
        {
            string[] directories = [];
            try
            {
                directories = Directory.GetDirectories(directoryPath);
            }
            catch (OperationCanceledException) { throw; }
            catch (UnauthorizedAccessException ex)
            {
                _auditFoldersAccessDenied++;
                AuditWarning("Cannot list subfolders", directoryPath);
                _logger?.LogWarning($"Access denied listing directories in {directoryPath}: {ex.Message}");
                scanProgress.Errors.Add(directoryPath);
            }
            catch (IOException ex)
            {
                _auditFoldersIoErrors++;
                AuditWarning("Folder listing I/O", directoryPath);
                _logger?.LogWarning($"IO error listing directories in {directoryPath}: {ex.Message}");
                scanProgress.Errors.Add(directoryPath);
            }

            foreach (string subDir in directories)
            {
                if (cancellationToken.IsCancellationRequested || _isCancelled)
                {
                    throw new OperationCanceledException();
                }

                _auditFoldersEncountered++;
                string dirName = Path.GetFileName(subDir);
                if (options.ExcludeFolders.Contains(dirName))
                {
                    _auditFoldersExcluded++;
                    AuditWarning("Excluded folder", subDir);
                    _logger?.LogDebug($"Skipping excluded folder: {subDir}");
                    continue;
                }

                if (!options.FollowSymbolicLinks && IsSymbolicLink(subDir))
                {
                    _auditFoldersSkippedLinks++;
                    AuditWarning("Skipped link", subDir);
                    _logger?.LogDebug($"Skipping symbolic link: {subDir}");
                    continue;
                }

                scanProgress.FoldersScanned++;

                try
                {
                    await ScanDirectoryAsync(subDir, results, options, progress, scanProgress, startTime, depth + 1, cancellationToken);
                }
                catch (OperationCanceledException) { throw; }
                catch (Exception ex)
                {
                    _logger?.LogWarning($"Error scanning subdirectory {subDir}: {ex.Message}");
                    AuditWarning("Subdirectory error", subDir);
                    scanProgress.Errors.Add(subDir);
                }
            }
        }

        // Final progress flush when we return to the root call
        if (depth == 0)
        {
            scanProgress.Elapsed = DateTime.UtcNow - startTime;
            scanProgress.IsComplete = true;
            progress?.Report(scanProgress.Clone());
            scanProgress.NewFiles.Clear();
        }
    }

    /// <summary>
    /// Determines if a file should be included based on configured filters.
    /// </summary>
    private bool ShouldIncludeFile(FileInfo fileInfo, FileScannerOptions options)
    {
        // Check hidden file filter
        if (options.SkipHiddenFiles && (fileInfo.Attributes & FileAttributes.Hidden) != 0)
        {
            return false;
        }

        // Check read-only filter
        if (options.SkipReadOnlyFiles && (fileInfo.Attributes & FileAttributes.ReadOnly) != 0)
        {
            return false;
        }

        // Check size filters
        if (options.MinFileSizeBytes > 0 && fileInfo.Length < options.MinFileSizeBytes)
        {
            return false;
        }

        if (options.MaxFileSizeBytes > 0 && fileInfo.Length > options.MaxFileSizeBytes)
        {
            return false;
        }

        // Check exclusion list first (takes precedence)
        if (options.ExcludeExtensions.Count > 0)
        {
            string extension = fileInfo.Extension.ToLowerInvariant();
            if (options.ExcludeExtensions.Contains(extension))
            {
                return false;
            }
        }

        // Check inclusion list
        if (options.IncludeExtensions.Count > 0)
        {
            string extension = fileInfo.Extension.ToLowerInvariant();
            if (!options.IncludeExtensions.Contains(extension))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Scans a directory recursively using parallel processing for optimal performance.
    /// Discovers files matching configured options with configurable parallelism.
    /// </summary>
    public async Task<List<FileEntry>> ScanAsyncParallel(
        string rootPath,
        ParallelFileScannerOptions? options = null,
        IProgress<ScanProgress>? progress = null,
        CancellationToken cancellationToken = default)
    {
        // Validate input
        if (string.IsNullOrWhiteSpace(rootPath))
        {
            throw new ArgumentNullException(nameof(rootPath));
        }

        if (!Directory.Exists(rootPath))
        {
            throw new DirectoryNotFoundException($"Directory not found: {rootPath}");
        }

        options ??= new ParallelFileScannerOptions();

        if (!options.ValidateParallel(out string? errorMessage))
        {
            throw new ArgumentException($"Invalid parallel scanner options: {errorMessage}");
        }

        _isCancelled = false;

        // Use concurrent collection for thread-safe result gathering
        ConcurrentBag<FileEntry> results = [];

        ScanProgress scanProgress = new()
        {
            CurrentPath = rootPath,
            Elapsed = TimeSpan.Zero
        };

        DateTime startTime = DateTime.UtcNow;
        ParallelScanState parallelState = new();

        using DirectoryEnumerationCache? cache = options.EnableDirectoryEnumerationCache
            ? new DirectoryEnumerationCache()
            : null;

        try
        {
            _logger?.LogInformation($"Starting parallel scan: {rootPath} (MaxDegreeOfParallelism: {options.MaxDegreeOfParallelism})");

            // Recursively scan directories with parallelization
            await ScanDirectoryAsyncParallel(
                rootPath,
                results,
                options,
                progress,
                scanProgress,
                startTime,
                0,
                cache,
                parallelState,
                cancellationToken);

            scanProgress.IsComplete = true;
            scanProgress.Elapsed = DateTime.UtcNow - startTime;
            progress?.Report(scanProgress);

            List<FileEntry> resultList = results.ToList();
            _logger?.LogInformation($"Parallel scan completed: {resultList.Count} files found in {scanProgress.Elapsed.TotalSeconds:F2}s");

            return resultList;
        }
        catch (OperationCanceledException)
        {
            _logger?.LogWarning("Parallel scan cancelled by user");
            scanProgress.ErrorMessage = "Scan was cancelled";
            progress?.Report(scanProgress);
            throw;
        }
        catch (Exception ex)
        {
            _logger?.LogError($"Error during parallel scan: {ex.Message}", ex);
            scanProgress.ErrorMessage = $"Scan failed: {ex.Message}";
            progress?.Report(scanProgress);
            throw;
        }
    }

    /// <summary>
    /// Recursively scans a directory and its subdirectories in parallel.
    /// </summary>
    private async Task ScanDirectoryAsyncParallel(
        string directoryPath,
        System.Collections.Concurrent.ConcurrentBag<FileEntry> results,
        ParallelFileScannerOptions options,
        IProgress<ScanProgress>? progress,
        ScanProgress scanProgress,
        DateTime startTime,
        int depth,
        DirectoryEnumerationCache? cache,
        ParallelScanState parallelState,
        CancellationToken cancellationToken)
    {
        // Check cancellation
        if (cancellationToken.IsCancellationRequested || _isCancelled)
        {
            throw new OperationCanceledException();
        }

        // Check depth limit
        if (options.MaxDepth > 0 && depth >= options.MaxDepth)
        {
            return;
        }

        try
        {
            // Get files in current directory (using cache if enabled)
            string[] files = cache?.GetFiles(directoryPath, options.DirectoryEnumerationCacheTTLSeconds)
                ?? Directory.GetFiles(directoryPath);

            // Process files sequentially within directory (file enumeration is already fast)
            foreach (string filePath in files)
            {
                if (cancellationToken.IsCancellationRequested || _isCancelled)
                {
                    throw new OperationCanceledException();
                }

                try
                {
                    FileInfo fileInfo = new(filePath);

                    // Apply filters
                    if (!ShouldIncludeFile(fileInfo, options))
                    {
                        continue;
                    }

                    // Create file entry
                    FileEntry entry = new()
                    {
                        FileName = fileInfo.Name,
                        FullPath = fileInfo.FullName,
                        DirectoryPath = fileInfo.DirectoryName ?? string.Empty,
                        FileType = fileInfo.Extension,
                        SizeBytes = fileInfo.Length,
                        LastModified = fileInfo.LastWriteTimeUtc,
                        DiscoveredAt = DateTime.UtcNow,
                        IsOnDisk = !IsCloudPlaceholder(fileInfo),
                        IsCloudFile = options.DetectCloudFiles && IsCloudFile(fileInfo)
                    };

                    results.Add(entry);

                    // Batch progress reporting
                    parallelState.ReportProgress(options, scanProgress, progress, startTime, directoryPath, fileInfo.Length);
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

            // Recursively scan subdirectories with parallelization
            if (options.IsRecursive && options.EnableParallelEnumeration)
            {
                string[] directories = cache?.GetDirectories(directoryPath, options.DirectoryEnumerationCacheTTLSeconds)
                    ?? Directory.GetDirectories(directoryPath);

                List<string> subdirectoriesToScan = directories
                    .Where(subDir =>
                    {
                        // Check if should exclude this folder
                        string dirName = Path.GetFileName(subDir);
                        if (options.ExcludeFolders.Contains(dirName))
                        {
                            _logger?.LogDebug($"Skipping excluded folder: {subDir}");
                            return false;
                        }

                        // Check for symbolic link if configured
                        if (!options.FollowSymbolicLinks && IsSymbolicLink(subDir))
                        {
                            _logger?.LogDebug($"Skipping symbolic link: {subDir}");
                            return false;
                        }

                        return true;
                    })
                    .ToList();

                // Parallel foreach with configurable degree of parallelism
                ParallelOptions parallelOptions = new()
                {
                    MaxDegreeOfParallelism = options.MaxDegreeOfParallelism,
                    CancellationToken = cancellationToken
                };

                await Parallel.ForEachAsync(subdirectoriesToScan, parallelOptions, async (subDir, ct) =>
                {
                    if (ct.IsCancellationRequested || _isCancelled)
                    {
                        ct.ThrowIfCancellationRequested();
                        return;
                    }

                    parallelState.IncrementFoldersScanned();

                    await ScanDirectoryAsyncParallel(
                        subDir,
                        results,
                        options,
                        progress,
                        scanProgress,
                        startTime,
                        depth + 1,
                        cache,
                        parallelState,
                        ct);
                });
            }
            else if (options.IsRecursive)
            {
                // Fallback to sequential processing if parallel enumeration is disabled
                string[] directories = cache?.GetDirectories(directoryPath, options.DirectoryEnumerationCacheTTLSeconds)
                    ?? Directory.GetDirectories(directoryPath);

                foreach (string subDir in directories)
                {
                    if (cancellationToken.IsCancellationRequested || _isCancelled)
                    {
                        throw new OperationCanceledException();
                    }

                    string dirName = Path.GetFileName(subDir);
                    if (options.ExcludeFolders.Contains(dirName))
                    {
                        _logger?.LogDebug($"Skipping excluded folder: {subDir}");
                        continue;
                    }

                    if (!options.FollowSymbolicLinks && IsSymbolicLink(subDir))
                    {
                        _logger?.LogDebug($"Skipping symbolic link: {subDir}");
                        continue;
                    }

                    parallelState.IncrementFoldersScanned();

                    await ScanDirectoryAsyncParallel(
                        subDir,
                        results,
                        options,
                        progress,
                        scanProgress,
                        startTime,
                        depth + 1,
                        cache,
                        parallelState,
                        cancellationToken);
                }
            }
        }
        catch (UnauthorizedAccessException ex)
        {
            _logger?.LogWarning($"Access denied to directory {directoryPath}: {ex.Message}");
        }
    }

    /// <summary>
    /// Detects if a file is cloud-based (OneDrive, Google Drive, Dropbox, etc).
    /// </summary>
    // Cloud Files API attributes: offline, recall-on-open, recall-on-data-access.
    // A placeholder may exist in the directory without its bytes being hydrated.
    private static bool IsCloudPlaceholder(FileInfo file)
    {
        FileAttributes a = file.Attributes;
        const FileAttributes RecallOnOpen = (FileAttributes)0x00040000;
        const FileAttributes RecallOnDataAccess = (FileAttributes)0x00400000;
        return (a & (FileAttributes.Offline | RecallOnOpen | RecallOnDataAccess)) != 0;
    }
    private bool IsCloudFile(FileInfo fileInfo)
    {
        // Check for OneDrive attributes
        if (IsCloudPlaceholder(fileInfo))
        {
            return true;
        }

        // Check for known cloud storage paths
        string path = fileInfo.FullName.ToLowerInvariant();
        string[] cloudProviders = new[] { "onedrive", "dropbox", "gdrive", "icloud", "sharepoint", "nextcloud" };

        return cloudProviders.Any(provider => path.Contains($"\\{provider}\\") || path.Contains($"/{provider}/"));
    }

    /// <summary>
    /// Checks if a path is a symbolic link.
    /// </summary>
    private bool IsSymbolicLink(string path)
    {
        try
        {
            DirectoryInfo info = new(path);
            return info.LinkTarget != null;
        }
        catch
        {
            return false;
        }
    }
}
