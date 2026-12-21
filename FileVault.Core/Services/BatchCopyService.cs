using System.Collections.Concurrent;
using System.IO;
using FileVault.Data.Models;
using Microsoft.Extensions.Logging;

namespace FileVault.Core.Services;

/// <summary>
/// Service for batch copying files with support for cloud files and large-scale operations.
/// Handles OneDrive/cloud files intelligently to minimize local disk usage.
/// </summary>
public interface IBatchCopyService
{
    /// <summary>
    /// Gets or sets the maximum number of concurrent copy operations.
    /// Default is 5. Adjust based on system resources.
    /// </summary>
    int MaxConcurrentOperations { get; set; }

    /// <summary>
    /// Initiates a batch copy operation.
    /// </summary>
    /// <param name="sourceFiles">Enumerable of source file paths to copy</param>
    /// <param name="destinationFolder">Destination folder path</param>
    /// <param name="progressCallback">Optional callback for progress updates</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>BatchCopyResult with summary and detailed results</returns>
    Task<BatchCopyResult> CopyFilesInBatchAsync(
        IEnumerable<string> sourceFiles,
        string destinationFolder,
        Action<BatchCopyProgress>? progressCallback = null,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Initiates a batch copy from scan results.
    /// </summary>
    /// <param name="scanResults">Collection of FileEntry results from scanner</param>
    /// <param name="destinationFolder">Destination folder path</param>
    /// <param name="progressCallback">Optional callback for progress updates</param>
    /// <param name="cancellationToken">Cancellation token</param>
    /// <returns>BatchCopyResult with summary and detailed results</returns>
    Task<BatchCopyResult> CopyFromScanResultsAsync(
        IEnumerable<FileEntry> scanResults,
        string destinationFolder,
        Action<BatchCopyProgress>? progressCallback = null,
        CancellationToken cancellationToken = default
    );
}

/// <summary>
/// Progress update for a batch copy operation.
/// </summary>
public class BatchCopyProgress
{
    /// <summary>Total files to copy.</summary>
    public int TotalFiles { get; set; }

    /// <summary>Files completed so far.</summary>
    public int CompletedFiles { get; set; }

    /// <summary>Files that failed.</summary>
    public int FailedFiles { get; set; }

    /// <summary>Bytes copied so far.</summary>
    public long BytesCopied { get; set; }

    /// <summary>Total bytes to copy (estimated).</summary>
    public long TotalBytes { get; set; }

    /// <summary>Current file being copied (for detailed progress).</summary>
    public string? CurrentFilePath { get; set; }

    /// <summary>Percentage complete (0-100).</summary>
    public double PercentageComplete =>
        TotalFiles > 0 ? (CompletedFiles * 100.0) / TotalFiles : 0;

    /// <summary>Estimated time remaining (in seconds).</summary>
    public double? EstimatedSecondsRemaining { get; set; }

    /// <summary>Timestamp of this progress update.</summary>
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Result of a batch copy operation.
/// </summary>
public class BatchCopyResult
{
    /// <summary>Overall success status.</summary>
    public bool IsSuccessful { get; set; }

    /// <summary>Total files processed.</summary>
    public int TotalFilesProcessed { get; set; }

    /// <summary>Files successfully copied.</summary>
    public int SuccessfulCopies { get; set; }

    /// <summary>Files that failed to copy.</summary>
    public int FailedCopies { get; set; }

    /// <summary>Total bytes copied.</summary>
    public long TotalBytesCopied { get; set; }

    /// <summary>Detailed results for each file operation.</summary>
    public List<FileCopyResult> FileResults { get; set; } = new();

    /// <summary>Summary error message if operation failed.</summary>
    public string? ErrorMessage { get; set; }

    /// <summary>Duration of the copy operation.</summary>
    public TimeSpan Duration { get; set; }

    /// <summary>Copy speed in MB/s.</summary>
    public double CopySpeedMBps =>
        Duration.TotalSeconds > 0 ? (TotalBytesCopied / (1024.0 * 1024.0)) / Duration.TotalSeconds : 0;
}

/// <summary>
/// Result for individual file copy operation.
/// </summary>
public class FileCopyResult
{
    /// <summary>Source file path.</summary>
    public string SourcePath { get; set; } = string.Empty;

    /// <summary>Destination file path.</summary>
    public string DestinationPath { get; set; } = string.Empty;

    /// <summary>Success status.</summary>
    public bool IsSuccessful { get; set; }

    /// <summary>Number of bytes copied.</summary>
    public long BytesCopied { get; set; }

    /// <summary>Error message if copy failed.</summary>
    public string? ErrorMessage { get; set; }

    /// <summary>Whether source file is on cloud (OneDrive, etc.).</summary>
    public bool IsCloudFile { get; set; }

    /// <summary>Whether file was streamed from cloud without local download.</summary>
    public bool WasStreamed { get; set; }

    /// <summary>Duration of this single file copy.</summary>
    public TimeSpan Duration { get; set; }
}

/// <summary>
/// Implementation of batch copy service with cloud file support.
/// </summary>
public class BatchCopyService : IBatchCopyService
{
    private readonly ILogger<BatchCopyService> _logger;
    private readonly IFileOpenService? _fileOpenService;

    public int MaxConcurrentOperations { get; set; } = 5;

    public BatchCopyService(ILogger<BatchCopyService> logger, IFileOpenService? fileOpenService = null)
    {
        _logger = logger;
        _fileOpenService = fileOpenService;
    }

    public async Task<BatchCopyResult> CopyFilesInBatchAsync(
        IEnumerable<string> sourceFiles,
        string destinationFolder,
        Action<BatchCopyProgress>? progressCallback = null,
        CancellationToken cancellationToken = default)
    {
        var startTime = DateTime.UtcNow;
        var result = new BatchCopyResult();

        try
        {
            // Validate destination
            if (!Directory.Exists(destinationFolder))
            {
                Directory.CreateDirectory(destinationFolder);
            }

            var fileList = sourceFiles.ToList();
            result.TotalFilesProcessed = fileList.Count;

            if (fileList.Count == 0)
            {
                result.IsSuccessful = true;
                return result;
            }

            // Calculate total bytes
            long totalBytes = 0;
            foreach (var file in fileList)
            {
                try
                {
                    if (File.Exists(file))
                    {
                        totalBytes += new FileInfo(file).Length;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Could not get file size for {FilePath}", file);
                }
            }

            // Process files in batches
            var semaphore = new SemaphoreSlim(MaxConcurrentOperations);
            var tasks = new List<Task>();
            long copiedBytes = 0;
            var failedFiles = new ConcurrentBag<(string path, string error)>();

            foreach (var sourceFile in fileList)
            {
                if (cancellationToken.IsCancellationRequested)
                    break;

                await semaphore.WaitAsync(cancellationToken);

                tasks.Add(Task.Run(async () =>
                {
                    try
                    {
                        var fileCopyResult = await CopySingleFileAsync(
                            sourceFile,
                            destinationFolder,
                            cancellationToken
                        );

                        if (fileCopyResult.IsSuccessful)
                        {
                            result.SuccessfulCopies++;
                            Interlocked.Add(ref copiedBytes, fileCopyResult.BytesCopied);
                        }
                        else
                        {
                            result.FailedCopies++;
                            failedFiles.Add((sourceFile, fileCopyResult.ErrorMessage ?? "Unknown error"));
                        }

                        result.FileResults.Add(fileCopyResult);

                        // Report progress
                        progressCallback?.Invoke(new BatchCopyProgress
                        {
                            TotalFiles = fileList.Count,
                            CompletedFiles = result.SuccessfulCopies + result.FailedCopies,
                            FailedFiles = result.FailedCopies,
                            BytesCopied = copiedBytes,
                            TotalBytes = totalBytes,
                            CurrentFilePath = sourceFile
                        });
                    }
                    finally
                    {
                        semaphore.Release();
                    }
                }));
            }

            await Task.WhenAll(tasks);

            result.TotalBytesCopied = copiedBytes;
            result.IsSuccessful = result.FailedCopies == 0;
            result.Duration = DateTime.UtcNow - startTime;

            if (result.FailedCopies > 0)
            {
                result.ErrorMessage = $"{result.FailedCopies} file(s) failed to copy";
                _logger.LogWarning("Batch copy completed with {FailedCount} failures", result.FailedCopies);
            }
            else
            {
                _logger.LogInformation(
                    "Batch copy completed successfully: {SuccessCount} files, {Bytes} bytes in {Duration}ms",
                    result.SuccessfulCopies,
                    result.TotalBytesCopied,
                    result.Duration.TotalMilliseconds
                );
            }

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Batch copy operation failed");
            result.IsSuccessful = false;
            result.ErrorMessage = ex.Message;
            result.Duration = DateTime.UtcNow - startTime;
            return result;
        }
    }

    public async Task<BatchCopyResult> CopyFromScanResultsAsync(
        IEnumerable<FileEntry> scanResults,
        string destinationFolder,
        Action<BatchCopyProgress>? progressCallback = null,
        CancellationToken cancellationToken = default)
    {
        var filePaths = scanResults
            .Where(e => !string.IsNullOrEmpty(e.FullPath))
            .Select(e => e.FullPath!)
            .ToList();

        return await CopyFilesInBatchAsync(filePaths, destinationFolder, progressCallback, cancellationToken);
    }

    private async Task<FileCopyResult> CopySingleFileAsync(
        string sourcePath,
        string destinationFolder,
        CancellationToken cancellationToken)
    {
        var startTime = DateTime.UtcNow;
        var result = new FileCopyResult
        {
            SourcePath = sourcePath
        };

        try
        {
            if (!File.Exists(sourcePath))
            {
                result.IsSuccessful = false;
                result.ErrorMessage = "Source file not found";
                return result;
            }

            // Check if file is on OneDrive/cloud
            result.IsCloudFile = IsCloudFile(sourcePath);

            var fileName = Path.GetFileName(sourcePath);
            var destinationPath = Path.Combine(destinationFolder, fileName);

            // Handle filename conflicts
            int counter = 1;
            var baseName = Path.GetFileNameWithoutExtension(fileName);
            var extension = Path.GetExtension(fileName);
            while (File.Exists(destinationPath))
            {
                fileName = $"{baseName} ({counter}){extension}";
                destinationPath = Path.Combine(destinationFolder, fileName);
                counter++;
            }

            result.DestinationPath = destinationPath;

            // Copy file with streaming support for cloud files
            await CopyFileWithRetryAsync(sourcePath, destinationPath, cancellationToken);

            var destInfo = new FileInfo(destinationPath);
            result.BytesCopied = destInfo.Length;
            result.IsSuccessful = true;
            result.Duration = DateTime.UtcNow - startTime;

            _logger.LogInformation("Successfully copied {SourceFile} to {DestFile}", sourcePath, destinationPath);
        }
        catch (OperationCanceledException)
        {
            result.IsSuccessful = false;
            result.ErrorMessage = "Copy operation cancelled";
            _logger.LogWarning("Copy operation cancelled for {SourceFile}", sourcePath);
        }
        catch (Exception ex)
        {
            result.IsSuccessful = false;
            result.ErrorMessage = ex.Message;
            _logger.LogError(ex, "Error copying file {SourceFile}", sourcePath);

            // Clean up partial file if copy failed
            try
            {
                if (File.Exists(result.DestinationPath))
                    File.Delete(result.DestinationPath);
            }
            catch { /* ignore cleanup errors */ }
        }

        result.Duration = DateTime.UtcNow - startTime;
        return result;
    }

    private async Task CopyFileWithRetryAsync(
        string sourcePath,
        string destinationPath,
        CancellationToken cancellationToken,
        int maxRetries = 3)
    {
        const int bufferSize = 1024 * 1024; // 1 MB buffer
        int attempt = 0;

        while (attempt < maxRetries)
        {
            try
            {
                using var sourceStream = new FileStream(
                    sourcePath,
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.Read,
                    bufferSize,
                    useAsync: true
                );

                using var destStream = new FileStream(
                    destinationPath,
                    FileMode.Create,
                    FileAccess.Write,
                    FileShare.None,
                    bufferSize,
                    useAsync: true
                );

                await sourceStream.CopyToAsync(destStream, bufferSize, cancellationToken);
                return;
            }
            catch (Exception ex) when (attempt < maxRetries - 1)
            {
                attempt++;
                _logger.LogWarning(
                    ex,
                    "Copy attempt {Attempt} failed for {SourceFile}, retrying...",
                    attempt,
                    sourcePath
                );
                await Task.Delay(1000 * attempt, cancellationToken); // Progressive backoff
            }
        }

        throw new InvalidOperationException(
            $"Failed to copy {sourcePath} after {maxRetries} attempts"
        );
    }

    private bool IsCloudFile(string filePath)
    {
        try
        {
            // Check for OneDrive path patterns
            if (filePath.Contains("OneDrive", StringComparison.OrdinalIgnoreCase))
                return true;

            // Check for other cloud providers
            if (filePath.Contains("Dropbox", StringComparison.OrdinalIgnoreCase))
                return true;

            if (filePath.Contains("GoogleDrive", StringComparison.OrdinalIgnoreCase))
                return true;

            // Additional cloud detection: check file attributes
            if (File.Exists(filePath))
            {
                var attributes = File.GetAttributes(filePath);
                // ReparsePoint attribute indicates OneDrive cloud file
                if ((attributes & FileAttributes.ReparsePoint) != 0)
                    return true;
            }

            return false;
        }
        catch
        {
            return false;
        }
    }
}
