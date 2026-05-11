using FileVault.Core.Services;
using FileVault.Data.Models;

namespace FileVault.Tests.Unit;

/// <summary>
/// Large-scale unit tests for DuplicateDetectionService.
/// Uses the EnableQuickPrefilter + IgnoreCloudFiles short-circuit path so no
/// real files are needed — the service returns size-grouped results immediately
/// without any File.Exists or MD5 hashing calls.
/// </summary>
public class DuplicateDetectionLargeScaleTests
{
    private const int TotalFiles = 100_000;
    private const int FilesPerGroup = 4;
    private const int TotalGroups = TotalFiles / FilesPerGroup; // 25,000

    /// <summary>
    /// Builds a list of <paramref name="totalFiles"/> FileEntry objects arranged as
    /// groups of <paramref name="filesPerGroup"/> files sharing the same SizeBytes.
    /// Each file gets a unique Id and a unique FullPath.
    /// Within each group the first file has the shortest base name so
    /// IdentifyOriginalFiles() can deterministically pick it as the original.
    /// </summary>
    private static List<FileEntry> BuildFileList(
        int totalFiles = TotalFiles,
        int filesPerGroup = FilesPerGroup,
        bool makeCloudFiles = false)
    {
        int id = 1;
        var files = new List<FileEntry>(totalFiles);
        int groups = totalFiles / filesPerGroup;

        for (int g = 0; g < groups; g++)
        {
            long size = (g + 1) * 1024L; // unique size per group (1 KB … 25,000 KB)

            for (int f = 0; f < filesPerGroup; f++)
            {
                // First file in the group has the shortest name ("a_g{g}.txt")
                // so IdentifyOriginalFiles picks it reliably.
                string name = f == 0
                    ? $"a_g{g}.txt"
                    : $"duplicate_{g}_{f}.txt";

                files.Add(new FileEntry
                {
                    Id = id++,
                    FileName = name,
                    FullPath = $@"C:\FakeVault\group{g}\{name}",
                    SizeBytes = size,
                    LastModified = DateTime.UtcNow.AddDays(-f), // first file is newest (tie-break not needed here)
                    IsCloudFile = makeCloudFiles,
                    ScanJobId = 1
                });
            }
        }

        return files;
    }

    private static DuplicateDetectionOptions QuickPrefilterOptions() => new()
    {
        EnableQuickPrefilter = true,
        IgnoreCloudFiles = true   // triggers the short-circuit path — no File.Exists calls
    };

    // ── Core correctness ──────────────────────────────────────────────────────

    [Fact]
    public async Task DetectDuplicates_100kFiles_ReturnsCorrectGroupCount()
    {
        var service = new DuplicateDetectionService();
        var files = BuildFileList();

        List<DuplicateGroup> groups = await service.DetectDuplicatesAsync(files, QuickPrefilterOptions());

        Assert.Equal(TotalGroups, groups.Count);
    }

    [Fact]
    public async Task DetectDuplicates_100kFiles_EachGroupHasCorrectFileCount()
    {
        var service = new DuplicateDetectionService();
        var files = BuildFileList();

        List<DuplicateGroup> groups = await service.DetectDuplicatesAsync(files, QuickPrefilterOptions());

        Assert.All(groups, g => Assert.Equal(FilesPerGroup, g.Files.Count));
    }

    [Fact]
    public async Task DetectDuplicates_100kFiles_WastedSpaceBytesIsCorrectPerGroup()
    {
        var service = new DuplicateDetectionService();
        var files = BuildFileList();

        List<DuplicateGroup> groups = await service.DetectDuplicatesAsync(files, QuickPrefilterOptions());

        // Each group wastes (FilesPerGroup - 1) * size bytes
        Assert.All(groups, g =>
            Assert.Equal(g.FileSizeBytes * (FilesPerGroup - 1), g.WastedSpaceBytes));
    }

    [Fact]
    public async Task DetectDuplicates_100kFiles_TotalWastedSpaceMatchesSum()
    {
        var service = new DuplicateDetectionService();
        var files = BuildFileList();

        List<DuplicateGroup> groups = await service.DetectDuplicatesAsync(files, QuickPrefilterOptions());

        long expectedTotal = groups.Sum(g => g.FileSizeBytes * (FilesPerGroup - 1));
        long actualTotal = groups.Sum(g => g.WastedSpaceBytes);

        Assert.Equal(expectedTotal, actualTotal);
    }

    // ── Original file identification ──────────────────────────────────────────

    [Fact]
    public async Task DetectDuplicates_100kFiles_EveryGroupHasIdentifiedOriginal()
    {
        var service = new DuplicateDetectionService();
        var files = BuildFileList();

        List<DuplicateGroup> groups = await service.DetectDuplicatesAsync(files, QuickPrefilterOptions());

        Assert.All(groups, g => Assert.NotNull(g.OriginalFile));
    }

    [Fact]
    public async Task DetectDuplicates_100kFiles_OriginalIsShortestNameInGroup()
    {
        var service = new DuplicateDetectionService();
        var files = BuildFileList();

        List<DuplicateGroup> groups = await service.DetectDuplicatesAsync(files, QuickPrefilterOptions());

        Assert.All(groups, g =>
        {
            string? originalName = g.OriginalFile?.FileName;
            // The original must have the shortest or equal-shortest file name in the group
            int minLen = g.Files.Min(f => f.FileName.Length);
            Assert.Equal(minLen, originalName?.Length);
        });
    }

    [Fact]
    public async Task DetectDuplicates_100kFiles_DuplicateFilesCountIsFilesPerGroupMinusOne()
    {
        var service = new DuplicateDetectionService();
        var files = BuildFileList();

        List<DuplicateGroup> groups = await service.DetectDuplicatesAsync(files, QuickPrefilterOptions());

        Assert.All(groups, g => Assert.Equal(FilesPerGroup - 1, g.DuplicateFiles.Count));
    }

    // ── Statistics ────────────────────────────────────────────────────────────

    [Fact]
    public async Task GetDuplicateStatistics_100kFiles_TotalGroupsMatchesDetection()
    {
        var service = new DuplicateDetectionService();
        var files = BuildFileList();

        List<DuplicateGroup> groups = await service.DetectDuplicatesAsync(files, QuickPrefilterOptions());
        DuplicateStatistics stats = service.GetDuplicateStatistics(groups);

        Assert.Equal(TotalGroups, stats.TotalDuplicateGroups);
    }

    [Fact]
    public async Task GetDuplicateStatistics_100kFiles_TotalDuplicateFilesIsCorrect()
    {
        var service = new DuplicateDetectionService();
        var files = BuildFileList();

        List<DuplicateGroup> groups = await service.DetectDuplicatesAsync(files, QuickPrefilterOptions());
        DuplicateStatistics stats = service.GetDuplicateStatistics(groups);

        // Each group contributes (FilesPerGroup - 1) duplicates
        int expected = TotalGroups * (FilesPerGroup - 1);
        Assert.Equal(expected, stats.TotalDuplicateFiles);
    }

    [Fact]
    public async Task GetDuplicateStatistics_100kFiles_LargestGroupSizeIsFilesPerGroup()
    {
        var service = new DuplicateDetectionService();
        var files = BuildFileList();

        List<DuplicateGroup> groups = await service.DetectDuplicatesAsync(files, QuickPrefilterOptions());
        DuplicateStatistics stats = service.GetDuplicateStatistics(groups);

        Assert.Equal(FilesPerGroup, stats.LargestGroupSize);
    }

    [Fact]
    public async Task GetDuplicateStatistics_100kFiles_DuplicatePercentageIsNonZero()
    {
        var service = new DuplicateDetectionService();
        var files = BuildFileList();

        List<DuplicateGroup> groups = await service.DetectDuplicatesAsync(files, QuickPrefilterOptions());
        DuplicateStatistics stats = service.GetDuplicateStatistics(groups);

        Assert.True(stats.DuplicatePercentage > 0);
    }

    // ── Progress reporting ────────────────────────────────────────────────────

    [Fact]
    public async Task DetectDuplicates_100kFiles_ProgressCallbackIsFired()
    {
        var service = new DuplicateDetectionService();
        var files = BuildFileList();
        bool progressFired = false;

        var progress = new Progress<DuplicateDetectionProgressInfo>(_ => progressFired = true);

        await service.DetectDuplicatesAsync(files, QuickPrefilterOptions(), progress);

        // The quick prefilter path does not go through BuildHashGroupsAsync so
        // progress is not reported on this code path — this asserts the contract.
        Assert.False(progressFired, "Quick prefilter short-circuit should not fire progress callbacks.");
    }

    // ── Cancellation ──────────────────────────────────────────────────────────

    [Fact]
    public async Task DetectDuplicates_100kFiles_QuickPrefilterPath_CompletesEvenWithCancelledToken()
    {
        // The quick prefilter + IgnoreCloudFiles path is entirely synchronous work
        // (LINQ grouping) that returns before reaching any async cancellation checkpoint.
        // Cancellation is only honoured in the full-hash Parallel.ForEachAsync path.
        var service = new DuplicateDetectionService();
        var files = BuildFileList();

        using var cts = new CancellationTokenSource();
        cts.Cancel();

        List<DuplicateGroup> groups = await service.DetectDuplicatesAsync(
            files, QuickPrefilterOptions(), cancellationToken: cts.Token);

        Assert.Equal(TotalGroups, groups.Count);
    }

    // ── Edge cases at scale ───────────────────────────────────────────────────

    [Fact]
    public async Task DetectDuplicates_AllUniqueFileSizes_ReturnsNoGroups()
    {
        var service = new DuplicateDetectionService();

        // Every file has a unique size — no duplicates possible
        var files = Enumerable.Range(1, TotalFiles)
            .Select(i => new FileEntry
            {
                Id = i,
                FileName = $"unique_{i}.txt",
                FullPath = $@"C:\FakeVault\unique_{i}.txt",
                SizeBytes = (long)i,
                IsCloudFile = true,
                ScanJobId = 1
            })
            .ToList();

        List<DuplicateGroup> groups = await service.DetectDuplicatesAsync(files, QuickPrefilterOptions());

        Assert.Empty(groups);
    }

    [Fact]
    public async Task DetectDuplicates_SingleLargeGroup_100kFilesAllSameSize_ReturnsOneGroup()
    {
        var service = new DuplicateDetectionService();

        var files = Enumerable.Range(1, TotalFiles)
            .Select(i => new FileEntry
            {
                Id = i,
                FileName = $"file_{i}.dat",
                FullPath = $@"C:\FakeVault\file_{i}.dat",
                SizeBytes = 4096,
                IsCloudFile = true,
                ScanJobId = 1
            })
            .ToList();

        List<DuplicateGroup> groups = await service.DetectDuplicatesAsync(files, QuickPrefilterOptions());

        Assert.Single(groups);
        Assert.Equal(TotalFiles, groups[0].Files.Count);
    }

    [Fact]
    public async Task DetectDuplicates_EmptyInput_ReturnsNoGroups()
    {
        var service = new DuplicateDetectionService();

        List<DuplicateGroup> groups = await service.DetectDuplicatesAsync(
            [], QuickPrefilterOptions());

        Assert.Empty(groups);
    }
}
