using FileVault.Data.Models;

namespace FileVault.Core.Services;

/// <summary>
/// Implementation of file analysis service.
/// Provides comprehensive statistics and insights from file collections.
/// </summary>
public class FileAnalysisService : IFileAnalysisService
{
    private const long Kb = 1024;
    private const long Mb = Kb * 1024;
    private const long Gb = Mb * 1024;
    private const long Tb = Gb * 1024;

    /// <summary>
    /// Analyzes a collection of files to generate comprehensive statistics.
    /// </summary>
    public async Task<FileStatistics> AnalyzeFilesAsync(
        IEnumerable<FileEntry> files,
        IProgress<int>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var fileList = files.ToList();

        if (fileList.Count == 0)
        {
            return new FileStatistics
            {
                TotalFileCount = 0,
                TotalBytes = 0,
                AverageFileSize = 0,
                MedianFileSize = 0,
                MinFileSize = 0,
                MaxFileSize = 0,
                UniqueFileTypes = 0,
                FormattedTotalBytes = "0 B",
                FormattedAverageFileSize = "0 B",
                FormattedMaxFileSize = "0 B"
            };
        }

        // Initialize statistics
        var statistics = new FileStatistics
        {
            TotalFileCount = fileList.Count
        };

        var totalBytes = 0L;
        var fileSizes = new List<long>();
        var fileTypeCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var cloudFileCount = 0;
        var cloudFileBytes = 0L;
        var notOnDiskCount = 0;

        // First pass: collect basic statistics
        for (int i = 0; i < fileList.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var file = fileList[i];
            totalBytes += file.SizeBytes;
            fileSizes.Add(file.SizeBytes);

            // Track file types
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (string.IsNullOrEmpty(extension))
                extension = "(no extension)";

            if (!fileTypeCounts.TryGetValue(extension, out var count))
                fileTypeCounts[extension] = 0;
            fileTypeCounts[extension]++;

            // Track cloud files
            if (file.IsCloudFile)
            {
                cloudFileCount++;
                cloudFileBytes += file.SizeBytes;
            }

            if (!file.IsOnDisk)
                notOnDiskCount++;

            // Report progress
            progress?.Report(((i + 1) * 50) / fileList.Count);

            // Simulate async work
            await Task.Yield();
        }

        statistics.TotalBytes = totalBytes;
        statistics.UniqueFileTypes = fileTypeCounts.Count;
        statistics.CloudFileCount = cloudFileCount;
        statistics.CloudFileTotalBytes = cloudFileBytes;
        statistics.NotOnDiskCount = notOnDiskCount;
        statistics.FileTypeFrequency = fileTypeCounts;

        // Calculate aggregate statistics
        statistics.AverageFileSize = statistics.TotalFileCount > 0 
            ? totalBytes / statistics.TotalFileCount 
            : 0;

        fileSizes.Sort();
        statistics.MedianFileSize = statistics.TotalFileCount > 0
            ? fileSizes[statistics.TotalFileCount / 2]
            : 0;

        statistics.MinFileSize = fileSizes.Count > 0 ? fileSizes.First() : 0;
        statistics.MaxFileSize = fileSizes.Count > 0 ? fileSizes.Last() : 0;

        // Calculate most common file type
        statistics.MostCommonFileType = fileTypeCounts.Count > 0
            ? fileTypeCounts.OrderByDescending(x => x.Value).First().Key
            : null;

        // Calculate standard deviation
        statistics.FileSizeStandardDeviation = CalculateStandardDeviation(fileSizes);

        // Calculate large files percentage (top 10%)
        var largeFilesCount = (int)Math.Ceiling(statistics.TotalFileCount * 0.10);
        var largeFilesBytes = fileSizes.OrderByDescending(s => s).Take(largeFilesCount).Sum();
        statistics.LargeFilesPercentage = statistics.TotalBytes > 0
            ? (largeFilesBytes / (double)statistics.TotalBytes) * 100
            : 0;

        // Format strings
        statistics.FormattedTotalBytes = FormatFileSize(statistics.TotalBytes);
        statistics.FormattedAverageFileSize = FormatFileSize(statistics.AverageFileSize);
        statistics.FormattedMaxFileSize = FormatFileSize(statistics.MaxFileSize);

        progress?.Report(100);

        return statistics;
    }

    /// <summary>
    /// Gets statistics broken down by file type.
    /// </summary>
    public async Task<Dictionary<string, FileTypeStatistics>> GetStatisticsByTypeAsync(
        IEnumerable<FileEntry> files,
        CancellationToken cancellationToken = default)
    {
        var fileList = files.ToList();
        var results = new Dictionary<string, FileTypeStatistics>(StringComparer.OrdinalIgnoreCase);
        var totalBytes = fileList.Sum(f => f.SizeBytes);
        var totalFiles = fileList.Count;

        var groupedByType = fileList
            .GroupBy(f => Path.GetExtension(f.FileName).ToLowerInvariant())
            .ToList();

        int processed = 0;
        foreach (var group in groupedByType)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var extension = string.IsNullOrEmpty(group.Key) ? "(no extension)" : group.Key;
            var groupFiles = group.ToList();
            var groupTotalBytes = groupFiles.Sum(f => f.SizeBytes);
            var groupAverageSize = groupFiles.Count > 0 ? groupTotalBytes / groupFiles.Count : 0;

            results[extension] = new FileTypeStatistics
            {
                Extension = extension,
                FileCount = groupFiles.Count,
                TotalBytes = groupTotalBytes,
                AverageFileSize = groupAverageSize,
                LargestFileSize = groupFiles.Max(f => f.SizeBytes),
                PercentageOfTotal = totalFiles > 0 ? (groupFiles.Count / (double)totalFiles) * 100 : 0,
                FormattedTotalBytes = FormatFileSize(groupTotalBytes)
            };

            processed++;
            await Task.Yield();
        }

        return results.OrderByDescending(x => x.Value.TotalBytes)
            .ToDictionary(x => x.Key, x => x.Value, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Formats bytes into human-readable size.
    /// </summary>
    public string FormatFileSize(long bytes)
    {
        if (bytes >= Tb)
            return $"{bytes / (double)Tb:F2} TB";
        if (bytes >= Gb)
            return $"{bytes / (double)Gb:F2} GB";
        if (bytes >= Mb)
            return $"{bytes / (double)Mb:F2} MB";
        if (bytes >= Kb)
            return $"{bytes / (double)Kb:F2} KB";
        return $"{bytes} B";
    }

    /// <summary>
    /// Gets the top N largest files.
    /// </summary>
    public List<FileEntry> GetLargestFiles(IEnumerable<FileEntry> files, int count = 10)
    {
        return files
            .OrderByDescending(f => f.SizeBytes)
            .Take(count)
            .ToList();
    }

    /// <summary>
    /// Categorizes files by size ranges.
    /// </summary>
    public Dictionary<string, SizeRangeStatistics> GetSizeRanges(IEnumerable<FileEntry> files)
    {
        var fileList = files.ToList();
        var totalBytes = fileList.Sum(f => f.SizeBytes);
        var totalFiles = fileList.Count;

        var ranges = new Dictionary<string, SizeRangeStatistics>
        {
            { "< 1 MB", new SizeRangeStatistics { RangeLabel = "< 1 MB" } },
            { "1 MB - 10 MB", new SizeRangeStatistics { RangeLabel = "1 MB - 10 MB" } },
            { "10 MB - 100 MB", new SizeRangeStatistics { RangeLabel = "10 MB - 100 MB" } },
            { "100 MB - 1 GB", new SizeRangeStatistics { RangeLabel = "100 MB - 1 GB" } },
            { "> 1 GB", new SizeRangeStatistics { RangeLabel = "> 1 GB" } }
        };

        foreach (var file in fileList)
        {
            var rangeKey = GetSizeRangeKey(file.SizeBytes);
            if (ranges.TryGetValue(rangeKey, out var range))
            {
                range.FileCount++;
                range.TotalBytes += file.SizeBytes;
            }
        }

        // Calculate percentages
        foreach (var range in ranges.Values)
        {
            range.PercentageOfFiles = totalFiles > 0 ? (range.FileCount / (double)totalFiles) * 100 : 0;
            range.PercentageOfBytes = totalBytes > 0 ? (range.TotalBytes / (double)totalBytes) * 100 : 0;
        }

        return ranges;
    }

    /// <summary>
    /// Calculates standard deviation of a collection of values.
    /// </summary>
    private static double CalculateStandardDeviation(List<long> values)
    {
        if (values.Count == 0)
            return 0;

        var mean = values.Average();
        var sumOfSquares = values.Sum(v => Math.Pow(v - mean, 2));
        var variance = sumOfSquares / values.Count;

        return Math.Sqrt(variance);
    }

    /// <summary>
    /// Determines the size range key for a given file size.
    /// </summary>
    private static string GetSizeRangeKey(long bytes)
    {
        if (bytes < Mb)
            return "< 1 MB";
        if (bytes < 10 * Mb)
            return "1 MB - 10 MB";
        if (bytes < 100 * Mb)
            return "10 MB - 100 MB";
        if (bytes < Gb)
            return "100 MB - 1 GB";
        return "> 1 GB";
    }
}
