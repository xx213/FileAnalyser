using System.Security.Cryptography;
using FileVault.Data.Models;

namespace FileVault.Core.Services;

/// <summary>
/// Service for detecting duplicate files using MD5 content hashing.
/// Implements efficient duplicate detection with progress reporting.
/// </summary>
public class DuplicateDetectionService : IDuplicateDetectionService
{
    /// <summary>
    /// Detects duplicate files by comparing file size and content hash.
    /// </summary>
    public async Task<List<DuplicateGroup>> DetectDuplicatesAsync(
        IEnumerable<FileEntry> files,
        DuplicateDetectionOptions? options = null,
        IProgress<int>? progress = null,
        CancellationToken cancellationToken = default)
    {
        options ??= new DuplicateDetectionOptions();

        if (!options.Validate(out var errorMessage))
            throw new ArgumentException($"Invalid duplicate detection options: {errorMessage}");

        var fileList = files.ToList();

        // Filter files based on options
        fileList = FilterFiles(fileList, options);

        if (fileList.Count == 0)
            return new List<DuplicateGroup>();

        var duplicateGroups = new List<DuplicateGroup>();
        var hashMap = new Dictionary<string, DuplicateGroup>();
        var processedCount = 0;

        // Group files by size first (optimization - can't be duplicates if different size)
        var filesBySize = fileList
            .GroupBy(f => f.SizeBytes)
            .Where(g => g.Count() > 1) // Only groups with potential duplicates
            .ToList();

        var totalToProcess = filesBySize.Sum(g => g.Count());

        foreach (var sizeGroup in filesBySize)
        {
            foreach (var file in sizeGroup)
            {
                cancellationToken.ThrowIfCancellationRequested();

                try
                {
                    // Only hash if file is accessible
                    if (!File.Exists(file.FullPath))
                    {
                        processedCount++;
                        progress?.Report((processedCount * 100) / totalToProcess);
                        continue;
                    }

                    var hash = options.DetectionMethod switch
                    {
                        DuplicateDetectionMethod.QuickHash => await CalculateQuickHashAsync(file.FullPath, cancellationToken),
                        DuplicateDetectionMethod.Similarity => await CalculateFileHashAsync(file.FullPath, cancellationToken),
                        _ => await CalculateFileHashAsync(file.FullPath, cancellationToken)
                    };

                    var key = $"{sizeGroup.Key}:{hash}";

                    if (!hashMap.TryGetValue(key, out var group))
                    {
                        group = new DuplicateGroup
                        {
                            FileHash = hash,
                            FileSizeBytes = sizeGroup.Key
                        };
                        hashMap[key] = group;
                        duplicateGroups.Add(group);
                    }

                    group.Files.Add(file);
                }
                catch
                {
                    // Skip files that can't be hashed
                }

                processedCount++;
                progress?.Report((processedCount * 100) / totalToProcess);
            }
        }

        // Return only actual duplicates (groups with 2+ files)
        var result = duplicateGroups.Where(g => g.Files.Count > 1).ToList();

        // Identify original file in each group
        IdentifyOriginalFiles(result);

        return result;
    }

    /// <summary>
    /// Calculates MD5 hash of a file.
    /// </summary>
    public async Task<string> CalculateFileHashAsync(
        string filePath,
        CancellationToken cancellationToken = default)
    {
        if (!File.Exists(filePath))
            throw new FileNotFoundException($"File not found: {filePath}");

        using var md5 = MD5.Create();
        await using var stream = File.OpenRead(filePath);

        var hash = await md5.ComputeHashAsync(stream, cancellationToken);
        return BitConverter.ToString(hash).Replace("-", string.Empty).ToLowerInvariant();
    }

    /// <summary>
    /// Generates statistics from duplicate groups.
    /// </summary>
    public DuplicateStatistics GetDuplicateStatistics(List<DuplicateGroup> duplicateGroups)
    {
        if (duplicateGroups.Count == 0)
            return new DuplicateStatistics
            {
                TotalDuplicateGroups = 0,
                TotalDuplicateFiles = 0,
                TotalWastedSpaceBytes = 0,
                LargestGroupSize = 0,
                DuplicatePercentage = 0
            };

        var totalDuplicateFiles = duplicateGroups.Sum(g => g.DuplicateCount);
        var totalWastedSpace = duplicateGroups.Sum(g => g.WastedSpaceBytes);
        var largestGroup = duplicateGroups.Max(g => g.Files.Count);

        // Calculate total files count (approximate - would need access to total from scan)
        var totalFiles = duplicateGroups.Sum(g => g.Files.Count);
        var duplicatePercentage = totalFiles > 0 ? (totalDuplicateFiles / (double)totalFiles) * 100 : 0;

        return new DuplicateStatistics
        {
            TotalDuplicateGroups = duplicateGroups.Count,
            TotalDuplicateFiles = totalDuplicateFiles,
            TotalWastedSpaceBytes = totalWastedSpace,
            LargestGroupSize = largestGroup,
            DuplicatePercentage = Math.Round(duplicatePercentage, 2)
        };
    }

    /// <summary>
    /// Filters files based on detection options.
    /// </summary>
    private static List<FileEntry> FilterFiles(List<FileEntry> files, DuplicateDetectionOptions options)
    {
        return files
            .Where(f =>
            {
                // Filter by size range
                if (f.SizeBytes < options.MinFileSizeBytes)
                    return false;

                if (options.MaxFileSizeToHash > 0 && f.SizeBytes > options.MaxFileSizeToHash)
                    return false;

                // Filter by cloud status
                if (options.IgnoreCloudFiles && f.IsCloudFile)
                    return false;

                // Filter by extensions
                if (options.IncludeExtensions != null)
                {
                    var ext = Path.GetExtension(f.FileName).ToLowerInvariant();
                    if (!options.IncludeExtensions.Any(e => e.Equals(ext, StringComparison.OrdinalIgnoreCase)))
                        return false;
                }

                if (options.ExcludeExtensions != null)
                {
                    var ext = Path.GetExtension(f.FileName).ToLowerInvariant();
                    if (options.ExcludeExtensions.Any(e => e.Equals(ext, StringComparison.OrdinalIgnoreCase)))
                        return false;
                }

                return true;
            })
            .ToList();
    }

    /// <summary>
    /// Calculates a quick hash of only the first and last 64KB of a file.
    /// Faster than full hashing but may have false positives for large files.
    /// </summary>
    private async Task<string> CalculateQuickHashAsync(
        string filePath,
        CancellationToken cancellationToken = default)
    {
        if (!File.Exists(filePath))
            throw new FileNotFoundException($"File not found: {filePath}");

        using var md5 = System.Security.Cryptography.MD5.Create();
        await using var stream = File.OpenRead(filePath);

        const int sampleSize = 65536; // 64KB
        var fileSize = stream.Length;
        var buffer = new byte[sampleSize * 2]; // For first + last

        // Read first 64KB
        int bytesRead = await stream.ReadAsync(buffer, 0, sampleSize, cancellationToken);

        // Read last 64KB if file is larger than 128KB
        if (fileSize > sampleSize * 2)
        {
            stream.Seek(-sampleSize, SeekOrigin.End);
            bytesRead += await stream.ReadAsync(buffer, sampleSize, sampleSize, cancellationToken);
        }

        var hash = md5.ComputeHash(buffer, 0, bytesRead);
        return BitConverter.ToString(hash).Replace("-", string.Empty).ToLowerInvariant();
    }

    /// <summary>
    /// Determines the original file in a duplicate group.
    /// Strategy: Shortest base file name (before any suffixes like '-copy', '-asdf', etc.) is considered original.
    /// If there are ties, earliest last modified date, then alphabetically by path, then first in list.
    /// </summary>
    private static FileEntry DetermineOriginalFile(List<FileEntry> duplicateGroup)
    {
        // Helper to get base name (before first dash or dot, not including extension)
        string GetBaseName(string fileName)
        {
            var name = System.IO.Path.GetFileNameWithoutExtension(fileName);
            var dashIdx = name.IndexOf('-');
            if (dashIdx > 0)
                name = name.Substring(0, dashIdx);
            return name;
        }

        // Strategy 1: Shortest base name (original)
        var byBaseName = duplicateGroup
            .OrderBy(f => GetBaseName(f.FileName).Length)
            .ThenBy(f => GetBaseName(f.FileName), StringComparer.OrdinalIgnoreCase)
            .ToList();
        var shortestBaseLen = GetBaseName(byBaseName[0].FileName).Length;
        var shortestBaseGroup = byBaseName.Where(f => GetBaseName(f.FileName).Length == shortestBaseLen).ToList();
        if (shortestBaseGroup.Count == 1)
            return shortestBaseGroup[0];

        // If tie, use earliest last modified date
        var byDate = shortestBaseGroup.OrderBy(f => f.LastModified).ToList();
        var earliestDate = byDate[0].LastModified;
        var earliestDateGroup = byDate.Where(f => f.LastModified == earliestDate).ToList();
        if (earliestDateGroup.Count == 1)
            return earliestDateGroup[0];

        // If still tie, use alphabetically first path
        var byPath = earliestDateGroup.OrderBy(f => f.FullPath, StringComparer.OrdinalIgnoreCase).FirstOrDefault();
        if (byPath != null)
            return byPath;

        // Fallback
        return duplicateGroup.First();
    }

    /// <summary>
    /// Identifies the original file in each duplicate group and updates the group.
    /// </summary>
    private static void IdentifyOriginalFiles(List<DuplicateGroup> duplicateGroups)
    {
        foreach (var group in duplicateGroups)
        {
            if (group.Files.Count > 0)
            {
                group.OriginalFile = DetermineOriginalFile(group.Files);
            }
        }
    }
}
