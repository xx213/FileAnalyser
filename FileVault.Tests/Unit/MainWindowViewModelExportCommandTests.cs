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
                   filterService, new Mock<IDiskTypeDetector>().Object, exportService)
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
        string? folderDialogResult = DefaultFolderDialogSentinel)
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
        }

        return new TestableViewModel(
            new Mock<IFileScanner>().Object,
            new Mock<IFileEntryRepository>().Object,
            new Mock<IScanJobRepository>().Object,
            new Mock<IDuplicateDetectionService>().Object,
            new Mock<IFileOpenService>().Object,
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
}

