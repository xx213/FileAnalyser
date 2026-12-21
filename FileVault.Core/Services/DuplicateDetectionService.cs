using FileVault.Data.Models;
using System.Collections.Concurrent;
using System.Security.Cryptography;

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
        IProgress<DuplicateDetectionProgressInfo>? progress = null,
        CancellationToken cancellationToken = default,
        DuplicateDetectionStrategy? strategy = null)
    {
        options ??= new DuplicateDetectionOptions();
        strategy ??= DuplicateDetectionStrategy.Default;

        if (!options.Validate(out string? errorMessage))
        {
            throw new ArgumentException($"Invalid duplicate detection options: {errorMessage}");
        }

        List<FileEntry> fileList = files.ToList();

        // Filter files based on options
        fileList = FilterFiles(fileList, options).ToList();

        if (fileList.Count == 0)
        {
            return [];
        }

        // Stage 1: metadata-only prefilter by file size.
        List<DuplicateGroup> prefilterGroups = BuildCandidateSizeGroups(fileList, options);

        if (options.EnableQuickPrefilter && options.IgnoreCloudFiles)
        {
            IdentifyOriginalFiles(prefilterGroups);
            return prefilterGroups;
        }

        List<DuplicateGroup> duplicateGroups = [];
        int processedCount = 0;
        int totalToProcess = prefilterGroups.Sum(g => g.Files.Count);
        int processedGroups = 0;
        int totalGroups = prefilterGroups.Count;

        foreach (DuplicateGroup sizeGroup in prefilterGroups)
        {
            List<DuplicateGroup> confirmedGroups = await ProcessSizeGroupAsync(
                sizeGroup,
                options,
                strategy,
                progress,
                totalToProcess,
                totalGroups,
                processedGroups,
                cancellationToken,
                processed => processedCount = processed,
                processedCount);

            duplicateGroups.AddRange(confirmedGroups);

            processedGroups++;
        }

        List<DuplicateGroup> result = duplicateGroups.Where(g => g.Files.Count > 1).ToList();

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
        {
            throw new FileNotFoundException($"File not found: {filePath}");
        }

        using MD5 md5 = MD5.Create();
        await using FileStream stream = File.OpenRead(filePath);

        byte[] hash = await md5.ComputeHashAsync(stream, cancellationToken);
        return BitConverter.ToString(hash).Replace("-", string.Empty).ToLowerInvariant();
    }

    /// <summary>
    /// Generates statistics from duplicate groups.
    /// </summary>
    public DuplicateStatistics GetDuplicateStatistics(List<DuplicateGroup> duplicateGroups)
    {
        if (duplicateGroups.Count == 0)
        {
            return new DuplicateStatistics
            {
                TotalDuplicateGroups = 0,
                TotalDuplicateFiles = 0,
                TotalWastedSpaceBytes = 0,
                LargestGroupSize = 0,
                DuplicatePercentage = 0
            };
        }

        int totalDuplicateFiles = duplicateGroups.Sum(g => g.DuplicateCount);
        long totalWastedSpace = duplicateGroups.Sum(g => g.WastedSpaceBytes);
        int largestGroup = duplicateGroups.Max(g => g.Files.Count);

        // Calculate total files count (approximate - would need access to total from scan)
        int totalFiles = duplicateGroups.Sum(g => g.Files.Count);
        double duplicatePercentage = totalFiles > 0 ? totalDuplicateFiles / (double)totalFiles * 100 : 0;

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
                {
                    return false;
                }

                if (options.MaxFileSizeToHash > 0 && f.SizeBytes > options.MaxFileSizeToHash)
                {
                    return false;
                }

                // Filter by cloud status
                // Keep cloud files in Stage 1 quick prefilter, but exclude them entirely when quick prefilter is disabled.
                if (options.IgnoreCloudFiles && !options.EnableQuickPrefilter && f.IsCloudFile)
                {
                    return false;
                }

                // Filter by extensions
                if (options.IncludeExtensions != null)
                {
                    string ext = Path.GetExtension(f.FileName).ToLowerInvariant();
                    if (!options.IncludeExtensions.Any(e => e.Equals(ext, StringComparison.OrdinalIgnoreCase)))
                    {
                        return false;
                    }
                }

                if (options.ExcludeExtensions != null)
                {
                    string ext = Path.GetExtension(f.FileName).ToLowerInvariant();
                    if (options.ExcludeExtensions.Any(e => e.Equals(ext, StringComparison.OrdinalIgnoreCase)))
                    {
                        return false;
                    }
                }

                return true;
            })
            .ToList();
    }

    private static List<DuplicateGroup> BuildCandidateSizeGroups(List<FileEntry> fileList, DuplicateDetectionOptions options)
    {
        return fileList
            .GroupBy(f => f.SizeBytes)
            .Where(g => g.Count() > 1)
            .Select(g => new DuplicateGroup
            {
                FileSizeBytes = g.Key,
                Files = g.ToList(),
                IsQuickPrefilterCandidate = options.EnableQuickPrefilter,
                IsFullyConfirmed = !options.EnableQuickPrefilter
            })
            .ToList();
    }

    private async Task<List<DuplicateGroup>> ProcessSizeGroupAsync(
        DuplicateGroup sizeGroup,
        DuplicateDetectionOptions options,
        DuplicateDetectionStrategy strategy,
        IProgress<DuplicateDetectionProgressInfo>? progress,
        int totalToProcess,
        int totalGroups,
        int processedGroups,
        CancellationToken cancellationToken,
        Action<int> processedCountSetter,
        int processedCount)
    {
        if (sizeGroup.Files.Count >= options.LargeDuplicateGroupThreshold)
        {
            List<DuplicateGroup> quickHashGroups = await BuildHashGroupsAsync(
                sizeGroup,
                options,
                strategy,
                progress,
                totalToProcess,
                totalGroups,
                processedGroups,
                cancellationToken,
                processedCountSetter,
                processedCount,
                useQuickHash: true,
                phase: "quick-hash");

            processedCount = _lastProcessedCount;

            List<DuplicateGroup> confirmedGroups = [];
            foreach (DuplicateGroup quickHashGroup in quickHashGroups.Where(g => g.Files.Count > 1))
            {
                List<DuplicateGroup> fullHashGroups = await BuildHashGroupsAsync(
                    quickHashGroup,
                    options,
                    strategy,
                    progress,
                    totalToProcess,
                    totalGroups,
                    processedGroups,
                    cancellationToken,
                    processedCountSetter,
                    processedCount,
                    useQuickHash: false,
                    phase: "full-hash");

                processedCount = _lastProcessedCount;
                confirmedGroups.AddRange(fullHashGroups.Where(g => g.Files.Count > 1));
            }

            return confirmedGroups;
        }

        return await BuildHashGroupsAsync(
            sizeGroup,
            options,
            strategy,
            progress,
            totalToProcess,
            totalGroups,
            processedGroups,
            cancellationToken,
            processedCountSetter,
            processedCount,
            useQuickHash: options.DetectionMethod == DuplicateDetectionMethod.QuickHash,
            phase: "full-hash");
    }

    private int _lastProcessedCount;

    private async Task<List<DuplicateGroup>> BuildHashGroupsAsync(
        DuplicateGroup sizeGroup,
        DuplicateDetectionOptions options,
        DuplicateDetectionStrategy strategy,
        IProgress<DuplicateDetectionProgressInfo>? progress,
        int totalToProcess,
        int totalGroups,
        int processedGroups,
        CancellationToken cancellationToken,
        Action<int> processedCountSetter,
        int processedCount,
        bool useQuickHash,
        string phase)
    {
        ConcurrentDictionary<string, DuplicateGroup> hashMap = new(StringComparer.OrdinalIgnoreCase);
        int currentProcessedCount = processedCount;
        int maxDegreeOfParallelism = Math.Max(1, Math.Min(Environment.ProcessorCount, strategy.MaxDegreeOfParallelism));

        // On HDD: sort files by path so the read head moves roughly sequentially
        IEnumerable<FileEntry> filesToProcess = strategy.SortGroupFilesByPath
            ? sizeGroup.Files.OrderBy(f => f.FullPath, StringComparer.OrdinalIgnoreCase)
            : sizeGroup.Files;

        ReportDuplicateProgress(progress, totalToProcess, currentProcessedCount, totalGroups, processedGroups, sizeGroup, phase, 0, force: true);

        try
        {
            await Parallel.ForEachAsync(
                filesToProcess,
                new ParallelOptions
                {
                    CancellationToken = cancellationToken,
                    MaxDegreeOfParallelism = maxDegreeOfParallelism
                },
                async (file, token) =>
                {
                    try
                    {
                        if (options.IgnoreCloudFiles && file.IsCloudFile)
                        {
                            return;
                        }

                        if (!File.Exists(file.FullPath))
                        {
                            return;
                        }

                        string hash = useQuickHash
                            ? await CalculateQuickHashAsync(file.FullPath, token)
                            : await CalculateFileHashAsync(file.FullPath, token);

                        string key = $"{sizeGroup.FileSizeBytes}:{hash}";
                        DuplicateGroup group = hashMap.GetOrAdd(
                            key,
                            _ => new DuplicateGroup
                            {
                                FileHash = hash,
                                FileSizeBytes = sizeGroup.FileSizeBytes,
                                IsQuickPrefilterCandidate = options.EnableQuickPrefilter,
                                IsFullyConfirmed = true
                            });

                        lock (group.Files)
                        {
                            group.Files.Add(file);
                        }
                    }
                    catch
                    {
                        // Skip files that can't be hashed
                    }
                    finally
                    {
                        int updatedProcessedCount = Interlocked.Increment(ref currentProcessedCount);
                        int currentGroupProcessedFiles = Math.Max(0, updatedProcessedCount - processedCount);
                        ReportDuplicateProgress(progress, totalToProcess, updatedProcessedCount, totalGroups, processedGroups, sizeGroup, phase, currentGroupProcessedFiles);
                    }
                });
        }
        catch (TaskCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw new OperationCanceledException(cancellationToken);
        }

        ReportDuplicateProgress(progress, totalToProcess, currentProcessedCount, totalGroups, processedGroups, sizeGroup, phase, sizeGroup.Files.Count, force: true);
        _lastProcessedCount = currentProcessedCount;
        processedCountSetter(currentProcessedCount);
        return hashMap.Values.ToList();
    }

    private static void ReportDuplicateProgress(
        IProgress<DuplicateDetectionProgressInfo>? progress,
        int totalToProcess,
        int processedCount,
        int totalGroups,
        int processedGroups,
        DuplicateGroup sizeGroup,
        string phase,
        int currentGroupProcessedFiles = 0,
        bool force = false)
    {
        if (!force && processedCount < totalToProcess && currentGroupProcessedFiles < sizeGroup.Files.Count && processedCount % 25 != 0)
        {
            return;
        }

        progress?.Report(new DuplicateDetectionProgressInfo
        {
            TotalCandidateFiles = totalToProcess,
            ProcessedFiles = processedCount,
            TotalGroups = totalGroups,
            ProcessedGroups = processedGroups,
            CurrentGroupSizeBytes = sizeGroup.FileSizeBytes,
            CurrentGroupFileCount = sizeGroup.Files.Count,
            CurrentGroupProcessedFiles = currentGroupProcessedFiles,
            Phase = phase
        });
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
        {
            throw new FileNotFoundException($"File not found: {filePath}");
        }

        using MD5 md5 = System.Security.Cryptography.MD5.Create();
        await using FileStream stream = File.OpenRead(filePath);

        const int sampleSize = 65536; // 64KB
        long fileSize = stream.Length;
        byte[] buffer = new byte[sampleSize * 2]; // For first + last

        // Read first 64KB
        int bytesRead = await stream.ReadAsync(buffer, 0, sampleSize, cancellationToken);

        // Read last 64KB if file is larger than 128KB
        if (fileSize > sampleSize * 2)
        {
            _ = stream.Seek(-sampleSize, SeekOrigin.End);
            bytesRead += await stream.ReadAsync(buffer, sampleSize, sampleSize, cancellationToken);
        }

        byte[] hash = md5.ComputeHash(buffer, 0, bytesRead);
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
            string name = System.IO.Path.GetFileNameWithoutExtension(fileName);
            int dashIdx = name.IndexOf('-');
            if (dashIdx > 0)
            {
                name = name.Substring(0, dashIdx);
            }

            return name;
        }

        // Strategy 1: Shortest base name (original)
        List<FileEntry> byBaseName = duplicateGroup
            .OrderBy(f => GetBaseName(f.FileName).Length)
            .ThenBy(f => GetBaseName(f.FileName), StringComparer.OrdinalIgnoreCase)
            .ToList();
        int shortestBaseLen = GetBaseName(byBaseName[0].FileName).Length;
        List<FileEntry> shortestBaseGroup = byBaseName.Where(f => GetBaseName(f.FileName).Length == shortestBaseLen).ToList();
        if (shortestBaseGroup.Count == 1)
        {
            return shortestBaseGroup[0];
        }

        // If tie, use earliest last modified date
        List<FileEntry> byDate = shortestBaseGroup.OrderBy(f => f.LastModified).ToList();
        DateTime earliestDate = byDate[0].LastModified;
        List<FileEntry> earliestDateGroup = byDate.Where(f => f.LastModified == earliestDate).ToList();
        if (earliestDateGroup.Count == 1)
        {
            return earliestDateGroup[0];
        }

        // If still tie, use alphabetically first path
        FileEntry? byPath = earliestDateGroup.OrderBy(f => f.FullPath, StringComparer.OrdinalIgnoreCase).FirstOrDefault();
        if (byPath != null)
        {
            return byPath;
        }

        // Fallback
        return duplicateGroup.First();
    }

    /// <summary>
    /// Identifies the original file in each duplicate group and updates the group.
    /// </summary>
    private static void IdentifyOriginalFiles(List<DuplicateGroup> duplicateGroups)
    {
        foreach (DuplicateGroup group in duplicateGroups)
        {
            if (group.Files.Count > 0)
            {
                group.OriginalFile = DetermineOriginalFile(group.Files);
            }
        }
    }
}
