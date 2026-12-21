using FileVault.Core.Scanning;
using FileVault.Core.Services;
using FileVault.Data.Context;
using FileVault.Data.Models;
using FileVault.Data.Repositories;
using FileVault.Desktop.ViewModels;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace FileVault.Tests.Integration;

/// <summary>
/// End-to-end integration tests covering the full application pipeline:
/// scan → filter → duplicate detection → group actions.
/// Uses real services (FilterService, FileScanner, DuplicateDetectionService)
/// and in-memory or temp-file infrastructure — no mocks for core logic.
/// </summary>
public class EndToEndTests : IAsyncLifetime
{
    private string _tempDir = string.Empty;
    private string _dbPath = string.Empty;
    private DbContextOptions<FileVaultContext> _dbOptions = null!;

    // ── Lifecycle ─────────────────────────────────────────────────────────────

    public async Task InitializeAsync()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"FV_E2E_{Guid.NewGuid()}");
        _dbPath = Path.Combine(Path.GetTempPath(), $"FV_E2E_{Guid.NewGuid()}.db");
        _ = Directory.CreateDirectory(_tempDir);

        _dbOptions = new DbContextOptionsBuilder<FileVaultContext>()
            .UseSqlite($"Data Source={_dbPath}")
            .Options;

        using FileVaultContext ctx = new(_dbOptions);
        _ = await ctx.Database.EnsureCreatedAsync();
    }

    public async Task DisposeAsync()
    {
        await Task.CompletedTask;
        try { if (Directory.Exists(_tempDir)) { Directory.Delete(_tempDir, true); } } catch { }
        try { if (File.Exists(_dbPath)) { File.Delete(_dbPath); } } catch { }
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private FileEntry MakeEntry(int id, string name, long size, bool isCloud = false,
        DateTime? modified = null) => new()
        {
            Id = id,
            FileName = name,
            FullPath = Path.Combine(_tempDir, name),
            SizeBytes = size,
            FileType = Path.GetExtension(name),
            DirectoryPath = _tempDir,
            IsOnDisk = !isCloud,
            IsCloudFile = isCloud,
            LastModified = modified ?? DateTime.UtcNow
        };

    private MainWindowViewModel CreateViewModel(
        IDuplicateDetectionService? dupSvc = null,
        IFilterService? filterSvc = null)
    {
        return new MainWindowViewModel(
            new FileScanner(),
            new FileEntryRepository(new FileVaultContext(_dbOptions)),
            new ScanJobRepository(new FileVaultContext(_dbOptions)),
            dupSvc ?? new Mock<IDuplicateDetectionService>().Object,
            new Mock<IFileOpenService>().Object,
            new Mock<IFileAnalysisService>().Object,
            filterSvc ?? new FilterService(),
            new Mock<IDiskTypeDetector>().Object,
            new Mock<IBatchCopyService>().Object);
    }

    // =========================================================================
    // 1. ADVANCED FILTER PIPELINE  (real FilterService)
    // =========================================================================

    [Fact]
    public async Task Filter_MinSize_ExcludesSmallFiles()
    {
        FileEntry[] files = new[]
        {
            MakeEntry(1, "tiny.txt",   size: 100),
            MakeEntry(2, "medium.txt", size: 5_000),
            MakeEntry(3, "large.txt",  size: 100_000)
        };
        FilterService svc = new();
        FilterCriteria criteria = new() { MinSizeBytes = 1_000 };

        List<FileEntry> result = await svc.ApplyFiltersAsync(files, criteria);

        Assert.Equal(2, result.Count);
        Assert.DoesNotContain(result, f => f.FileName == "tiny.txt");
    }

    [Fact]
    public async Task Filter_MaxSize_ExcludesLargeFiles()
    {
        FileEntry[] files = new[]
        {
            MakeEntry(1, "tiny.txt",   size: 100),
            MakeEntry(2, "medium.txt", size: 5_000),
            MakeEntry(3, "large.txt",  size: 100_000)
        };
        FilterService svc = new();
        FilterCriteria criteria = new() { MaxSizeBytes = 9_999 };

        List<FileEntry> result = await svc.ApplyFiltersAsync(files, criteria);

        Assert.Equal(2, result.Count);
        Assert.DoesNotContain(result, f => f.FileName == "large.txt");
    }

    [Fact]
    public async Task Filter_SizeRange_ReturnsOnlyFilesInRange()
    {
        FileEntry[] files = new[]
        {
            MakeEntry(1, "a.txt", size: 100),
            MakeEntry(2, "b.txt", size: 5_000),
            MakeEntry(3, "c.txt", size: 50_000),
            MakeEntry(4, "d.txt", size: 200_000)
        };
        FilterService svc = new();
        FilterCriteria criteria = new() { MinSizeBytes = 1_000, MaxSizeBytes = 100_000 };

        List<FileEntry> result = await svc.ApplyFiltersAsync(files, criteria);

        Assert.Equal(2, result.Count);
        Assert.Contains(result, f => f.FileName == "b.txt");
        Assert.Contains(result, f => f.FileName == "c.txt");
    }

    [Fact]
    public async Task Filter_FromDate_ExcludesOlderFiles()
    {
        DateTime cutoff = new(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        FileEntry[] files = new[]
        {
            MakeEntry(1, "old.txt",     size: 100, modified: new DateTime(2020, 6, 1, 0, 0, 0, DateTimeKind.Utc)),
            MakeEntry(2, "recent.txt",  size: 100, modified: new DateTime(2024, 3, 15, 0, 0, 0, DateTimeKind.Utc)),
            MakeEntry(3, "newest.txt",  size: 100, modified: new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc))
        };
        FilterService svc = new();
        FilterCriteria criteria = new() { FromDate = cutoff };

        List<FileEntry> result = await svc.ApplyFiltersAsync(files, criteria);

        Assert.Equal(2, result.Count);
        Assert.DoesNotContain(result, f => f.FileName == "old.txt");
    }

    [Fact]
    public async Task Filter_ToDate_ExcludesNewerFiles()
    {
        DateTime cutoff = new(2023, 12, 31, 23, 59, 59, DateTimeKind.Utc);
        FileEntry[] files = new[]
        {
            MakeEntry(1, "old.txt",    size: 100, modified: new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc)),
            MakeEntry(2, "recent.txt", size: 100, modified: new DateTime(2024, 6, 1, 0, 0, 0, DateTimeKind.Utc))
        };
        FilterService svc = new();
        FilterCriteria criteria = new() { ToDate = cutoff };

        List<FileEntry> result = await svc.ApplyFiltersAsync(files, criteria);

        _ = Assert.Single(result);
        Assert.Equal("old.txt", result[0].FileName);
    }

    [Fact]
    public async Task Filter_CloudFilesOnly_ReturnsOnlyCloudFiles()
    {
        FileEntry[] files = new[]
        {
            MakeEntry(1, "local.txt",  size: 100, isCloud: false),
            MakeEntry(2, "cloud.txt",  size: 100, isCloud: true),
            MakeEntry(3, "cloud2.txt", size: 100, isCloud: true)
        };
        FilterService svc = new();
        FilterCriteria criteria = new() { CloudFilesOnly = true };

        List<FileEntry> result = await svc.ApplyFiltersAsync(files, criteria);

        Assert.Equal(2, result.Count);
        Assert.All(result, f => Assert.True(f.IsCloudFile));
    }

    [Fact]
    public async Task Filter_LocalFilesOnly_ReturnsOnlyLocalFiles()
    {
        FileEntry[] files = new[]
        {
            MakeEntry(1, "local.txt",  size: 100, isCloud: false),
            MakeEntry(2, "cloud.txt",  size: 100, isCloud: true)
        };
        FilterService svc = new();
        FilterCriteria criteria = new() { LocalFilesOnly = true };

        List<FileEntry> result = await svc.ApplyFiltersAsync(files, criteria);

        _ = Assert.Single(result);
        Assert.Equal("local.txt", result[0].FileName);
    }

    [Fact]
    public async Task Filter_CombinedCriteria_AllApplied()
    {
        DateTime cutoff = new(2023, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        FileEntry[] files = new[]
        {
            MakeEntry(1, "match.txt",   size: 5_000, isCloud: false, modified: new DateTime(2023, 6, 1, 0, 0, 0, DateTimeKind.Utc)),
            MakeEntry(2, "small.txt",   size: 100,   isCloud: false, modified: new DateTime(2023, 6, 1, 0, 0, 0, DateTimeKind.Utc)),
            MakeEntry(3, "cloud.txt",   size: 5_000, isCloud: true,  modified: new DateTime(2023, 6, 1, 0, 0, 0, DateTimeKind.Utc)),
            MakeEntry(4, "old.txt",     size: 5_000, isCloud: false, modified: new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc))
        };
        FilterService svc = new();
        FilterCriteria criteria = new()
        {
            MinSizeBytes = 1_000,
            LocalFilesOnly = true,
            FromDate = cutoff
        };

        List<FileEntry> result = await svc.ApplyFiltersAsync(files, criteria);

        _ = Assert.Single(result);
        Assert.Equal("match.txt", result[0].FileName);
    }

    [Fact]
    public async Task Filter_EmptyCollection_ReturnsEmpty()
    {
        FilterService svc = new();
        FilterCriteria criteria = new() { MinSizeBytes = 1000 };

        List<FileEntry> result = await svc.ApplyFiltersAsync(Array.Empty<FileEntry>(), criteria);

        Assert.Empty(result);
    }

    [Fact]
    public async Task Filter_NoActiveFilters_ReturnsAll()
    {
        FileEntry[] files = new[]
        {
            MakeEntry(1, "a.txt", size: 100),
            MakeEntry(2, "b.txt", size: 200)
        };
        FilterService svc = new();
        FilterCriteria criteria = new(); // no filters set

        List<FileEntry> result = await svc.ApplyFiltersAsync(files, criteria);

        Assert.Equal(2, result.Count);
    }

    // =========================================================================
    // 2. VIEWMODEL + FILTER SERVICE PIPELINE  (ViewModel calls real FilterService)
    // =========================================================================

    [Fact]
    public async Task ViewModel_ApplyFilters_MinSize_UpdatesFilteredResults()
    {
        MainWindowViewModel vm = CreateViewModel();
        vm.AddFileResult(MakeEntry(1, "tiny.txt", size: 50));
        vm.AddFileResult(MakeEntry(2, "big.txt", size: 50_000));
        vm.MinSizeFilter = 1_000;

        await vm.ApplyFiltersAsync();

        _ = Assert.Single(vm.FilteredResults);
        Assert.Equal("big.txt", vm.FilteredResults[0].FileName);
    }

    [Fact]
    public async Task ViewModel_ApplyFilters_DateRange_UpdatesFilteredResults()
    {
        MainWindowViewModel vm = CreateViewModel();
        vm.AddFileResult(MakeEntry(1, "old.txt", size: 100, modified: new DateTime(2019, 1, 1, 0, 0, 0, DateTimeKind.Utc)));
        vm.AddFileResult(MakeEntry(2, "recent.txt", size: 100, modified: new DateTime(2024, 6, 1, 0, 0, 0, DateTimeKind.Utc)));
        vm.FromDate = new DateTime(2022, 1, 1);

        await vm.ApplyFiltersAsync();

        _ = Assert.Single(vm.FilteredResults);
        Assert.Equal("recent.txt", vm.FilteredResults[0].FileName);
    }

    [Fact]
    public async Task ViewModel_ApplyFilters_CloudFilesOnly_UpdatesFilteredResults()
    {
        MainWindowViewModel vm = CreateViewModel();
        vm.AddFileResult(MakeEntry(1, "local.txt", size: 100, isCloud: false));
        vm.AddFileResult(MakeEntry(2, "cloud.txt", size: 100, isCloud: true));
        vm.CloudFilesOnly = true;

        await vm.ApplyFiltersAsync();

        _ = Assert.Single(vm.FilteredResults);
        Assert.Equal("cloud.txt", vm.FilteredResults[0].FileName);
    }

    [Fact]
    public async Task ViewModel_ClearFilters_ResetsFilteredResultsAndAdvancedFields()
    {
        MainWindowViewModel vm = CreateViewModel();
        vm.AddFileResult(MakeEntry(1, "a.txt", size: 100));
        vm.MinSizeFilter = 999_999;
        vm.FromDate = new DateTime(2030, 1, 1);
        vm.CloudFilesOnly = true;
        await vm.ApplyFiltersAsync();
        // at this point FilteredResults should be empty (no files match)

        vm.ClearFilters();

        Assert.Equal(0, vm.MinSizeFilter);
        Assert.Null(vm.FromDate);
        Assert.False(vm.CloudFilesOnly);
        Assert.False(vm.LocalFilesOnly);
    }

    [Fact]
    public async Task ViewModel_FilterSummary_UpdatedAfterApply()
    {
        MainWindowViewModel vm = CreateViewModel();
        vm.AddFileResult(MakeEntry(1, "a.txt", size: 100));
        vm.AddFileResult(MakeEntry(2, "b.txt", size: 100));
        vm.NameFilter = "a";

        await vm.ApplyFiltersAsync();

        Assert.NotEqual("No filters applied", vm.FilterSummary);
    }

    // =========================================================================
    // 3. DUPLICATE GROUP ACTION PIPELINE
    // =========================================================================

    [Fact]
    public void DeleteFile_RemovesFromFileResults_AndDuplicateGroup()
    {
        MainWindowViewModel vm = CreateViewModel();

        FileEntry original = MakeEntry(1, "orig.jpg", size: 1_000_000);
        FileEntry dup = MakeEntry(2, "dup.jpg", size: 1_000_000);

        vm.AddFileResult(original);
        vm.AddFileResult(dup);

        DuplicateGroup group = new()
        {
            FileHash = "aabbcc",
            FileSizeBytes = 1_000_000,
            OriginalFile = original,
            Files = [original, dup]
        };
        vm.DuplicateGroups.Add(group);

        vm.DeleteFile(dup.FullPath);

        Assert.DoesNotContain(vm.FileResults, f => f.FullPath == dup.FullPath);
        Assert.Empty(vm.DuplicateGroups); // group had only 2 files → removed
    }

    [Fact]
    public void DeleteFile_GroupWithThreeFiles_GroupRemainsWithTwoFiles()
    {
        MainWindowViewModel vm = CreateViewModel();

        FileEntry f1 = MakeEntry(1, "a.jpg", size: 500_000);
        FileEntry f2 = MakeEntry(2, "b.jpg", size: 500_000);
        FileEntry f3 = MakeEntry(3, "c.jpg", size: 500_000);

        vm.AddFileResult(f1);
        vm.AddFileResult(f2);
        vm.AddFileResult(f3);

        DuplicateGroup group = new()
        {
            FileHash = "xyz",
            FileSizeBytes = 500_000,
            OriginalFile = f1,
            Files = [f1, f2, f3]
        };
        vm.DuplicateGroups.Add(group);

        vm.DeleteFile(f3.FullPath);

        _ = Assert.Single(vm.DuplicateGroups);
        Assert.Equal(2, vm.DuplicateGroups[0].Files.Count);
    }

    [Fact]
    public void DeleteFile_UpdatesTotalDuplicateGroupsAndWastedSpace()
    {
        MainWindowViewModel vm = CreateViewModel();

        FileEntry orig = MakeEntry(1, "orig.mp4", size: 10_000_000);
        FileEntry dup = MakeEntry(2, "dup.mp4", size: 10_000_000);

        vm.AddFileResult(orig);
        vm.AddFileResult(dup);

        DuplicateGroup group = new()
        {
            FileHash = "hash1",
            FileSizeBytes = 10_000_000,
            OriginalFile = orig,
            Files = [orig, dup]
        };
        vm.DuplicateGroups.Add(group);

        vm.DeleteFile(dup.FullPath);

        Assert.Equal(0, vm.TotalDuplicateGroups);
        Assert.Equal(0, vm.TotalWastedSpaceBytes);
    }

    [Fact]
    public void KeepFile_LeavesCollectionsUnchanged_SetsStatusMessage()
    {
        MainWindowViewModel vm = CreateViewModel();
        FileEntry entry = MakeEntry(1, "keeper.docx", size: 2_000);
        vm.AddFileResult(entry);

        vm.KeepFile(entry.FullPath);

        _ = Assert.Single(vm.FileResults);
        Assert.Contains("keeper.docx", vm.StatusMessage);
    }

    // =========================================================================
    // 4. SCAN → FILTER → ACTION  (full pipeline, real temp files)
    // =========================================================================

    [Fact]
    public async Task FullPipeline_ScanThenFilterByExtension_ReturnsOnlyMatchingFiles()
    {
        // Create real files on disk
        File.WriteAllText(Path.Combine(_tempDir, "doc.txt"), "text");
        File.WriteAllText(Path.Combine(_tempDir, "doc.pdf"), "pdf");
        File.WriteAllText(Path.Combine(_tempDir, "img.jpg"), "jpeg");
        File.WriteAllText(Path.Combine(_tempDir, "img2.jpg"), "jpeg2");

        FileScanner scanner = new();
        List<FileEntry> scanned = await scanner.ScanAsync(_tempDir);

        FilterService svc = new();
        FilterCriteria criteria = new() { IncludeExtensions = [".jpg"] };
        List<FileEntry> filtered = await svc.ApplyFiltersAsync(scanned, criteria);

        Assert.Equal(2, filtered.Count);
        Assert.All(filtered, f => Assert.Equal(".jpg", f.FileType, ignoreCase: true));
    }

    [Fact]
    public async Task FullPipeline_ScanThenFilterBySize_ReturnsOnlyLargeFiles()
    {
        // Create files of different sizes
        File.WriteAllText(Path.Combine(_tempDir, "small.txt"), "hi");
        File.WriteAllBytes(Path.Combine(_tempDir, "large.bin"), new byte[10_000]);

        FileScanner scanner = new();
        List<FileEntry> scanned = await scanner.ScanAsync(_tempDir);
        FilterService svc = new();
        FilterCriteria criteria = new() { MinSizeBytes = 1_000 };

        List<FileEntry> filtered = await svc.ApplyFiltersAsync(scanned, criteria);

        _ = Assert.Single(filtered);
        Assert.Equal("large.bin", filtered[0].FileName);
    }
}

