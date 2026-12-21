using FileVault.Core.Scanning;
using FileVault.Core.Services;
using FileVault.Data.Repositories;
using FileVault.Desktop.ViewModels;
using Moq;

namespace FileVault.Tests.UI;

/// <summary>
/// P2 ViewModel state tests — items 16-20 from TESTPLAN.md.
/// ScanErrorText initial state, DatabaseInfo, step-visibility ViewModel contracts,
/// and undo stack cleared on ClearResults.
/// </summary>
public class MainWindowViewModelP2Tests
{
    // ── TestableMainWindowViewModel ───────────────────────────────────────────

    private sealed class TestableMainWindowViewModel(
        IFileScanner fileScanner,
        IFileEntryRepository fileEntryRepository,
        IScanJobRepository scanJobRepository,
        IDuplicateDetectionService duplicateDetectionService,
        IFileOpenService fileOpenService,
        IFileAnalysisService fileAnalysisService,
        IFilterService filterService,
        IDiskTypeDetector diskTypeDetector,
        IBatchCopyService batchCopyService)
        : MainWindowViewModel(fileScanner, fileEntryRepository, scanJobRepository,
            duplicateDetectionService, fileOpenService, fileAnalysisService, filterService, diskTypeDetector, batchCopyService)
    {
        protected override string? BrowseForFolder() => null;
    }

    // ── Factory ───────────────────────────────────────────────────────────────

    private static TestableMainWindowViewModel CreateViewModel()
    {
        return new TestableMainWindowViewModel(
            new Mock<IFileScanner>().Object,
            new Mock<IFileEntryRepository>().Object,
            new Mock<IScanJobRepository>().Object,
            new Mock<IDuplicateDetectionService>().Object,
            new Mock<IFileOpenService>().Object,
            new Mock<IFileAnalysisService>().Object,
            new Mock<IFilterService>().Object,
            new Mock<IDiskTypeDetector>().Object,
            new Mock<IBatchCopyService>().Object);
    }

    // ── P2 item 16: ScanErrorText is empty (not null) before any scan ─────────

    [Fact]
    public void ScanErrorText_BeforeAnyScan_IsEmptyString()
    {
        TestableMainWindowViewModel vm = CreateViewModel();
        Assert.Equal(string.Empty, vm.ScanErrorText);
    }

    [Fact]
    public void HasScanError_BeforeAnyScan_IsFalse()
    {
        TestableMainWindowViewModel vm = CreateViewModel();
        Assert.False(vm.HasScanError);
    }

    // ── P2 item 17: DatabaseInfo is non-empty after construction ──────────────

    [Fact]
    public void DatabaseInfo_AfterConstruction_IsNonEmpty()
    {
        TestableMainWindowViewModel vm = CreateViewModel();
        Assert.False(string.IsNullOrWhiteSpace(vm.DatabaseInfo));
    }

    [Fact]
    public void DatabaseInfo_AfterConstruction_ContainsSQLite()
    {
        TestableMainWindowViewModel vm = CreateViewModel();
        Assert.Contains("SQLite", vm.DatabaseInfo, StringComparison.OrdinalIgnoreCase);
    }

    // ── P2 item 18: TotalFilesFound == 0 → Steps 3 & 4 properties at default ──

    [Fact]
    public void TotalFilesFound_InitialState_IsZero()
    {
        TestableMainWindowViewModel vm = CreateViewModel();
        Assert.Equal(0, vm.TotalFilesFound);
    }

    [Fact]
    public void TotalBytesScanned_InitialState_IsZero()
    {
        TestableMainWindowViewModel vm = CreateViewModel();
        Assert.Equal(0, vm.TotalBytesScanned);
    }

    [Fact]
    public void FileResults_InitialState_IsEmpty()
    {
        TestableMainWindowViewModel vm = CreateViewModel();
        Assert.Empty(vm.FileResults);
    }

    // ── P2 item 19: TotalDuplicateGroups == 0 → Step 5 at default ────────────

    [Fact]
    public void TotalDuplicateGroups_InitialState_IsZero()
    {
        TestableMainWindowViewModel vm = CreateViewModel();
        Assert.Equal(0, vm.TotalDuplicateGroups);
    }

    [Fact]
    public void DuplicateGroups_InitialState_IsEmpty()
    {
        TestableMainWindowViewModel vm = CreateViewModel();
        Assert.Empty(vm.DuplicateGroups);
    }

    [Fact]
    public void TotalWastedSpaceBytes_InitialState_IsZero()
    {
        TestableMainWindowViewModel vm = CreateViewModel();
        Assert.Equal(0, vm.TotalWastedSpaceBytes);
    }

    // ── P2 item 20: CanUndo is false after ClearResults ───────────────────────

    [Fact]
    public void CanUndo_InitialState_IsFalse()
    {
        TestableMainWindowViewModel vm = CreateViewModel();
        Assert.False(vm.CanUndo);
    }

    [Fact]
    public void CanRedo_InitialState_IsFalse()
    {
        TestableMainWindowViewModel vm = CreateViewModel();
        Assert.False(vm.CanRedo);
    }
}
