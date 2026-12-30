using FileVault.Data.Models;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace FileVault.Core.Services;

/// <summary>
/// Exports scan results, duplicate groups and files.
/// Supports incremental copying and destination-drive cloud staging.
/// </summary>
public class ExportService : IExportService
{
    private readonly ICloudFileService? _cloudFileService;
    private readonly string _tempDownloadRoot;

    private readonly int _cloudDownloadMaxRetries;
    private readonly TimeSpan _cloudDownloadAttemptTimeout;
    private readonly long _cloudDownloadSizeTimeoutThreshold;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    public ExportService(
        ICloudFileService? cloudFileService = null,
        int cloudDownloadMaxRetries = 3,
        TimeSpan? cloudDownloadAttemptTimeout = null,
        long cloudDownloadSizeTimeoutThreshold = 50 * 1024 * 1024)
    {
        _cloudFileService = cloudFileService;

        _tempDownloadRoot = Path.Combine(
            Path.GetTempPath(),
            "FileVaultExports");

        _cloudDownloadMaxRetries = Math.Max(1, cloudDownloadMaxRetries);

        _cloudDownloadAttemptTimeout =
            cloudDownloadAttemptTimeout ?? TimeSpan.FromMinutes(2);

        _cloudDownloadSizeTimeoutThreshold =
            cloudDownloadSizeTimeoutThreshold;
    }

    // ============================================================
    // CLOUD DOWNLOAD
    // ============================================================

    private async Task<CloudDownloadResult?> SafeDownloadToTempAsync(
        FileEntry file,
        string stagingDirectory,
        CancellationToken cancellationToken)
    {
        if (_cloudFileService == null)
            return null;

        bool largeFile =
            _cloudDownloadSizeTimeoutThreshold > 0 &&
            file.SizeBytes >= _cloudDownloadSizeTimeoutThreshold;

        for (int attempt = 1;
             attempt <= _cloudDownloadMaxRetries;
             attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                TimeSpan timeout = largeFile
                    ? TimeSpan.FromMinutes(10)
                    : _cloudDownloadAttemptTimeout;

                using CancellationTokenSource cts =
                    CancellationTokenSource.CreateLinkedTokenSource(
                        cancellationToken);

                cts.CancelAfter(timeout);

                CloudDownloadResult result =
                    await _cloudFileService.DownloadToTempAsync(
                        file,
                        stagingDirectory,
                        cts.Token);

                return result;
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch when (attempt < _cloudDownloadMaxRetries)
            {
                await Task.Delay(
                    TimeSpan.FromSeconds(2 * attempt),
                    cancellationToken);
            }
            catch
            {
                return null;
            }
        }

        return null;
    }

    // ============================================================
    // CSV EXPORT
    // ============================================================

    public async Task ExportToCsvAsync(
        IEnumerable<FileEntry> files,
        string filePath,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        StringBuilder sb = new();

        sb.AppendLine(
            "FileName,FullPath,FileType,SizeBytes," +
            "LastModified,IsCloudFile,IsOnDisk,DirectoryPath");

        foreach (FileEntry file in files)
        {
            cancellationToken.ThrowIfCancellationRequested();

            sb.AppendLine(string.Join(",",
                CsvEscape(file.FileName),
                CsvEscape(file.FullPath),
                CsvEscape(file.FileType),
                file.SizeBytes.ToString(CultureInfo.InvariantCulture),
                file.LastModified.ToString(
                    "o",
                    CultureInfo.InvariantCulture),
                file.IsCloudFile.ToString(
                    CultureInfo.InvariantCulture),
                file.IsOnDisk.ToString(
                    CultureInfo.InvariantCulture),
                CsvEscape(file.DirectoryPath)));
        }

        await File.WriteAllTextAsync(
            filePath,
            sb.ToString(),
            Encoding.UTF8,
            cancellationToken);
    }

    // ============================================================
    // JSON EXPORT
    // ============================================================

    public async Task ExportToJsonAsync(
        IEnumerable<FileEntry> files,
        string filePath,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        List<FileExportRecord> records =
            files.Select(f => new FileExportRecord(f)).ToList();

        string json =
            JsonSerializer.Serialize(records, JsonOptions);

        await File.WriteAllTextAsync(
            filePath,
            json,
            Encoding.UTF8,
            cancellationToken);
    }

    public async Task ExportDuplicatesToJsonAsync(
        IEnumerable<DuplicateGroup> groups,
        string filePath,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        List<DuplicateGroupExportRecord> records =
            groups.Select(g =>
                new DuplicateGroupExportRecord(g)).ToList();

        string json =
            JsonSerializer.Serialize(records, JsonOptions);

        await File.WriteAllTextAsync(
            filePath,
            json,
            Encoding.UTF8,
            cancellationToken);
    }

    // ============================================================
    // HASHING
    // ============================================================

    private static async Task<string> ComputeFileHashAsync(
        string path,
        CancellationToken cancellationToken)
    {
        using MD5 md5 = MD5.Create();

        await using FileStream stream = new(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            81920,
            true);

        byte[] hash =
            await md5.ComputeHashAsync(
                stream,
                cancellationToken);

        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    // ============================================================
    // EXPORT ORIGINAL FILES
    // ============================================================

    public async Task ExportOriginalsToFolderAsync(
        IEnumerable<DuplicateGroup> duplicateGroups,
        string sourceRoot,
        string destinationRoot,
        IProgress<ExportProgressInfo>? progress = null,
        IProgress<string>? currentFileProgress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceRoot);
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationRoot);

        List<FileEntry> originals =
            duplicateGroups
                .Select(g => g.OriginalFile)
                .Where(f =>
                    f != null &&
                    !string.IsNullOrWhiteSpace(f.FullPath))
                .Select(f => f!)
                .ToList();

        long processed = 0;

        foreach (FileEntry file in originals)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                string relativePath =
                    Path.GetRelativePath(
                        sourceRoot,
                        file.FullPath);

                string destinationPath =
                    Path.Combine(
                        destinationRoot,
                        relativePath);

                string? directory =
                    Path.GetDirectoryName(destinationPath);

                if (!string.IsNullOrWhiteSpace(directory))
                    Directory.CreateDirectory(directory);

                if (!File.Exists(destinationPath))
                {
                    await using FileStream sourceStream =
                        File.Open(
                            file.FullPath,
                            FileMode.Open,
                            FileAccess.Read,
                            FileShare.Read);

                    await using FileStream destinationStream =
                        File.Open(
                            destinationPath,
                            FileMode.CreateNew,
                            FileAccess.Write);

                    await sourceStream.CopyToAsync(
                        destinationStream,
                        cancellationToken);
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch
            {
                // Continue processing remaining files.
            }

            processed++;

            progress?.Report(new ExportProgressInfo
            {
                ProcessedFiles = processed,
                TotalFiles = originals.Count
            });

            currentFileProgress?.Report(file.FullPath);
        }
    }

    // ============================================================
    // EXPORT UNIQUE FILES
    // ============================================================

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

        HashSet<string> duplicatePaths = new(
            duplicateGroups
                .SelectMany(g => g.Files)
                .Select(f => f.FullPath),
            StringComparer.OrdinalIgnoreCase);

        List<FileEntry> uniqueFiles =
            files
                .Where(f =>
                    !duplicatePaths.Contains(f.FullPath))
                .GroupBy(
                    f => f.FullPath,
                    StringComparer.OrdinalIgnoreCase)
                .Select(g => g.First())
                .ToList();

        await CopyAllFilesToFolderAsync(
            uniqueFiles,
            sourceRoot,
            destinationRoot,
            progress,
            currentFileProgress,
            cancellationToken);
    }

    // ============================================================
    // EXPORT DEDUPLICATED LIBRARY
    // ============================================================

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

        List<DuplicateGroup> groups =
            duplicateGroups.ToList();

        HashSet<string> duplicatePaths = new(
            groups
                .SelectMany(g => g.Files)
                .Select(f => f.FullPath),
            StringComparer.OrdinalIgnoreCase);

        HashSet<string> originalPaths = new(
            groups
                .Where(g => g.OriginalFile != null)
                .Select(g => g.OriginalFile!.FullPath),
            StringComparer.OrdinalIgnoreCase);

        List<FileEntry> filesToCopy =
            files
                .Where(f =>
                    originalPaths.Contains(f.FullPath) ||
                    !duplicatePaths.Contains(f.FullPath))
                .GroupBy(
                    f => f.FullPath,
                    StringComparer.OrdinalIgnoreCase)
                .Select(g => g.First())
                .ToList();

        await CopyAllFilesToFolderAsync(
            filesToCopy,
            sourceRoot,
            destinationRoot,
            progress,
            currentFileProgress,
            cancellationToken);
    }

    // ============================================================
    // DELETE DUPLICATES
    // ============================================================

    public async Task<long> DeleteDuplicatesAsync(
        IEnumerable<DuplicateGroup> duplicateGroups,
        IProgress<ExportProgressInfo>? progress = null,
        IProgress<string>? currentFileProgress = null,
        CancellationToken cancellationToken = default)
    {
        List<FileEntry> toDelete =
            duplicateGroups
                .Where(g => g.HasIdentifiedOriginal)
                .SelectMany(g => g.DuplicateFiles)
                .Where(f =>
                    !string.IsNullOrWhiteSpace(f.FullPath))
                .ToList();

        long deleted = 0;
        long processed = 0;

        progress?.Report(new ExportProgressInfo
        {
            ProcessedFiles = 0,
            TotalFiles = toDelete.Count
        });

        foreach (FileEntry file in toDelete)
        {
            cancellationToken.ThrowIfCancellationRequested();

            currentFileProgress?.Report(file.FileName);

            if (File.Exists(file.FullPath))
            {
                File.Delete(file.FullPath);
                deleted++;
            }

            processed++;

            progress?.Report(new ExportProgressInfo
            {
                ProcessedFiles = processed,
                TotalFiles = toDelete.Count
            });
        }

        await Task.CompletedTask;

        return deleted;
    }

    // ============================================================
    // INCREMENTAL COPY
    // ============================================================

    // FILEVAULT_INCREMENTAL_CLOUD_V2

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

        string source = Path.GetFullPath(sourceRoot);
        string destination = Path.GetFullPath(destinationRoot);

        string sourcePrefix =
            Path.TrimEndingDirectorySeparator(source) +
            Path.DirectorySeparatorChar;

        if (string.Equals(
                Path.TrimEndingDirectorySeparator(source),
                Path.TrimEndingDirectorySeparator(destination),
                StringComparison.OrdinalIgnoreCase) ||
            destination.StartsWith(
                sourcePrefix,
                StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "Destination must not be inside source.");
        }

        List<FileEntry> fileList =
            files
                .Where(f =>
                    !string.IsNullOrWhiteSpace(f.FullPath))
                .GroupBy(
                    f => f.FullPath,
                    StringComparer.OrdinalIgnoreCase)
                .Select(g => g.First())
                .ToList();

        Directory.CreateDirectory(destination);

        long processed = 0;
        long copied = 0;
        long skipped = 0;

        List<string> failures = new();

        progress?.Report(new ExportProgressInfo
        {
            ProcessedFiles = 0,
            TotalFiles = fileList.Count
        });

        foreach (FileEntry file in fileList)
        {
            cancellationToken.ThrowIfCancellationRequested();

            string? stage = null;
            string? downloaded = null;
            bool ownsDownload = false;

            try
            {
                string relativePath =
                    Path.GetRelativePath(
                        source,
                        file.FullPath);

                if (Path.IsPathRooted(relativePath) ||
                    relativePath == ".." ||
                    relativePath.StartsWith(
                        ".." + Path.DirectorySeparatorChar,
                        StringComparison.Ordinal))
                {
                    throw new IOException(
                        $"File is outside source: {file.FullPath}");
                }

                string target =
                    Path.Combine(
                        destination,
                        relativePath);

                // ------------------------------------------------
                // INCREMENTAL CHECK
                // ------------------------------------------------

                if (File.Exists(target))
                {
                    FileInfo existingFile = new(target);

                    bool sameSize =
                        existingFile.Length == file.SizeBytes;

                    bool sameTimestamp =
                        Math.Abs(
                            (existingFile.LastWriteTimeUtc -
                             file.LastModified.ToUniversalTime())
                            .TotalSeconds) <= 2;

                    if (sameSize && sameTimestamp)
                    {
                        skipped++;
                        continue;
                    }
                }

                // ------------------------------------------------
                // DESTINATION STAGING
                // ------------------------------------------------

                string directory =
                    Path.GetDirectoryName(target)!;

                Directory.CreateDirectory(directory);

                stage = Path.Combine(
                    directory,
                    ".filevault-" +
                    Guid.NewGuid().ToString("N") +
                    ".partial");

                string inputPath = file.FullPath;

                // ------------------------------------------------
                // CLOUD FILE HANDLING
                // ------------------------------------------------

                if (file.IsCloudFile && !file.IsOnDisk)
                {
                    // FIX FOR ORIGINAL LINE 616:
                    // Do not assign to the readonly field.

                    if (_cloudFileService == null)
                    {
                        throw new InvalidOperationException(
                            "Cloud download service is not configured. " +
                            "Register ICloudFileService before " +
                            "copying cloud-only files.");
                    }

                    // Download into destination directory,
                    // not the Windows temporary directory.

                    CloudDownloadResult? downloadResult =
                        await SafeDownloadToTempAsync(
                            file,
                            directory,
                            cancellationToken);

                    if (downloadResult == null ||
                        string.IsNullOrWhiteSpace(
                            downloadResult.LocalPath) ||
                        !File.Exists(downloadResult.LocalPath))
                    {
                        throw new IOException(
                            $"Cloud download failed: {file.FullPath}");
                    }

                    inputPath = downloadResult.LocalPath;
                    downloaded = downloadResult.LocalPath;
                    ownsDownload = downloadResult.DownloadedNow;

                    // Verify cloud staging remains
                    // on the destination drive.

                    string downloadFull =
                        Path.GetFullPath(inputPath);

                    string destinationRootPath =
                        Path.GetPathRoot(destination)!;

                    if (!downloadFull.StartsWith(
                            destinationRootPath,
                            StringComparison.OrdinalIgnoreCase))
                    {
                        throw new IOException(
                            "Cloud adapter staged content " +
                            "outside destination drive.");
                    }
                }

                // ------------------------------------------------
                // COPY TO PARTIAL FILE
                // ------------------------------------------------

                await using (FileStream input = new(
                    inputPath,
                    FileMode.Open,
                    FileAccess.Read,
                    FileShare.Read,
                    81920,
                    true))
                await using (FileStream output = new(
                    stage,
                    FileMode.CreateNew,
                    FileAccess.Write,
                    FileShare.None,
                    81920,
                    true))
                {
                    await input.CopyToAsync(
                        output,
                        cancellationToken);
                }

                cancellationToken.ThrowIfCancellationRequested();

                // ------------------------------------------------
                // VERIFY FILE SIZE
                // ------------------------------------------------

                FileInfo stagedFile = new(stage);

                if (stagedFile.Length != file.SizeBytes)
                {
                    throw new IOException(
                        $"Size verification failed for " +
                        $"{file.FullPath}. " +
                        $"Expected {file.SizeBytes}, " +
                        $"received {stagedFile.Length}.");
                }

                File.SetLastWriteTimeUtc(
                    stage,
                    file.LastModified.ToUniversalTime());

                // ------------------------------------------------
                // COMMIT COMPLETED FILE
                // ------------------------------------------------

                if (File.Exists(target))
                {
                    string backup = Path.Combine(
                        directory,
                        ".filevault-" +
                        Guid.NewGuid().ToString("N") +
                        ".backup");

                    File.Replace(
                        stage,
                        target,
                        backup);

                    stage = null;

                    try
                    {
                        File.Delete(backup);
                    }
                    catch
                    {
                        // Preserve backup if cleanup fails.
                    }
                }
                else
                {
                    File.Move(stage, target);
                    stage = null;
                }

                copied++;
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                failures.Add(
                    $"{file.FullPath}: {ex.Message}");
            }
            finally
            {
                // ------------------------------------------------
                // CLEAN UP PARTIAL FILE
                // ------------------------------------------------

                if (stage != null)
                {
                    try
                    {
                        File.Delete(stage);
                    }
                    catch
                    {
                        // Best-effort cleanup.
                    }
                }

                // ------------------------------------------------
                // CLEAN UP CLOUD DOWNLOAD
                // ------------------------------------------------

                if (ownsDownload &&
                    downloaded != null &&
                    _cloudFileService != null)
                {
                    try
                    {
                        await _cloudFileService
                            .TryDeleteLocalCopyAsync(
                                downloaded,
                                CancellationToken.None);
                    }
                    catch
                    {
                        // Best-effort cleanup.
                    }
                }

                processed++;

                currentFileProgress?.Report(
                    file.FullPath);

                progress?.Report(new ExportProgressInfo
                {
                    ProcessedFiles = processed,
                    TotalFiles = fileList.Count
                });
            }
        }

        cancellationToken.ThrowIfCancellationRequested();

        // --------------------------------------------------------
        // REPORT FAILURES
        // --------------------------------------------------------

        if (failures.Count > 0)
        {
            throw new IOException(
                $"Copied {copied}, " +
                $"skipped unchanged {skipped}, " +
                $"failed {failures.Count}:\n" +
                string.Join(
                    "\n",
                    failures.Take(30)));
        }
    }

    // ============================================================
    // HELPERS
    // ============================================================

    private static string CsvEscape(string value)
    {
        return value.Contains(',') ||
               value.Contains('"') ||
               value.Contains('\n')
            ? $"\"{value.Replace("\"", "\"\"")}\""
            : value;
    }

    private static string GetCollisionSafeDestinationPath(
        string destinationPath)
    {
        if (!File.Exists(destinationPath))
            return destinationPath;

        string directory =
            Path.GetDirectoryName(destinationPath)
            ?? string.Empty;

        string name =
            Path.GetFileNameWithoutExtension(destinationPath);

        string extension =
            Path.GetExtension(destinationPath);

        return Path.Combine(
            directory,
            $"{name}-{Guid.NewGuid():N}{extension}");
    }

    // ============================================================
    // SERIALISATION RECORDS
    // ============================================================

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
        public FileExportRecord(FileEntry file) : this(
            file.FileName,
            file.FullPath,
            file.FileType,
            file.SizeBytes,
            file.LastModified,
            file.IsCloudFile,
            file.IsOnDisk,
            file.DirectoryPath)
        {
        }
    }

    private sealed record DuplicateGroupExportRecord(
        string FileHash,
        long FileSizeBytes,
        long WastedSpaceBytes,
        int FileCount,
        string? OriginalFilePath,
        List<string> DuplicateFilePaths)
    {
        public DuplicateGroupExportRecord(
            DuplicateGroup group) : this(
            group.FileHash,
            group.FileSizeBytes,
            group.WastedSpaceBytes,
            group.Files.Count,
            group.OriginalFile?.FullPath,
            group.DuplicateFiles
                .Select(f => f.FullPath)
                .ToList())
        {
        }
    }
}