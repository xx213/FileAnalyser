using FileVault.Data.Models;
using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace FileVault.Core.Services;

/// <summary>
/// Exports scan results and duplicate groups to CSV and JSON formats.
/// </summary>
public class ExportService : IExportService
{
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
        IProgress<int>? progress = null,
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

        int total = originals.Count;
        int processed = 0;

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
            progress?.Report(processed * 100 / total);
        }
        progress?.Report(100);
    }

    /// <inheritdoc />
    public async Task ExportDeduplicatedLibraryToFolderAsync(
        IEnumerable<FileEntry> files,
        IEnumerable<DuplicateGroup> duplicateGroups,
        string sourceRoot,
        string destinationRoot,
        IProgress<int>? progress = null,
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
            progress?.Report(100);
            return;
        }

        int processed = 0;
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
            progress?.Report(processed * 100 / filesToCopy.Count);
        }

        progress?.Report(100);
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
}
