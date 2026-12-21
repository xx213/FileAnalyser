using FileVault.Core.Scanning;
using FileVault.Core.Services;
using FileVault.Data.Models;
using FileVault.Data.Repositories;
using FileVault.Desktop.ViewModels;
using Moq;

namespace FileVault.Tests.Unit;

/// <summary>
/// Unit tests for ViewModel export commands:
/// ExportCsvCommand, ExportJsonCommand, ExportDuplicatesJsonCommand.
/// </summary>
public class MainWindowViewModelExportCommandTests
{
    private const string DefaultFolderDialogSentinel = "__DEFAULT_FOLDER_DIALOG__";

    // ── test subclass overrides PromptSaveFilePath ────────────────────────────

    private sealed class TestableViewModel : MainWindowViewModel
    {
        private readonly string? _saveDialogResult;
        private readonly string? _folderDialogResult;

        public TestableViewModel(
            IFileScanner fileScanner,
            IFileEntryRepository fileEntryRepository,
            IScanJobRepository scanJobRepository,
            IDuplicateDetectionService duplicateDetectionService,
            IFileOpenService fileOpenService,
            IFileAnalysisService fileAnalysisService,
            IFilterService filterService,
            IExportService exportService,
            string? saveDialogResult,
            string? folderDialogResult = null)
            : base(fileScanner, fileEntryRepository, scanJobRepository,
                   duplicateDetectionService, fileOpenService, fileAnalysisService,
                   filterService, new Mock<IDiskTypeDetector>().Object, new Mock<IBatchCopyService>().Object, exportService)
        {
            _saveDialogResult = saveDialogResult;
            _folderDialogResult = folderDialogResult;
        }

        protected override string? PromptSaveFilePath(string filter, string defaultName)
            => _saveDialogResult;

        protected override string? BrowseForFolder()
            => _folderDialogResult;

        public bool ConfirmResult { get; set; } = true;
        protected override bool ConfirmDeleteDuplicates(long count) => ConfirmResult;

        public void SetDuplicateAnalysisRunForTest(bool value)
        {
            typeof(MainWindowViewModel)
                .GetProperty(nameof(HasDuplicateAnalysisRun), System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public)!
                .SetValue(this, value);
        }
    }

    // ── factory ───────────────────────────────────────────────────────────────

    private static int _fileIdCounter = 0;
    private static FileEntry MakeFile(string name = "test.txt") => new()
    {
        Id = System.Threading.Interlocked.Increment(ref _fileIdCounter),
        FileName = name,
        FullPath = $@"C:\Dir\{name}",
        DirectoryPath = @"C:\Dir",
        FileType = ".txt",
        SizeBytes = 1024,
        LastModified = DateTime.UtcNow
    };

    private static FileEntryViewModel MakeFileVm(string name = "test.txt") => new(MakeFile(name));

    private static DuplicateGroup MakeGroup()
    {
        FileEntry f1 = MakeFile("a.txt");
        FileEntry f2 = MakeFile("b.txt");
        return new DuplicateGroup
        {
            FileHash = "hash1",
            FileSizeBytes = 1024,
            Files = [f1, f2]
        };
    }

    private TestableViewModel CreateVm(
        Mock<IExportService>? exportMock = null,
        string? saveDialogResult = @"C:\Temp\export.csv",
        string? folderDialogResult = DefaultFolderDialogSentinel,
        Mock<IFileOpenService>? fileOpenMock = null)
    {
        bool isNewMock = exportMock == null;
        exportMock ??= new Mock<IExportService>();
        if (isNewMock)
        {
            _ = exportMock.Setup(e => e.ExportToCsvAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                      .Returns(Task.CompletedTask);
            _ = exportMock.Setup(e => e.ExportToJsonAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                      .Returns(Task.CompletedTask);
            _ = exportMock.Setup(e => e.ExportDuplicatesToJsonAsync(It.IsAny<IEnumerable<DuplicateGroup>>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                      .Returns(Task.CompletedTask);
            _ = exportMock.Setup(e => e.ExportDeduplicatedLibraryToFolderAsync(
                    It.IsAny<IEnumerable<FileEntry>>(),
                    It.IsAny<IEnumerable<DuplicateGroup>>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<IProgress<ExportProgressInfo>>(),
                    It.IsAny<IProgress<string>>(),
                    It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);
            _ = exportMock.Setup(e => e.ExportUniqueFilesToFolderAsync(
                    It.IsAny<IEnumerable<FileEntry>>(),
                    It.IsAny<IEnumerable<DuplicateGroup>>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<IProgress<ExportProgressInfo>>(),
                    It.IsAny<IProgress<string>>(),
                    It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);
            _ = exportMock.Setup(e => e.DeleteDuplicatesAsync(
                    It.IsAny<IEnumerable<DuplicateGroup>>(),
                    It.IsAny<IProgress<ExportProgressInfo>>(),
                    It.IsAny<IProgress<string>>(),
                    It.IsAny<CancellationToken>()))
                .ReturnsAsync(0);
            _ = exportMock.Setup(e => e.CopyAllFilesToFolderAsync(
                    It.IsAny<IEnumerable<FileEntry>>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<IProgress<ExportProgressInfo>>(),
                    It.IsAny<IProgress<string>>(),
                    It.IsAny<CancellationToken>()))
                .Returns(Task.CompletedTask);
        }

        return new TestableViewModel(
            new Mock<IFileScanner>().Object,
            new Mock<IFileEntryRepository>().Object,
            new Mock<IScanJobRepository>().Object,
            new Mock<IDuplicateDetectionService>().Object,
            (fileOpenMock ?? new Mock<IFileOpenService>()).Object,
            new Mock<IFileAnalysisService>().Object,
            new Mock<IFilterService>().Object,
            exportMock.Object,
            saveDialogResult,
            folderDialogResult == DefaultFolderDialogSentinel
                ? Path.GetTempPath().TrimEnd(Path.DirectorySeparatorChar)
                : folderDialogResult);
    }

    // ── ExportCsvCommand ──────────────────────────────────────────────────────

    [Fact]
    public void ExportCsvCommand_IsNotNull()
    {
        TestableViewModel vm = CreateVm();
        Assert.NotNull(vm.ExportCsvCommand);
    }

    [Fact]
    public void ExportCsvCommand_CannotExecute_WhenNoFiles()
    {
        TestableViewModel vm = CreateVm();
        Assert.False(vm.ExportCsvCommand.CanExecute(null));
    }

    [Fact]
    public void ExportCsvCommand_CanExecute_WhenFilesExist()
    {
        TestableViewModel vm = CreateVm();
        vm.FileResults.Add(MakeFileVm());
        Assert.True(vm.ExportCsvCommand.CanExecute(null));
    }

    [Fact]
    public async Task ExportCsvCommand_CallsExportService_WhenFilesExistAndPathSelected()
    {
        Mock<IExportService> exportMock = new();
        _ = exportMock.Setup(e => e.ExportToCsvAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                  .Returns(Task.CompletedTask);

        TestableViewModel vm = CreateVm(exportMock, @"C:\Temp\out.csv");
        vm.FileResults.Add(MakeFileVm());

        await vm.ExportCsvAsync();

        exportMock.Verify(e => e.ExportToCsvAsync(
            It.IsAny<IEnumerable<FileEntry>>(), @"C:\Temp\out.csv", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ExportCsvAsync_WhenDialogCancelled_DoesNotCallService()
    {
        Mock<IExportService> exportMock = new();
        TestableViewModel vm = CreateVm(exportMock, saveDialogResult: null);
        vm.FileResults.Add(MakeFileVm());

        await vm.ExportCsvAsync();

        exportMock.Verify(e => e.ExportToCsvAsync(
            It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ExportCsvAsync_SetsStatusMessage_OnSuccess()
    {
        TestableViewModel vm = CreateVm(saveDialogResult: @"C:\Temp\out.csv");
        vm.FileResults.Add(MakeFileVm());

        await vm.ExportCsvAsync();

        Assert.Contains("out.csv", vm.StatusMessage);
    }

    [Fact]
    public async Task ExportCsvAsync_SetsStatusMessage_OnServiceException()
    {
        Mock<IExportService> exportMock = new();
        _ = exportMock.Setup(e => e.ExportToCsvAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                  .ThrowsAsync(new IOException("disk full"));
        _ = exportMock.Setup(e => e.ExportToJsonAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                  .Returns(Task.CompletedTask);
        _ = exportMock.Setup(e => e.ExportDuplicatesToJsonAsync(It.IsAny<IEnumerable<DuplicateGroup>>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                  .Returns(Task.CompletedTask);

        TestableViewModel vm = new(
            new Mock<IFileScanner>().Object,
            new Mock<IFileEntryRepository>().Object,
            new Mock<IScanJobRepository>().Object,
            new Mock<IDuplicateDetectionService>().Object,
            new Mock<IFileOpenService>().Object,
            new Mock<IFileAnalysisService>().Object,
            new Mock<IFilterService>().Object,
            exportMock.Object,
            @"C:\Temp\out.csv");

        vm.FileResults.Add(MakeFileVm());

        await vm.ExportCsvAsync();

        Assert.Contains("Export failed", vm.StatusMessage);
        Assert.Contains("disk full", vm.StatusMessage);
    }

    // ── ExportJsonCommand ─────────────────────────────────────────────────────

    [Fact]
    public void ExportJsonCommand_IsNotNull()
    {
        TestableViewModel vm = CreateVm();
        Assert.NotNull(vm.ExportJsonCommand);
    }

    [Fact]
    public void ExportJsonCommand_CannotExecute_WhenNoFiles()
    {
        TestableViewModel vm = CreateVm();
        Assert.False(vm.ExportJsonCommand.CanExecute(null));
    }

    [Fact]
    public async Task ExportJsonAsync_CallsExportService_WhenFilesExistAndPathSelected()
    {
        Mock<IExportService> exportMock = new();
        _ = exportMock.Setup(e => e.ExportToJsonAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                  .Returns(Task.CompletedTask);

        TestableViewModel vm = CreateVm(exportMock, @"C:\Temp\out.json");
        vm.AddFileResult(MakeFile());

        await vm.ExportJsonAsync();

        exportMock.Verify(e => e.ExportToJsonAsync(
            It.IsAny<IEnumerable<FileEntry>>(), @"C:\Temp\out.json", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ExportJsonAsync_WhenDialogCancelled_DoesNotCallService()
    {
        Mock<IExportService> exportMock = new();
        TestableViewModel vm = CreateVm(exportMock, saveDialogResult: null);
        vm.AddFileResult(MakeFile());

        await vm.ExportJsonAsync();

        exportMock.Verify(e => e.ExportToJsonAsync(
            It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // ── ExportDuplicatesJsonCommand ───────────────────────────────────────────

    [Fact]
    public void ExportDuplicatesJsonCommand_IsNotNull()
    {
        TestableViewModel vm = CreateVm();
        Assert.NotNull(vm.ExportDuplicatesJsonCommand);
    }

    [Fact]
    public void ExportDuplicatesJsonCommand_CannotExecute_WhenNoDuplicates()
    {
        TestableViewModel vm = CreateVm();
        Assert.False(vm.ExportDuplicatesJsonCommand.CanExecute(null));
    }

    [Fact]
    public void ExportDuplicatesJsonCommand_CanExecute_WhenDuplicatesExist()
    {
        TestableViewModel vm = CreateVm();
        vm.DuplicateGroups.Add(MakeGroup());
        Assert.True(vm.ExportDuplicatesJsonCommand.CanExecute(null));
    }

    [Fact]
    public async Task ExportDuplicatesJsonAsync_CallsExportService()
    {
        Mock<IExportService> exportMock = new();
        _ = exportMock.Setup(e => e.ExportDuplicatesToJsonAsync(It.IsAny<IEnumerable<DuplicateGroup>>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                  .Returns(Task.CompletedTask);

        TestableViewModel vm = CreateVm(exportMock, @"C:\Temp\dups.json");
        vm.DuplicateGroups.Add(MakeGroup());

        await vm.ExportDuplicatesJsonAsync();

        exportMock.Verify(e => e.ExportDuplicatesToJsonAsync(
            It.IsAny<IEnumerable<DuplicateGroup>>(), @"C:\Temp\dups.json", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ExportDuplicatesJsonAsync_WhenDialogCancelled_DoesNotCallService()
    {
        Mock<IExportService> exportMock = new();
        TestableViewModel vm = CreateVm(exportMock, saveDialogResult: null);
        vm.DuplicateGroups.Add(MakeGroup());

        await vm.ExportDuplicatesJsonAsync();

        exportMock.Verify(e => e.ExportDuplicatesToJsonAsync(
            It.IsAny<IEnumerable<DuplicateGroup>>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ExportDuplicatesJsonAsync_SetsStatusMessage_OnSuccess()
    {
        TestableViewModel vm = CreateVm(saveDialogResult: @"C:\Temp\dups.json");
        vm.DuplicateGroups.Add(MakeGroup());

        await vm.ExportDuplicatesJsonAsync();

        Assert.Contains("dups.json", vm.StatusMessage);
    }

    // ── ExportOriginalsCommand ─────────────────────────────────────────────

    [Fact]
    public void ExportOriginalsCommand_IsNotNull()
    {
        TestableViewModel vm = CreateVm();
        Assert.NotNull(vm.ExportOriginalsCommand);
    }

    [Fact]
    public void ExportOriginalsCommand_CannotExecute_WhenNoDuplicates()
    {
        TestableViewModel vm = CreateVm();
        Assert.False(vm.ExportOriginalsCommand.CanExecute(null));
    }

    [Fact]
    public void ExportOriginalsCommand_CanExecute_WhenDuplicatesExist()
    {
        TestableViewModel vm = CreateVm();
        vm.DuplicateGroups.Add(MakeGroup());
        Assert.True(vm.ExportOriginalsCommand.CanExecute(null));
    }

    [Fact]
    public async Task ExportOriginalsAsync_CallsExportService()
    {
        Mock<IExportService> exportMock = new();
        _ = exportMock.Setup(e => e.ExportOriginalsToFolderAsync(
            It.IsAny<IEnumerable<DuplicateGroup>>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<IProgress<ExportProgressInfo>>(),
            It.IsAny<IProgress<string>>(),
            It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        TestableViewModel vm = CreateVm(exportMock);
        vm.DuplicateGroups.Add(MakeGroup());
        // Simulate folder selection
        vm.FolderPath = @"C:\Source";
        // Call ExportOriginalsAsync
        await vm.ExportOriginalsAsync();
        exportMock.Verify(e => e.ExportOriginalsToFolderAsync(
            It.IsAny<IEnumerable<DuplicateGroup>>(),
            @"C:\Source",
            It.IsAny<string>(),
            It.IsAny<IProgress<ExportProgressInfo>>(),
            It.IsAny<IProgress<string>>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ExportOriginalsAsync_WhenDialogCancelled_DoesNotCallService()
    {
        Mock<IExportService> exportMock = new();
        TestableViewModel vm = CreateVm(exportMock, saveDialogResult: null, folderDialogResult: null);
        vm.DuplicateGroups.Add(MakeGroup());

        await vm.ExportOriginalsAsync();

        exportMock.Verify(e => e.ExportOriginalsToFolderAsync(
            It.IsAny<IEnumerable<DuplicateGroup>>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<IProgress<ExportProgressInfo>>(),
            It.IsAny<IProgress<string>>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public void ExportDeduplicatedLibraryCommand_IsNotNull()
    {
        TestableViewModel vm = CreateVm();
        Assert.NotNull(vm.ExportDeduplicatedLibraryCommand);
    }

    [Fact]
    public void ExportUniqueFilesCommand_IsNotNull()
    {
        TestableViewModel vm = CreateVm();
        Assert.NotNull(vm.ExportUniqueFilesCommand);
    }

    [Fact]
    public void ExportUniqueFilesCommand_IsDisabled_BeforeDuplicateAnalysisRuns()
    {
        TestableViewModel vm = CreateVm();
        vm.AddFileResult(MakeFile("unique.txt"));

        Assert.False(vm.ExportUniqueFilesCommand.CanExecute(null));
    }

    [Fact]
    public void ExportDeduplicatedLibraryCommand_CanExecute_WhenUniqueOrOriginalFilesExist()
    {
        TestableViewModel vm = CreateVm();
        vm.AddFileResult(MakeFile());
        Assert.True(vm.ExportDeduplicatedLibraryCommand.CanExecute(null));
    }

    [Fact]
    public async Task ExportDeduplicatedLibraryAsync_CallsExportService()
    {
        Mock<IExportService> exportMock = new();
        _ = exportMock.Setup(e => e.ExportToCsvAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<string>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _ = exportMock.Setup(e => e.ExportToJsonAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<string>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _ = exportMock.Setup(e => e.ExportDuplicatesToJsonAsync(It.IsAny<IEnumerable<DuplicateGroup>>(), It.IsAny<string>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _ = exportMock.Setup(e => e.ExportDeduplicatedLibraryToFolderAsync(
                It.IsAny<IEnumerable<FileEntry>>(),
                It.IsAny<IEnumerable<DuplicateGroup>>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<IProgress<ExportProgressInfo>>(),
                It.IsAny<IProgress<string>>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        TestableViewModel vm = CreateVm(exportMock);
        vm.FolderPath = @"C:\Source";
        vm.AddFileResult(MakeFile("unique.txt"));

        await vm.ExportDeduplicatedLibraryAsync();

        exportMock.Verify(e => e.ExportDeduplicatedLibraryToFolderAsync(
            It.IsAny<IEnumerable<FileEntry>>(),
            It.IsAny<IEnumerable<DuplicateGroup>>(),
            @"C:\Source",
            It.IsAny<string>(),
            It.IsAny<IProgress<ExportProgressInfo>>(),
            It.IsAny<IProgress<string>>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ExportUniqueFilesAsync_CallsExportService()
    {
        Mock<IExportService> exportMock = new();
        _ = exportMock.Setup(e => e.ExportToCsvAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<string>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _ = exportMock.Setup(e => e.ExportToJsonAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<string>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _ = exportMock.Setup(e => e.ExportDuplicatesToJsonAsync(It.IsAny<IEnumerable<DuplicateGroup>>(), It.IsAny<string>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _ = exportMock.Setup(e => e.ExportUniqueFilesToFolderAsync(
                It.IsAny<IEnumerable<FileEntry>>(),
                It.IsAny<IEnumerable<DuplicateGroup>>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<IProgress<ExportProgressInfo>>(),
                It.IsAny<IProgress<string>>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        TestableViewModel vm = CreateVm(exportMock);
        vm.FolderPath = @"C:\Source";
        vm.AddFileResult(MakeFile("unique.txt"));
        vm.SetDuplicateAnalysisRunForTest(true);

        await vm.ExportUniqueFilesAsync();

        exportMock.Verify(e => e.ExportUniqueFilesToFolderAsync(
            It.IsAny<IEnumerable<FileEntry>>(),
            It.IsAny<IEnumerable<DuplicateGroup>>(),
            @"C:\Source",
            It.IsAny<string>(),
            It.IsAny<IProgress<ExportProgressInfo>>(),
            It.IsAny<IProgress<string>>(),
            It.IsAny<CancellationToken>()), Times.Once);

        Assert.Contains("Export unique files", vm.CurrentOperationName);
        Assert.True(vm.OperationTotalFiles > 0);
    }

    // ── DeleteDuplicatesCommand ───────────────────────────────────────────────

    [Fact]
    public void DeleteDuplicatesCommand_IsNotNull()
    {
        TestableViewModel vm = CreateVm();
        Assert.NotNull(vm.DeleteDuplicatesCommand);
    }

    [Fact]
    public void DeleteDuplicatesCommand_IsDisabled_WhenNoDuplicateGroupsWithOriginal()
    {
        TestableViewModel vm = CreateVm();
        // Group with no identified original — command should be disabled
        DuplicateGroup groupNoOriginal = new()
        {
            FileHash = "abc",
            FileSizeBytes = 100,
            Files = [MakeFile("a.txt"), MakeFile("b.txt")],
            OriginalFile = null
        };
        vm.DuplicateGroups.Add(groupNoOriginal);
        Assert.False(vm.DeleteDuplicatesCommand.CanExecute(null));
    }

    [Fact]
    public void DeleteDuplicatesCommand_IsEnabled_WhenGroupHasIdentifiedOriginalAndDuplicates()
    {
        TestableViewModel vm = CreateVm();
        FileEntry orig = MakeFile("orig.txt");
        DuplicateGroup group = new()
        {
            FileHash = "abc",
            FileSizeBytes = 100,
            Files = [orig, MakeFile("dup.txt")],
            OriginalFile = orig
        };
        vm.DuplicateGroups.Add(group);
        Assert.True(vm.DeleteDuplicatesCommand.CanExecute(null));
    }

    [Fact]
    public async Task DeleteDuplicatesAsync_CallsExportService_WhenConfirmed()
    {
        Mock<IExportService> exportMock = new();
        _ = exportMock.Setup(e => e.DeleteDuplicatesAsync(
                It.IsAny<IEnumerable<DuplicateGroup>>(),
                It.IsAny<IProgress<ExportProgressInfo>>(),
                It.IsAny<IProgress<string>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(1);

        TestableViewModel vm = CreateVm(exportMock);
        FileEntry orig = MakeFile("orig.txt");
        DuplicateGroup group = new()
        {
            FileHash = "abc",
            FileSizeBytes = 100,
            Files = [orig, MakeFile("dup.txt")],
            OriginalFile = orig
        };
        vm.DuplicateGroups.Add(group);
        vm.ConfirmResult = true;

        await vm.DeleteDuplicatesAsync();

        exportMock.Verify(e => e.DeleteDuplicatesAsync(
            It.IsAny<IEnumerable<DuplicateGroup>>(),
            It.IsAny<IProgress<ExportProgressInfo>>(),
            It.IsAny<IProgress<string>>(),
            It.IsAny<CancellationToken>()), Times.Once);
        Assert.Contains("Deleted 1", vm.StatusMessage);
    }

    [Fact]
    public async Task DeleteDuplicatesAsync_DoesNotCallService_WhenCancelled()
    {
        Mock<IExportService> exportMock = new();

        TestableViewModel vm = CreateVm(exportMock);
        FileEntry orig = MakeFile("orig.txt");
        DuplicateGroup group = new()
        {
            FileHash = "abc",
            FileSizeBytes = 100,
            Files = [orig, MakeFile("dup.txt")],
            OriginalFile = orig
        };
        vm.DuplicateGroups.Add(group);
        vm.ConfirmResult = false;

        await vm.DeleteDuplicatesAsync();

        exportMock.Verify(e => e.DeleteDuplicatesAsync(
            It.IsAny<IEnumerable<DuplicateGroup>>(),
            It.IsAny<IProgress<ExportProgressInfo>>(),
            It.IsAny<IProgress<string>>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task DeleteDuplicatesAsync_SetsStatusMessage_WhenNoDeletableGroups()
    {
        TestableViewModel vm = CreateVm();
        // No groups at all
        await vm.DeleteDuplicatesAsync();
        Assert.Contains("No duplicate files", vm.StatusMessage);
    }

    // ── CopyAllFilesToFolderCommand ───────────────────────────────────────────

    [Fact]
    public void CopyAllFilesToFolderCommand_IsNotNull()
    {
        TestableViewModel vm = CreateVm();
        Assert.NotNull(vm.CopyAllFilesToFolderCommand);
    }

    [Fact]
    public void CopyAllFilesToFolderCommand_IsDisabled_WhenNoFiles()
    {
        TestableViewModel vm = CreateVm();
        Assert.False(vm.CopyAllFilesToFolderCommand.CanExecute(null));
    }

    [Fact]
    public void CopyAllFilesToFolderCommand_IsEnabled_AfterFilesAdded()
    {
        TestableViewModel vm = CreateVm();
        vm.AddFileResult(MakeFile("file.txt"));
        Assert.True(vm.CopyAllFilesToFolderCommand.CanExecute(null));
    }

    [Fact]
    public async Task CopyAllFilesToFolderAsync_CallsService_WithCorrectSourceRoot()
    {
        Mock<IExportService> exportMock = new();
        exportMock
            .Setup(e => e.CopyAllFilesToFolderAsync(
                It.IsAny<IEnumerable<FileEntry>>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<IProgress<ExportProgressInfo>>(),
                It.IsAny<IProgress<string>>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        TestableViewModel vm = CreateVm(exportMock);
        vm.FolderPath = @"C:\MyPhotos";
        vm.AddFileResult(MakeFile("img.jpg"));

        await vm.CopyAllFilesToFolderAsync();

        exportMock.Verify(e => e.CopyAllFilesToFolderAsync(
            It.IsAny<IEnumerable<FileEntry>>(),
            @"C:\MyPhotos",
            It.IsAny<string>(),
            It.IsAny<IProgress<ExportProgressInfo>>(),
            It.IsAny<IProgress<string>>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CopyAllFilesToFolderAsync_SetsStatusMessage_WhenNoFiles()
    {
        TestableViewModel vm = CreateVm();
        await vm.CopyAllFilesToFolderAsync();
        Assert.Contains("Run a scan first", vm.StatusMessage);
    }

    [Fact]
    public async Task CopyAllFilesToFolderAsync_SetsStatusMessage_OnSuccess()
    {
        Mock<IExportService> exportMock = new();
        exportMock
            .Setup(e => e.CopyAllFilesToFolderAsync(
                It.IsAny<IEnumerable<FileEntry>>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<IProgress<ExportProgressInfo>>(),
                It.IsAny<IProgress<string>>(),
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        TestableViewModel vm = CreateVm(exportMock);
        vm.FolderPath = @"C:\Source";
        vm.AddFileResult(MakeFile("a.txt"));

        await vm.CopyAllFilesToFolderAsync();

        Assert.Contains("Copy complete", vm.StatusMessage);
    }

    // ── CopyAllFilesToFolderCommand — visibility / enable conditions ──────────

    [Fact]
    public void CopyAllFilesToFolderCommand_IsDisabled_WhileScanning()
    {
        // Arrange — add a file first so the only blocker is IsScanning
        TestableViewModel vm = CreateVm();
        vm.AddFileResult(MakeFile("a.txt"));

        // Act — simulate scan in progress
        typeof(MainWindowViewModel)
            .GetProperty(nameof(MainWindowViewModel.IsScanning))!
            .SetValue(vm, true);

        // Assert — button must not be usable while scan is running
        Assert.False(vm.CopyAllFilesToFolderCommand.CanExecute(null));
    }

    [Fact]
    public void CopyAllFilesToFolderCommand_BecomesEnabled_WhenScanFinishes()
    {
        // Arrange — scanning, file already in results
        TestableViewModel vm = CreateVm();
        vm.AddFileResult(MakeFile("a.txt"));
        typeof(MainWindowViewModel)
            .GetProperty(nameof(MainWindowViewModel.IsScanning))!
            .SetValue(vm, true);
        Assert.False(vm.CopyAllFilesToFolderCommand.CanExecute(null));

        // Act — scan ends
        typeof(MainWindowViewModel)
            .GetProperty(nameof(MainWindowViewModel.IsScanning))!
            .SetValue(vm, false);

        // Assert — now enabled
        Assert.True(vm.CopyAllFilesToFolderCommand.CanExecute(null));
    }

    [Fact]
    public async Task CopyAllFilesToFolderAsync_WhenFolderPickerCancelled_DoesNotCallService()
    {
        // Arrange — folderDialogResult = null simulates user cancelling the picker
        Mock<IExportService> exportMock = new();
        TestableViewModel vm = CreateVm(exportMock, folderDialogResult: null);
        vm.AddFileResult(MakeFile("a.txt"));

        // Act
        await vm.CopyAllFilesToFolderAsync();

        // Assert — service must never be called
        exportMock.Verify(e => e.CopyAllFilesToFolderAsync(
            It.IsAny<IEnumerable<FileEntry>>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<IProgress<ExportProgressInfo>>(),
            It.IsAny<IProgress<string>>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CopyAllFilesToFolderAsync_WhenServiceThrows_SetsErrorStatusMessage()
    {
        // Arrange
        Mock<IExportService> exportMock = new();
        exportMock
            .Setup(e => e.CopyAllFilesToFolderAsync(
                It.IsAny<IEnumerable<FileEntry>>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<IProgress<ExportProgressInfo>>(),
                It.IsAny<IProgress<string>>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new IOException("Disk full"));

        TestableViewModel vm = CreateVm(exportMock);
        vm.FolderPath = @"C:\Source";
        vm.AddFileResult(MakeFile("a.txt"));

        // Act
        await vm.CopyAllFilesToFolderAsync();

        // Assert
        Assert.Contains("Error copying files", vm.StatusMessage);
    }

    // ── All three export buttons — enabled/disabled lifecycle ─────────────────

    [Theory]
    [InlineData("csv")]
    [InlineData("json")]
    [InlineData("copy")]
    public void ExportButtons_AreDisabled_ByDefault_BeforeAnyScan(string which)
    {
        TestableViewModel vm = CreateVm();
        // No files added — all three must be disabled
        Assert.False(Pick(vm, which).CanExecute(null));
    }

    [Theory]
    [InlineData("csv")]
    [InlineData("json")]
    [InlineData("copy")]
    public void ExportButtons_AreDisabled_WhileScanIsRunning(string which)
    {
        TestableViewModel vm = CreateVm();
        vm.AddFileResult(MakeFile("a.txt"));

        typeof(MainWindowViewModel)
            .GetProperty(nameof(MainWindowViewModel.IsScanning))!
            .SetValue(vm, true);

        Assert.False(Pick(vm, which).CanExecute(null));
    }

    [Theory]
    [InlineData("csv")]
    [InlineData("json")]
    [InlineData("copy")]
    public void ExportButtons_BecomeEnabled_WhenScanCompletes(string which)
    {
        TestableViewModel vm = CreateVm();
        vm.AddFileResult(MakeFile("a.txt"));

        // Simulate scan running then finishing
        typeof(MainWindowViewModel)
            .GetProperty(nameof(MainWindowViewModel.IsScanning))!
            .SetValue(vm, true);
        typeof(MainWindowViewModel)
            .GetProperty(nameof(MainWindowViewModel.IsScanning))!
            .SetValue(vm, false);

        Assert.True(Pick(vm, which).CanExecute(null));
    }

    [Theory]
    [InlineData("csv")]
    [InlineData("json")]
    [InlineData("copy")]
    public void ExportButtons_BecomeDisabled_AfterClearResults(string which)
    {
        TestableViewModel vm = CreateVm();
        vm.AddFileResult(MakeFile("a.txt"));
        Assert.True(Pick(vm, which).CanExecute(null)); // enabled before clear

        vm.ClearResultsCommand.Execute(null);

        Assert.False(Pick(vm, which).CanExecute(null));
    }

    // Helper — picks the right command by short name
    private static System.Windows.Input.ICommand Pick(TestableViewModel vm, string which) => which switch
    {
        "csv"  => vm.ExportCsvCommand,
        "json" => vm.ExportJsonCommand,
        "copy" => vm.CopyAllFilesToFolderCommand,
        _      => throw new ArgumentOutOfRangeException(nameof(which))
    };

    // ── BuildExportFileName / slug naming ─────────────────────────────────────

    [Theory]
    [InlineData(@"C:\folder1\sub", ".csv", "c-folder1-sub.csv")]
    [InlineData(@"C:\folder1\sub", ".json", "c-folder1-sub.json")]
    [InlineData(@"D:\My Docs\Reports", ".csv", "d-my_docs-reports.csv")]
    [InlineData(@"G:\a\b\c", ".json", "g-a-b-c.json")]
    public async Task ExportCsv_DefaultFileName_IsSlugOfFolderPath(string folder, string ext, string expectedSlug)
    {
        string capturedDefault = string.Empty;
        Mock<IExportService> exportMock = new();
        _ = exportMock.Setup(e => e.ExportToCsvAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                      .Returns(Task.CompletedTask);
        _ = exportMock.Setup(e => e.ExportToJsonAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                      .Returns(Task.CompletedTask);
        _ = exportMock.Setup(e => e.ExportDuplicatesToJsonAsync(It.IsAny<IEnumerable<DuplicateGroup>>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                      .Returns(Task.CompletedTask);
        _ = exportMock.Setup(e => e.ExportDeduplicatedLibraryToFolderAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<IEnumerable<DuplicateGroup>>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<IProgress<ExportProgressInfo>>(), It.IsAny<IProgress<string>>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _ = exportMock.Setup(e => e.ExportUniqueFilesToFolderAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<IEnumerable<DuplicateGroup>>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<IProgress<ExportProgressInfo>>(), It.IsAny<IProgress<string>>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
        _ = exportMock.Setup(e => e.DeleteDuplicatesAsync(It.IsAny<IEnumerable<DuplicateGroup>>(), It.IsAny<IProgress<ExportProgressInfo>>(), It.IsAny<IProgress<string>>(), It.IsAny<CancellationToken>())).ReturnsAsync(0);
        _ = exportMock.Setup(e => e.CopyAllFilesToFolderAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<IProgress<ExportProgressInfo>>(), It.IsAny<IProgress<string>>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);

        // Use a subclass that captures the defaultName argument
        CapturingViewModel vm = new(
            new Mock<IFileScanner>().Object,
            new Mock<IFileEntryRepository>().Object,
            new Mock<IScanJobRepository>().Object,
            new Mock<IDuplicateDetectionService>().Object,
            new Mock<IFileOpenService>().Object,
            new Mock<IFileAnalysisService>().Object,
            new Mock<IFilterService>().Object,
            exportMock.Object,
            saveResult: @"C:\Temp\out" + ext);
        vm.AddFileResult(MakeFile("x.txt"));
        vm.FolderPath = folder;

        if (ext == ".csv")
            await vm.ExportCsvAsync();
        else
            await vm.ExportJsonAsync();

        Assert.Equal(expectedSlug, vm.LastDefaultName);
    }

    [Fact]
    public async Task ExportCsv_OpensFile_AfterSuccessfulSave()
    {
        const string savePath = @"C:\Temp\export.csv";
        Mock<IFileOpenService> fileOpenMock = new();
        fileOpenMock.Setup(s => s.OpenFile(It.IsAny<string>()));
        TestableViewModel vm = CreateVm(saveDialogResult: savePath, fileOpenMock: fileOpenMock);
        vm.AddFileResult(MakeFile());

        await vm.ExportCsvAsync();

        fileOpenMock.Verify(s => s.OpenFile(savePath), Times.Once);
    }

    [Fact]
    public async Task ExportCsv_DoesNotOpenFile_WhenDialogCancelled()
    {
        Mock<IFileOpenService> fileOpenMock = new();
        TestableViewModel vm = CreateVm(saveDialogResult: null, fileOpenMock: fileOpenMock);
        vm.AddFileResult(MakeFile());

        await vm.ExportCsvAsync();

        fileOpenMock.Verify(s => s.OpenFile(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task ExportJson_OpensFile_AfterSuccessfulSave()
    {
        const string savePath = @"C:\Temp\export.json";
        Mock<IFileOpenService> fileOpenMock = new();
        fileOpenMock.Setup(s => s.OpenFile(It.IsAny<string>()));
        TestableViewModel vm = CreateVm(saveDialogResult: savePath, fileOpenMock: fileOpenMock);
        vm.AddFileResult(MakeFile());

        await vm.ExportJsonAsync();

        fileOpenMock.Verify(s => s.OpenFile(savePath), Times.Once);
    }

    [Fact]
    public async Task ExportJson_DoesNotOpenFile_WhenDialogCancelled()
    {
        Mock<IFileOpenService> fileOpenMock = new();
        TestableViewModel vm = CreateVm(saveDialogResult: null, fileOpenMock: fileOpenMock);
        vm.AddFileResult(MakeFile());

        await vm.ExportJsonAsync();

        fileOpenMock.Verify(s => s.OpenFile(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task CopyAllFilesToFolder_OpensFolder_AfterSuccessfulCopy()
    {
        string destination = Path.GetTempPath().TrimEnd(Path.DirectorySeparatorChar);
        Mock<IFileOpenService> fileOpenMock = new();
        fileOpenMock.Setup(s => s.OpenFolder(It.IsAny<string>()));
        TestableViewModel vm = CreateVm(fileOpenMock: fileOpenMock);
        vm.AddFileResult(MakeFile());

        await vm.CopyAllFilesToFolderAsync();

        fileOpenMock.Verify(s => s.OpenFolder(destination), Times.Once);
    }

    [Fact]
    public async Task CopyAllFilesToFolder_DoesNotOpenFolder_WhenNoFiles()
    {
        Mock<IFileOpenService> fileOpenMock = new();
        TestableViewModel vm = CreateVm(fileOpenMock: fileOpenMock);

        await vm.CopyAllFilesToFolderAsync();

        fileOpenMock.Verify(s => s.OpenFolder(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task BuildExportFileName_ReturnsDefault_WhenFolderPathEmpty()
    {
        CapturingViewModel vm = new(
            new Mock<IFileScanner>().Object,
            new Mock<IFileEntryRepository>().Object,
            new Mock<IScanJobRepository>().Object,
            new Mock<IDuplicateDetectionService>().Object,
            new Mock<IFileOpenService>().Object,
            new Mock<IFileAnalysisService>().Object,
            new Mock<IFilterService>().Object,
            new Mock<IExportService>().Object,
            saveResult: @"C:\Temp\out.csv");
        vm.AddFileResult(MakeFile());
        // FolderPath is empty string by default

        await vm.ExportCsvAsync();

        Assert.Equal("FileVault-Export.csv", vm.LastDefaultName);
    }

    // ── Capturing subclass ────────────────────────────────────────────────────

    private sealed class CapturingViewModel : MainWindowViewModel
    {
        private readonly string? _saveResult;
        public string LastDefaultName { get; private set; } = string.Empty;

        public CapturingViewModel(
            IFileScanner fileScanner,
            IFileEntryRepository fileEntryRepository,
            IScanJobRepository scanJobRepository,
            IDuplicateDetectionService duplicateDetectionService,
            IFileOpenService fileOpenService,
            IFileAnalysisService fileAnalysisService,
            IFilterService filterService,
            IExportService exportService,
            string? saveResult)
            : base(fileScanner, fileEntryRepository, scanJobRepository,
                   duplicateDetectionService, fileOpenService, fileAnalysisService,
                   filterService, new Mock<IDiskTypeDetector>().Object, new Mock<IBatchCopyService>().Object, exportService)
        {
            _saveResult = saveResult;
        }

        protected override string? PromptSaveFilePath(string filter, string defaultName)
        {
            LastDefaultName = defaultName;
            return _saveResult;
        }

        protected override string? BrowseForFolder() => null;
    }
}

