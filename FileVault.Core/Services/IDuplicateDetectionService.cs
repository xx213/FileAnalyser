using FileVault.Data.Models;

namespace FileVault.Core.Services;

/// <summary>
/// Detailed progress information for duplicate detection.
/// </summary>
public sealed class DuplicateDetectionProgressInfo
{
    /// <summary>Total candidate files participating in duplicate analysis.</summary>
    public long TotalCandidateFiles { get; init; }

    /// <summary>Files processed so far.</summary>
    public long ProcessedFiles { get; init; }

    /// <summary>Total number of size groups with more than one file.</summary>
    public long TotalGroups { get; init; }

    /// <summary>Number of size groups fully processed so far.</summary>
    public long ProcessedGroups { get; init; }

    /// <summary>The size, in bytes, of the group currently being processed.</summary>
    public long CurrentGroupSizeBytes { get; init; }

    /// <summary>The number of files in the group currently being processed.</summary>
    public long CurrentGroupFileCount { get; init; }

    /// <summary>How many files in the current group have been processed so far.</summary>
    public long CurrentGroupProcessedFiles { get; init; }

    /// <summary>A short phase label such as quick identify or full hash.</summary>
    public string Phase { get; init; } = string.Empty;

    /// <summary>Percentage complete across all candidate files.</summary>
    public int Percentage => TotalCandidateFiles <= 0 ? 100 : (int)(ProcessedFiles * 100 / TotalCandidateFiles);
}

/// <summary>
/// Service for detecting duplicate files based on content hash and file properties.
/// Uses MD5 hashing for efficient duplicate detection.
/// </summary>
public interface IDuplicateDetectionService
{
    /// <summary>
    /// Detects duplicate files in the provided collection.
    /// Duplicates are identified by file size and content hash.
    /// </summary>
    /// <param name="files">Collection of files to analyze for duplicates.</param>
    /// <param name="options">Detection options (null = use defaults).</param>
    /// <param name="progress">Progress callback for real-time updates (optional).</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns>A list of duplicate groups, each containing files with identical content.</returns>
    Task<List<DuplicateGroup>> DetectDuplicatesAsync(
        IEnumerable<FileEntry> files,
        DuplicateDetectionOptions? options = null,
        IProgress<DuplicateDetectionProgressInfo>? progress = null,
        CancellationToken cancellationToken = default,
        DuplicateDetectionStrategy? strategy = null);

    /// <summary>
    /// Calculates the MD5 hash of a file.
    /// Used for identifying duplicate content.
    /// </summary>
    /// <param name="filePath">Path to the file.</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns>The MD5 hash as a hex string.</returns>
    /// <exception cref="System.IO.FileNotFoundException">Thrown when the file does not exist.</exception>
    /// <exception cref="UnauthorizedAccessException">Thrown when access to the file is denied.</exception>
    Task<string> CalculateFileHashAsync(
        string filePath,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets statistics about detected duplicates.
    /// </summary>
    /// <param name="duplicateGroups">List of duplicate groups to analyze.</param>
    /// <returns>Statistics including total duplicate count and space wasted.</returns>
    DuplicateStatistics GetDuplicateStatistics(List<DuplicateGroup> duplicateGroups);
}

/// <summary>
/// Represents a group of duplicate files (same content).
/// </summary>
public class DuplicateGroup
{
    /// <summary>MD5 hash of the duplicate files.</summary>
    public string FileHash { get; set; } = string.Empty;

    /// <summary>Size of each file in the group (in bytes).</summary>
    public long FileSizeBytes { get; set; }

    /// <summary>Files that are duplicates of each other.</summary>
    public List<FileEntry> Files { get; set; } = [];

    /// <summary>The original file (earliest created, or first alphabetically).</summary>
    public FileEntry? OriginalFile { get; set; }

    /// <summary>
    /// Indicates whether this group is only a quick prefilter candidate and has not yet been fully confirmed by content-based comparison.
    /// </summary>
    public bool IsQuickPrefilterCandidate { get; set; }

    /// <summary>
    /// Indicates whether this group has been fully confirmed by downloaded/content-based comparison.
    /// </summary>
    public bool IsFullyConfirmed { get; set; }

    /// <summary>Indicates if original file was successfully identified.</summary>
    public bool HasIdentifiedOriginal => OriginalFile != null;

    /// <summary>Gets only the duplicate files (excluding the original).</summary>
    public List<FileEntry> DuplicateFiles
    {
        get
        {
            return OriginalFile == null ? Files : Files.Where(f => f.Id != OriginalFile.Id).ToList();
        }
    }

    /// <summary>Total space used by this duplicate group (excluding first instance).</summary>
    public long WastedSpaceBytes => FileSizeBytes * (Files.Count - 1);

    /// <summary>Number of duplicate instances (excluding original).</summary>
    public int DuplicateCount => Files.Count - 1;
}

/// <summary>
/// Statistics about duplicate files detected in a scan.
/// </summary>
public class DuplicateStatistics
{
    /// <summary>Total number of duplicate groups found.</summary>
    public int TotalDuplicateGroups { get; set; }

    /// <summary>Total number of duplicate files (excluding originals).</summary>
    public int TotalDuplicateFiles { get; set; }

    /// <summary>Total space wasted by duplicates (in bytes).</summary>
    public long TotalWastedSpaceBytes { get; set; }

    /// <summary>Largest duplicate group by file count.</summary>
    public int LargestGroupSize { get; set; }

    /// <summary>Percentage of files that are duplicates.</summary>
    public double DuplicatePercentage { get; set; }

    /// <summary>Human-readable wasted space (e.g., "2.5 GB").</summary>
    public string FormattedWastedSpace
    {
        get
        {
            const long kb = 1024;
            const long mb = kb * 1024;
            const long gb = mb * 1024;

            return TotalWastedSpaceBytes >= gb
                ? $"{TotalWastedSpaceBytes / (double)gb:F2} GB"
                : TotalWastedSpaceBytes >= mb
                ? $"{TotalWastedSpaceBytes / (double)mb:F2} MB"
                : TotalWastedSpaceBytes >= kb ? $"{TotalWastedSpaceBytes / (double)kb:F2} KB" : $"{TotalWastedSpaceBytes} Bytes";
        }
    }
}
