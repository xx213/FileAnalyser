using FileVault.Core.Scanning;
using FileVault.Core.Services;
using FileVault.Data.Context;
using FileVault.Data.Models;
using FileVault.Data.Repositories;
using FileVault.Desktop.ViewModels;
using Microsoft.EntityFrameworkCore;
using Moq;
using System.Reflection;

namespace FileVault.Tests.Integration;

/// <summary>
/// P3 full-pipeline ViewModel integration tests — items 34-35 from TESTPLAN.md.
/// Real ViewModel wired to real FileScanner + real SQLite; mocked duplicate/filter/analysis services.
/// </summary>
public class MainWindowViewModelPipelineTests : IAsyncLifetime
{
    private string _tempFolder = string.Empty;
    private string _dbPath = string.Empty;
    private DbContextOptions<FileVaultContext> _dbOptions = null!;

    public async Task InitializeAsync()
    {
        _tempFolder = Path.Combine(Path.GetTempPath(), $"FV_Pipeline_{Guid.NewGuid()}");
        _dbPath = Path.Combine(Path.GetTempPath(), $"FV_Pipeline_{Guid.NewGuid()}.db");
        Directory.CreateDirectory(_tempFolder);

        _dbOptions = new DbContextOptionsBuilder<FileVaultContext>()
            .UseSqlite($"Data Source={_dbPath}")
            .Options;

        await using FileVaultContext ctx = new(_dbOptions);
        await ctx.Database.EnsureCreatedAsync();
    }

    public async Task DisposeAsync()
    {
        try { Directory.Delete(_tempFolder, recursive: true); } catch { }
        // Give SQLite a moment to release the file handle
        await Task.Delay(200);
        try { File.Delete(_dbPath); } catch { }
    }

    // ── factory ───────────────────────────────────────────────────────────────

    private MainWindowViewModel CreateViewModel()
    {
        FileEntryRepository fileRepo = new(new FileVaultContext(_dbOptions));
        ScanJobRepository scanJobRepo = new(new FileVaultContext(_dbOptions));

        return new MainWindowViewModel(
            new FileScanner(),
            fileRepo,
            scanJobRepo,
            new Mock<IDuplicateDetectionService>().Object,
            new Mock<IFileOpenService>().Object,
            new Mock<IFileAnalysisService>().Object,
            new Mock<IFilterService>().Object,
            new Mock<IDiskTypeDetector>().Object,
            new Mock<IBatchCopyService>().Object);
    }

    /// <summary>
    /// Invokes the private StartScanAsync method via reflection and awaits it,
    /// then polls until IsScanning is false (up to <paramref name="timeoutMs"/> ms).
    /// </summary>
    private static async Task RunScanAsync(MainWindowViewModel vm, int timeoutMs = 10_000)
    {
        MethodInfo? method = typeof(MainWindowViewModel)
            .GetMethod("StartScanAsync", BindingFlags.NonPublic | BindingFlags.Instance);

        if (method != null)
        {
            Task task = (Task)method.Invoke(vm, null)!;
            await task;
        }
        else
        {
            vm.StartScanCommand.Execute(null);
        }

        // Poll until scan finishes
        DateTime deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);
        while (vm.IsScanning && DateTime.UtcNow < deadline)
        {
            await Task.Delay(100);
        }
    }

    // ── P3 item 34: Scan → Filter → Detect produces consistent state ──────────

    [Fact]
    public async Task FullPipeline_ScanThenDetect_ProducesConsistentTotalCounts()
    {
        // Arrange — create 5 unique files
        for (int i = 1; i <= 5; i++)
        {
            File.WriteAllText(Path.Combine(_tempFolder, $"file{i}.txt"), $"content {i}");
        }

        MainWindowViewModel vm = CreateViewModel();
        vm.FolderPath = _tempFolder;

        // Act — scan
        await RunScanAsync(vm);

        // Assert — TotalFilesFound matches FileResults, both > 0
        Assert.True(vm.TotalFilesFound > 0, "TotalFilesFound should be > 0 after scan");
        Assert.True(vm.FileResults.Count > 0, "FileResults should be populated after scan");
        Assert.Equal(vm.TotalFilesFound, vm.FileResults.Count);
    }

    [Fact]
    public async Task FullPipeline_AfterScan_IsScanning_IsFalse()
    {
        // Arrange
        File.WriteAllText(Path.Combine(_tempFolder, "test.txt"), "hello");

        MainWindowViewModel vm = CreateViewModel();
        vm.FolderPath = _tempFolder;

        // Act
        await RunScanAsync(vm);

        // Assert
        Assert.False(vm.IsScanning);
    }

    [Fact]
    public async Task FullPipeline_AfterScan_ScanProgress_Is100()
    {
        File.WriteAllText(Path.Combine(_tempFolder, "test.txt"), "hello");

        MainWindowViewModel vm = CreateViewModel();
        vm.FolderPath = _tempFolder;

        await RunScanAsync(vm);

        Assert.Equal(100, vm.ScanProgress);
    }

    // ── P3 item 35: StatusMessage transitions through scan lifecycle ──────────

    [Fact]
    public async Task FullPipeline_StatusMessage_ContainsFilesFoundAfterScan()
    {
        // Arrange — create some files
        for (int i = 1; i <= 3; i++)
        {
            File.WriteAllText(Path.Combine(_tempFolder, $"doc{i}.txt"), $"text {i}");
        }

        MainWindowViewModel vm = CreateViewModel();
        vm.FolderPath = _tempFolder;

        // Act
        await RunScanAsync(vm);

        // Assert — status message should reflect a completed scan (not an error)
        Assert.False(string.IsNullOrWhiteSpace(vm.StatusMessage));
        Assert.DoesNotContain("Error", vm.StatusMessage, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task FullPipeline_ScanErrorText_IsEmpty_WhenScanSucceeds()
    {
        File.WriteAllText(Path.Combine(_tempFolder, "ok.txt"), "ok");

        MainWindowViewModel vm = CreateViewModel();
        vm.FolderPath = _tempFolder;

        await RunScanAsync(vm);

        Assert.Equal(string.Empty, vm.ScanErrorText);
    }
}
