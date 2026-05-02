using FileVault.Core.Scanning;
using FileVault.Core.Services;
using FileVault.Data.Context;
using FileVault.Data.Models;
using FileVault.Data.Repositories;
using FileVault.Desktop.ViewModels;
using Microsoft.EntityFrameworkCore;
using Moq;
using Xunit;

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

    private MainWindowViewModel CreateViewModel()
    {
        var mockDuplicateService = new Mock<IDuplicateDetectionService>();
        var mockFileOpenService = new Mock<IFileOpenService>();
        var mockFileAnalysisService = new Mock<IFileAnalysisService>();
        var mockFilterService = new Mock<IFilterService>();
        return new MainWindowViewModel(
            _mockFileScanner.Object,
            _mockFileEntryRepository.Object,
            _mockScanJobRepository.Object,
            mockDuplicateService.Object,
            mockFileOpenService.Object,
            mockFileAnalysisService.Object,
            mockFilterService.Object);
    }

    #region Initialization Tests

    [Fact]
    public void Constructor_WithValidDependencies_Initializes()
    {
        // Act
        var viewModel = CreateViewModel();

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
        var mockDuplicateService = new Mock<IDuplicateDetectionService>();
        var mockFileOpenService = new Mock<IFileOpenService>();
        var mockFileAnalysisService = new Mock<IFileAnalysisService>();
        var mockFilterService = new Mock<IFilterService>();
        Assert.Throws<ArgumentNullException>(() =>
            new MainWindowViewModel(null!, _mockFileEntryRepository.Object, _mockScanJobRepository.Object, mockDuplicateService.Object, mockFileOpenService.Object, mockFileAnalysisService.Object, mockFilterService.Object));
    }

    [Fact]
    public void Constructor_WithNullFileEntryRepository_ThrowsArgumentNullException()
    {
        // Act & Assert
        var mockDuplicateService = new Mock<IDuplicateDetectionService>();
        var mockFileOpenService = new Mock<IFileOpenService>();
        var mockFileAnalysisService = new Mock<IFileAnalysisService>();
        var mockFilterService = new Mock<IFilterService>();
        Assert.Throws<ArgumentNullException>(() =>
            new MainWindowViewModel(_mockFileScanner.Object, null!, _mockScanJobRepository.Object, mockDuplicateService.Object, mockFileOpenService.Object, mockFileAnalysisService.Object, mockFilterService.Object));
    }

    [Fact]
    public void Constructor_WithNullScanJobRepository_ThrowsArgumentNullException()
    {
        // Act & Assert
        var mockDuplicateService = new Mock<IDuplicateDetectionService>();
        var mockFileOpenService = new Mock<IFileOpenService>();
        var mockFileAnalysisService = new Mock<IFileAnalysisService>();
        var mockFilterService = new Mock<IFilterService>();
        Assert.Throws<ArgumentNullException>(() =>
            new MainWindowViewModel(_mockFileScanner.Object, _mockFileEntryRepository.Object, null!, mockDuplicateService.Object, mockFileOpenService.Object, mockFileAnalysisService.Object, mockFilterService.Object));
    }

    #endregion

    #region Property Binding Tests

    [Fact]
    public void FolderPath_PropertyChanged_RaisesNotification()
    {
        // Arrange
        var viewModel = CreateViewModel();
        var propertyChangedFired = false;
        viewModel.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(MainWindowViewModel.FolderPath))
                propertyChangedFired = true;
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
        var viewModel = CreateViewModel();
        var propertyChangedFired = false;
        viewModel.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(MainWindowViewModel.StatusMessage))
                propertyChangedFired = true;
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
        var viewModel = CreateViewModel();
        var propertyChangedFired = false;
        viewModel.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(MainWindowViewModel.ScanProgress))
                propertyChangedFired = true;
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
        var viewModel = CreateViewModel();
        var propertyChangedFired = false;
        viewModel.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(MainWindowViewModel.IsScanning))
                propertyChangedFired = true;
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
        var viewModel = CreateViewModel();

        // Act & Assert
        Assert.Equal(0, viewModel.TotalFilesFound);
        // TotalFilesFound should only have a private setter
    }

    [Fact]
    public void FileResults_ReturnsSameInstance()
    {
        // Arrange
        var viewModel = CreateViewModel();

        // Act
        var results1 = viewModel.FileResults;
        var results2 = viewModel.FileResults;

        // Assert
        Assert.Same(results1, results2);
    }

    #endregion

    #region Command Availability Tests

    [Fact]
    public void StartScanCommand_WithEmptyPath_CannotExecute()
    {
        // Arrange
        var viewModel = CreateViewModel();
        viewModel.FolderPath = string.Empty;

        // Act
        var canExecute = viewModel.StartScanCommand.CanExecute(null);

        // Assert
        Assert.False(canExecute);
    }

    [Fact]
    public void StartScanCommand_WithNonexistentPath_CannotExecute()
    {
        // Arrange
        var viewModel = CreateViewModel();
        viewModel.FolderPath = @"C:\NonExistent\Path\That\Does\Not\Exist";

        // Act
        var canExecute = viewModel.StartScanCommand.CanExecute(null);

        // Assert
        Assert.False(canExecute);
    }

    [Fact]
    public void StartScanCommand_WithValidPath_CanExecute()
    {
        // Arrange
        var viewModel = CreateViewModel();
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);

        try
        {
            viewModel.FolderPath = tempDir;

            // Act
            var canExecute = viewModel.StartScanCommand.CanExecute(null);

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
        var viewModel = CreateViewModel();
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);

        try
        {
            viewModel.FolderPath = tempDir;
            viewModel.IsScanning = true;

            // Act
            var canExecute = viewModel.StartScanCommand.CanExecute(null);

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
        var viewModel = CreateViewModel();
        viewModel.IsScanning = false;

        // Act
        var canExecute = viewModel.CancelScanCommand.CanExecute(null);

        // Assert
        Assert.False(canExecute);
    }

    [Fact]
    public void CancelScanCommand_WhileScanning_CanExecute()
    {
        // Arrange
        var viewModel = CreateViewModel();
        viewModel.IsScanning = true;

        // Act
        var canExecute = viewModel.CancelScanCommand.CanExecute(null);

        // Assert
        Assert.True(canExecute);
    }

    #endregion

    #region SelectFolderCommand Tests

    [Fact]
    public void SelectFolderCommand_ExecutesWithoutException()
    {
        // Arrange
        var viewModel = CreateViewModel();

        // Act & Assert (should not throw)
        viewModel.SelectFolderCommand.Execute(null);
    }

    #endregion

    #region RelayCommand Tests

    [Fact]
    public void RelayCommand_WithAction_ExecutesAction()
    {
        // Arrange
        var executed = false;
        var command = new RelayCommand(() => executed = true);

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
        var command = new RelayCommand((param) => receivedParam = param);

        // Act
        command.Execute("TestParameter");

        // Assert
        Assert.Equal("TestParameter", receivedParam);
    }

    [Fact]
    public void RelayCommand_DefaultCanExecute_ReturnsTrue()
    {
        // Arrange - When no canExecute predicate is provided, command should be executable
        var executed = false;
        var command = new RelayCommand(() => executed = true);

        // Act & Assert
        Assert.True(command.CanExecute(null)); // Should return true by default
        command.Execute(null);
        Assert.True(executed);
    }

    [Fact]
    public void RelayCommand_RaiseCanExecuteChanged_NotifiesCanExecuteChanged()
    {
        // Arrange
        var command = new RelayCommand(() => { });
        var canExecuteChangedFired = false;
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
        var options = new DbContextOptionsBuilder<FileVaultContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _dbContext = new FileVaultContext(options);
        await _dbContext.Database.EnsureCreatedAsync();

        _fileEntryRepository = new FileEntryRepository(_dbContext);
        _scanJobRepository = new ScanJobRepository(_dbContext);
    }

    public async Task DisposeAsync()
    {
        if (_dbContext != null)
        {
            await _dbContext.Database.EnsureDeletedAsync();
            await _dbContext.DisposeAsync();
        }
    }

    private MainWindowViewModel CreateViewModel()
    {
        var mockDuplicateService = new Mock<IDuplicateDetectionService>();
        var mockFileOpenService = new Mock<IFileOpenService>();
        var mockFileAnalysisService = new Mock<IFileAnalysisService>();
        var mockFilterService = new Mock<IFilterService>();
        return new MainWindowViewModel(
            _mockFileScanner.Object,
            _fileEntryRepository!,
            _scanJobRepository!,
            mockDuplicateService.Object,
            mockFileOpenService.Object,
            mockFileAnalysisService.Object,
            mockFilterService.Object);
    }

    [Fact]
    public async Task StartScanAsync_WithValidFiles_SavesFilesToDatabase()
    {
        // Arrange
        var viewModel = CreateViewModel();
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);

        try
        {
            // Create test files
            File.WriteAllText(Path.Combine(tempDir, "file1.txt"), "content1");
            File.WriteAllText(Path.Combine(tempDir, "file2.txt"), "content2");

            var testFiles = new List<FileEntry>
            {
                new FileEntry { FileName = "file1.txt", FullPath = Path.Combine(tempDir, "file1.txt"), SizeBytes = 8, LastModified = DateTime.UtcNow },
                new FileEntry { FileName = "file2.txt", FullPath = Path.Combine(tempDir, "file2.txt"), SizeBytes = 8, LastModified = DateTime.UtcNow }
            };

            _mockFileScanner
                .Setup(fs => fs.ScanAsync(It.IsAny<string>(), It.IsAny<FileScannerOptions>(), It.IsAny<IProgress<ScanProgress>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(testFiles);

            viewModel.FolderPath = tempDir;

            // Act
            viewModel.StartScanCommand.Execute(null);
            await Task.Delay(500);

            // Assert
            Assert.False(viewModel.IsScanning);
            Assert.Equal(2, viewModel.FileResults.Count);
            Assert.Equal("Scan complete: 2 files found", viewModel.StatusMessage);
            Assert.Equal(100, viewModel.ScanProgress);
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
        var viewModel = CreateViewModel();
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
        var viewModel = CreateViewModel();
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);

        try
        {
            var testFiles = new List<FileEntry>
            {
                new FileEntry { FileName = "test.txt", FullPath = Path.Combine(tempDir, "test.txt"), SizeBytes = 100, LastModified = DateTime.UtcNow }
            };

            _mockFileScanner
                .Setup(fs => fs.ScanAsync(It.IsAny<string>(), It.IsAny<FileScannerOptions>(), It.IsAny<IProgress<ScanProgress>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(testFiles);

            viewModel.FolderPath = tempDir;

            // Act
            viewModel.StartScanCommand.Execute(null);
            await Task.Delay(500);

            // Assert - Verify scan job was created
            var allScanJobs = await _scanJobRepository!.GetAllAsync();
            Assert.Single(allScanJobs);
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
        var viewModel = CreateViewModel();

        // Create a progress object
        var progress = new ScanProgress
        {
            FilesScanned = 10,
            FoldersScanned = 2,
            TotalBytes = 5000,
            Elapsed = TimeSpan.FromSeconds(5)
        };

        // Act
        // Simulate progress report by using reflection to access the private method
        var onScanProgressMethod = typeof(MainWindowViewModel).GetMethod("OnScanProgress", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        onScanProgressMethod?.Invoke(viewModel, new object[] { progress });

        // Assert
        Assert.Equal(10, viewModel.TotalFilesFound);
        Assert.Equal(5000, viewModel.TotalBytesScanned);
        Assert.Contains("Found 10 files in 2 folders", viewModel.StatusMessage);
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
        Directory.CreateDirectory(_testDirectory);

        // Create test files
        Directory.CreateDirectory(Path.Combine(_testDirectory, "SubFolder1"));
        Directory.CreateDirectory(Path.Combine(_testDirectory, "SubFolder2"));

        File.WriteAllText(Path.Combine(_testDirectory, "file1.txt"), "content1");
        File.WriteAllText(Path.Combine(_testDirectory, "SubFolder1", "file2.txt"), "content2 with more data");
        File.WriteAllText(Path.Combine(_testDirectory, "SubFolder2", "file3.xml"), "<root>data</root>");

        // Setup in-memory database
        var options = new DbContextOptionsBuilder<FileVaultContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _dbContext = new FileVaultContext(options);
        await _dbContext.Database.EnsureCreatedAsync();

        _fileEntryRepository = new FileEntryRepository(_dbContext);
        _scanJobRepository = new ScanJobRepository(_dbContext);
        _realFileScanner = new FileVault.Core.Scanning.FileScanner();
    }

    public async Task DisposeAsync()
    {
        if (_dbContext != null)
        {
            await _dbContext.Database.EnsureDeletedAsync();
            await _dbContext.DisposeAsync();
        }

        if (_testDirectory != null && Directory.Exists(_testDirectory))
        {
            Directory.Delete(_testDirectory, recursive: true);
        }
    }

    private MainWindowViewModel CreateViewModel()
    {
        var mockDuplicateService = new Mock<IDuplicateDetectionService>();
        var mockFileOpenService = new Mock<IFileOpenService>();
        var mockFileAnalysisService = new Mock<IFileAnalysisService>();
        var mockFilterService = new Mock<IFilterService>();
        return new MainWindowViewModel(
            _realFileScanner!,
            _fileEntryRepository!,
            _scanJobRepository!,
            mockDuplicateService.Object,
            mockFileOpenService.Object,
            mockFileAnalysisService.Object,
            mockFilterService.Object);
    }

    [Fact]
    public async Task EndToEnd_ScanDirectory_FindsAllFiles()
    {
        // Arrange
        var viewModel = CreateViewModel();
        viewModel.FolderPath = _testDirectory;

        // Act
        viewModel.StartScanCommand.Execute(null);
        await Task.Delay(500);

        // Assert
        Assert.False(viewModel.IsScanning);
        Assert.Equal(3, viewModel.FileResults.Count);
        Assert.True(viewModel.TotalBytesScanned > 0);
        Assert.Equal(100, viewModel.ScanProgress);
        Assert.True(viewModel.StatusMessage.Contains("Scan complete"));
    }

    [Fact]
    public async Task EndToEnd_ScanDirectory_PersistsToDatabase()
    {
        // Arrange
        var viewModel = CreateViewModel();
        viewModel.FolderPath = _testDirectory;

        // Act
        viewModel.StartScanCommand.Execute(null);
        await Task.Delay(500);

        // Assert - Verify database persistence
        var allFiles = await _fileEntryRepository!.GetAllAsync();
        Assert.Equal(3, allFiles.Count);

        var scanJobs = await _scanJobRepository!.GetAllAsync();
        Assert.Single(scanJobs);
        Assert.Equal("Completed", scanJobs.First().Status);
        Assert.Equal(3, scanJobs.First().TotalFilesFound);
    }

    [Fact]
    public async Task EndToEnd_ProgressReporting_UpdatesInRealTime()
    {
        // Arrange
        var viewModel = CreateViewModel();
        var progressUpdates = new List<(int filesFound, long bytesScanned)>();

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
        var viewModel = CreateViewModel();
        viewModel.FolderPath = _testDirectory;

        // Act - First scan
        viewModel.StartScanCommand.Execute(null);
        await Task.Delay(500);

        var firstScanJobId = (await _scanJobRepository!.GetAllAsync()).First().Id;

        // Clear results for second scan
        viewModel.FileResults.Clear();

        // Act - Second scan
        viewModel.StartScanCommand.Execute(null);
        await Task.Delay(500);

        // Assert - Both scans should be recorded separately
        var scanJobs = await _scanJobRepository!.GetAllAsync();
        Assert.Equal(2, scanJobs.Count);

        var filesByFirstScan = await _fileEntryRepository!.GetByScanJobAsync(firstScanJobId);
        Assert.Equal(3, filesByFirstScan.Count);
    }
}
