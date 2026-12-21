using FileVault.Data.Models;
using System.Globalization;
using System.Security.Cryptography;
using System.Threading;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace FileVault.Core.Services;

/// <summary>
/// Exports scan results and duplicate groups to CSV and JSON formats.
/// </summary>
    public class ExportService : IExportService
{
        private readonly ICloudFileService? _cloudFileService;
        private readonly string _tempDownloadRoot;

        public ExportService(ICloudFileService? cloudFileService = null, int cloudDownloadMaxRetries = 3, TimeSpan? cloudDownloadAttemptTimeout = null, long cloudDownloadSizeTimeoutThreshold = 50 * 1024 * 1024)
        {
            _cloudFileService = cloudFileService;
            _tempDownloadRoot = Path.Combine(Path.GetTempPath(), "FileVaultExports");
            _ = Directory.CreateDirectory(_tempDownloadRoot);
            _cloudDownloadMaxRetries = cloudDownloadMaxRetries;
            _cloudDownloadAttemptTimeout = cloudDownloadAttemptTimeout ?? TimeSpan.FromMinutes(2);
            _cloudDownloadSizeTimeoutThreshold = cloudDownloadSizeTimeoutThreshold;
        }

    private async Task<CloudDownloadResult?> SafeDownloadToTempAsync(FileEntry file, CancellationToken cancellationToken)
    {
        if (_cloudFileService == null)
        {
            return null;
        }

        int attempt = 0;
        bool largeFile = file.SizeBytes >= _cloudDownloadSizeTimeoutThreshold && _cloudDownloadSizeTimeoutThreshold > 0;
        while (attempt < _cloudDownloadMaxRetries && !cancellationToken.IsCancellationRequested)
        {
            attempt++;
            try
            {
                TimeSpan attemptTimeout = largeFile ? TimeSpan.FromMinutes(10) : _cloudDownloadAttemptTimeout;
                using CancellationTokenSource cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                cts.CancelAfter(attemptTimeout);
                CloudDownloadResult result = await _cloudFileService.DownloadToTempAsync(file, _tempDownloadRoot, cts.Token);
                return result;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // Propagate cancellation
                throw;
            }
            catch
            {
                // swallow and retry
                if (attempt >= _cloudDownloadMaxRetries)
                {
                    return null;
                }
                await Task.Delay(TimeSpan.FromSeconds(2 * attempt), cancellationToken);
            }
        }

        return null;
    }

    // Download retry / timeout policy
    private readonly int _cloudDownloadMaxRetries;
    private readonly TimeSpan _cloudDownloadAttemptTimeout;
    private readonly long _cloudDownloadSizeTimeoutThreshold;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    /// <inheritdoc />
    public async Task ExportToCsvAsync(
        IEnumerable<FileEntry> files,
        string filePath,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        StringBuilder sb = new();
        _ = sb.AppendLine("FileName,FullPath,FileType,SizeBytes,LastModified,IsCloudFile,IsOnDisk,DirectoryPath");

        foreach (FileEntry f in files)
        {
            cancellationToken.ThrowIfCancellationRequested();
            _ = sb.AppendLine(string.Join(",",
                CsvEscape(f.FileName),
                CsvEscape(f.FullPath),
                CsvEscape(f.FileType),
                f.SizeBytes.ToString(CultureInfo.InvariantCulture),
                f.LastModified.ToString("o", CultureInfo.InvariantCulture),
                f.IsCloudFile.ToString(CultureInfo.InvariantCulture),
                f.IsOnDisk.ToString(CultureInfo.InvariantCulture),
                CsvEscape(f.DirectoryPath)));
        }

        await File.WriteAllTextAsync(filePath, sb.ToString(), Encoding.UTF8, cancellationToken);
    }

    /// <inheritdoc />
    public async Task ExportToJsonAsync(
        IEnumerable<FileEntry> files,
        string filePath,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        List<FileExportRecord> records = files.Select(f => new FileExportRecord(f)).ToList();
        string json = JsonSerializer.Serialize(records, JsonOptions);
        await File.WriteAllTextAsync(filePath, json, Encoding.UTF8, cancellationToken);
    }

    private static async Task<string> ComputeFileHashAsync(string path, CancellationToken cancellationToken)
    {
        using MD5 md5 = MD5.Create();
        //To do Gets stuck hetre bif connection or somehting is lost
        await using FileStream stream = File.OpenRead(path);
        byte[] hash = await md5.ComputeHashAsync(stream, cancellationToken);
        return BitConverter.ToString(hash).Replace("-", string.Empty).ToLowerInvariant();
    }

    /// <inheritdoc />
    public async Task ExportDuplicatesToJsonAsync(
        IEnumerable<DuplicateGroup> groups,
        string filePath,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        List<DuplicateGroupExportRecord> records = groups.Select(g => new DuplicateGroupExportRecord(g)).ToList();
        string json = JsonSerializer.Serialize(records, JsonOptions);
        await File.WriteAllTextAsync(filePath, json, Encoding.UTF8, cancellationToken);
    }

    /// <inheritdoc />
    public async Task ExportOriginalsToFolderAsync(
        IEnumerable<DuplicateGroup> duplicateGroups,
        string sourceRoot,
        string destinationRoot,
        IProgress<ExportProgressInfo>? progress = null,
        IProgress<string>? currentFileProgress = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(sourceRoot) || string.IsNullOrWhiteSpace(destinationRoot))
        {
            throw new ArgumentException("Source and destination roots must be provided.");
        }

        List<FileEntry?> originals = duplicateGroups
            .Select(g => g.OriginalFile)
            .Where(f => f != null && !string.IsNullOrWhiteSpace(f.FullPath))
            .ToList();

        long total = originals.Count;
        long processed = 0;

        foreach (FileEntry? file in originals)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (file == null)
            {
                continue;
            }

            try
            {
                string relPath = Path.GetRelativePath(sourceRoot, file.FullPath);
                string destPath = Path.Combine(destinationRoot, relPath);
                string? destDir = Path.GetDirectoryName(destPath);
                if (!Directory.Exists(destDir))
                {
                    _ = Directory.CreateDirectory(destDir!);
                }

                if (!File.Exists(destPath))
                {
                    using FileStream sourceStream = File.Open(file.FullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
                    using FileStream destStream = File.Open(destPath, FileMode.CreateNew, FileAccess.Write);
                    await sourceStream.CopyToAsync(destStream, cancellationToken);
                }
                // else: skip or log warning (file exists)
            }
            catch (Exception)
            {
                // Optionally log or collect errors for reporting
            }
            processed++;
            progress?.Report(new ExportProgressInfo { ProcessedFiles = processed, TotalFiles = total });
            currentFileProgress?.Report(file.FullPath);
        }
        progress?.Report(new ExportProgressInfo { ProcessedFiles = total, TotalFiles = total });
    }

    /// <inheritdoc />
    public async Task ExportUniqueFilesToFolderAsync(
        IEnumerable<FileEntry> files,
        IEnumerable<DuplicateGroup> duplicateGroups,
        string sourceRoot,
        string destinationRoot,
        IProgress<ExportProgressInfo>? progress = null,
        IProgress<string>? currentFileProgress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceRoot);
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationRoot);

        _ = Directory.CreateDirectory(destinationRoot);

        HashSet<string> duplicatePaths = new(
            duplicateGroups.SelectMany(g => g.Files)
                           .Select(f => f.FullPath),
            StringComparer.OrdinalIgnoreCase);

        List<FileEntry> uniqueFiles = files
            .Where(f => !duplicatePaths.Contains(f.FullPath))
            .GroupBy(f => f.FullPath, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .ToList();

        if (uniqueFiles.Count == 0)
        {
            progress?.Report(new ExportProgressInfo { ProcessedFiles = 0, TotalFiles = 0 });
            return;
        }

        long processed = 0;

        // Separate locally-available files and cloud-only placeholders to allow queued async handling for cloud files.
        List<FileEntry> localFiles = uniqueFiles.Where(f => f.IsOnDisk).ToList();
        List<FileEntry> cloudFiles = uniqueFiles.Where(f => f.IsCloudFile && !f.IsOnDisk).ToList();

        // Helper to report progress safely
        void ReportProcessed(string? currentFile = null)
        {
            long proc = Interlocked.Increment(ref processed);
            progress?.Report(new ExportProgressInfo { ProcessedFiles = proc, TotalFiles = uniqueFiles.Count });
            if (!string.IsNullOrWhiteSpace(currentFile) && currentFileProgress != null)
            {
                currentFileProgress.Report(currentFile);
            }
        }

        // First copy local files serially (preserve order, avoid excessive parallel disk reads)
        foreach (FileEntry file in localFiles)
        {
            cancellationToken.ThrowIfCancellationRequested();

            string relativePath = Path.GetRelativePath(sourceRoot, file.FullPath);
            string destinationPath = Path.Combine(destinationRoot, relativePath);
            string? destinationDirectory = Path.GetDirectoryName(destinationPath);
            if (!string.IsNullOrWhiteSpace(destinationDirectory))
            {
                _ = Directory.CreateDirectory(destinationDirectory);
            }

            // If destination exists and matches size and hash, skip copy to save time
            if (File.Exists(destinationPath))
            {
                FileInfo destInfo = new(destinationPath);
                if (destInfo.Length == file.SizeBytes)
                {
                    // compute hashes to ensure identical content
                    string destHash = await ComputeFileHashAsync(destinationPath, cancellationToken);
                    string srcHash = await ComputeFileHashAsync(file.FullPath, cancellationToken);
                    if (string.Equals(destHash, srcHash, StringComparison.OrdinalIgnoreCase))
                    {
                        // skip copying
                        ReportProcessed();
                        continue;
                    }
                }
            }

            await using FileStream sourceStream = File.Open(file.FullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            await using FileStream destinationStream = File.Open(destinationPath, FileMode.Create, FileAccess.Write, FileShare.None);
            await sourceStream.CopyToAsync(destinationStream, cancellationToken);

            ReportProcessed(file.FullPath);
        }

        // Now process cloud files in a queued parallel manner to allow concurrent downloads/copies
        if (cloudFiles.Count > 0)
        {
            int maxDop = Math.Max(1, Math.Min(Environment.ProcessorCount, 4));
            await Parallel.ForEachAsync(cloudFiles, new ParallelOptions { CancellationToken = cancellationToken, MaxDegreeOfParallelism = maxDop }, async (file, token) =>
            {
                try
                {
                    string relativePath = Path.GetRelativePath(sourceRoot, file.FullPath);
                    string destinationPath = Path.Combine(destinationRoot, relativePath);
                    string? destinationDirectory = Path.GetDirectoryName(destinationPath);
                    if (!string.IsNullOrWhiteSpace(destinationDirectory))
                    {
                        _ = Directory.CreateDirectory(destinationDirectory);
                    }

                    // If destination exists and matches size and hash, skip
                    if (File.Exists(destinationPath))
                    {
                        FileInfo destInfo = new(destinationPath);
                        if (destInfo.Length == file.SizeBytes)
                        {
                            string destHash = await ComputeFileHashAsync(destinationPath, token);
                            string srcHash = string.Empty;
                            if (File.Exists(file.FullPath))
                            {
                                srcHash = await ComputeFileHashAsync(file.FullPath, token);
                            }

                            if (!string.IsNullOrEmpty(srcHash) && string.Equals(destHash, srcHash, StringComparison.OrdinalIgnoreCase))
                            {
                        ReportProcessed(file.FullPath);
                                return;
                            }
                        }
                    }

                    string? localSourcePath = null;
                    bool downloadedNow = false;

                    if (File.Exists(file.FullPath))
                    {
                        localSourcePath = file.FullPath;
                    }
                    else if (_cloudFileService != null && file.IsCloudFile)
                    {
                        // Download to temp
                        CloudDownloadResult dl = await _cloudFileService.DownloadToTempAsync(file, _tempDownloadRoot, token);
                        localSourcePath = dl.LocalPath;
                        downloadedNow = dl.DownloadedNow;
                    }

                    if (localSourcePath == null && _cloudFileService != null && file.IsCloudFile)
                    {
                        // Attempt guarded download with timeout/retries
                        CloudDownloadResult? dl = await SafeDownloadToTempAsync(file, token);
                        if (dl != null && !string.IsNullOrEmpty(dl.LocalPath))
                        {
                            localSourcePath = dl.LocalPath;
                            downloadedNow = dl.DownloadedNow;
                        }
                    }

                    if (!string.IsNullOrEmpty(localSourcePath) && File.Exists(localSourcePath))
                    {
                        await using FileStream sourceStream = File.Open(localSourcePath, FileMode.Open, FileAccess.Read, FileShare.Read);
                        await using FileStream destinationStream = File.Open(destinationPath, FileMode.Create, FileAccess.Write, FileShare.None);
                        await sourceStream.CopyToAsync(destinationStream, token);

                        // If we downloaded this file for the export, attempt to delete the temp local copy
                        if (downloadedNow && _cloudFileService != null)
                        {
                            _ = await _cloudFileService.TryDeleteLocalCopyAsync(localSourcePath!, token);
                        }
                    }
                    else
                    {
                        // No local copy and no cloud service available; skip.
                    }
                }
                catch
                {
                    // swallow per-file errors; continue with others
                }
                finally
                {
                    ReportProcessed(file.FullPath);
                }
            });
        }

        // Ensure final report equals total
        progress?.Report(new ExportProgressInfo { ProcessedFiles = uniqueFiles.Count, TotalFiles = uniqueFiles.Count });
    }

    /// <inheritdoc />
    public async Task ExportDeduplicatedLibraryToFolderAsync(
        IEnumerable<FileEntry> files,
        IEnumerable<DuplicateGroup> duplicateGroups,
        string sourceRoot,
        string destinationRoot,
        IProgress<ExportProgressInfo>? progress = null,
        IProgress<string>? currentFileProgress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceRoot);
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationRoot);

        _ = Directory.CreateDirectory(destinationRoot);

        List<FileEntry> allFiles = files.ToList();
        List<DuplicateGroup> groups = duplicateGroups.ToList();

        HashSet<string> duplicatePaths = new(
            groups.SelectMany(g => g.Files)
                  .Select(f => f.FullPath),
            StringComparer.OrdinalIgnoreCase);

        HashSet<string> originalPaths = new(
            groups.Where(g => g.OriginalFile != null)
                  .Select(g => g.OriginalFile!.FullPath),
            StringComparer.OrdinalIgnoreCase);

        List<FileEntry> filesToCopy = allFiles
            .Where(f => originalPaths.Contains(f.FullPath) || !duplicatePaths.Contains(f.FullPath))
            .GroupBy(f => f.FullPath, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .ToList();

        string[] sourceDirectories = Directory.Exists(sourceRoot)
            ? Directory.GetDirectories(sourceRoot, "*", SearchOption.AllDirectories)
            : Array.Empty<string>();

        foreach (string dir in sourceDirectories)
        {
            cancellationToken.ThrowIfCancellationRequested();
            string relativeDir = Path.GetRelativePath(sourceRoot, dir);
            string targetDir = Path.Combine(destinationRoot, relativeDir);
            _ = Directory.CreateDirectory(targetDir);
        }

        if (filesToCopy.Count == 0)
        {
            progress?.Report(new ExportProgressInfo { ProcessedFiles = 0, TotalFiles = 0 });
            return;
        }

        long processed = 0;
        foreach (FileEntry file in filesToCopy)
        {
            cancellationToken.ThrowIfCancellationRequested();

            string relativePath = Path.GetRelativePath(sourceRoot, file.FullPath);
            string destinationPath = Path.Combine(destinationRoot, relativePath);
            string? destinationDirectory = Path.GetDirectoryName(destinationPath);
            if (!string.IsNullOrWhiteSpace(destinationDirectory))
            {
                _ = Directory.CreateDirectory(destinationDirectory);
            }

            string finalDestinationPath = GetCollisionSafeDestinationPath(destinationPath);

            await using FileStream sourceStream = File.Open(file.FullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            await using FileStream destinationStream = File.Open(finalDestinationPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            await sourceStream.CopyToAsync(destinationStream, cancellationToken);

            processed++;
            progress?.Report(new ExportProgressInfo { ProcessedFiles = processed, TotalFiles = filesToCopy.Count });
            currentFileProgress?.Report(file.FullPath);
        }

        progress?.Report(new ExportProgressInfo { ProcessedFiles = filesToCopy.Count, TotalFiles = filesToCopy.Count });
    }

    // ── helpers ───────────────────────────────────────────────────────────────

    private static string CsvEscape(string value)
    {
        return value.Contains(',') || value.Contains('"') || value.Contains('\n') ? $"\"{value.Replace("\"", "\"\"")}\"" : value;
    }

    private static string GetCollisionSafeDestinationPath(string destinationPath)
    {
        if (!File.Exists(destinationPath))
        {
            return destinationPath;
        }

        string directory = Path.GetDirectoryName(destinationPath) ?? string.Empty;
        string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(destinationPath);
        string extension = Path.GetExtension(destinationPath);
        string timestamp = DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
        return Path.Combine(directory, $"{fileNameWithoutExtension}-{timestamp}{extension}");
    }

    // ── serialisation DTOs ────────────────────────────────────────────────────

    private sealed record FileExportRecord(
        string FileName,
        string FullPath,
        string FileType,
        long SizeBytes,
        DateTime LastModified,
        bool IsCloudFile,
        bool IsOnDisk,
        string DirectoryPath)
    {
        public FileExportRecord(FileEntry f) : this(
            f.FileName, f.FullPath, f.FileType, f.SizeBytes,
            f.LastModified, f.IsCloudFile, f.IsOnDisk, f.DirectoryPath)
        { }
    }

    private sealed record DuplicateGroupExportRecord(
        string FileHash,
        long FileSizeBytes,
        long WastedSpaceBytes,
        int FileCount,
        string? OriginalFilePath,
        List<string> DuplicateFilePaths)
    {
        public DuplicateGroupExportRecord(DuplicateGroup g) : this(
            g.FileHash,
            g.FileSizeBytes,
            g.WastedSpaceBytes,
            g.Files.Count,
            g.OriginalFile?.FullPath,
            g.DuplicateFiles.Select(f => f.FullPath).ToList())
        { }
    }

    /// <inheritdoc />
    public async Task<long> DeleteDuplicatesAsync(
        IEnumerable<DuplicateGroup> duplicateGroups,
        IProgress<ExportProgressInfo>? progress = null,
        IProgress<string>? currentFileProgress = null,
        CancellationToken cancellationToken = default)
    {
        List<FileEntry> toDelete = duplicateGroups
            .Where(g => g.HasIdentifiedOriginal)
            .SelectMany(g => g.DuplicateFiles)
            .Where(f => !string.IsNullOrWhiteSpace(f.FullPath))
            .ToList();

        long total = toDelete.Count;
        long deleted = 0;

        progress?.Report(new ExportProgressInfo { ProcessedFiles = 0, TotalFiles = total });

        foreach (FileEntry file in toDelete)
        {
            cancellationToken.ThrowIfCancellationRequested();

            currentFileProgress?.Report(file.FileName);

            if (File.Exists(file.FullPath))
            {
                File.Delete(file.FullPath);
                deleted++;
            }

            progress?.Report(new ExportProgressInfo { ProcessedFiles = deleted, TotalFiles = total });
        }

        await Task.CompletedTask;
        return deleted;
    }

    /// <inheritdoc />
    public async Task CopyAllFilesToFolderAsync(
        IEnumerable<FileEntry> files,
        string sourceRoot,
        string destinationRoot,
        IProgress<ExportProgressInfo>? progress = null,
        IProgress<string>? currentFileProgress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceRoot);
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationRoot);

        _ = Directory.CreateDirectory(destinationRoot);

        List<FileEntry> fileList = files
            .Where(f => !string.IsNullOrWhiteSpace(f.FullPath) && f.IsOnDisk)
            .GroupBy(f => f.FullPath, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .ToList();

        long total = fileList.Count;
        long processed = 0;

        progress?.Report(new ExportProgressInfo { ProcessedFiles = 0, TotalFiles = total });

        foreach (FileEntry file in fileList)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                string relPath = Path.GetRelativePath(sourceRoot, file.FullPath);
                string destPath = Path.Combine(destinationRoot, relPath);
                string? destDir = Path.GetDirectoryName(destPath);
                if (!string.IsNullOrWhiteSpace(destDir))
                {
                    _ = Directory.CreateDirectory(destDir);
                }

                if (!File.Exists(destPath))
                {
                    await using FileStream src = File.Open(file.FullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
                    await using FileStream dst = File.Open(destPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
                    await src.CopyToAsync(dst, cancellationToken);
                }
            }
            catch (Exception)
            {
                // Skip files that cannot be read; continue with remainder
            }

            processed++;
            progress?.Report(new ExportProgressInfo { ProcessedFiles = processed, TotalFiles = total });
            currentFileProgress?.Report(file.FullPath);
        }

        progress?.Report(new ExportProgressInfo { ProcessedFiles = total, TotalFiles = total });
    }
}
