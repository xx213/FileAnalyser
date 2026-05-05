using FileVault.Data.Models;
using System.Text.RegularExpressions;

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
        if (!filterCriteria.Validate(out string? errorMessage))
        {
            throw new ArgumentException($"Invalid filter criteria: {errorMessage}");
        }

        List<FileEntry> fileList = files.ToList();

        if (fileList.Count == 0)
        {
            return [];
        }

        if (!filterCriteria.HasActiveFilters)
        {
            return fileList;
        }

        List<FileEntry> result = [];
        int processedCount = 0;

        foreach (FileEntry file in fileList)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (MatchesAllCriteria(file, filterCriteria))
            {
                result.Add(file);
            }

            processedCount++;
            progress?.Report(processedCount * 100 / fileList.Count);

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
        {
            return files.ToList();
        }

        // Convert wildcard pattern to regex
        string regexPattern = WildcardToRegex(searchPattern);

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
                return (!minSizeBytes.HasValue || !(f.SizeBytes < minSizeBytes)) && (!maxSizeBytes.HasValue || !(f.SizeBytes > maxSizeBytes));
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
                return (!fromDate.HasValue || !(f.LastModified < fromDate)) && (!toDate.HasValue || !(f.LastModified > toDate));
            })
            .ToList();
    }

    /// <summary>
    /// Filters files by extension.
    /// </summary>
    public List<FileEntry> FilterByExtension(IEnumerable<FileEntry> files, IEnumerable<string> extensions, bool includeMode = true)
    {
        List<string> extensionList = extensions
            .Select(e => e.StartsWith(".") ? e.ToLowerInvariant() : $".{e.ToLowerInvariant()}")
            .ToList();

        return extensionList.Count == 0
            ? files.ToList()
            : files
            .Where(f =>
            {
                string fileExt = Path.GetExtension(f.FileName).ToLowerInvariant();
                bool matches = extensionList.Any(e => e.Equals(fileExt, StringComparison.OrdinalIgnoreCase));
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
            string regexPattern = WildcardToRegex(criteria.NamePattern);
            if (!Regex.IsMatch(file.FileName, regexPattern, RegexOptions.IgnoreCase))
            {
                return false;
            }
        }

        // Check size range
        if (criteria.MinSizeBytes.HasValue && file.SizeBytes < criteria.MinSizeBytes)
        {
            return false;
        }

        if (criteria.MaxSizeBytes.HasValue && file.SizeBytes > criteria.MaxSizeBytes)
        {
            return false;
        }

        // Check date range
        if (criteria.FromDate.HasValue && file.LastModified < criteria.FromDate)
        {
            return false;
        }

        if (criteria.ToDate.HasValue && file.LastModified > criteria.ToDate)
        {
            return false;
        }

        // Check include extensions
        if (criteria.IncludeExtensions.Count > 0)
        {
            string fileExt = Path.GetExtension(file.FileName).ToLowerInvariant();
            bool matches = criteria.IncludeExtensions.Any(e =>
                e.Equals(fileExt, StringComparison.OrdinalIgnoreCase) ||
                e.Equals(fileExt.TrimStart('.'), StringComparison.OrdinalIgnoreCase)
            );
            if (!matches)
            {
                return false;
            }
        }

        // Check exclude extensions
        if (criteria.ExcludeExtensions.Count > 0)
        {
            string fileExt = Path.GetExtension(file.FileName).ToLowerInvariant();
            bool matches = criteria.ExcludeExtensions.Any(e =>
                e.Equals(fileExt, StringComparison.OrdinalIgnoreCase) ||
                e.Equals(fileExt.TrimStart('.'), StringComparison.OrdinalIgnoreCase)
            );
            if (matches)
            {
                return false;
            }
        }

        // Check cloud status
        if (criteria.CloudFilesOnly && !file.IsCloudFile)
        {
            return false;
        }

        if (criteria.LocalFilesOnly && file.IsCloudFile)
        {
            return false;
        }

        // Check disk status
        return (!criteria.OnDiskOnly || file.IsOnDisk) && (!criteria.NotOnDiskOnly || !file.IsOnDisk);
    }

    /// <summary>
    /// Converts a wildcard pattern to a regex pattern.
    /// Supports * (any characters) and ? (single character).
    /// </summary>
    private static string WildcardToRegex(string pattern)
    {
        string regexPattern = Regex.Escape(pattern)
            .Replace(@"\*", ".*")
            .Replace(@"\?", ".");

        return $"^{regexPattern}$";
    }
}
