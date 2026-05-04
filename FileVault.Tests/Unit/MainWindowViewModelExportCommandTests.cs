using FileVault.Core.Scanning;
using FileVault.Core.Services;
using FileVault.Data.Models;
using FileVault.Data.Repositories;
using FileVault.Desktop.ViewModels;
using Moq;
using Xunit;

namespace FileVault.Tests.Unit;

/// <summary>
/// Unit tests for ViewModel export commands:
/// ExportCsvCommand, ExportJsonCommand, ExportDuplicatesJsonCommand.
/// </summary>
public class MainWindowViewModelExportCommandTests
{
    // ── test subclass overrides PromptSaveFilePath ────────────────────────────

    private sealed class TestableViewModel : MainWindowViewModel
    {
        private readonly string? _saveDialogResult;

        public TestableViewModel(
            IFileScanner fileScanner,
            IFileEntryRepository fileEntryRepository,
            IScanJobRepository scanJobRepository,
            IDuplicateDetectionService duplicateDetectionService,
            IFileOpenService fileOpenService,
            IFileAnalysisService fileAnalysisService,
            IFilterService filterService,
            IExportService exportService,
            string? saveDialogResult)
            : base(fileScanner, fileEntryRepository, scanJobRepository,
                   duplicateDetectionService, fileOpenService, fileAnalysisService,
                   filterService, exportService)
        {
            _saveDialogResult = saveDialogResult;
        }

        protected override string? PromptSaveFilePath(string filter, string defaultName)
            => _saveDialogResult;
    }

    // ── factory ───────────────────────────────────────────────────────────────

    private static FileEntry MakeFile(string name = "test.txt") => new()
    {
        FileName      = name,
        FullPath      = $@"C:\Dir\{name}",
        DirectoryPath = @"C:\Dir",
        FileType      = ".txt",
        SizeBytes     = 1024,
        LastModified  = DateTime.UtcNow
    };

    private static FileEntryViewModel MakeFileVm(string name = "test.txt") => new FileEntryViewModel(MakeFile(name));

    private static DuplicateGroup MakeGroup()
    {
        var f1 = MakeFile("a.txt");
        var f2 = MakeFile("b.txt");
        return new DuplicateGroup
        {
            FileHash      = "hash1",
            FileSizeBytes = 1024,
            Files         = [f1, f2]
        };
    }

    private TestableViewModel CreateVm(
        Mock<IExportService>? exportMock = null,
        string? saveDialogResult = @"C:\Temp\export.csv")
    {
        exportMock ??= new Mock<IExportService>();
        exportMock.Setup(e => e.ExportToCsvAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                  .Returns(Task.CompletedTask);
        exportMock.Setup(e => e.ExportToJsonAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                  .Returns(Task.CompletedTask);
        exportMock.Setup(e => e.ExportDuplicatesToJsonAsync(It.IsAny<IEnumerable<DuplicateGroup>>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                  .Returns(Task.CompletedTask);

        return new TestableViewModel(
            new Mock<IFileScanner>().Object,
            new Mock<IFileEntryRepository>().Object,
            new Mock<IScanJobRepository>().Object,
            new Mock<IDuplicateDetectionService>().Object,
            new Mock<IFileOpenService>().Object,
            new Mock<IFileAnalysisService>().Object,
            new Mock<IFilterService>().Object,
            exportMock.Object,
            saveDialogResult);
    }

    // ── ExportCsvCommand ──────────────────────────────────────────────────────

    [Fact]
    public void ExportCsvCommand_IsNotNull()
    {
        var vm = CreateVm();
        Assert.NotNull(vm.ExportCsvCommand);
    }

    [Fact]
    public void ExportCsvCommand_CannotExecute_WhenNoFiles()
    {
        var vm = CreateVm();
        Assert.False(vm.ExportCsvCommand.CanExecute(null));
    }

    [Fact]
    public void ExportCsvCommand_CanExecute_WhenFilesExist()
    {
        var vm = CreateVm();
        vm.FileResults.Add(MakeFileVm());
        Assert.True(vm.ExportCsvCommand.CanExecute(null));
    }

    [Fact]
    public async Task ExportCsvCommand_CallsExportService_WhenFilesExistAndPathSelected()
    {
        var exportMock = new Mock<IExportService>();
        exportMock.Setup(e => e.ExportToCsvAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                  .Returns(Task.CompletedTask);

        var vm = CreateVm(exportMock, @"C:\Temp\out.csv");
        vm.FileResults.Add(MakeFileVm());

        await vm.ExportCsvAsync();

        exportMock.Verify(e => e.ExportToCsvAsync(
            It.IsAny<IEnumerable<FileEntry>>(), @"C:\Temp\out.csv", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ExportCsvAsync_WhenDialogCancelled_DoesNotCallService()
    {
        var exportMock = new Mock<IExportService>();
        var vm = CreateVm(exportMock, saveDialogResult: null);
        vm.FileResults.Add(MakeFileVm());

        await vm.ExportCsvAsync();

        exportMock.Verify(e => e.ExportToCsvAsync(
            It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ExportCsvAsync_SetsStatusMessage_OnSuccess()
    {
        var vm = CreateVm(saveDialogResult: @"C:\Temp\out.csv");
        vm.FileResults.Add(MakeFileVm());

        await vm.ExportCsvAsync();

        Assert.Contains("out.csv", vm.StatusMessage);
    }

    [Fact]
    public async Task ExportCsvAsync_SetsStatusMessage_OnServiceException()
    {
        var exportMock = new Mock<IExportService>();
        exportMock.Setup(e => e.ExportToCsvAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                  .ThrowsAsync(new IOException("disk full"));
        exportMock.Setup(e => e.ExportToJsonAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                  .Returns(Task.CompletedTask);
        exportMock.Setup(e => e.ExportDuplicatesToJsonAsync(It.IsAny<IEnumerable<DuplicateGroup>>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                  .Returns(Task.CompletedTask);

        var vm = new TestableViewModel(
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
        var vm = CreateVm();
        Assert.NotNull(vm.ExportJsonCommand);
    }

    [Fact]
    public void ExportJsonCommand_CannotExecute_WhenNoFiles()
    {
        var vm = CreateVm();
        Assert.False(vm.ExportJsonCommand.CanExecute(null));
    }

    [Fact]
    public async Task ExportJsonAsync_CallsExportService_WhenFilesExistAndPathSelected()
    {
        var exportMock = new Mock<IExportService>();
        exportMock.Setup(e => e.ExportToJsonAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                  .Returns(Task.CompletedTask);

        var vm = CreateVm(exportMock, @"C:\Temp\out.json");
        vm.AddFileResult(MakeFile());

        await vm.ExportJsonAsync();

        exportMock.Verify(e => e.ExportToJsonAsync(
            It.IsAny<IEnumerable<FileEntry>>(), @"C:\Temp\out.json", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ExportJsonAsync_WhenDialogCancelled_DoesNotCallService()
    {
        var exportMock = new Mock<IExportService>();
        var vm = CreateVm(exportMock, saveDialogResult: null);
        vm.AddFileResult(MakeFile());

        await vm.ExportJsonAsync();

        exportMock.Verify(e => e.ExportToJsonAsync(
            It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    // ── ExportDuplicatesJsonCommand ───────────────────────────────────────────

    [Fact]
    public void ExportDuplicatesJsonCommand_IsNotNull()
    {
        var vm = CreateVm();
        Assert.NotNull(vm.ExportDuplicatesJsonCommand);
    }

    [Fact]
    public void ExportDuplicatesJsonCommand_CannotExecute_WhenNoDuplicates()
    {
        var vm = CreateVm();
        Assert.False(vm.ExportDuplicatesJsonCommand.CanExecute(null));
    }

    [Fact]
    public void ExportDuplicatesJsonCommand_CanExecute_WhenDuplicatesExist()
    {
        var vm = CreateVm();
        vm.DuplicateGroups.Add(MakeGroup());
        Assert.True(vm.ExportDuplicatesJsonCommand.CanExecute(null));
    }

    [Fact]
    public async Task ExportDuplicatesJsonAsync_CallsExportService()
    {
        var exportMock = new Mock<IExportService>();
        exportMock.Setup(e => e.ExportDuplicatesToJsonAsync(It.IsAny<IEnumerable<DuplicateGroup>>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
                  .Returns(Task.CompletedTask);

        var vm = CreateVm(exportMock, @"C:\Temp\dups.json");
        vm.DuplicateGroups.Add(MakeGroup());

        await vm.ExportDuplicatesJsonAsync();

        exportMock.Verify(e => e.ExportDuplicatesToJsonAsync(
            It.IsAny<IEnumerable<DuplicateGroup>>(), @"C:\Temp\dups.json", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ExportDuplicatesJsonAsync_WhenDialogCancelled_DoesNotCallService()
    {
        var exportMock = new Mock<IExportService>();
        var vm = CreateVm(exportMock, saveDialogResult: null);
        vm.DuplicateGroups.Add(MakeGroup());

        await vm.ExportDuplicatesJsonAsync();

        exportMock.Verify(e => e.ExportDuplicatesToJsonAsync(
            It.IsAny<IEnumerable<DuplicateGroup>>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ExportDuplicatesJsonAsync_SetsStatusMessage_OnSuccess()
    {
        var vm = CreateVm(saveDialogResult: @"C:\Temp\dups.json");
        vm.DuplicateGroups.Add(MakeGroup());

        await vm.ExportDuplicatesJsonAsync();

        Assert.Contains("dups.json", vm.StatusMessage);
    }

    // ── ExportOriginalsCommand ─────────────────────────────────────────────

    [Fact]
    public void ExportOriginalsCommand_IsNotNull()
    {
        var vm = CreateVm();
        Assert.NotNull(vm.ExportOriginalsCommand);
    }

    [Fact]
    public void ExportOriginalsCommand_CannotExecute_WhenNoDuplicates()
    {
        var vm = CreateVm();
        Assert.False(vm.ExportOriginalsCommand.CanExecute(null));
    }

    [Fact]
    public void ExportOriginalsCommand_CanExecute_WhenDuplicatesExist()
    {
        var vm = CreateVm();
        vm.DuplicateGroups.Add(MakeGroup());
        Assert.True(vm.ExportOriginalsCommand.CanExecute(null));
    }

    [Fact]
    public async Task ExportOriginalsAsync_CallsExportService()
    {
        var exportMock = new Mock<IExportService>();
        exportMock.Setup(e => e.ExportOriginalsToFolderAsync(
            It.IsAny<IEnumerable<DuplicateGroup>>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<IProgress<int>>(),
            It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var vm = CreateVm(exportMock);
        vm.DuplicateGroups.Add(MakeGroup());
        // Simulate folder selection
        vm.FolderPath = @"C:\Source";
        // Call ExportOriginalsAsync
        await vm.ExportOriginalsAsync();
        exportMock.Verify(e => e.ExportOriginalsToFolderAsync(
            It.IsAny<IEnumerable<DuplicateGroup>>(),
            @"C:\Source",
            It.IsAny<string>(),
            It.IsAny<IProgress<int>>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ExportOriginalsAsync_WhenDialogCancelled_DoesNotCallService()
    {
        var exportMock = new Mock<IExportService>();
        var vm = CreateVm(exportMock, saveDialogResult: null);
        vm.DuplicateGroups.Add(MakeGroup());

        await vm.ExportOriginalsAsync();

        exportMock.Verify(e => e.ExportOriginalsToFolderAsync(
            It.IsAny<IEnumerable<DuplicateGroup>>(),
            It.IsAny<string>(),
            It.IsAny<string>(),
            It.IsAny<IProgress<int>>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }
}

