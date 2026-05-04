using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using FileVault.Data.Models;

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

        var sb = new StringBuilder();
        sb.AppendLine("FileName,FullPath,FileType,SizeBytes,LastModified,IsCloudFile,IsOnDisk,DirectoryPath");

        foreach (var f in files)
        {
            cancellationToken.ThrowIfCancellationRequested();
            sb.AppendLine(string.Join(",",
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

        var records = files.Select(f => new FileExportRecord(f)).ToList();
        var json = JsonSerializer.Serialize(records, JsonOptions);
        await File.WriteAllTextAsync(filePath, json, Encoding.UTF8, cancellationToken);
    }

    /// <inheritdoc />
    public async Task ExportDuplicatesToJsonAsync(
        IEnumerable<DuplicateGroup> groups,
        string filePath,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);

        var records = groups.Select(g => new DuplicateGroupExportRecord(g)).ToList();
        var json = JsonSerializer.Serialize(records, JsonOptions);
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
            throw new ArgumentException("Source and destination roots must be provided.");

        var originals = duplicateGroups
            .Select(g => g.OriginalFile)
            .Where(f => f != null && !string.IsNullOrWhiteSpace(f.FullPath))
            .ToList();

        int total = originals.Count;
        int processed = 0;

        foreach (var file in originals)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (file == null) continue;
            try
            {
                var relPath = Path.GetRelativePath(sourceRoot, file.FullPath);
                var destPath = Path.Combine(destinationRoot, relPath);
                var destDir = Path.GetDirectoryName(destPath);
                if (!Directory.Exists(destDir))
                    Directory.CreateDirectory(destDir!);
                if (!File.Exists(destPath))
                {
                    using var sourceStream = File.Open(file.FullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
                    using var destStream = File.Open(destPath, FileMode.CreateNew, FileAccess.Write);
                    await sourceStream.CopyToAsync(destStream, cancellationToken);
                }
                // else: skip or log warning (file exists)
            }
            catch (Exception)
            {
                // Optionally log or collect errors for reporting
            }
            processed++;
            progress?.Report((processed * 100) / total);
        }
        progress?.Report(100);
    }

    // ── helpers ───────────────────────────────────────────────────────────────

    private static string CsvEscape(string value)
    {
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n'))
            return $"\"{value.Replace("\"", "\"\"")}\"";
        return value;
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
            f.LastModified, f.IsCloudFile, f.IsOnDisk, f.DirectoryPath) { }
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
            g.DuplicateFiles.Select(f => f.FullPath).ToList()) { }
    }
}
