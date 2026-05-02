using FileVault.Data.Models;

namespace FileVault.Core.Services;

/// <summary>
/// Service for filtering and searching file collections based on various criteria.
/// Supports extension, size, date, name, and cloud status filters.
/// </summary>
public interface IFilterService
{
    /// <summary>
    /// Applies all active filters to a file collection asynchronously.
    /// </summary>
    /// <param name="files">Collection of files to filter.</param>
    /// <param name="filterCriteria">Filter criteria to apply.</param>
    /// <param name="progress">Progress callback for real-time updates (optional).</param>
    /// <param name="cancellationToken">Token to cancel the operation.</param>
    /// <returns>Filtered list of files matching all criteria.</returns>
    Task<List<FileEntry>> ApplyFiltersAsync(
        IEnumerable<FileEntry> files,
        FilterCriteria filterCriteria,
        IProgress<int>? progress = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Searches files by name pattern (supports wildcards and case-insensitive matching).
    /// </summary>
    /// <param name="files">Collection of files to search.</param>
    /// <param name="searchPattern">Name pattern (e.g., "*.txt", "*report*").</param>
    /// <returns>Files matching the pattern.</returns>
    List<FileEntry> SearchByName(IEnumerable<FileEntry> files, string searchPattern);

    /// <summary>
    /// Filters files by size range.
    /// </summary>
    /// <param name="files">Collection of files to filter.</param>
    /// <param name="minSizeBytes">Minimum size (inclusive), or null for no minimum.</param>
    /// <param name="maxSizeBytes">Maximum size (inclusive), or null for no maximum.</param>
    /// <returns>Files within the size range.</returns>
    List<FileEntry> FilterBySize(IEnumerable<FileEntry> files, long? minSizeBytes = null, long? maxSizeBytes = null);

    /// <summary>
    /// Filters files by modification date range.
    /// </summary>
    /// <param name="files">Collection of files to filter.</param>
    /// <param name="fromDate">Start date (inclusive), or null for no start.</param>
    /// <param name="toDate">End date (inclusive), or null for no end.</param>
    /// <returns>Files within the date range.</returns>
    List<FileEntry> FilterByDate(IEnumerable<FileEntry> files, DateTime? fromDate = null, DateTime? toDate = null);

    /// <summary>
    /// Filters files by extension.
    /// </summary>
    /// <param name="files">Collection of files to filter.</param>
    /// <param name="extensions">File extensions to include (e.g., ".txt", ".pdf").</param>
    /// <param name="includeMode">If true, include matching extensions; if false, exclude them.</param>
    /// <returns>Files matching the extension criteria.</returns>
    List<FileEntry> FilterByExtension(IEnumerable<FileEntry> files, IEnumerable<string> extensions, bool includeMode = true);

    /// <summary>
    /// Filters files by cloud status.
    /// </summary>
    /// <param name="files">Collection of files to filter.</param>
    /// <param name="cloudOnly">If true, return only cloud files; if false, only local files.</param>
    /// <returns>Files matching the cloud status criteria.</returns>
    List<FileEntry> FilterByCloudStatus(IEnumerable<FileEntry> files, bool cloudOnly);

    /// <summary>
    /// Filters files by on-disk status.
    /// </summary>
    /// <param name="files">Collection of files to filter.</param>
    /// <param name="onDiskOnly">If true, return only files on disk; if false, only files not on disk.</param>
    /// <returns>Files matching the on-disk status criteria.</returns>
    List<FileEntry> FilterByDiskStatus(IEnumerable<FileEntry> files, bool onDiskOnly);
}

/// <summary>
/// Criteria for filtering files.
/// All criteria are combined with AND logic (all must match).
/// </summary>
public class FilterCriteria
{
    /// <summary>Name search pattern (e.g., "*.txt", "*report*").</summary>
    public string? NamePattern { get; set; }

    /// <summary>Minimum file size in bytes (inclusive).</summary>
    public long? MinSizeBytes { get; set; }

    /// <summary>Maximum file size in bytes (inclusive).</summary>
    public long? MaxSizeBytes { get; set; }

    /// <summary>File modified from date (inclusive).</summary>
    public DateTime? FromDate { get; set; }

    /// <summary>File modified to date (inclusive).</summary>
    public DateTime? ToDate { get; set; }

    /// <summary>Extensions to include (e.g., ".txt", ".pdf").</summary>
    public List<string> IncludeExtensions { get; set; } = new();

    /// <summary>Extensions to exclude (e.g., ".tmp", ".cache").</summary>
    public List<string> ExcludeExtensions { get; set; } = new();

    /// <summary>If true, only include cloud files.</summary>
    public bool CloudFilesOnly { get; set; }

    /// <summary>If true, only include local (non-cloud) files.</summary>
    public bool LocalFilesOnly { get; set; }

    /// <summary>If true, only include files on disk.</summary>
    public bool OnDiskOnly { get; set; }

    /// <summary>If true, only include files not on disk.</summary>
    public bool NotOnDiskOnly { get; set; }

    /// <summary>
    /// Validates filter criteria for logical consistency.
    /// </summary>
    /// <param name="errorMessage">Description of validation error, if any.</param>
    /// <returns>True if criteria is valid.</returns>
    public bool Validate(out string errorMessage)
    {
        errorMessage = string.Empty;

        // Check for conflicting size criteria
        if (MinSizeBytes.HasValue && MaxSizeBytes.HasValue && MinSizeBytes > MaxSizeBytes)
        {
            errorMessage = "MinSizeBytes cannot be greater than MaxSizeBytes";
            return false;
        }

        // Check for conflicting date criteria
        if (FromDate.HasValue && ToDate.HasValue && FromDate > ToDate)
        {
            errorMessage = "FromDate cannot be after ToDate";
            return false;
        }

        // Check for conflicting cloud status criteria
        if (CloudFilesOnly && LocalFilesOnly)
        {
            errorMessage = "Cannot filter for both cloud-only and local-only files";
            return false;
        }

        // Check for conflicting disk status criteria
        if (OnDiskOnly && NotOnDiskOnly)
        {
            errorMessage = "Cannot filter for both on-disk and not-on-disk files";
            return false;
        }

        return true;
    }

    /// <summary>
    /// Returns true if any filters are active.
    /// </summary>
    public bool HasActiveFilters =>
        !string.IsNullOrWhiteSpace(NamePattern) ||
        MinSizeBytes.HasValue ||
        MaxSizeBytes.HasValue ||
        FromDate.HasValue ||
        ToDate.HasValue ||
        IncludeExtensions.Count > 0 ||
        ExcludeExtensions.Count > 0 ||
        CloudFilesOnly ||
        LocalFilesOnly ||
        OnDiskOnly ||
        NotOnDiskOnly;
}

/// <summary>
/// Filter result with metadata about the filtering operation.
/// </summary>
public class FilterResult
{
    /// <summary>Filtered files matching all criteria.</summary>
    public List<FileEntry> Files { get; set; } = new();

    /// <summary>Total files before filtering.</summary>
    public int OriginalCount { get; set; }

    /// <summary>Files after filtering.</summary>
    public int FilteredCount { get; set; }

    /// <summary>Number of files excluded by filtering.</summary>
    public int ExcludedCount => OriginalCount - FilteredCount;

    /// <summary>Percentage of files retained.</summary>
    public double RetentionPercentage =>
        OriginalCount > 0 ? (FilteredCount / (double)OriginalCount) * 100 : 100;

    /// <summary>When the filter was applied.</summary>
    public DateTime AppliedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Total bytes in filtered results.</summary>
    public long TotalBytes { get; set; }

    /// <summary>Human-readable total bytes (e.g., "2.5 GB").</summary>
    public string FormattedTotalBytes { get; set; } = string.Empty;
}
