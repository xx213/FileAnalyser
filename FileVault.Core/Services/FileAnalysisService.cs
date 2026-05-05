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
        List<FileEntry> fileList = files.ToList();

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
        FileStatistics statistics = new()
        {
            TotalFileCount = fileList.Count
        };

        long totalBytes = 0L;
        List<long> fileSizes = [];
        Dictionary<string, int> fileTypeCounts = new(StringComparer.OrdinalIgnoreCase);
        int cloudFileCount = 0;
        long cloudFileBytes = 0L;
        int notOnDiskCount = 0;

        // First pass: collect basic statistics
        for (int i = 0; i < fileList.Count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            FileEntry file = fileList[i];
            totalBytes += file.SizeBytes;
            fileSizes.Add(file.SizeBytes);

            // Track file types
            string extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (string.IsNullOrEmpty(extension))
            {
                extension = "(no extension)";
            }

            if (!fileTypeCounts.TryGetValue(extension, out int count))
            {
                fileTypeCounts[extension] = 0;
            }

            fileTypeCounts[extension]++;

            // Track cloud files
            if (file.IsCloudFile)
            {
                cloudFileCount++;
                cloudFileBytes += file.SizeBytes;
            }

            if (!file.IsOnDisk)
            {
                notOnDiskCount++;
            }

            // Report progress
            progress?.Report((i + 1) * 50 / fileList.Count);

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
        int largeFilesCount = (int)Math.Ceiling(statistics.TotalFileCount * 0.10);
        long largeFilesBytes = fileSizes.OrderByDescending(s => s).Take(largeFilesCount).Sum();
        statistics.LargeFilesPercentage = statistics.TotalBytes > 0
            ? largeFilesBytes / (double)statistics.TotalBytes * 100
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
        List<FileEntry> fileList = files.ToList();
        Dictionary<string, FileTypeStatistics> results = new(StringComparer.OrdinalIgnoreCase);
        long totalBytes = fileList.Sum(f => f.SizeBytes);
        int totalFiles = fileList.Count;

        List<IGrouping<string, FileEntry>> groupedByType = fileList
            .GroupBy(f => Path.GetExtension(f.FileName).ToLowerInvariant())
            .ToList();

        int processed = 0;
        foreach (IGrouping<string, FileEntry> group in groupedByType)
        {
            cancellationToken.ThrowIfCancellationRequested();

            string extension = string.IsNullOrEmpty(group.Key) ? "(no extension)" : group.Key;
            List<FileEntry> groupFiles = group.ToList();
            long groupTotalBytes = groupFiles.Sum(f => f.SizeBytes);
            long groupAverageSize = groupFiles.Count > 0 ? groupTotalBytes / groupFiles.Count : 0;

            results[extension] = new FileTypeStatistics
            {
                Extension = extension,
                FileCount = groupFiles.Count,
                TotalBytes = groupTotalBytes,
                AverageFileSize = groupAverageSize,
                LargestFileSize = groupFiles.Max(f => f.SizeBytes),
                PercentageOfTotal = totalFiles > 0 ? groupFiles.Count / (double)totalFiles * 100 : 0,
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
        return bytes >= Tb
            ? $"{bytes / (double)Tb:F2} TB"
            : bytes >= Gb
            ? $"{bytes / (double)Gb:F2} GB"
            : bytes >= Mb ? $"{bytes / (double)Mb:F2} MB" : bytes >= Kb ? $"{bytes / (double)Kb:F2} KB" : $"{bytes} B";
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
        List<FileEntry> fileList = files.ToList();
        long totalBytes = fileList.Sum(f => f.SizeBytes);
        int totalFiles = fileList.Count;

        Dictionary<string, SizeRangeStatistics> ranges = new()
        {
            { "< 1 MB", new SizeRangeStatistics { RangeLabel = "< 1 MB" } },
            { "1 MB - 10 MB", new SizeRangeStatistics { RangeLabel = "1 MB - 10 MB" } },
            { "10 MB - 100 MB", new SizeRangeStatistics { RangeLabel = "10 MB - 100 MB" } },
            { "100 MB - 1 GB", new SizeRangeStatistics { RangeLabel = "100 MB - 1 GB" } },
            { "> 1 GB", new SizeRangeStatistics { RangeLabel = "> 1 GB" } }
        };

        foreach (FileEntry file in fileList)
        {
            string rangeKey = GetSizeRangeKey(file.SizeBytes);
            if (ranges.TryGetValue(rangeKey, out SizeRangeStatistics? range))
            {
                range.FileCount++;
                range.TotalBytes += file.SizeBytes;
            }
        }

        // Calculate percentages
        foreach (SizeRangeStatistics range in ranges.Values)
        {
            range.PercentageOfFiles = totalFiles > 0 ? range.FileCount / (double)totalFiles * 100 : 0;
            range.PercentageOfBytes = totalBytes > 0 ? range.TotalBytes / (double)totalBytes * 100 : 0;
        }

        return ranges;
    }

    /// <summary>
    /// Calculates standard deviation of a collection of values.
    /// </summary>
    private static double CalculateStandardDeviation(List<long> values)
    {
        if (values.Count == 0)
        {
            return 0;
        }

        double mean = values.Average();
        double sumOfSquares = values.Sum(v => Math.Pow(v - mean, 2));
        double variance = sumOfSquares / values.Count;

        return Math.Sqrt(variance);
    }

    /// <summary>
    /// Determines the size range key for a given file size.
    /// </summary>
    private static string GetSizeRangeKey(long bytes)
    {
        return bytes < Mb
            ? "< 1 MB"
            : bytes < 10 * Mb ? "1 MB - 10 MB" : bytes < 100 * Mb ? "10 MB - 100 MB" : bytes < Gb ? "100 MB - 1 GB" : "> 1 GB";
    }
}
