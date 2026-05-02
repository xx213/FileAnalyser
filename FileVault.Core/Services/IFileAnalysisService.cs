using FileVault.Data.Models;

namespace FileVault.Core.Services;

/// <summary>
/// Service for analyzing file statistics and generating insights from file collections.
/// Provides comprehensive statistics about file sizes, types, and distribution.
/// </summary>
public interface IFileAnalysisService
{
    /// <summary>
    /// Analyzes a collection of files to generate comprehensive statistics.
    /// </summary>
    /// <param name="files">Collection of files to analyze.</param>
    /// <param name="progress">Progress callback for real-time updates (optional).</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns>Detailed file statistics including size, type, and distribution data.</returns>
    Task<FileStatistics> AnalyzeFilesAsync(
        IEnumerable<FileEntry> files,
        IProgress<int>? progress = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets statistics broken down by file type.
    /// </summary>
    /// <param name="files">Collection of files to analyze.</param>
    /// <returns>Dictionary mapping file extension to statistics.</returns>
    Task<Dictionary<string, FileTypeStatistics>> GetStatisticsByTypeAsync(
        IEnumerable<FileEntry> files,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Formats bytes into human-readable size (B, KB, MB, GB, TB).
    /// </summary>
    /// <param name="bytes">Number of bytes.</param>
    /// <returns>Formatted string (e.g., "2.5 GB").</returns>
    string FormatFileSize(long bytes);

    /// <summary>
    /// Gets the top N largest files in a collection.
    /// </summary>
    /// <param name="files">Collection of files to analyze.</param>
    /// <param name="count">Number of top files to return.</param>
    /// <returns>List of largest files, sorted descending by size.</returns>
    List<FileEntry> GetLargestFiles(IEnumerable<FileEntry> files, int count = 10);

    /// <summary>
    /// Categorizes files by size ranges.
    /// </summary>
    /// <param name="files">Collection of files to categorize.</param>
    /// <returns>Dictionary mapping size range to file count and total bytes.</returns>
    Dictionary<string, SizeRangeStatistics> GetSizeRanges(IEnumerable<FileEntry> files);
}

/// <summary>
/// Comprehensive statistics about a file collection.
/// </summary>
public class FileStatistics
{
    /// <summary>Total number of files analyzed.</summary>
    public int TotalFileCount { get; set; }

    /// <summary>Total bytes used by all files.</summary>
    public long TotalBytes { get; set; }

    /// <summary>Average file size in bytes.</summary>
    public long AverageFileSize { get; set; }

    /// <summary>Median file size in bytes.</summary>
    public long MedianFileSize { get; set; }

    /// <summary>Smallest file size in bytes.</summary>
    public long MinFileSize { get; set; }

    /// <summary>Largest file size in bytes.</summary>
    public long MaxFileSize { get; set; }

    /// <summary>Number of unique file extensions.</summary>
    public int UniqueFileTypes { get; set; }

    /// <summary>Number of cloud files detected.</summary>
    public int CloudFileCount { get; set; }

    /// <summary>Total bytes in cloud files.</summary>
    public long CloudFileTotalBytes { get; set; }

    /// <summary>Number of files not on disk (cloud-only).</summary>
    public int NotOnDiskCount { get; set; }

    /// <summary>Standard deviation of file sizes (for distribution analysis).</summary>
    public double FileSizeStandardDeviation { get; set; }

    /// <summary>File types by frequency (extension -> count).</summary>
    public Dictionary<string, int> FileTypeFrequency { get; set; } = new();

    /// <summary>Most common file extension.</summary>
    public string? MostCommonFileType { get; set; }

    /// <summary>Percentage of total bytes used by largest files (top 10%).</summary>
    public double LargeFilesPercentage { get; set; }

    /// <summary>Human-readable total bytes (e.g., "2.5 GB").</summary>
    public string FormattedTotalBytes { get; set; } = string.Empty;

    /// <summary>Human-readable average file size.</summary>
    public string FormattedAverageFileSize { get; set; } = string.Empty;

    /// <summary>Human-readable largest file size.</summary>
    public string FormattedMaxFileSize { get; set; } = string.Empty;
}

/// <summary>
/// Statistics for a specific file type.
/// </summary>
public class FileTypeStatistics
{
    /// <summary>File extension (e.g., ".pdf").</summary>
    public string Extension { get; set; } = string.Empty;

    /// <summary>Number of files with this extension.</summary>
    public int FileCount { get; set; }

    /// <summary>Total bytes used by files with this extension.</summary>
    public long TotalBytes { get; set; }

    /// <summary>Average file size for this type.</summary>
    public long AverageFileSize { get; set; }

    /// <summary>Largest file of this type.</summary>
    public long LargestFileSize { get; set; }

    /// <summary>Percentage of total files this type represents.</summary>
    public double PercentageOfTotal { get; set; }

    /// <summary>Human-readable total bytes for this type.</summary>
    public string FormattedTotalBytes { get; set; } = string.Empty;
}

/// <summary>
/// Statistics for files in a size range.
/// </summary>
public class SizeRangeStatistics
{
    /// <summary>Range label (e.g., "1-10 MB").</summary>
    public string RangeLabel { get; set; } = string.Empty;

    /// <summary>Number of files in this range.</summary>
    public int FileCount { get; set; }

    /// <summary>Total bytes used by files in this range.</summary>
    public long TotalBytes { get; set; }

    /// <summary>Percentage of files in this range.</summary>
    public double PercentageOfFiles { get; set; }

    /// <summary>Percentage of total bytes in this range.</summary>
    public double PercentageOfBytes { get; set; }
}
