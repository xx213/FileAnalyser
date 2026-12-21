using FileVault.Core.Scanning;
using FileVault.Core.Services;
using FileVault.Data.Repositories;
using FileVault.Desktop.ViewModels;
using Moq;
using System.Windows.Input;

namespace FileVault.Tests.UI;

/// <summary>
/// P1 ViewModel command tests — items 12-15 from TESTPLAN.md.
/// OpenFolderCommand / OpenFileCommand existence, path forwarding,
/// and StartScan CanExecute guard while scanning.
/// </summary>
public class MainWindowViewModelP1Tests
{
    // ── TestableMainWindowViewModel (mirrors existing pattern) ────────────────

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

    private static (TestableMainWindowViewModel vm, Mock<IFileOpenService> mockFileOpen) CreateViewModel()
    {
        Mock<IFileScanner> mockScanner = new();
        Mock<IFileEntryRepository> mockFileRepo = new();
        Mock<IScanJobRepository> mockScanRepo = new();
        Mock<IDuplicateDetectionService> mockDupService = new();
        Mock<IFileOpenService> mockFileOpen = new();
        Mock<IFileAnalysisService> mockAnalysis = new();
        Mock<IFilterService> mockFilter = new();

        var vm = new TestableMainWindowViewModel(
            mockScanner.Object,
            mockFileRepo.Object,
            mockScanRepo.Object,
            mockDupService.Object,
            mockFileOpen.Object,
            mockAnalysis.Object,
            mockFilter.Object,
            new Mock<IDiskTypeDetector>().Object,
            new Mock<IBatchCopyService>().Object);

        return (vm, mockFileOpen);
    }

    // ── P1 item 12: OpenFolderCommand is not null ─────────────────────────────

    [Fact]
    public void OpenFolderCommand_IsNotNull()
    {
        (TestableMainWindowViewModel vm, _) = CreateViewModel();
        Assert.NotNull(vm.OpenFolderCommand);
    }

    // ── P1 item 13: OpenFileCommand is not null ───────────────────────────────

    [Fact]
    public void OpenFileCommand_IsNotNull()
    {
        (TestableMainWindowViewModel vm, _) = CreateViewModel();
        Assert.NotNull(vm.OpenFileCommand);
    }

    // ── P1 item 14: OpenFolderCommand passes correct path to IFileOpenService ─

    [Fact]
    public void OpenFolderCommand_Execute_CallsOpenContainingFolderWithCorrectPath()
    {
        (TestableMainWindowViewModel vm, Mock<IFileOpenService> mockFileOpen) = CreateViewModel();
        const string testPath = @"C:\Users\test\documents\file.txt";

        vm.OpenFileFolder(testPath);

        mockFileOpen.Verify(s => s.OpenContainingFolder(testPath), Times.Once);
    }

    [Fact]
    public void OpenFileCommand_Execute_CallsOpenFileWithCorrectPath()
    {
        (TestableMainWindowViewModel vm, Mock<IFileOpenService> mockFileOpen) = CreateViewModel();
        const string testPath = @"C:\Users\test\documents\file.txt";

        vm.OpenFile(testPath);

        mockFileOpen.Verify(s => s.OpenFile(testPath), Times.Once);
    }

    // ── P1 item 15: StartScanCommand CanExecute is false while IsScanning ─────

    [Fact]
    public void StartScanCommand_CanExecute_ReturnsFalse_WhenIsScanning()
    {
        (TestableMainWindowViewModel vm, _) = CreateViewModel();

        // Directly set IsScanning — CanStartScan checks this flag
        vm.IsScanning = true;

        Assert.False(vm.StartScanCommand.CanExecute(null));
    }

    [Fact]
    public void StartScanCommand_CanExecute_ReturnsFalse_WhenFolderPathIsEmpty()
    {
        (TestableMainWindowViewModel vm, _) = CreateViewModel();

        vm.FolderPath = string.Empty;

        Assert.False(vm.StartScanCommand.CanExecute(null));
    }

    [Fact]
    public void StartScanCommand_CanExecute_ReturnsFalse_WhenFolderDoesNotExist()
    {
        (TestableMainWindowViewModel vm, _) = CreateViewModel();

        vm.FolderPath = @"C:\This\Path\Does\Not\Exist\At\All\9z9z9z";

        Assert.False(vm.StartScanCommand.CanExecute(null));
    }

    [Fact]
    public void StartScanCommand_CanExecute_ReturnsTrue_WhenFolderExistsAndNotScanning()
    {
        (TestableMainWindowViewModel vm, _) = CreateViewModel();

        vm.FolderPath = Path.GetTempPath(); // guaranteed to exist
        vm.IsScanning = false;

        Assert.True(vm.StartScanCommand.CanExecute(null));
    }
}
