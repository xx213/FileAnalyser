using System.Text.RegularExpressions;
using FileVault.Data.Models;

namespace FileVault.Core.Services;

/// <summary>
/// Implementation of filter service for file collections.
/// Provides comprehensive filtering and searching capabilities.
/// </summary>
public class FilterService : IFilterService
{
    private const long Kb = 1024;
    private const long Mb = Kb * 1024;
    private const long Gb = Mb * 1024;
    private const long Tb = Gb * 1024;

    /// <summary>
    /// Applies all active filters to a file collection asynchronously.
    /// </summary>
    public async Task<List<FileEntry>> ApplyFiltersAsync(
        IEnumerable<FileEntry> files,
        FilterCriteria filterCriteria,
        IProgress<int>? progress = null,
        CancellationToken cancellationToken = default)
    {
        if (!filterCriteria.Validate(out var errorMessage))
            throw new ArgumentException($"Invalid filter criteria: {errorMessage}");

        var fileList = files.ToList();

        if (fileList.Count == 0)
            return new List<FileEntry>();

        if (!filterCriteria.HasActiveFilters)
            return fileList;

        var result = new List<FileEntry>();
        var processedCount = 0;

        foreach (var file in fileList)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (MatchesAllCriteria(file, filterCriteria))
            {
                result.Add(file);
            }

            processedCount++;
            progress?.Report((processedCount * 100) / fileList.Count);

            await Task.Yield();
        }

        progress?.Report(100);

        return result;
    }

    /// <summary>
    /// Searches files by name pattern.
    /// </summary>
    public List<FileEntry> SearchByName(IEnumerable<FileEntry> files, string searchPattern)
    {
        if (string.IsNullOrWhiteSpace(searchPattern))
            return files.ToList();

        // Convert wildcard pattern to regex
        var regexPattern = WildcardToRegex(searchPattern);

        return files
            .Where(f => Regex.IsMatch(f.FileName, regexPattern, RegexOptions.IgnoreCase))
            .ToList();
    }

    /// <summary>
    /// Filters files by size range.
    /// </summary>
    public List<FileEntry> FilterBySize(IEnumerable<FileEntry> files, long? minSizeBytes = null, long? maxSizeBytes = null)
    {
        return files
            .Where(f =>
            {
                if (minSizeBytes.HasValue && f.SizeBytes < minSizeBytes)
                    return false;

                if (maxSizeBytes.HasValue && f.SizeBytes > maxSizeBytes)
                    return false;

                return true;
            })
            .ToList();
    }

    /// <summary>
    /// Filters files by modification date range.
    /// </summary>
    public List<FileEntry> FilterByDate(IEnumerable<FileEntry> files, DateTime? fromDate = null, DateTime? toDate = null)
    {
        return files
            .Where(f =>
            {
                if (fromDate.HasValue && f.LastModified < fromDate)
                    return false;

                if (toDate.HasValue && f.LastModified > toDate)
                    return false;

                return true;
            })
            .ToList();
    }

    /// <summary>
    /// Filters files by extension.
    /// </summary>
    public List<FileEntry> FilterByExtension(IEnumerable<FileEntry> files, IEnumerable<string> extensions, bool includeMode = true)
    {
        var extensionList = extensions
            .Select(e => e.StartsWith(".") ? e.ToLowerInvariant() : $".{e.ToLowerInvariant()}")
            .ToList();

        if (extensionList.Count == 0)
            return files.ToList();

        return files
            .Where(f =>
            {
                var fileExt = Path.GetExtension(f.FileName).ToLowerInvariant();
                var matches = extensionList.Any(e => e.Equals(fileExt, StringComparison.OrdinalIgnoreCase));
                return includeMode ? matches : !matches;
            })
            .ToList();
    }

    /// <summary>
    /// Filters files by cloud status.
    /// </summary>
    public List<FileEntry> FilterByCloudStatus(IEnumerable<FileEntry> files, bool cloudOnly)
    {
        return files
            .Where(f => cloudOnly ? f.IsCloudFile : !f.IsCloudFile)
            .ToList();
    }

    /// <summary>
    /// Filters files by on-disk status.
    /// </summary>
    public List<FileEntry> FilterByDiskStatus(IEnumerable<FileEntry> files, bool onDiskOnly)
    {
        return files
            .Where(f => onDiskOnly ? f.IsOnDisk : !f.IsOnDisk)
            .ToList();
    }

    /// <summary>
    /// Checks if a file matches all active filter criteria.
    /// </summary>
    private static bool MatchesAllCriteria(FileEntry file, FilterCriteria criteria)
    {
        // Check name pattern
        if (!string.IsNullOrWhiteSpace(criteria.NamePattern))
        {
            var regexPattern = WildcardToRegex(criteria.NamePattern);
            if (!Regex.IsMatch(file.FileName, regexPattern, RegexOptions.IgnoreCase))
                return false;
        }

        // Check size range
        if (criteria.MinSizeBytes.HasValue && file.SizeBytes < criteria.MinSizeBytes)
            return false;

        if (criteria.MaxSizeBytes.HasValue && file.SizeBytes > criteria.MaxSizeBytes)
            return false;

        // Check date range
        if (criteria.FromDate.HasValue && file.LastModified < criteria.FromDate)
            return false;

        if (criteria.ToDate.HasValue && file.LastModified > criteria.ToDate)
            return false;

        // Check include extensions
        if (criteria.IncludeExtensions.Count > 0)
        {
            var fileExt = Path.GetExtension(file.FileName).ToLowerInvariant();
            var matches = criteria.IncludeExtensions.Any(e =>
                e.Equals(fileExt, StringComparison.OrdinalIgnoreCase) ||
                e.Equals(fileExt.TrimStart('.'), StringComparison.OrdinalIgnoreCase)
            );
            if (!matches)
                return false;
        }

        // Check exclude extensions
        if (criteria.ExcludeExtensions.Count > 0)
        {
            var fileExt = Path.GetExtension(file.FileName).ToLowerInvariant();
            var matches = criteria.ExcludeExtensions.Any(e =>
                e.Equals(fileExt, StringComparison.OrdinalIgnoreCase) ||
                e.Equals(fileExt.TrimStart('.'), StringComparison.OrdinalIgnoreCase)
            );
            if (matches)
                return false;
        }

        // Check cloud status
        if (criteria.CloudFilesOnly && !file.IsCloudFile)
            return false;

        if (criteria.LocalFilesOnly && file.IsCloudFile)
            return false;

        // Check disk status
        if (criteria.OnDiskOnly && !file.IsOnDisk)
            return false;

        if (criteria.NotOnDiskOnly && file.IsOnDisk)
            return false;

        return true;
    }

    /// <summary>
    /// Converts a wildcard pattern to a regex pattern.
    /// Supports * (any characters) and ? (single character).
    /// </summary>
    private static string WildcardToRegex(string pattern)
    {
        var regexPattern = Regex.Escape(pattern)
            .Replace(@"\*", ".*")
            .Replace(@"\?", ".");

        return $"^{regexPattern}$";
    }
}
