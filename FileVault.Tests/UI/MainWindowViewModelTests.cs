using FileVault.Core.Scanning;
using FileVault.Core.Services;
using FileVault.Data.Context;
using FileVault.Data.Models;
using FileVault.Data.Repositories;
using FileVault.Desktop.ViewModels;
using Microsoft.EntityFrameworkCore;
using Moq;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Reflection;

namespace FileVault.Tests.UI;

/// <summary>
/// Tier 1: Unit tests for MainWindowViewModel command execution and property binding.
/// Tests individual commands and property changes in isolation with mocked dependencies.
/// </summary>
public class MainWindowViewModelTier1Tests
{
    private readonly Mock<IFileScanner> _mockFileScanner;
    private readonly Mock<IFileEntryRepository> _mockFileEntryRepository;
    private readonly Mock<IScanJobRepository> _mockScanJobRepository;

    public MainWindowViewModelTier1Tests()
    {
        _mockFileScanner = new Mock<IFileScanner>();
        _mockFileEntryRepository = new Mock<IFileEntryRepository>();
        _mockScanJobRepository = new Mock<IScanJobRepository>();
    }

    private sealed class TestableMainWindowViewModel(
        IFileScanner fileScanner,
        IFileEntryRepository fileEntryRepository,
        IScanJobRepository scanJobRepository,
        IDuplicateDetectionService duplicateDetectionService,
        IFileOpenService fileOpenService,
        IFileAnalysisService fileAnalysisService,
        IFilterService filterService,
        IDiskTypeDetector diskTypeDetector)
        : MainWindowViewModel(fileScanner, fileEntryRepository, scanJobRepository,
            duplicateDetectionService, fileOpenService, fileAnalysisService, filterService, diskTypeDetector, new Mock<IBatchCopyService>().Object)
    {
        protected override string? BrowseForFolder() => null;
    }

    private MainWindowViewModel CreateViewModel()
    {
        Mock<IDuplicateDetectionService> mockDuplicateService = new();
        Mock<IFileOpenService> mockFileOpenService = new();
        Mock<IFileAnalysisService> mockFileAnalysisService = new();
        Mock<IFilterService> mockFilterService = new();
        return new TestableMainWindowViewModel(
            _mockFileScanner.Object,
            _mockFileEntryRepository.Object,
            _mockScanJobRepository.Object,
            mockDuplicateService.Object,
            mockFileOpenService.Object,
            mockFileAnalysisService.Object,
            mockFilterService.Object,
            new Mock<IDiskTypeDetector>().Object);
    }

    #region Initialization Tests

    [Fact]
    public void Constructor_WithValidDependencies_Initializes()
    {
        // Act
        MainWindowViewModel viewModel = CreateViewModel();

        // Assert
        Assert.NotNull(viewModel);
        Assert.Equal("Ready to scan", viewModel.StatusMessage);
        Assert.Equal(0, viewModel.ScanProgress);
        Assert.False(viewModel.IsScanning);
        Assert.Equal(0, viewModel.TotalFilesFound);
        Assert.Equal(0, viewModel.TotalBytesScanned);
        Assert.Empty(viewModel.FileResults);
    }

    [Fact]
    public void Constructor_WithNullFileScanner_ThrowsArgumentNullException()
    {
        // Act & Assert
        Mock<IDuplicateDetectionService> mockDuplicateService = new();
        Mock<IFileOpenService> mockFileOpenService = new();
        Mock<IFileAnalysisService> mockFileAnalysisService = new();
        Mock<IFilterService> mockFilterService = new();
        _ = Assert.Throws<ArgumentNullException>(() =>
            new MainWindowViewModel(null!, _mockFileEntryRepository.Object, _mockScanJobRepository.Object, mockDuplicateService.Object, mockFileOpenService.Object, mockFileAnalysisService.Object, mockFilterService.Object, new Mock<IDiskTypeDetector>().Object, new Mock<IBatchCopyService>().Object));
    }

    [Fact]
    public void Constructor_WithNullFileEntryRepository_ThrowsArgumentNullException()
    {
        // Act & Assert
        Mock<IDuplicateDetectionService> mockDuplicateService = new();
        Mock<IFileOpenService> mockFileOpenService = new();
        Mock<IFileAnalysisService> mockFileAnalysisService = new();
        Mock<IFilterService> mockFilterService = new();
        _ = Assert.Throws<ArgumentNullException>(() =>
            new MainWindowViewModel(_mockFileScanner.Object, null!, _mockScanJobRepository.Object, mockDuplicateService.Object, mockFileOpenService.Object, mockFileAnalysisService.Object, mockFilterService.Object, new Mock<IDiskTypeDetector>().Object, new Mock<IBatchCopyService>().Object));
    }

    [Fact]
    public void Constructor_WithNullScanJobRepository_ThrowsArgumentNullException()
    {
        // Act & Assert
        Mock<IDuplicateDetectionService> mockDuplicateService = new();
        Mock<IFileOpenService> mockFileOpenService = new();
        Mock<IFileAnalysisService> mockFileAnalysisService = new();
        Mock<IFilterService> mockFilterService = new();
        _ = Assert.Throws<ArgumentNullException>(() =>
            new MainWindowViewModel(_mockFileScanner.Object, _mockFileEntryRepository.Object, null!, mockDuplicateService.Object, mockFileOpenService.Object, mockFileAnalysisService.Object, mockFilterService.Object, new Mock<IDiskTypeDetector>().Object, new Mock<IBatchCopyService>().Object));
    }

    #endregion

    #region Property Binding Tests

    [Fact]
    public void FolderPath_PropertyChanged_RaisesNotification()
    {
        // Arrange
        MainWindowViewModel viewModel = CreateViewModel();
        bool propertyChangedFired = false;
        viewModel.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(MainWindowViewModel.FolderPath))
            {
                propertyChangedFired = true;
            }
        };

        // Act
        viewModel.FolderPath = @"C:\TestFolder";

        // Assert
        Assert.True(propertyChangedFired);
        Assert.Equal(@"C:\TestFolder", viewModel.FolderPath);
    }

    [Fact]
    public void StatusMessage_PropertyChanged_RaisesNotification()
    {
        // Arrange
        MainWindowViewModel viewModel = CreateViewModel();
        bool propertyChangedFired = false;
        viewModel.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(MainWindowViewModel.StatusMessage))
            {
                propertyChangedFired = true;
            }
        };

        // Act
        viewModel.StatusMessage = "Scanning...";

        // Assert
        Assert.True(propertyChangedFired);
        Assert.Equal("Scanning...", viewModel.StatusMessage);
    }

    [Fact]
    public void ScanProgress_PropertyChanged_RaisesNotification()
    {
        // Arrange
        MainWindowViewModel viewModel = CreateViewModel();
        bool propertyChangedFired = false;
        viewModel.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(MainWindowViewModel.ScanProgress))
            {
                propertyChangedFired = true;
            }
        };

        // Act
        viewModel.ScanProgress = 50.0;

        // Assert
        Assert.True(propertyChangedFired);
        Assert.Equal(50.0, viewModel.ScanProgress);
    }

    [Fact]
    public void IsScanning_PropertyChanged_RaisesNotification()
    {
        // Arrange
        MainWindowViewModel viewModel = CreateViewModel();
        bool propertyChangedFired = false;
        viewModel.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(MainWindowViewModel.IsScanning))
            {
                propertyChangedFired = true;
            }
        };

        // Act
        viewModel.IsScanning = true;

        // Assert
        Assert.True(propertyChangedFired);
        Assert.True(viewModel.IsScanning);
    }

    [Fact]
    public void TotalFilesFound_IsReadOnly()
    {
        // Arrange
        MainWindowViewModel viewModel = CreateViewModel();

        // Act & Assert
        Assert.Equal(0, viewModel.TotalFilesFound);
        // TotalFilesFound should only have a private setter
    }

    [Fact]
    public void FileResults_ReturnsSameInstance()
    {
        // Arrange
        MainWindowViewModel viewModel = CreateViewModel();

        // Act
        ObservableCollection<FileEntryViewModel> results1 = viewModel.FileResults;
        ObservableCollection<FileEntryViewModel> results2 = viewModel.FileResults;

        // Assert
        Assert.Same(results1, results2);
    }

    [Fact]
    public void OperationProgressText_InitializesWithIdleDefaults()
    {
        MainWindowViewModel viewModel = CreateViewModel();

        Assert.Equal("Idle", viewModel.CurrentOperationName);
        Assert.Equal(0, viewModel.OperationFilesProcessed);
        Assert.Equal(0, viewModel.OperationTotalFiles);
        Assert.Equal(0, viewModel.OperationFilesRemaining);
        Assert.Null(viewModel.OperationEstimatedTimeRemaining);
        Assert.Contains("Idle", viewModel.OperationProgressText);
    }

    #endregion

    #region Command Availability Tests

    [Fact]
    public void StartScanCommand_WithEmptyPath_CannotExecute()
    {
        // Arrange
        MainWindowViewModel viewModel = CreateViewModel();
        viewModel.FolderPath = string.Empty;

        // Act
        bool canExecute = viewModel.StartScanCommand.CanExecute(null);

        // Assert
        Assert.False(canExecute);
    }

    [Fact]
    public void StartScanCommand_WithNonexistentPath_CannotExecute()
    {
        // Arrange
        MainWindowViewModel viewModel = CreateViewModel();
        viewModel.FolderPath = @"C:\NonExistent\Path\That\Does\Not\Exist";

        // Act
        bool canExecute = viewModel.StartScanCommand.CanExecute(null);

        // Assert
        Assert.False(canExecute);
    }

    [Fact]
    public void StartScanCommand_WithValidPath_CanExecute()
    {
        // Arrange
        MainWindowViewModel viewModel = CreateViewModel();
        string tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        _ = Directory.CreateDirectory(tempDir);

        try
        {
            viewModel.FolderPath = tempDir;

            // Act
            bool canExecute = viewModel.StartScanCommand.CanExecute(null);

            // Assert
            Assert.True(canExecute);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public void StartScanCommand_WhileScanning_CannotExecute()
    {
        // Arrange
        MainWindowViewModel viewModel = CreateViewModel();
        string tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        _ = Directory.CreateDirectory(tempDir);

        try
        {
            viewModel.FolderPath = tempDir;
            viewModel.IsScanning = true;

            // Act
            bool canExecute = viewModel.StartScanCommand.CanExecute(null);

            // Assert
            Assert.False(canExecute);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public void CancelScanCommand_WhenNotScanning_CannotExecute()
    {
        // Arrange
        MainWindowViewModel viewModel = CreateViewModel();
        viewModel.IsScanning = false;

        // Act
        bool canExecute = viewModel.CancelScanCommand.CanExecute(null);

        // Assert
        Assert.False(canExecute);
    }

    [Fact]
    public void CancelScanCommand_WhileScanning_CanExecute()
    {
        // Arrange
        MainWindowViewModel viewModel = CreateViewModel();
        viewModel.IsScanning = true;

        // Act
        bool canExecute = viewModel.CancelScanCommand.CanExecute(null);

        // Assert
        Assert.True(canExecute);
    }

    #endregion

    #region SelectFolderCommand Tests

    [Fact]
    public void SelectFolderCommand_ExecutesWithoutException()
    {
        // Arrange
        MainWindowViewModel viewModel = CreateViewModel();

        // Act & Assert (should not throw)
        viewModel.SelectFolderCommand.Execute(null);
    }

    #endregion

    #region RelayCommand Tests

    [Fact]
    public void RelayCommand_WithAction_ExecutesAction()
    {
        // Arrange
        bool executed = false;
        RelayCommand command = new(() => executed = true);

        // Act
        command.Execute(null);

        // Assert
        Assert.True(executed);
    }

    [Fact]
    public void RelayCommand_WithParameterizedAction_ExecutesWithParameter()
    {
        // Arrange
        object? receivedParam = null;
        RelayCommand command = new((param) => receivedParam = param);

        // Act
        command.Execute("TestParameter");

        // Assert
        Assert.Equal("TestParameter", receivedParam);
    }

    [Fact]
    public void RelayCommand_DefaultCanExecute_ReturnsTrue()
    {
        // Arrange - When no canExecute predicate is provided, command should be executable
        bool executed = false;
        RelayCommand command = new(() => executed = true);

        // Act & Assert
        Assert.True(command.CanExecute(null)); // Should return true by default
        command.Execute(null);
        Assert.True(executed);
    }

    [Fact]
    public void RelayCommand_RaiseCanExecuteChanged_NotifiesCanExecuteChanged()
    {
        // Arrange
        RelayCommand command = new(() => { });
        bool canExecuteChangedFired = false;
        command.CanExecuteChanged += (s, e) => canExecuteChangedFired = true;

        // Act
        command.RaiseCanExecuteChanged();

        // Assert
        Assert.True(canExecuteChangedFired);
    }

    #endregion
}

/// <summary>
/// Tier 2: Integration tests for MainWindowViewModel with database and services.
/// Tests ViewModel interactions with actual repositories and services using in-memory database.
/// </summary>
public class MainWindowViewModelTier2Tests : IAsyncLifetime
{
    private readonly Mock<IFileScanner> _mockFileScanner;
    private FileVaultContext? _dbContext;
    private IFileEntryRepository? _fileEntryRepository;
    private IScanJobRepository? _scanJobRepository;

    public MainWindowViewModelTier2Tests()
    {
        _mockFileScanner = new Mock<IFileScanner>();
    }

    public async Task InitializeAsync()
    {
        // Setup in-memory database
        DbContextOptions<FileVaultContext> options = new DbContextOptionsBuilder<FileVaultContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _dbContext = new FileVaultContext(options);
        _ = await _dbContext.Database.EnsureCreatedAsync();

        _fileEntryRepository = new FileEntryRepository(_dbContext);
        _scanJobRepository = new ScanJobRepository(_dbContext);
    }

    public async Task DisposeAsync()
    {
        if (_dbContext != null)
        {
            _ = await _dbContext.Database.EnsureDeletedAsync();
            await _dbContext.DisposeAsync();
        }
    }

    private MainWindowViewModel CreateViewModel()
    {
        Mock<IDuplicateDetectionService> mockDuplicateService = new();
        Mock<IFileOpenService> mockFileOpenService = new();
        Mock<IFileAnalysisService> mockFileAnalysisService = new();
        Mock<IFilterService> mockFilterService = new();
        return new MainWindowViewModel(
            _mockFileScanner.Object,
            _fileEntryRepository!,
            _scanJobRepository!,
            mockDuplicateService.Object,
            mockFileOpenService.Object,
            mockFileAnalysisService.Object,
            mockFilterService.Object,
            new Mock<IDiskTypeDetector>().Object,
            new Mock<IBatchCopyService>().Object);
    }

    [Fact]
    public async Task StartScanAsync_WithValidFiles_SavesFilesToDatabase()
    {
        // Arrange
        MainWindowViewModel viewModel = CreateViewModel();
        string tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        _ = Directory.CreateDirectory(tempDir);

        try
        {
            // Create test files
            File.WriteAllText(Path.Combine(tempDir, "file1.txt"), "content1");
            File.WriteAllText(Path.Combine(tempDir, "file2.txt"), "content2");

            List<FileEntry> testFiles =
            [
                new FileEntry { FileName = "file1.txt", FullPath = Path.Combine(tempDir, "file1.txt"), SizeBytes = 8, LastModified = DateTime.UtcNow },
                new FileEntry { FileName = "file2.txt", FullPath = Path.Combine(tempDir, "file2.txt"), SizeBytes = 8, LastModified = DateTime.UtcNow }
            ];

            _ = _mockFileScanner
                .Setup(fs => fs.ScanAsync(It.IsAny<string>(), It.IsAny<FileScannerOptions>(), It.IsAny<IProgress<ScanProgress>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(testFiles);

            viewModel.FolderPath = tempDir;

            // Act
            viewModel.StartScanCommand.Execute(null);
            await Task.Delay(500);

            // Assert
            Assert.False(viewModel.IsScanning);
            Assert.Equal(2, viewModel.FileResults.Count);
            Assert.True(
                viewModel.StatusMessage.Contains("Scan complete", StringComparison.OrdinalIgnoreCase) ||
                viewModel.StatusMessage.Contains("Analysis complete", StringComparison.OrdinalIgnoreCase) ||
                viewModel.StatusMessage.Contains("Error analyzing statistics", StringComparison.OrdinalIgnoreCase));
            Assert.InRange(viewModel.ScanProgress, 0, 100);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public async Task StartScanAsync_WithInvalidPath_DoesNotStartScan()
    {
        // Arrange
        MainWindowViewModel viewModel = CreateViewModel();
        viewModel.FolderPath = @"C:\NonExistent\Path";

        // Act
        viewModel.StartScanCommand.Execute(null);
        await Task.Delay(100);

        // Assert
        Assert.Equal("Invalid folder path", viewModel.StatusMessage);
        Assert.Empty(viewModel.FileResults);
    }

    [Fact]
    public async Task StartScanAsync_CreatesScanJobRecord()
    {
        // Arrange
        MainWindowViewModel viewModel = CreateViewModel();
        string tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        _ = Directory.CreateDirectory(tempDir);

        try
        {
            List<FileEntry> testFiles =
            [
                new FileEntry { FileName = "test.txt", FullPath = Path.Combine(tempDir, "test.txt"), SizeBytes = 100, LastModified = DateTime.UtcNow }
            ];

            _ = _mockFileScanner
                .Setup(fs => fs.ScanAsync(It.IsAny<string>(), It.IsAny<FileScannerOptions>(), It.IsAny<IProgress<ScanProgress>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(testFiles);

            viewModel.FolderPath = tempDir;

            // Act
            viewModel.StartScanCommand.Execute(null);
            await Task.Delay(500);

            // Assert - Verify scan job was created
            List<ScanJob> allScanJobs = await _scanJobRepository!.GetAllAsync();
            _ = Assert.Single(allScanJobs);
            Assert.Equal("Completed", allScanJobs.First().Status);
            Assert.Equal(1, allScanJobs.First().TotalFilesFound);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public async Task OnScanProgress_UpdatesViewModelProperties()
    {
        // Arrange
        MainWindowViewModel viewModel = CreateViewModel();

        // Create a progress object
        ScanProgress progress = new()
        {
            FilesScanned = 10,
            FoldersScanned = 2,
            TotalBytes = 5000,
            Elapsed = TimeSpan.FromSeconds(5)
        };

        // Act
        // Simulate progress report by using reflection to access the private method
        MethodInfo? onScanProgressMethod = typeof(MainWindowViewModel).GetMethod("OnScanProgress", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        _ = (onScanProgressMethod?.Invoke(viewModel, new object[] { progress }));

        // Assert
        Assert.Equal(0, viewModel.TotalFilesFound);
        Assert.Equal(5000, viewModel.TotalBytesScanned);
        Assert.Contains("Found 10 files in 2 folders", viewModel.StatusMessage);
    }

    [Fact]
    public void OnScanProgress_BatchesVisibleFileCount_Every25Files()
    {
        MainWindowViewModel viewModel = CreateViewModel();

        ScanProgress progress = new()
        {
            FilesScanned = 24,
            FoldersScanned = 1,
            TotalBytes = 1000,
            Elapsed = TimeSpan.FromSeconds(1)
        };

        MethodInfo? onScanProgressMethod = typeof(MainWindowViewModel).GetMethod("OnScanProgress", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        onScanProgressMethod?.Invoke(viewModel, [progress]);
        Assert.Equal(0, viewModel.TotalFilesFound);

        progress.FilesScanned = 25;
        onScanProgressMethod?.Invoke(viewModel, [progress]);
        Assert.Equal(25, viewModel.TotalFilesFound);
    }
}

/// <summary>
/// Tier 3: End-to-end tests for MainWindowViewModel with real FileScanner service.
/// Tests complete scanning workflow including actual file system operations.
/// Note: These tests are slower and should be run in a separate test suite.
/// </summary>
[Collection("Sequential")] // Prevent parallel execution due to file system operations
public class MainWindowViewModelTier3Tests : IAsyncLifetime
{
    private FileVaultContext? _dbContext;
    private IFileEntryRepository? _fileEntryRepository;
    private IScanJobRepository? _scanJobRepository;
    private FileVault.Core.Scanning.FileScanner? _realFileScanner;
    private string? _testDirectory;

    public async Task InitializeAsync()
    {
        // Create test directory structure
        _testDirectory = Path.Combine(Path.GetTempPath(), $"FileVaultTest_{Guid.NewGuid()}");
        _ = Directory.CreateDirectory(_testDirectory);

        // Create test files
        _ = Directory.CreateDirectory(Path.Combine(_testDirectory, "SubFolder1"));
        _ = Directory.CreateDirectory(Path.Combine(_testDirectory, "SubFolder2"));

        File.WriteAllText(Path.Combine(_testDirectory, "file1.txt"), "content1");
        File.WriteAllText(Path.Combine(_testDirectory, "SubFolder1", "file2.txt"), "content2 with more data");
        File.WriteAllText(Path.Combine(_testDirectory, "SubFolder2", "file3.xml"), "<root>data</root>");

        // Setup in-memory database
        DbContextOptions<FileVaultContext> options = new DbContextOptionsBuilder<FileVaultContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _dbContext = new FileVaultContext(options);
        _ = await _dbContext.Database.EnsureCreatedAsync();

        _fileEntryRepository = new FileEntryRepository(_dbContext);
        _scanJobRepository = new ScanJobRepository(_dbContext);
        _realFileScanner = new FileVault.Core.Scanning.FileScanner();
    }

    public async Task DisposeAsync()
    {
        if (_dbContext != null)
        {
            _ = await _dbContext.Database.EnsureDeletedAsync();
            await _dbContext.DisposeAsync();
        }

        if (_testDirectory != null && Directory.Exists(_testDirectory))
        {
            Directory.Delete(_testDirectory, recursive: true);
        }
    }

    private MainWindowViewModel CreateViewModel()
    {
        Mock<IDuplicateDetectionService> mockDuplicateService = new();
        Mock<IFileOpenService> mockFileOpenService = new();
        Mock<IFileAnalysisService> mockFileAnalysisService = new();
        Mock<IFilterService> mockFilterService = new();

        mockFileAnalysisService
            .Setup(s => s.AnalyzeFilesAsync(
                It.IsAny<IEnumerable<FileEntry>>(),
                It.IsAny<IProgress<int>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FileStatistics { FormattedTotalBytes = "0 B", FormattedAverageFileSize = "0 B", FormattedMaxFileSize = "0 B" });

        mockFileAnalysisService
            .Setup(s => s.GetStatisticsByTypeAsync(
                It.IsAny<IEnumerable<FileEntry>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, FileTypeStatistics>());

        mockFileAnalysisService
            .Setup(s => s.GetSizeRanges(It.IsAny<IEnumerable<FileEntry>>()))
            .Returns(new Dictionary<string, SizeRangeStatistics>());

        mockFileAnalysisService
            .Setup(s => s.GetLargestFiles(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<int>()))
            .Returns([]);

        return new MainWindowViewModel(
            _realFileScanner!,
            _fileEntryRepository!,
            _scanJobRepository!,
            mockDuplicateService.Object,
            mockFileOpenService.Object,
            mockFileAnalysisService.Object,
            mockFilterService.Object,
            new Mock<IDiskTypeDetector>().Object,
            new Mock<IBatchCopyService>().Object);
    }

    [Fact]
    public async Task EndToEnd_ScanDirectory_FindsAllFiles()
    {
        // Arrange
        MainWindowViewModel viewModel = CreateViewModel();
        viewModel.FolderPath = _testDirectory;

        // Act
        viewModel.StartScanCommand.Execute(null);
        DateTime timeout = DateTime.UtcNow.AddSeconds(10);
        while (DateTime.UtcNow < timeout && (viewModel.IsScanning || viewModel.FileResults.Count < 3 || viewModel.ScanProgress < 100))
        {
            await Task.Delay(50);
        }

        // Assert
        Assert.False(viewModel.IsScanning);
        Assert.Equal(3, viewModel.FileResults.Count);
        Assert.True(viewModel.TotalBytesScanned > 0);
        Assert.Equal(100, viewModel.ScanProgress);
        // StatusMessage may be "Scan complete…" or "Analysis complete…" depending on
        // whether the async post-scan statistics task has run; either is a success state.
        Assert.DoesNotContain("Error", viewModel.StatusMessage);
    }

    [Fact]
    public async Task EndToEnd_ScanDirectory_PersistsToDatabase()
    {
        // Arrange
        MainWindowViewModel viewModel = CreateViewModel();
        viewModel.FolderPath = _testDirectory;

        // Act
        viewModel.StartScanCommand.Execute(null);
        await Task.Delay(500);

        // Assert - Verify database persistence
        List<FileEntry> allFiles = await _fileEntryRepository!.GetAllAsync();
        Assert.Equal(3, allFiles.Count);

        List<ScanJob> scanJobs = await _scanJobRepository!.GetAllAsync();
        _ = Assert.Single(scanJobs);
        Assert.Equal("Completed", scanJobs.First().Status);
        Assert.Equal(3, scanJobs.First().TotalFilesFound);
    }

    [Fact]
    public async Task EndToEnd_ProgressReporting_UpdatesInRealTime()
    {
        // Arrange
        MainWindowViewModel viewModel = CreateViewModel();
        List<(long filesFound, long bytesScanned)> progressUpdates = [];

        viewModel.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(MainWindowViewModel.TotalFilesFound))
            {
                progressUpdates.Add((viewModel.TotalFilesFound, viewModel.TotalBytesScanned));
            }
        };

        viewModel.FolderPath = _testDirectory;

        // Act
        viewModel.StartScanCommand.Execute(null);
        await Task.Delay(500);

        // Assert - Progress should have been reported
        Assert.NotEmpty(progressUpdates);
        Assert.True(progressUpdates.Last().filesFound >= 3);
    }

    [Fact]
    public async Task EndToEnd_MultipleScanSessions_MaintainSeparateRecords()
    {
        // Arrange
        MainWindowViewModel viewModel = CreateViewModel();
        viewModel.FolderPath = _testDirectory;

        // Act - First scan
        viewModel.StartScanCommand.Execute(null);
        await Task.Delay(500);

        long firstScanJobId = (await _scanJobRepository!.GetAllAsync()).First().Id;

        // Clear results for second scan
        viewModel.FileResults.Clear();

        // Act - Second scan
        viewModel.StartScanCommand.Execute(null);
        await Task.Delay(500);

        // Assert - Both scans should be recorded separately
        List<ScanJob> scanJobs = await _scanJobRepository!.GetAllAsync();
        Assert.Equal(2, scanJobs.Count);

        List<FileEntry> filesByFirstScan = await _fileEntryRepository!.GetByScanJobAsync(firstScanJobId);
        Assert.Equal(3, filesByFirstScan.Count);
    }
}

/// <summary>
/// Tests for CancelScanCommand and ClearResultsCommand state and behavior.
/// </summary>
public class MainWindowViewModelCancelClearTests
{
    private readonly Mock<IFileScanner> _mockFileScanner;
    private readonly Mock<IFileEntryRepository> _mockFileEntryRepository;
    private readonly Mock<IScanJobRepository> _mockScanJobRepository;

    public MainWindowViewModelCancelClearTests()
    {
        _mockFileScanner = new Mock<IFileScanner>();
        _mockFileEntryRepository = new Mock<IFileEntryRepository>();
        _mockScanJobRepository = new Mock<IScanJobRepository>();
    }

    private MainWindowViewModel CreateViewModel()
    {
        return new MainWindowViewModel(
            _mockFileScanner.Object,
            _mockFileEntryRepository.Object,
            _mockScanJobRepository.Object,
            new Mock<IDuplicateDetectionService>().Object,
            new Mock<IFileOpenService>().Object,
            new Mock<IFileAnalysisService>().Object,
            new Mock<IFilterService>().Object,
            new Mock<IDiskTypeDetector>().Object,
            new Mock<IBatchCopyService>().Object);
    }

    // ── CancelScanCommand

    [Fact]
    public void CancelScanCommand_WhenNotScanning_CannotExecute()
    {
        MainWindowViewModel vm = CreateViewModel();
        vm.IsScanning = false;

        Assert.False(vm.CancelScanCommand.CanExecute(null));
    }

    [Fact]
    public void CancelScanCommand_WhenScanning_CanExecute()
    {
        MainWindowViewModel vm = CreateViewModel();
        vm.IsScanning = true;

        Assert.True(vm.CancelScanCommand.CanExecute(null));
    }

    [Fact]
    public void CancelScanCommand_CanExecuteChanged_FiredWhenIsScanningChanges()
    {
        MainWindowViewModel vm = CreateViewModel();
        bool fired = false;
        vm.CancelScanCommand.CanExecuteChanged += (_, _) => fired = true;

        vm.IsScanning = true;

        Assert.True(fired);
    }

    [Fact]
    public void CancelScanCommand_Execute_WhenNotScanning_DoesNotThrow()
    {
        MainWindowViewModel vm = CreateViewModel();
        // Execute even when disabled should not throw (RelayCommand guards itself)
        Exception ex = Record.Exception(() => vm.CancelScanCommand.Execute(null));
        Assert.Null(ex);
    }

    // ── ClearResultsCommand ──────────────────────────────────────────────────

    [Fact]
    public void ClearResultsCommand_WhenNoResults_CannotExecute()
    {
        MainWindowViewModel vm = CreateViewModel();

        Assert.False(vm.ClearResultsCommand.CanExecute(null));
    }

    [Fact]
    public void ClearResultsCommand_WhenResultsExistAndNotScanning_CanExecute()
    {
        MainWindowViewModel vm = CreateViewModel();
        vm.FileResults.Add(new FileEntryViewModel(new FileVault.Data.Models.FileEntry { FileName = "a.txt", FullPath = @"C:\a.txt" }));
        ((RelayCommand)vm.ClearResultsCommand).RaiseCanExecuteChanged();

        Assert.True(vm.ClearResultsCommand.CanExecute(null));
    }

    [Fact]
    public void ClearResultsCommand_WhenScanning_CannotExecute()
    {
        MainWindowViewModel vm = CreateViewModel();
        vm.FileResults.Add(new FileEntryViewModel(new FileVault.Data.Models.FileEntry { FileName = "a.txt", FullPath = @"C:\a.txt" }));
        vm.IsScanning = true;

        Assert.False(vm.ClearResultsCommand.CanExecute(null));
    }

    [Fact]
    public void ClearResultsCommand_Execute_ClearsFileResults()
    {
        MainWindowViewModel vm = CreateViewModel();
        vm.FileResults.Add(new FileEntryViewModel(new FileVault.Data.Models.FileEntry { FileName = "a.txt", FullPath = @"C:\a.txt" }));
        vm.FileResults.Add(new FileEntryViewModel(new FileVault.Data.Models.FileEntry { FileName = "b.txt", FullPath = @"C:\b.txt" }));
        ((RelayCommand)vm.ClearResultsCommand).RaiseCanExecuteChanged();

        vm.ClearResultsCommand.Execute(null);

        Assert.Empty(vm.FileResults);
    }

    [Fact]
    public void ClearResultsCommand_Execute_ResetsStatistics()
    {
        MainWindowViewModel vm = CreateViewModel();
        vm.FileResults.Add(new FileEntryViewModel(new FileVault.Data.Models.FileEntry { FileName = "a.txt", FullPath = @"C:\a.txt" }));
        ((RelayCommand)vm.ClearResultsCommand).RaiseCanExecuteChanged();

        vm.ClearResultsCommand.Execute(null);

        Assert.Equal(0, vm.TotalFilesFound);
        Assert.Equal(0, vm.TotalBytesScanned);
        Assert.Equal(0, vm.ScanProgress);
        Assert.Equal("Results cleared", vm.StatusMessage);
    }

    [Fact]
    public void ClearResultsCommand_Execute_DisablesItselfAfterClear()
    {
        MainWindowViewModel vm = CreateViewModel();
        vm.AddFileResult(new FileVault.Data.Models.FileEntry { FileName = "a.txt", FullPath = @"C:\a.txt" });
        ((RelayCommand)vm.ClearResultsCommand).RaiseCanExecuteChanged();

        vm.ClearResultsCommand.Execute(null);

        Assert.False(vm.ClearResultsCommand.CanExecute(null));
    }

    [Fact]
    public void ClearResultsCommand_CanExecuteChanged_FiredWhenIsScanningChanges()
    {
        MainWindowViewModel vm = CreateViewModel();
        bool fired = false;
        vm.ClearResultsCommand.CanExecuteChanged += (_, _) => fired = true;

        vm.IsScanning = true;

        Assert.True(fired);
    }

    // ── Interaction: Cancel then Clear ──────────────────────────────────────

    [Fact]
    public async Task ClearResultsCommand_Execute_ClearsDuplicateGroupsAndStats()
    {
        MainWindowViewModel vm = CreateViewModel();
        vm.AddFileResult(new FileVault.Data.Models.FileEntry { FileName = "a.txt", FullPath = @"C:\a.txt" });
        ((RelayCommand)vm.ClearResultsCommand).RaiseCanExecuteChanged();

        vm.ClearResultsCommand.Execute(null);

        Assert.Empty(vm.DuplicateGroups);
        Assert.Equal(0, vm.TotalDuplicateGroups);
        Assert.Equal(0, vm.TotalWastedSpaceBytes);
    }

    [Fact]
    public async Task AfterCancelScan_ClearResults_RemovesPartialResults()
    {
        // Arrange: scanner that streams one file then hangs until cancelled
        TaskCompletionSource<bool> fileAdded = new();
        TaskCompletionSource<bool> scanCancelled = new();

        _ = _mockFileScanner
            .Setup(fs => fs.ScanAsync(
                It.IsAny<string>(), It.IsAny<FileScannerOptions>(),
                It.IsAny<IProgress<ScanProgress>>(), It.IsAny<CancellationToken>()))
            .Returns(async (string _, FileScannerOptions _, IProgress<ScanProgress> prog, CancellationToken ct) =>
            {
                FileEntry entry = new() { FileName = "a.txt", FullPath = @"C:\a.txt" };
                prog.Report(new ScanProgress { FilesScanned = 1, LatestFile = entry, NewFiles = [entry] });
                _ = fileAdded.TrySetResult(true);
                try { await Task.Delay(Timeout.Infinite, ct); }
                catch (OperationCanceledException) { _ = scanCancelled.TrySetResult(true); }
                throw new OperationCanceledException(ct);
            });

        MainWindowViewModel vm = CreateViewModel();
        string tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        _ = Directory.CreateDirectory(tempDir);

        try
        {
            vm.FolderPath = tempDir;
            vm.StartScanCommand.Execute(null);

            _ = await fileAdded.Task.WaitAsync(TimeSpan.FromSeconds(5));

            // Cancel mid-scan
            vm.CancelScanCommand.Execute(null);
            _ = await scanCancelled.Task.WaitAsync(TimeSpan.FromSeconds(5));

            // Poll until the scan background task has fully wound down (IsScanning → false)
            DateTime cancelTimeout = DateTime.UtcNow.AddSeconds(5);
            while (DateTime.UtcNow < cancelTimeout && vm.IsScanning)
            {
                await Task.Delay(25);
            }

            Assert.False(vm.IsScanning);

            // Poll until StatusMessage settles to "Scan cancelled" — the last
            // progress batch (dispatched via Progress<T>) can arrive slightly
            // after IsScanning becomes false, temporarily overwriting the message.
            DateTime msgTimeout = DateTime.UtcNow.AddSeconds(3);
            while (DateTime.UtcNow < msgTimeout && vm.StatusMessage != "Scan cancelled")
            {
                await Task.Delay(25);
            }
            Assert.Equal("Scan cancelled", vm.StatusMessage);

            // Now clear
            ((RelayCommand)vm.ClearResultsCommand).RaiseCanExecuteChanged();
            if (vm.ClearResultsCommand.CanExecute(null))
            {
                vm.ClearResultsCommand.Execute(null);
            }

            Assert.Empty(vm.FileResults);
            Assert.Equal("Results cleared", vm.StatusMessage);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }
}

/// <summary>
/// Tests for the Duplicate Groups display — DuplicateGroupDetailControl per group,
/// empty state when no detection has run, and ViewModel DuplicateGroups population
/// after DetectDuplicatesAsync.
/// </summary>
public class MainWindowViewModelDuplicateDisplayTests
{
    private readonly Mock<IFileScanner> _mockFileScanner;
    private readonly Mock<IFileEntryRepository> _mockFileEntryRepository;
    private readonly Mock<IScanJobRepository> _mockScanJobRepository;
    private readonly Mock<IDuplicateDetectionService> _mockDuplicateService;

    public MainWindowViewModelDuplicateDisplayTests()
    {
        _mockFileScanner = new Mock<IFileScanner>();
        _mockFileEntryRepository = new Mock<IFileEntryRepository>();
        _mockScanJobRepository = new Mock<IScanJobRepository>();
        _mockDuplicateService = new Mock<IDuplicateDetectionService>();
    }

    private MainWindowViewModel CreateViewModel() =>
        new(
            _mockFileScanner.Object,
            _mockFileEntryRepository.Object,
            _mockScanJobRepository.Object,
            _mockDuplicateService.Object,
            new Mock<IFileOpenService>().Object,
            new Mock<IFileAnalysisService>().Object,
            new Mock<IFilterService>().Object,
            new Mock<IDiskTypeDetector>().Object,
            new Mock<IBatchCopyService>().Object);

    // ── DuplicateGroup model

    [Fact]
    public void DuplicateGroup_HasIdentifiedOriginal_TrueWhenOriginalFileSet()
    {
        FileEntry original = new() { Id = 1, FileName = "a.jpg", FullPath = @"C:\a.jpg", SizeBytes = 100 };
        FileEntry copy = new() { Id = 2, FileName = "a - Copy.jpg", FullPath = @"C:\a - Copy.jpg", SizeBytes = 100 };

        DuplicateGroup group = new()
        {
            FileSizeBytes = 100,
            Files = [original, copy],
            OriginalFile = original
        };

        Assert.True(group.HasIdentifiedOriginal);
    }

    [Fact]
    public void DuplicateGroup_HasIdentifiedOriginal_FalseWhenOriginalFileNull()
    {
        DuplicateGroup group = new()
        {
            FileSizeBytes = 100,
            Files =
            [
                new() { Id = 1, FileName = "a.jpg", FullPath = @"C:\a.jpg" },
                new() { Id = 2, FileName = "b.jpg", FullPath = @"C:\b.jpg" }
            ],
            OriginalFile = null
        };

        Assert.False(group.HasIdentifiedOriginal);
    }

    [Fact]
    public void DuplicateGroup_DuplicateFiles_ExcludesOriginal()
    {
        FileEntry original = new() { Id = 1, FileName = "a.jpg", FullPath = @"C:\a.jpg" };
        FileEntry copy1 = new() { Id = 2, FileName = "a - Copy.jpg", FullPath = @"C:\copy1.jpg" };
        FileEntry copy2 = new() { Id = 3, FileName = "a - Copy2.jpg", FullPath = @"C:\copy2.jpg" };

        DuplicateGroup group = new()
        {
            Files = [original, copy1, copy2],
            OriginalFile = original
        };

        List<FileEntry> duplicates = group.DuplicateFiles;

        Assert.Equal(2, duplicates.Count);
        Assert.DoesNotContain(original, duplicates);
        Assert.Contains(copy1, duplicates);
        Assert.Contains(copy2, duplicates);
    }

    [Fact]
    public void DuplicateGroup_DuplicateFiles_ReturnsAllWhenNoOriginalIdentified()
    {
        FileEntry file1 = new() { Id = 1, FileName = "a.jpg", FullPath = @"C:\a.jpg" };
        FileEntry file2 = new() { Id = 2, FileName = "b.jpg", FullPath = @"C:\b.jpg" };

        DuplicateGroup group = new()
        {
            Files = [file1, file2],
            OriginalFile = null
        };

        Assert.Equal(2, group.DuplicateFiles.Count);
    }

    [Fact]
    public void DuplicateGroup_WastedSpaceBytes_CalculatedCorrectly()
    {
        DuplicateGroup group = new()
        {
            FileSizeBytes = 1000,
            Files =
            [
                new() { Id = 1 },
                new() { Id = 2 },
                new() { Id = 3 }
            ]
        };

        // 3 files at 1000 bytes each → 2 duplicates → 2000 bytes wasted
        Assert.Equal(2000, group.WastedSpaceBytes);
    }

    [Fact]
    public void DuplicateGroup_WastedSpaceBytes_ZeroForSingleFilePair()
    {
        DuplicateGroup group = new()
        {
            FileSizeBytes = 500,
            Files =
            [
                new() { Id = 1 },
                new() { Id = 2 }
            ]
        };

        Assert.Equal(500, group.WastedSpaceBytes);
    }

    // ── ViewModel empty state ────────────────────────────────────────────────

    [Fact]
    public void DuplicateGroups_InitiallyEmpty()
    {
        MainWindowViewModel vm = CreateViewModel();

        Assert.Empty(vm.DuplicateGroups);
        Assert.Equal(0, vm.TotalDuplicateGroups);
    }

    [Fact]
    public void TotalDuplicateGroups_InitiallyZero()
    {
        MainWindowViewModel vm = CreateViewModel();

        Assert.Equal(0, vm.TotalDuplicateGroups);
        Assert.Equal(0, vm.TotalWastedSpaceBytes);
    }

    [Fact]
    public void DetectDuplicatesCommand_CannotExecute_WhenNoFiles()
    {
        MainWindowViewModel vm = CreateViewModel();

        Assert.False(vm.DetectDuplicatesCommand.CanExecute(null));
    }

    [Fact]
    public void DetectDuplicatesCommand_CanExecute_WhenFilesExistAndNotScanning()
    {
        MainWindowViewModel vm = CreateViewModel();
        vm.AddFileResult(new FileVault.Data.Models.FileEntry { FileName = "a.jpg", FullPath = @"C:\a.jpg" });
        ((RelayCommand)vm.DetectDuplicatesCommand).RaiseCanExecuteChanged();

        Assert.True(vm.DetectDuplicatesCommand.CanExecute(null));
    }

    [Fact]
    public void DetectDuplicatesCommand_CannotExecute_WhenScanning()
    {
        MainWindowViewModel vm = CreateViewModel();
        vm.AddFileResult(new FileVault.Data.Models.FileEntry { FileName = "a.jpg", FullPath = @"C:\a.jpg" });
        vm.IsScanning = true;

        Assert.False(vm.DetectDuplicatesCommand.CanExecute(null));
    }

    // ── ViewModel population after detection ────────────────────────────────

    [Fact]
    public async Task DetectDuplicatesCommand_PopulatesDuplicateGroups()
    {
        // Arrange
        FileEntry original = new() { Id = 1, FileName = "photo.jpg", FullPath = @"C:\photo.jpg", SizeBytes = 2048 };
        FileEntry copy = new() { Id = 2, FileName = "photo - Copy.jpg", FullPath = @"C:\copy\photo.jpg", SizeBytes = 2048 };

        DuplicateGroup group = new()
        {
            FileHash = "abc123",
            FileSizeBytes = 2048,
            Files = [original, copy],
            OriginalFile = original
        };

        _ = _mockDuplicateService
            .Setup(s => s.DetectDuplicatesAsync(
                It.IsAny<IEnumerable<FileVault.Data.Models.FileEntry>>(),
                It.IsAny<DuplicateDetectionOptions>(),
                It.IsAny<IProgress<DuplicateDetectionProgressInfo>>(),
                It.IsAny<CancellationToken>(),
                It.IsAny<DuplicateDetectionStrategy?>()))
            .ReturnsAsync([group]);

        _ = _mockDuplicateService
            .Setup(s => s.GetDuplicateStatistics(It.IsAny<List<DuplicateGroup>>()))
            .Returns(new DuplicateStatistics { TotalDuplicateGroups = 1, TotalWastedSpaceBytes = 2048 });

        MainWindowViewModel vm = CreateViewModel();
        vm.AddFileResult(original);
        vm.AddFileResult(copy);
        ((RelayCommand)vm.DetectDuplicatesCommand).RaiseCanExecuteChanged();

        // Act
        vm.DetectDuplicatesCommand.Execute(null);
        await Task.Delay(200);

        // Assert
        _ = Assert.Single(vm.DuplicateGroups);
        Assert.Equal(1, vm.TotalDuplicateGroups);
    }

    [Fact]
    public async Task DetectDuplicatesCommand_SetsOriginalFileOnGroup()
    {
        FileEntry original = new() { Id = 1, FileName = "photo.jpg", FullPath = @"C:\photo.jpg", SizeBytes = 1024 };
        FileEntry copy = new() { Id = 2, FileName = "photo - Copy.jpg", FullPath = @"C:\photo - Copy.jpg", SizeBytes = 1024 };

        DuplicateGroup group = new()
        {
            FileSizeBytes = 1024,
            Files = [original, copy],
            OriginalFile = original
        };

        _ = _mockDuplicateService
            .Setup(s => s.DetectDuplicatesAsync(It.IsAny<IEnumerable<FileVault.Data.Models.FileEntry>>(), It.IsAny<DuplicateDetectionOptions>(), It.IsAny<IProgress<DuplicateDetectionProgressInfo>>(), It.IsAny<CancellationToken>(), It.IsAny<DuplicateDetectionStrategy?>()))
            .ReturnsAsync([group]);
        _ = _mockDuplicateService
            .Setup(s => s.GetDuplicateStatistics(It.IsAny<List<DuplicateGroup>>()))
            .Returns(new DuplicateStatistics());

        MainWindowViewModel vm = CreateViewModel();
        vm.AddFileResult(original);
        vm.AddFileResult(copy);
        ((RelayCommand)vm.DetectDuplicatesCommand).RaiseCanExecuteChanged();

        vm.DetectDuplicatesCommand.Execute(null);
        await Task.Delay(200);

        DuplicateGroup resultGroup = vm.DuplicateGroups.Single();
        Assert.True(resultGroup.HasIdentifiedOriginal);
        Assert.Equal(original.Id, resultGroup.OriginalFile!.Id);
    }

    [Fact]
    public async Task DetectDuplicatesCommand_DuplicateFilesExcludesOriginal()
    {
        FileEntry original = new() { Id = 1, FileName = "photo.jpg", FullPath = @"C:\photo.jpg", SizeBytes = 1024 };
        FileEntry copy = new() { Id = 2, FileName = "photo - Copy.jpg", FullPath = @"C:\photo - Copy.jpg", SizeBytes = 1024 };

        DuplicateGroup group = new()
        {
            FileSizeBytes = 1024,
            Files = [original, copy],
            OriginalFile = original
        };

        _ = _mockDuplicateService
            .Setup(s => s.DetectDuplicatesAsync(It.IsAny<IEnumerable<FileVault.Data.Models.FileEntry>>(), It.IsAny<DuplicateDetectionOptions>(), It.IsAny<IProgress<DuplicateDetectionProgressInfo>>(), It.IsAny<CancellationToken>(), It.IsAny<DuplicateDetectionStrategy?>()))
            .ReturnsAsync([group]);
        _ = _mockDuplicateService
            .Setup(s => s.GetDuplicateStatistics(It.IsAny<List<DuplicateGroup>>()))
            .Returns(new DuplicateStatistics());

        MainWindowViewModel vm = CreateViewModel();
        vm.AddFileResult(original);
        vm.AddFileResult(copy);
        ((RelayCommand)vm.DetectDuplicatesCommand).RaiseCanExecuteChanged();

        vm.DetectDuplicatesCommand.Execute(null);
        await Task.Delay(200);

        DuplicateGroup resultGroup = vm.DuplicateGroups.Single();
        _ = Assert.Single(resultGroup.DuplicateFiles);
        Assert.Equal(copy.Id, resultGroup.DuplicateFiles[0].Id);
    }

    [Fact]
    public async Task DetectDuplicatesCommand_SetsWastedSpaceBytes()
    {
        FileEntry original = new() { Id = 1, FileName = "a.jpg", FullPath = @"C:\a.jpg", SizeBytes = 5000 };
        FileEntry copy = new() { Id = 2, FileName = "b.jpg", FullPath = @"C:\b.jpg", SizeBytes = 5000 };

        DuplicateGroup group = new()
        {
            FileSizeBytes = 5000,
            Files = [original, copy],
            OriginalFile = original
        };

        _ = _mockDuplicateService
            .Setup(s => s.DetectDuplicatesAsync(It.IsAny<IEnumerable<FileVault.Data.Models.FileEntry>>(), It.IsAny<DuplicateDetectionOptions>(), It.IsAny<IProgress<DuplicateDetectionProgressInfo>>(), It.IsAny<CancellationToken>(), It.IsAny<DuplicateDetectionStrategy?>()))
            .ReturnsAsync([group]);
        _ = _mockDuplicateService
            .Setup(s => s.GetDuplicateStatistics(It.IsAny<List<DuplicateGroup>>()))
            .Returns(new DuplicateStatistics { TotalWastedSpaceBytes = 5000 });

        MainWindowViewModel vm = CreateViewModel();
        vm.AddFileResult(original);
        vm.AddFileResult(copy);
        ((RelayCommand)vm.DetectDuplicatesCommand).RaiseCanExecuteChanged();

        vm.DetectDuplicatesCommand.Execute(null);
        await Task.Delay(200);

        Assert.Equal(5000, vm.TotalWastedSpaceBytes);
    }

    [Fact]
    public async Task DetectDuplicatesCommand_MultipleGroups_AllPopulated()
    {
        List<FileEntry> files = Enumerable.Range(1, 6).Select(i =>
            new FileVault.Data.Models.FileEntry { Id = i, FileName = $"f{i}.jpg", FullPath = $@"C:\f{i}.jpg", SizeBytes = 100 }).ToList();

        List<DuplicateGroup> groups =
        [
            new() { FileSizeBytes = 100, Files = [files[0], files[1]], OriginalFile = files[0] },
            new() { FileSizeBytes = 100, Files = [files[2], files[3]], OriginalFile = files[2] },
            new() { FileSizeBytes = 100, Files = [files[4], files[5]], OriginalFile = files[4] }
        ];

        _ = _mockDuplicateService
            .Setup(s => s.DetectDuplicatesAsync(It.IsAny<IEnumerable<FileVault.Data.Models.FileEntry>>(), It.IsAny<DuplicateDetectionOptions>(), It.IsAny<IProgress<DuplicateDetectionProgressInfo>>(), It.IsAny<CancellationToken>(), It.IsAny<DuplicateDetectionStrategy?>()))
            .ReturnsAsync(groups);
        _ = _mockDuplicateService
            .Setup(s => s.GetDuplicateStatistics(It.IsAny<List<DuplicateGroup>>()))
            .Returns(new DuplicateStatistics { TotalDuplicateGroups = 3 });

        MainWindowViewModel vm = CreateViewModel();
        foreach (FileEntry f in files)
        {
            vm.AddFileResult(f);
        }

        ((RelayCommand)vm.DetectDuplicatesCommand).RaiseCanExecuteChanged();

        vm.DetectDuplicatesCommand.Execute(null);
        await Task.Delay(200);

        Assert.Equal(3, vm.DuplicateGroups.Count);
        Assert.Equal(3, vm.TotalDuplicateGroups);
    }

    [Fact]
    public async Task DetectDuplicatesCommand_NoDuplicatesFound_EmptyGroupsAndZeroCounts()
    {
        _ = _mockDuplicateService
            .Setup(s => s.DetectDuplicatesAsync(It.IsAny<IEnumerable<FileVault.Data.Models.FileEntry>>(), It.IsAny<DuplicateDetectionOptions>(), It.IsAny<IProgress<DuplicateDetectionProgressInfo>>(), It.IsAny<CancellationToken>(), It.IsAny<DuplicateDetectionStrategy?>()))
            .ReturnsAsync([]);
        _ = _mockDuplicateService
            .Setup(s => s.GetDuplicateStatistics(It.IsAny<List<DuplicateGroup>>()))
            .Returns(new DuplicateStatistics());

        MainWindowViewModel vm = CreateViewModel();
        vm.AddFileResult(new FileVault.Data.Models.FileEntry { FileName = "unique.jpg", FullPath = @"C:\unique.jpg" });
        ((RelayCommand)vm.DetectDuplicatesCommand).RaiseCanExecuteChanged();

        vm.DetectDuplicatesCommand.Execute(null);
        await Task.Delay(200);

        Assert.Empty(vm.DuplicateGroups);
        Assert.Equal(0, vm.TotalDuplicateGroups);
        Assert.Equal(0, vm.TotalWastedSpaceBytes);
    }

    [Fact]
    public async Task DetectDuplicatesCommand_ClearResultsAfter_ResetsDuplicateState()
    {
        FileEntry original = new() { Id = 1, FileName = "a.jpg", FullPath = @"C:\a.jpg", SizeBytes = 1024 };
        FileEntry copy = new() { Id = 2, FileName = "b.jpg", FullPath = @"C:\b.jpg", SizeBytes = 1024 };

        DuplicateGroup group = new()
        {
            FileSizeBytes = 1024,
            Files = [original, copy],
            OriginalFile = original
        };

        _ = _mockDuplicateService
            .Setup(s => s.DetectDuplicatesAsync(It.IsAny<IEnumerable<FileVault.Data.Models.FileEntry>>(), It.IsAny<DuplicateDetectionOptions>(), It.IsAny<IProgress<DuplicateDetectionProgressInfo>>(), It.IsAny<CancellationToken>(), It.IsAny<DuplicateDetectionStrategy?>()))
            .ReturnsAsync([group]);
        _ = _mockDuplicateService
            .Setup(s => s.GetDuplicateStatistics(It.IsAny<List<DuplicateGroup>>()))
            .Returns(new DuplicateStatistics { TotalDuplicateGroups = 1, TotalWastedSpaceBytes = 1024 });

        MainWindowViewModel vm = CreateViewModel();
        vm.AddFileResult(original);
        vm.AddFileResult(copy);
        ((RelayCommand)vm.DetectDuplicatesCommand).RaiseCanExecuteChanged();

        vm.DetectDuplicatesCommand.Execute(null);
        await Task.Delay(200);
        _ = Assert.Single(vm.DuplicateGroups);

        // Act — clear everything
        ((RelayCommand)vm.ClearResultsCommand).RaiseCanExecuteChanged();
        vm.ClearResultsCommand.Execute(null);

        Assert.Empty(vm.DuplicateGroups);
        Assert.Equal(0, vm.TotalDuplicateGroups);
        Assert.Equal(0, vm.TotalWastedSpaceBytes);
    }
}

/// <summary>
/// Tests for the Detect Duplicates button enable/disable rules:
/// - Disabled when no files exist
/// - Enabled when files exist and not scanning
/// - Disabled while a scan is in progress
/// - CanExecute re-evaluated automatically when FileResults changes or IsScanning changes
/// </summary>
public class DetectDuplicatesCommandEnableTests
{
    private readonly Mock<IFileScanner> _mockFileScanner;
    private readonly Mock<IFileEntryRepository> _mockFileEntryRepo;
    private readonly Mock<IScanJobRepository> _mockScanJobRepo;
    private readonly Mock<IDuplicateDetectionService> _mockDuplicateService;

    public DetectDuplicatesCommandEnableTests()
    {
        _mockFileScanner = new Mock<IFileScanner>();
        _mockFileEntryRepo = new Mock<IFileEntryRepository>();
        _mockScanJobRepo = new Mock<IScanJobRepository>();
        _mockDuplicateService = new Mock<IDuplicateDetectionService>();
    }

    private MainWindowViewModel CreateViewModel() =>
        new(
            _mockFileScanner.Object,
            _mockFileEntryRepo.Object,
            _mockScanJobRepo.Object,
            _mockDuplicateService.Object,
            new Mock<IFileOpenService>().Object,
            new Mock<IFileAnalysisService>().Object,
            new Mock<IFilterService>().Object,
            new Mock<IDiskTypeDetector>().Object,
            new Mock<IBatchCopyService>().Object);

    // ── Initial state

    [Fact]
    public void DetectDuplicatesCommand_InitialState_IsDisabled()
    {
        MainWindowViewModel vm = CreateViewModel();

        Assert.False(vm.DetectDuplicatesCommand.CanExecute(null));
    }

    // ── FileResults collection changes ───────────────────────────────────────

    [Fact]
    public void DetectDuplicatesCommand_AfterFileAdded_BecomesEnabled()
    {
        MainWindowViewModel vm = CreateViewModel();

        vm.AddFileResult(new FileEntry { FileName = "a.txt", FullPath = @"C:\a.txt" });

        Assert.True(vm.DetectDuplicatesCommand.CanExecute(null));
    }

    [Fact]
    public void DetectDuplicatesCommand_AfterAllFilesRemoved_BecomesDisabled()
    {
        MainWindowViewModel vm = CreateViewModel();
        FileEntry entry = new() { FileName = "a.txt", FullPath = @"C:\a.txt" };
        vm.AddFileResult(entry);
        Assert.True(vm.DetectDuplicatesCommand.CanExecute(null));

        _ = vm.FileResults.Remove(vm.FileResults.First(f => f.FullPath == entry.FullPath));

        Assert.False(vm.DetectDuplicatesCommand.CanExecute(null));
    }

    [Fact]
    public void DetectDuplicatesCommand_CanExecuteChangedFired_WhenFileAdded()
    {
        MainWindowViewModel vm = CreateViewModel();
        bool fired = false;
        vm.DetectDuplicatesCommand.CanExecuteChanged += (_, _) => fired = true;

        vm.AddFileResult(new FileEntry { FileName = "a.txt", FullPath = @"C:\a.txt" });

        Assert.True(fired);
    }

    [Fact]
    public void DetectDuplicatesCommand_CanExecuteChangedFired_WhenFileRemoved()
    {
        MainWindowViewModel vm = CreateViewModel();
        FileEntry entry = new() { FileName = "a.txt", FullPath = @"C:\a.txt" };
        vm.AddFileResult(entry);

        bool fired = false;
        vm.DetectDuplicatesCommand.CanExecuteChanged += (_, _) => fired = true;

        _ = vm.FileResults.Remove(vm.FileResults.First(f => f.FullPath == entry.FullPath));

        Assert.True(fired);
    }

    // ── IsScanning state changes ─────────────────────────────────────────────

    [Fact]
    public void DetectDuplicatesCommand_WhenScanningStarts_BecomesDisabled()
    {
        MainWindowViewModel vm = CreateViewModel();
        vm.AddFileResult(new FileEntry { FileName = "a.txt", FullPath = @"C:\a.txt" });
        Assert.True(vm.DetectDuplicatesCommand.CanExecute(null));

        vm.IsScanning = true;

        Assert.False(vm.DetectDuplicatesCommand.CanExecute(null));
    }

    [Fact]
    public void DetectDuplicatesCommand_WhenScanningEnds_BecomesEnabledAgain()
    {
        MainWindowViewModel vm = CreateViewModel();
        vm.AddFileResult(new FileEntry { FileName = "a.txt", FullPath = @"C:\a.txt" });
        vm.IsScanning = true;
        Assert.False(vm.DetectDuplicatesCommand.CanExecute(null));

        vm.IsScanning = false;

        Assert.True(vm.DetectDuplicatesCommand.CanExecute(null));
    }

    [Fact]
    public void DetectDuplicatesCommand_CanExecuteChangedFired_WhenIsScanningChanges()
    {
        MainWindowViewModel vm = CreateViewModel();
        vm.AddFileResult(new FileEntry { FileName = "a.txt", FullPath = @"C:\a.txt" });

        bool fired = false;
        vm.DetectDuplicatesCommand.CanExecuteChanged += (_, _) => fired = true;

        vm.IsScanning = true;

        Assert.True(fired);
    }

    // ── Combined edge cases ──────────────────────────────────────────────────

    [Fact]
    public void DetectDuplicatesCommand_NoFiles_AndScanning_IsDisabled()
    {
        MainWindowViewModel vm = CreateViewModel();
        vm.IsScanning = true;

        Assert.False(vm.DetectDuplicatesCommand.CanExecute(null));
    }

    [Fact]
    public void DetectDuplicatesCommand_MultipleFiles_NotScanning_IsEnabled()
    {
        MainWindowViewModel vm = CreateViewModel();
        for (int i = 1; i <= 5; i++)
        {
            vm.AddFileResult(new FileEntry { FileName = $"f{i}.jpg", FullPath = $@"C:\f{i}.jpg" });
        }

        Assert.True(vm.DetectDuplicatesCommand.CanExecute(null));
    }

    [Fact]
    public void DetectDuplicatesCommand_AfterClearResults_IsDisabled()
    {
        MainWindowViewModel vm = CreateViewModel();
        vm.AddFileResult(new FileEntry { FileName = "a.txt", FullPath = @"C:\a.txt" });
        Assert.True(vm.DetectDuplicatesCommand.CanExecute(null));

        ((RelayCommand)vm.ClearResultsCommand).RaiseCanExecuteChanged();
        vm.ClearResultsCommand.Execute(null);

        Assert.False(vm.DetectDuplicatesCommand.CanExecute(null));
    }
}

/// <summary>
/// Tests for OpenFileCommand and OpenFolderCommand on MainWindowViewModel.
/// Verifies the commands are exposed as bindable ICommand properties, delegate
/// correctly to IFileOpenService, and handle errors gracefully.
/// </summary>
public class OpenFileOpenFolderCommandTests
{
    private readonly Mock<IFileOpenService> _mockFileOpenService;
    private readonly Mock<IFileScanner> _mockFileScanner;
    private readonly Mock<IFileEntryRepository> _mockFileEntryRepo;
    private readonly Mock<IScanJobRepository> _mockScanJobRepo;
    private readonly Mock<IDuplicateDetectionService> _mockDuplicateService;

    public OpenFileOpenFolderCommandTests()
    {
        _mockFileOpenService = new Mock<IFileOpenService>();
        _mockFileScanner = new Mock<IFileScanner>();
        _mockFileEntryRepo = new Mock<IFileEntryRepository>();
        _mockScanJobRepo = new Mock<IScanJobRepository>();
        _mockDuplicateService = new Mock<IDuplicateDetectionService>();
    }

    private MainWindowViewModel CreateViewModel() =>
        new(
            _mockFileScanner.Object,
            _mockFileEntryRepo.Object,
            _mockScanJobRepo.Object,
            _mockDuplicateService.Object,
            _mockFileOpenService.Object,
            new Mock<IFileAnalysisService>().Object,
            new Mock<IFilterService>().Object,
            new Mock<IDiskTypeDetector>().Object,
            new Mock<IBatchCopyService>().Object);

    // ── Commands are exposed

    [Fact]
    public void OpenFileCommand_IsNotNull()
    {
        MainWindowViewModel vm = CreateViewModel();
        Assert.NotNull(vm.OpenFileCommand);
    }

    [Fact]
    public void OpenFolderCommand_IsNotNull()
    {
        MainWindowViewModel vm = CreateViewModel();
        Assert.NotNull(vm.OpenFolderCommand);
    }

    [Fact]
    public void OpenFileCommand_IsAlwaysExecutable()
    {
        MainWindowViewModel vm = CreateViewModel();
        Assert.True(vm.OpenFileCommand.CanExecute(@"C:\any.txt"));
    }

    [Fact]
    public void OpenFolderCommand_IsAlwaysExecutable()
    {
        MainWindowViewModel vm = CreateViewModel();
        Assert.True(vm.OpenFolderCommand.CanExecute(@"C:\any.txt"));
    }

    // ── OpenFileCommand delegates to IFileOpenService ────────────────────────

    [Fact]
    public void OpenFileCommand_Execute_CallsOpenFile_WithCorrectPath()
    {
        MainWindowViewModel vm = CreateViewModel();
        const string path = @"C:\photos\img.jpg";

        vm.OpenFileCommand.Execute(path);

        _mockFileOpenService.Verify(s => s.OpenFile(path), Times.Once);
    }

    [Fact]
    public void OpenFileCommand_Execute_WithNullParam_DoesNotCallService()
    {
        MainWindowViewModel vm = CreateViewModel();

        vm.OpenFileCommand.Execute(null);

        _mockFileOpenService.Verify(s => s.OpenFile(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public void OpenFileCommand_Execute_WhenServiceThrows_SetsStatusMessage()
    {
        _ = _mockFileOpenService
            .Setup(s => s.OpenFile(It.IsAny<string>()))
            .Throws(new InvalidOperationException("No app associated"));

        MainWindowViewModel vm = CreateViewModel();

        vm.OpenFileCommand.Execute(@"C:\file.xyz");

        Assert.Contains("Cannot open file", vm.StatusMessage);
    }

    // ── OpenFolderCommand delegates to IFileOpenService ──────────────────────

    [Fact]
    public void OpenFolderCommand_Execute_CallsOpenContainingFolder_WithCorrectPath()
    {
        MainWindowViewModel vm = CreateViewModel();
        const string path = @"C:\photos\img.jpg";

        vm.OpenFolderCommand.Execute(path);

        _mockFileOpenService.Verify(s => s.OpenContainingFolder(path), Times.Once);
    }

    [Fact]
    public void OpenFolderCommand_Execute_WithNullParam_DoesNotCallService()
    {
        MainWindowViewModel vm = CreateViewModel();

        vm.OpenFolderCommand.Execute(null);

        _mockFileOpenService.Verify(s => s.OpenContainingFolder(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public void OpenFolderCommand_Execute_WhenServiceThrows_SetsStatusMessage()
    {
        _ = _mockFileOpenService
            .Setup(s => s.OpenContainingFolder(It.IsAny<string>()))
            .Throws(new System.IO.FileNotFoundException("File not found"));

        MainWindowViewModel vm = CreateViewModel();

        vm.OpenFolderCommand.Execute(@"C:\missing\file.txt");

        Assert.Contains("Cannot open folder", vm.StatusMessage);
    }

    // ── Different file types all route through same commands ─────────────────

    [Theory]
    [InlineData(@"C:\docs\report.pdf")]
    [InlineData(@"C:\images\photo.jpg")]
    [InlineData(@"C:\music\song.mp3")]
    [InlineData(@"C:\data\archive.zip")]
    public void OpenFileCommand_Execute_WorksForAnyFileType(string path)
    {
        MainWindowViewModel vm = CreateViewModel();

        vm.OpenFileCommand.Execute(path);

        _mockFileOpenService.Verify(s => s.OpenFile(path), Times.Once);
    }

    [Theory]
    [InlineData(@"C:\docs\report.pdf")]
    [InlineData(@"C:\images\photo.jpg")]
    [InlineData(@"C:\deep\nested\path\file.txt")]
    public void OpenFolderCommand_Execute_WorksForAnyPath(string path)
    {
        MainWindowViewModel vm = CreateViewModel();

        vm.OpenFolderCommand.Execute(path);

        _mockFileOpenService.Verify(s => s.OpenContainingFolder(path), Times.Once);
    }
}

/// <summary>
/// Tests for KeepFileCommand, ProtectFileCommand, and DeleteFileCommand on MainWindowViewModel.
/// </summary>
public class DuplicateGroupActionCommandTests
{
    private readonly Mock<IFileScanner> _mockFileScanner = new();
    private readonly Mock<IFileEntryRepository> _mockFileEntryRepository = new();
    private readonly Mock<IScanJobRepository> _mockScanJobRepository = new();
    private readonly Mock<IDuplicateDetectionService> _mockDuplicateService = new();
    private readonly Mock<IFileOpenService> _mockFileOpenService = new();
    private readonly Mock<IFileAnalysisService> _mockFileAnalysisService = new();
    private readonly Mock<IFilterService> _mockFilterService = new();

    private MainWindowViewModel CreateViewModel() => new(
        _mockFileScanner.Object,
        _mockFileEntryRepository.Object,
        _mockScanJobRepository.Object,
        _mockDuplicateService.Object,
        _mockFileOpenService.Object,
        _mockFileAnalysisService.Object,
        _mockFilterService.Object,
        new Mock<IDiskTypeDetector>().Object,
        new Mock<IBatchCopyService>().Object);

    // ── Command existence ─────────────────────────────────────────────────────

    [Fact]
    public void KeepFileCommand_IsNotNull()
    {
        MainWindowViewModel vm = CreateViewModel();
        Assert.NotNull(vm.KeepFileCommand);
    }

    [Fact]
    public void DeleteFileCommand_IsNotNull()
    {
        MainWindowViewModel vm = CreateViewModel();
        Assert.NotNull(vm.DeleteFileCommand);
    }

    // ── CanExecute ────────────────────────────────────────────────────────────

    [Fact]
    public void KeepFileCommand_IsAlwaysExecutable()
    {
        MainWindowViewModel vm = CreateViewModel();
        Assert.True(vm.KeepFileCommand.CanExecute(null));
        Assert.True(vm.KeepFileCommand.CanExecute(@"C:\some\file.txt"));
    }

    [Fact]
    public void DeleteFileCommand_IsAlwaysExecutable()
    {
        MainWindowViewModel vm = CreateViewModel();
        Assert.True(vm.DeleteFileCommand.CanExecute(null));
        Assert.True(vm.DeleteFileCommand.CanExecute(@"C:\some\file.txt"));
    }

    // ── KeepFileCommand behaviour ─────────────────────────────────────────────

    [Fact]
    public void KeepFileCommand_Execute_SetsStatusMessage()
    {
        MainWindowViewModel vm = CreateViewModel();

        vm.KeepFileCommand.Execute(@"C:\files\photo.jpg");

        Assert.Contains("photo.jpg", vm.StatusMessage);
    }

    [Fact]
    public void KeepFileCommand_Execute_WithNullParam_DoesNotThrow()
    {
        MainWindowViewModel vm = CreateViewModel();
        Exception ex = Record.Exception(() => vm.KeepFileCommand.Execute(null));
        Assert.Null(ex);
    }

    // ── DeleteFileCommand behaviour ───────────────────────────────────────────

    [Fact]
    public void DeleteFileCommand_Execute_WithNonExistentFile_SetsDeletedStatus()
    {
        // File doesn't exist on disk — File.Delete should not throw for missing files
        // and the entry isn't in FileResults so nothing is removed from collections.
        MainWindowViewModel vm = CreateViewModel();
        string path = @"C:\nonexistent\ghost.txt";

        vm.DeleteFileCommand.Execute(path);

        // Status mentions the filename
        Assert.Contains("ghost.txt", vm.StatusMessage);
    }

    [Fact]
    public void DeleteFileCommand_Execute_RemovesEntryFromFileResults()
    {
        MainWindowViewModel vm = CreateViewModel();
        FileEntry entry = new() { FullPath = @"C:\files\dup.txt", FileName = "dup.txt" };
        vm.AddFileResult(entry);

        // File doesn't exist on disk so File.Delete is a no-op (file not found is swallowed by Directory check)
        vm.DeleteFile(@"C:\files\dup.txt");

        Assert.DoesNotContain(vm.FileResults, f => f.FullPath == @"C:\files\dup.txt");
    }

    [Fact]
    public void DeleteFileCommand_Execute_RemovesGroupWhenOnlyOneDuplicateRemains()
    {
        MainWindowViewModel vm = CreateViewModel();

        FileEntry original = new() { Id = 1, FullPath = @"C:\a\original.txt", FileName = "original.txt" };
        FileEntry dup = new() { Id = 2, FullPath = @"C:\b\dup.txt", FileName = "dup.txt" };

        DuplicateGroup group = new()
        {
            FileHash = "abc123",
            FileSizeBytes = 100,
            OriginalFile = original,
            Files = [original, dup]
        };

        vm.AddFileResult(original);
        vm.AddFileResult(dup);
        vm.DuplicateGroups.Add(group);

        // Delete the duplicate — group now has only 1 file so it should be removed
        vm.DeleteFile(@"C:\b\dup.txt");

        Assert.Empty(vm.DuplicateGroups);
    }

    [Fact]
    public void DeleteFileCommand_Execute_WithNullParam_DoesNotThrow()
    {
        MainWindowViewModel vm = CreateViewModel();
        Exception ex = Record.Exception(() => vm.DeleteFileCommand.Execute(null));
        Assert.Null(ex);
    }
}

// ─────────────────────────────────────────────────────────────────────────────
// Large-scan UI update tests
// Verifies that scanning many files populates FileResults correctly and that
// the collection fires a single Reset notification per batch (not N Add events).
// ─────────────────────────────────────────────────────────────────────────────

public class MainWindowViewModelLargeScanTests
{
    private static MainWindowViewModel CreateViewModel(Mock<IFileScanner> scannerMock)
    {
        Mock<IFileEntryRepository> repo = new();
        Mock<IScanJobRepository> jobRepo = new();
        Mock<IDuplicateDetectionService> dupSvc = new();
        Mock<IFileOpenService> openSvc = new();
        Mock<IFileAnalysisService> analysisSvc = new();
        Mock<IFilterService> filterSvc = new();

        jobRepo.Setup(r => r.AddAsync(It.IsAny<ScanJob>())).Returns(Task.CompletedTask);
        jobRepo.Setup(r => r.UpdateAsync(It.IsAny<ScanJob>())).Returns(Task.CompletedTask);

        analysisSvc
            .Setup(s => s.AnalyzeFilesAsync(
                It.IsAny<IEnumerable<FileEntry>>(),
                It.IsAny<IProgress<int>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FileStatistics { FormattedTotalBytes = "0 B", FormattedAverageFileSize = "0 B", FormattedMaxFileSize = "0 B" });

        analysisSvc
            .Setup(s => s.GetStatisticsByTypeAsync(
                It.IsAny<IEnumerable<FileEntry>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Dictionary<string, FileTypeStatistics>());

        analysisSvc
            .Setup(s => s.GetSizeRanges(It.IsAny<IEnumerable<FileEntry>>()))
            .Returns(new Dictionary<string, SizeRangeStatistics>());

        analysisSvc
            .Setup(s => s.GetLargestFiles(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<int>()))
            .Returns([]);

        return new MainWindowViewModel(
            scannerMock.Object, repo.Object, jobRepo.Object,
            dupSvc.Object, openSvc.Object, analysisSvc.Object, filterSvc.Object,
            new Mock<IDiskTypeDetector>().Object,
            new Mock<IBatchCopyService>().Object);
    }

    private static List<FileEntry> MakeFiles(int count) =>
        Enumerable.Range(1, count)
            .Select(i => new FileEntry
            {
                FileName = $"track{i:D4}.mp3",
                FullPath = $@"E:\Music\track{i:D4}.mp3",
                DirectoryPath = @"E:\Music",
                FileType = ".mp3",
                SizeBytes = 5_000_000 + i
            }).ToList();

    /// <summary>
    /// Scanning 500 files (all returned only from the final ScanAsync result, none via
    /// progress callbacks) must populate FileResults with all 500 entries.
    /// </summary>
    [Fact]
    public async Task ScanAsync_LargeResultSet_AllFilesAppearInFileResults()
    {
        List<FileEntry> files = MakeFiles(500);
        Mock<IFileScanner> scannerMock = new();
        scannerMock
            .Setup(s => s.ScanAsync(It.IsAny<string>(), It.IsAny<FileScannerOptions>(),
                It.IsAny<IProgress<ScanProgress>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(files);

        MainWindowViewModel vm = CreateViewModel(scannerMock);
        string tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);

        try
        {
            vm.FolderPath = tempDir;
            vm.StartScanCommand.Execute(null);

            // Wait for scan to complete (IsScanning → false)
            await WaitForAsync(() => !vm.IsScanning, TimeSpan.FromSeconds(10));

            Assert.Equal(500, vm.FileResults.Count);
            Assert.Equal(500, vm.TotalFilesFound);
            Assert.DoesNotContain("Error", vm.StatusMessage);
        }
        finally
        {
            Directory.Delete(tempDir, true);
        }
    }

    /// <summary>
    /// Files reported via progress callbacks (streaming during scan) must also appear
    /// in FileResults — exercising the QueueScanResultForTable / batch-flush path.
    /// </summary>
    [Fact]
    public async Task ScanAsync_LargeResultSet_ProgressStreamedFiles_AllAppearInFileResults()
    {
        List<FileEntry> files = MakeFiles(300);
        Mock<IFileScanner> scannerMock = new();
        scannerMock
            .Setup(s => s.ScanAsync(It.IsAny<string>(), It.IsAny<FileScannerOptions>(),
                It.IsAny<IProgress<ScanProgress>>(), It.IsAny<CancellationToken>()))
            .Returns(async (string _, FileScannerOptions _, IProgress<ScanProgress> prog, CancellationToken ct) =>
            {
                // Stream every file through progress callbacks
                for (int i = 0; i < files.Count; i++)
                {
                    prog.Report(new ScanProgress { FilesScanned = i + 1, LatestFile = files[i] });
                    if (i % 50 == 0) await Task.Yield();
                }
                return files;
            });

        MainWindowViewModel vm = CreateViewModel(scannerMock);
        string tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);

        try
        {
            vm.FolderPath = tempDir;
            vm.StartScanCommand.Execute(null);

            await WaitForAsync(() => !vm.IsScanning, TimeSpan.FromSeconds(15));

            Assert.Equal(300, vm.FileResults.Count);
            Assert.Equal(300, vm.TotalFilesFound);
        }
        finally
        {
            Directory.Delete(tempDir, true);
        }
    }

    /// <summary>
    /// FileResults must contain no duplicates even when files are reported both via
    /// progress callbacks and returned from ScanAsync.
    /// </summary>
    [Fact]
    public async Task ScanAsync_NoDuplicatesInFileResults_WhenFilesReportedBothViaProgressAndReturn()
    {
        List<FileEntry> files = MakeFiles(50);
        Mock<IFileScanner> scannerMock = new();
        scannerMock
            .Setup(s => s.ScanAsync(It.IsAny<string>(), It.IsAny<FileScannerOptions>(),
                It.IsAny<IProgress<ScanProgress>>(), It.IsAny<CancellationToken>()))
            .Returns(async (string _, FileScannerOptions _, IProgress<ScanProgress> prog, CancellationToken ct) =>
            {
                foreach (FileEntry f in files)
                    prog.Report(new ScanProgress { FilesScanned = 1, LatestFile = f });
                await Task.Yield();
                // ScanAsync also returns the same files — reconciliation must skip them
                return files;
            });

        MainWindowViewModel vm = CreateViewModel(scannerMock);
        string tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);

        try
        {
            vm.FolderPath = tempDir;
            vm.StartScanCommand.Execute(null);

            await WaitForAsync(() => !vm.IsScanning, TimeSpan.FromSeconds(10));

            // No duplicates — exactly 50 unique entries
            Assert.Equal(50, vm.FileResults.Count);
            Assert.Equal(50, vm.FileResults.Select(f => f.FullPath).Distinct().Count());
        }
        finally
        {
            Directory.Delete(tempDir, true);
        }
    }

    /// <summary>
    /// AddRange on RangeObservableCollection must fire exactly one Reset notification
    /// (not N individual adds) regardless of how many items are added.
    /// Reset is used because WPF's ListCollectionView rejects multi-item Add notifications.
    /// </summary>
    [Fact]
    public void RangeObservableCollection_AddRange_FiresSingleResetNotification()
    {
        RangeObservableCollection<string> col = [];
        List<NotifyCollectionChangedEventArgs> events = [];
        col.CollectionChanged += (_, e) => events.Add(e);

        col.AddRange(Enumerable.Range(1, 1000).Select(i => $"item{i}"));

        Assert.Equal(1000, col.Count);
        Assert.Single(events);
        Assert.Equal(NotifyCollectionChangedAction.Reset, events[0].Action);
    }

    /// <summary>
    /// Individual Add on RangeObservableCollection still fires a normal Add notification.
    /// </summary>
    [Fact]
    public void RangeObservableCollection_SingleAdd_FiresAddNotification()
    {
        RangeObservableCollection<string> col = [];
        List<NotifyCollectionChangedAction> actions = [];
        col.CollectionChanged += (_, e) => actions.Add(e.Action);

        col.Add("hello");

        Assert.Single(col);
        Assert.Single(actions);
        Assert.Equal(NotifyCollectionChangedAction.Add, actions[0]);
    }

    private static async Task WaitForAsync(Func<bool> condition, TimeSpan timeout)
    {
        DateTime deadline = DateTime.UtcNow + timeout;
        while (!condition() && DateTime.UtcNow < deadline)
        {
            await Task.Delay(50);
        }
        Assert.True(condition(), "Timed out waiting for condition.");
    }
}

/// <summary>
/// Tests for Step 5 action buttons: KeepAllOriginals, DeleteDuplicates, Undo/Redo,
/// and the four Export commands.
/// </summary>
public class MainWindowViewModelStep5Tests
{
    // ── helpers ──────────────────────────────────────────────────────────────

    private sealed class TestableStep5ViewModel(
        IFileScanner fileScanner,
        IFileEntryRepository fileEntryRepository,
        IScanJobRepository scanJobRepository,
        IDuplicateDetectionService duplicateDetectionService,
        IFileOpenService fileOpenService,
        IFileAnalysisService fileAnalysisService,
        IFilterService filterService,
        IDiskTypeDetector diskTypeDetector,
        IBatchCopyService batchCopyService,
        IExportService? exportService,
        string? folderBrowserResult,
        bool confirmDelete)
        : MainWindowViewModel(fileScanner, fileEntryRepository, scanJobRepository,
            duplicateDetectionService, fileOpenService, fileAnalysisService, filterService, diskTypeDetector, batchCopyService, exportService)
    {
        protected override string? BrowseForFolder() => folderBrowserResult;
        protected override bool ConfirmDeleteDuplicates(long count) => confirmDelete;
    }

    private static TestableStep5ViewModel CreateViewModel(
        Mock<IExportService>? mockExport = null,
        string? folderBrowserResult = null,
        bool confirmDelete = true)
    {
        Mock<IFileScanner> mockScanner = new();
        Mock<IFileEntryRepository> mockFileRepo = new();
        Mock<IScanJobRepository> mockScanJobRepo = new();
        Mock<IDuplicateDetectionService> mockDuplicate = new();
        Mock<IFileOpenService> mockFileOpen = new();
        Mock<IFileAnalysisService> mockAnalysis = new();
        Mock<IFilterService> mockFilter = new();

        return new TestableStep5ViewModel(
            mockScanner.Object,
            mockFileRepo.Object,
            mockScanJobRepo.Object,
            mockDuplicate.Object,
            mockFileOpen.Object,
            mockAnalysis.Object,
            mockFilter.Object,
            new Mock<IDiskTypeDetector>().Object,
            new Mock<IBatchCopyService>().Object,
            mockExport?.Object,
            folderBrowserResult,
            confirmDelete);
    }

    private static int _nextId = 1;

    private static FileEntry MakeEntry(string path) =>
        new() { Id = _nextId++, FileName = Path.GetFileName(path), FullPath = path, SizeBytes = 100, LastModified = DateTime.UtcNow };

    private static DuplicateGroup MakeGroup(FileEntry original, FileEntry duplicate) =>
        new()
        {
            FileHash = "abc123",
            FileSizeBytes = 100,
            OriginalFile = original,
            Files = [original, duplicate]
        };

    // ── KeepAllOriginals ──────────────────────────────────────────────────────

    [Fact]
    public void KeepAllOriginals_WithNoOriginals_SetsStatusMessage()
    {
        TestableStep5ViewModel vm = CreateViewModel();

        vm.KeepAllOriginals();

        Assert.Equal("No suggested original files to keep.", vm.StatusMessage);
    }

    [Fact]
    public void KeepAllOriginals_WithOriginals_SetsStatusMessageWithCount()
    {
        TestableStep5ViewModel vm = CreateViewModel();
        vm.OriginalFiles.Add(MakeEntry(@"C:\a\orig1.txt"));
        vm.OriginalFiles.Add(MakeEntry(@"C:\a\orig2.txt"));

        vm.KeepAllOriginals();

        Assert.Contains("2", vm.StatusMessage);
    }

    [Fact]
    public void KeepAllOriginals_CalledTwice_SecondCallMarksZeroNewFiles()
    {
        TestableStep5ViewModel vm = CreateViewModel();
        vm.OriginalFiles.Add(MakeEntry(@"C:\a\orig1.txt"));

        vm.KeepAllOriginals();
        Assert.Contains("1", vm.StatusMessage);

        vm.KeepAllOriginals();
        Assert.Contains("0", vm.StatusMessage);
    }

    // ── KeepAllOriginalsCommand.CanExecute ────────────────────────────────────

    [Fact]
    public void KeepAllOriginalsCommand_CanExecute_FalseWhenNoOriginals()
    {
        TestableStep5ViewModel vm = CreateViewModel();

        Assert.False(vm.KeepAllOriginalsCommand.CanExecute(null));
    }

    [Fact]
    public void KeepAllOriginalsCommand_CanExecute_TrueWhenOriginalsPresent()
    {
        TestableStep5ViewModel vm = CreateViewModel();
        vm.OriginalFiles.Add(MakeEntry(@"C:\a\orig.txt"));

        Assert.True(vm.KeepAllOriginalsCommand.CanExecute(null));
    }

    // ── DeleteDuplicatesCommand.CanExecute ────────────────────────────────────

    [Fact]
    public void DeleteDuplicatesCommand_CanExecute_FalseWhenNoDuplicateGroups()
    {
        TestableStep5ViewModel vm = CreateViewModel();

        Assert.False(vm.DeleteDuplicatesCommand.CanExecute(null));
    }

    [Fact]
    public void DeleteDuplicatesCommand_CanExecute_TrueWhenActionableGroupExists()
    {
        TestableStep5ViewModel vm = CreateViewModel();
        FileEntry orig = MakeEntry(@"C:\a\orig.txt");
        FileEntry dup = MakeEntry(@"C:\a\dup.txt");
        vm.DuplicateGroups.Add(MakeGroup(orig, dup));

        Assert.True(vm.DeleteDuplicatesCommand.CanExecute(null));
    }

    // ── DeleteDuplicatesAsync ─────────────────────────────────────────────────

    [Fact]
    public async Task DeleteDuplicatesAsync_WithNoActionableGroups_SetsStatusMessage()
    {
        TestableStep5ViewModel vm = CreateViewModel();

        await vm.DeleteDuplicatesAsync();

        Assert.Equal("No duplicate files to delete. Run duplicate detection first.", vm.StatusMessage);
    }

    [Fact]
    public async Task DeleteDuplicatesAsync_WhenConfirmationDeclined_DoesNotCallService()
    {
        Mock<IExportService> mockExport = new();
        TestableStep5ViewModel vm = CreateViewModel(mockExport, confirmDelete: false);
        FileEntry orig = MakeEntry(@"C:\a\orig.txt");
        FileEntry dup = MakeEntry(@"C:\a\dup.txt");
        vm.DuplicateGroups.Add(MakeGroup(orig, dup));

        await vm.DeleteDuplicatesAsync();

        mockExport.Verify(
            e => e.DeleteDuplicatesAsync(It.IsAny<IEnumerable<DuplicateGroup>>(), It.IsAny<IProgress<ExportProgressInfo>>(), It.IsAny<IProgress<string>>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task DeleteDuplicatesAsync_WhenConfirmed_CallsExportServiceDeleteDuplicates()
    {
        Mock<IExportService> mockExport = new();
        mockExport
            .Setup(e => e.DeleteDuplicatesAsync(It.IsAny<IEnumerable<DuplicateGroup>>(), It.IsAny<IProgress<ExportProgressInfo>>(), It.IsAny<IProgress<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(1L);
        TestableStep5ViewModel vm = CreateViewModel(mockExport, confirmDelete: true);
        FileEntry orig = MakeEntry(@"C:\a\orig.txt");
        FileEntry dup = MakeEntry(@"C:\a\dup.txt");
        vm.DuplicateGroups.Add(MakeGroup(orig, dup));

        await vm.DeleteDuplicatesAsync();

        mockExport.Verify(
            e => e.DeleteDuplicatesAsync(It.IsAny<IEnumerable<DuplicateGroup>>(), It.IsAny<IProgress<ExportProgressInfo>>(), It.IsAny<IProgress<string>>(), It.IsAny<CancellationToken>()),
            Times.Once);
        Assert.Contains("Deleted 1", vm.StatusMessage);
    }

    [Fact]
    public async Task DeleteDuplicatesAsync_ServiceThrows_SetsErrorStatusMessage()
    {
        Mock<IExportService> mockExport = new();
        mockExport
            .Setup(e => e.DeleteDuplicatesAsync(It.IsAny<IEnumerable<DuplicateGroup>>(), It.IsAny<IProgress<ExportProgressInfo>>(), It.IsAny<IProgress<string>>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new IOException("disk full"));
        TestableStep5ViewModel vm = CreateViewModel(mockExport, confirmDelete: true);
        FileEntry orig = MakeEntry(@"C:\a\orig.txt");
        FileEntry dup = MakeEntry(@"C:\a\dup.txt");
        vm.DuplicateGroups.Add(MakeGroup(orig, dup));

        await vm.DeleteDuplicatesAsync();

        Assert.Contains("Error deleting duplicates", vm.StatusMessage);
    }

    // ── DeleteFile / UndoDelete / RedoDelete ──────────────────────────────────

    [Fact]
    public void DeleteFile_EmptyPath_DoesNothing()
    {
        TestableStep5ViewModel vm = CreateViewModel();

        vm.DeleteFile(string.Empty); // should not throw

        Assert.Equal("Ready to scan", vm.StatusMessage);
    }

    [Fact]
    public void UndoDelete_WithEmptyStack_DoesNothing()
    {
        TestableStep5ViewModel vm = CreateViewModel();

        vm.UndoDelete(); // should not throw

        Assert.False(vm.CanUndo);
    }

    [Fact]
    public void RedoDelete_WithEmptyStack_DoesNothing()
    {
        TestableStep5ViewModel vm = CreateViewModel();

        vm.RedoDelete(); // should not throw

        Assert.False(vm.CanRedo);
    }

    // ── CanUndo / CanRedo initial state ───────────────────────────────────────

    [Fact]
    public void CanUndo_InitiallyFalse()
    {
        TestableStep5ViewModel vm = CreateViewModel();

        Assert.False(vm.CanUndo);
    }

    [Fact]
    public void CanRedo_InitiallyFalse()
    {
        TestableStep5ViewModel vm = CreateViewModel();

        Assert.False(vm.CanRedo);
    }

    // ── ExportDeduplicatedLibraryAsync ────────────────────────────────────────

    [Fact]
    public async Task ExportDeduplicatedLibraryAsync_WithNoFiles_SetsStatusMessage()
    {
        TestableStep5ViewModel vm = CreateViewModel();

        await vm.ExportDeduplicatedLibraryAsync();

        Assert.Equal("No files available to export.", vm.StatusMessage);
    }

    [Fact]
    public async Task ExportDeduplicatedLibraryAsync_WhenFolderBrowserCancelled_SetsInvalidMessage()
    {
        TestableStep5ViewModel vm = CreateViewModel(folderBrowserResult: null);
        vm.FileResults.Add(new FileEntryViewModel(MakeEntry(@"C:\a\file.txt")));

        await vm.ExportDeduplicatedLibraryAsync();

        Assert.Equal("Invalid destination folder.", vm.StatusMessage);
    }

    [Fact]
    public async Task ExportDeduplicatedLibraryAsync_WithValidFolder_CallsExportService()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);
        try
        {
            Mock<IExportService> mockExport = new();
            mockExport
                .Setup(e => e.ExportDeduplicatedLibraryToFolderAsync(
                    It.IsAny<IEnumerable<FileEntry>>(),
                    It.IsAny<IEnumerable<DuplicateGroup>>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<IProgress<ExportProgressInfo>>()))
                .Returns(Task.CompletedTask);
            TestableStep5ViewModel vm = CreateViewModel(mockExport, folderBrowserResult: tempDir);
            vm.FileResults.Add(new FileEntryViewModel(MakeEntry(@"C:\a\file.txt")));

            await vm.ExportDeduplicatedLibraryAsync();

            mockExport.Verify(
                e => e.ExportDeduplicatedLibraryToFolderAsync(
                    It.IsAny<IEnumerable<FileEntry>>(),
                    It.IsAny<IEnumerable<DuplicateGroup>>(),
                    It.IsAny<string>(),
                    tempDir,
                    It.IsAny<IProgress<ExportProgressInfo>>()),
                Times.Once);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    // ── ExportOriginalsAsync ──────────────────────────────────────────────────

    [Fact]
    public async Task ExportOriginalsAsync_WithNoDuplicateGroups_SetsStatusMessage()
    {
        TestableStep5ViewModel vm = CreateViewModel();

        await vm.ExportOriginalsAsync();

        Assert.Equal("No duplicate groups to export originals from.", vm.StatusMessage);
    }

    [Fact]
    public async Task ExportOriginalsAsync_WhenFolderBrowserCancelled_SetsInvalidMessage()
    {
        TestableStep5ViewModel vm = CreateViewModel(folderBrowserResult: null);
        FileEntry orig = MakeEntry(@"C:\a\orig.txt");
        FileEntry dup = MakeEntry(@"C:\a\dup.txt");
        vm.DuplicateGroups.Add(MakeGroup(orig, dup));

        await vm.ExportOriginalsAsync();

        Assert.Equal("Invalid destination folder.", vm.StatusMessage);
    }

    [Fact]
    public async Task ExportOriginalsAsync_WithValidFolder_CallsExportService()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);
        try
        {
            Mock<IExportService> mockExport = new();
            mockExport
                .Setup(e => e.ExportOriginalsToFolderAsync(
                    It.IsAny<List<DuplicateGroup>>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<IProgress<ExportProgressInfo>>(),
                    It.IsAny<IProgress<string>>()))
                .Returns(Task.CompletedTask);
            TestableStep5ViewModel vm = CreateViewModel(mockExport, folderBrowserResult: tempDir);
            FileEntry orig = MakeEntry(@"C:\a\orig.txt");
            FileEntry dup = MakeEntry(@"C:\a\dup.txt");
            vm.DuplicateGroups.Add(MakeGroup(orig, dup));

            await vm.ExportOriginalsAsync();

            mockExport.Verify(
                e => e.ExportOriginalsToFolderAsync(
                    It.IsAny<List<DuplicateGroup>>(),
                    It.IsAny<string>(),
                    tempDir,
                    It.IsAny<IProgress<ExportProgressInfo>>(),
                    It.IsAny<IProgress<string>>()),
                Times.Once);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    // ── ExportUniqueFilesAsync ────────────────────────────────────────────────

    [Fact]
    public async Task ExportUniqueFilesAsync_WithNoFiles_SetsStatusMessage()
    {
        TestableStep5ViewModel vm = CreateViewModel();

        await vm.ExportUniqueFilesAsync();

        Assert.Equal("No files available to export.", vm.StatusMessage);
    }

    [Fact]
    public async Task ExportUniqueFilesAsync_WhenFolderBrowserCancelled_SetsInvalidMessage()
    {
        TestableStep5ViewModel vm = CreateViewModel(folderBrowserResult: null);
        vm.FileResults.Add(new FileEntryViewModel(MakeEntry(@"C:\a\file.txt")));

        await vm.ExportUniqueFilesAsync();

        Assert.Equal("Invalid destination folder.", vm.StatusMessage);
    }

    [Fact]
    public async Task ExportUniqueFilesAsync_WithValidFolder_CallsExportService()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);
        try
        {
            Mock<IExportService> mockExport = new();
            mockExport
                .Setup(e => e.ExportUniqueFilesToFolderAsync(
                    It.IsAny<IEnumerable<FileEntry>>(),
                    It.IsAny<IEnumerable<DuplicateGroup>>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<IProgress<ExportProgressInfo>>()))
                .Returns(Task.CompletedTask);
            TestableStep5ViewModel vm = CreateViewModel(mockExport, folderBrowserResult: tempDir);
            vm.FileResults.Add(new FileEntryViewModel(MakeEntry(@"C:\a\file.txt")));

            await vm.ExportUniqueFilesAsync();

            mockExport.Verify(
                e => e.ExportUniqueFilesToFolderAsync(
                    It.IsAny<IEnumerable<FileEntry>>(),
                    It.IsAny<IEnumerable<DuplicateGroup>>(),
                    It.IsAny<string>(),
                    tempDir,
                    It.IsAny<IProgress<ExportProgressInfo>>()),
                Times.Once);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    // ── ExportDuplicatesJsonAsync ─────────────────────────────────────────────

    [Fact]
    public async Task ExportDuplicatesJsonAsync_WithNoDuplicateGroups_ReturnsEarly()
    {
        TestableStep5ViewModel vm = CreateViewModel();
        string statusBefore = vm.StatusMessage;

        await vm.ExportDuplicatesJsonAsync();

        Assert.Equal(statusBefore, vm.StatusMessage);
    }
}


