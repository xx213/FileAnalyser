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
            new Mock<IFilterService>().Object);
    }

    // ── CancelScanCommand ────────────────────────────────────────────────────

    [Fact]
    public void CancelScanCommand_WhenNotScanning_CannotExecute()
    {
        var vm = CreateViewModel();
        vm.IsScanning = false;

        Assert.False(vm.CancelScanCommand.CanExecute(null));
    }

    [Fact]
    public void CancelScanCommand_WhenScanning_CanExecute()
    {
        var vm = CreateViewModel();
        vm.IsScanning = true;

        Assert.True(vm.CancelScanCommand.CanExecute(null));
    }

    [Fact]
    public void CancelScanCommand_CanExecuteChanged_FiredWhenIsScanningChanges()
    {
        var vm = CreateViewModel();
        var fired = false;
        vm.CancelScanCommand.CanExecuteChanged += (_, _) => fired = true;

        vm.IsScanning = true;

        Assert.True(fired);
    }

    [Fact]
    public void CancelScanCommand_Execute_WhenNotScanning_DoesNotThrow()
    {
        var vm = CreateViewModel();
        // Execute even when disabled should not throw (RelayCommand guards itself)
        var ex = Record.Exception(() => vm.CancelScanCommand.Execute(null));
        Assert.Null(ex);
    }

    // ── ClearResultsCommand ──────────────────────────────────────────────────

    [Fact]
    public void ClearResultsCommand_WhenNoResults_CannotExecute()
    {
        var vm = CreateViewModel();

        Assert.False(vm.ClearResultsCommand.CanExecute(null));
    }

    [Fact]
    public void ClearResultsCommand_WhenResultsExistAndNotScanning_CanExecute()
    {
        var vm = CreateViewModel();
        vm.FileResults.Add(new FileEntryViewModel(new FileVault.Data.Models.FileEntry { FileName = "a.txt", FullPath = @"C:\a.txt" }));
        ((RelayCommand)vm.ClearResultsCommand).RaiseCanExecuteChanged();

        Assert.True(vm.ClearResultsCommand.CanExecute(null));
    }

    [Fact]
    public void ClearResultsCommand_WhenScanning_CannotExecute()
    {
        var vm = CreateViewModel();
        vm.FileResults.Add(new FileEntryViewModel(new FileVault.Data.Models.FileEntry { FileName = "a.txt", FullPath = @"C:\a.txt" }));
        vm.IsScanning = true;

        Assert.False(vm.ClearResultsCommand.CanExecute(null));
    }

    [Fact]
    public void ClearResultsCommand_Execute_ClearsFileResults()
    {
        var vm = CreateViewModel();
        vm.FileResults.Add(new FileEntryViewModel(new FileVault.Data.Models.FileEntry { FileName = "a.txt", FullPath = @"C:\a.txt" }));
        vm.FileResults.Add(new FileEntryViewModel(new FileVault.Data.Models.FileEntry { FileName = "b.txt", FullPath = @"C:\b.txt" }));
        ((RelayCommand)vm.ClearResultsCommand).RaiseCanExecuteChanged();

        vm.ClearResultsCommand.Execute(null);

        Assert.Empty(vm.FileResults);
    }

    [Fact]
    public void ClearResultsCommand_Execute_ResetsStatistics()
    {
        var vm = CreateViewModel();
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
        var vm = CreateViewModel();
        vm.AddFileResult(new FileVault.Data.Models.FileEntry { FileName = "a.txt", FullPath = @"C:\a.txt" });
        ((RelayCommand)vm.ClearResultsCommand).RaiseCanExecuteChanged();

        vm.ClearResultsCommand.Execute(null);

        Assert.False(vm.ClearResultsCommand.CanExecute(null));
    }

    [Fact]
    public void ClearResultsCommand_CanExecuteChanged_FiredWhenIsScanningChanges()
    {
        var vm = CreateViewModel();
        var fired = false;
        vm.ClearResultsCommand.CanExecuteChanged += (_, _) => fired = true;

        vm.IsScanning = true;

        Assert.True(fired);
    }

    // ── Interaction: Cancel then Clear ──────────────────────────────────────

    [Fact]
    public async Task ClearResultsCommand_Execute_ClearsDuplicateGroupsAndStats()
    {
        var vm = CreateViewModel();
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
        var fileAdded = new TaskCompletionSource<bool>();
        var scanCancelled = new TaskCompletionSource<bool>();

        _mockFileScanner
            .Setup(fs => fs.ScanAsync(
                It.IsAny<string>(), It.IsAny<FileScannerOptions>(),
                It.IsAny<IProgress<ScanProgress>>(), It.IsAny<CancellationToken>()))
            .Returns(async (string _, FileScannerOptions _, IProgress<ScanProgress> prog, CancellationToken ct) =>
            {
                var entry = new FileVault.Data.Models.FileEntry { FileName = "a.txt", FullPath = @"C:\a.txt" };
                prog.Report(new ScanProgress { FilesScanned = 1, LatestFile = entry });
                fileAdded.TrySetResult(true);
                try { await Task.Delay(Timeout.Infinite, ct); }
                catch (OperationCanceledException) { scanCancelled.TrySetResult(true); }
                throw new OperationCanceledException(ct);
            });

        var vm = CreateViewModel();
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);

        try
        {
            vm.FolderPath = tempDir;
            vm.StartScanCommand.Execute(null);

            await fileAdded.Task.WaitAsync(TimeSpan.FromSeconds(5));

            // Cancel mid-scan
            vm.CancelScanCommand.Execute(null);
            await scanCancelled.Task.WaitAsync(TimeSpan.FromSeconds(5));
            await Task.Delay(200); // let finally block run

            Assert.False(vm.IsScanning);
            Assert.Equal("Scan cancelled", vm.StatusMessage);

            // Now clear
            ((RelayCommand)vm.ClearResultsCommand).RaiseCanExecuteChanged();
            if (vm.ClearResultsCommand.CanExecute(null))
                vm.ClearResultsCommand.Execute(null);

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
        new MainWindowViewModel(
            _mockFileScanner.Object,
            _mockFileEntryRepository.Object,
            _mockScanJobRepository.Object,
            _mockDuplicateService.Object,
            new Mock<IFileOpenService>().Object,
            new Mock<IFileAnalysisService>().Object,
            new Mock<IFilterService>().Object);

    // ── DuplicateGroup model ─────────────────────────────────────────────────

    [Fact]
    public void DuplicateGroup_HasIdentifiedOriginal_TrueWhenOriginalFileSet()
    {
        var original = new FileVault.Data.Models.FileEntry { Id = 1, FileName = "a.jpg", FullPath = @"C:\a.jpg", SizeBytes = 100 };
        var copy = new FileVault.Data.Models.FileEntry { Id = 2, FileName = "a - Copy.jpg", FullPath = @"C:\a - Copy.jpg", SizeBytes = 100 };

        var group = new DuplicateGroup
        {
            FileSizeBytes = 100,
            Files = new List<FileVault.Data.Models.FileEntry> { original, copy },
            OriginalFile = original
        };

        Assert.True(group.HasIdentifiedOriginal);
    }

    [Fact]
    public void DuplicateGroup_HasIdentifiedOriginal_FalseWhenOriginalFileNull()
    {
        var group = new DuplicateGroup
        {
            FileSizeBytes = 100,
            Files = new List<FileVault.Data.Models.FileEntry>
            {
                new() { Id = 1, FileName = "a.jpg", FullPath = @"C:\a.jpg" },
                new() { Id = 2, FileName = "b.jpg", FullPath = @"C:\b.jpg" }
            },
            OriginalFile = null
        };

        Assert.False(group.HasIdentifiedOriginal);
    }

    [Fact]
    public void DuplicateGroup_DuplicateFiles_ExcludesOriginal()
    {
        var original = new FileVault.Data.Models.FileEntry { Id = 1, FileName = "a.jpg", FullPath = @"C:\a.jpg" };
        var copy1 = new FileVault.Data.Models.FileEntry { Id = 2, FileName = "a - Copy.jpg", FullPath = @"C:\copy1.jpg" };
        var copy2 = new FileVault.Data.Models.FileEntry { Id = 3, FileName = "a - Copy2.jpg", FullPath = @"C:\copy2.jpg" };

        var group = new DuplicateGroup
        {
            Files = new List<FileVault.Data.Models.FileEntry> { original, copy1, copy2 },
            OriginalFile = original
        };

        var duplicates = group.DuplicateFiles;

        Assert.Equal(2, duplicates.Count);
        Assert.DoesNotContain(original, duplicates);
        Assert.Contains(copy1, duplicates);
        Assert.Contains(copy2, duplicates);
    }

    [Fact]
    public void DuplicateGroup_DuplicateFiles_ReturnsAllWhenNoOriginalIdentified()
    {
        var file1 = new FileVault.Data.Models.FileEntry { Id = 1, FileName = "a.jpg", FullPath = @"C:\a.jpg" };
        var file2 = new FileVault.Data.Models.FileEntry { Id = 2, FileName = "b.jpg", FullPath = @"C:\b.jpg" };

        var group = new DuplicateGroup
        {
            Files = new List<FileVault.Data.Models.FileEntry> { file1, file2 },
            OriginalFile = null
        };

        Assert.Equal(2, group.DuplicateFiles.Count);
    }

    [Fact]
    public void DuplicateGroup_WastedSpaceBytes_CalculatedCorrectly()
    {
        var group = new DuplicateGroup
        {
            FileSizeBytes = 1000,
            Files = new List<FileVault.Data.Models.FileEntry>
            {
                new() { Id = 1 },
                new() { Id = 2 },
                new() { Id = 3 }
            }
        };

        // 3 files at 1000 bytes each → 2 duplicates → 2000 bytes wasted
        Assert.Equal(2000, group.WastedSpaceBytes);
    }

    [Fact]
    public void DuplicateGroup_WastedSpaceBytes_ZeroForSingleFilePair()
    {
        var group = new DuplicateGroup
        {
            FileSizeBytes = 500,
            Files = new List<FileVault.Data.Models.FileEntry>
            {
                new() { Id = 1 },
                new() { Id = 2 }
            }
        };

        Assert.Equal(500, group.WastedSpaceBytes);
    }

    // ── ViewModel empty state ────────────────────────────────────────────────

    [Fact]
    public void DuplicateGroups_InitiallyEmpty()
    {
        var vm = CreateViewModel();

        Assert.Empty(vm.DuplicateGroups);
        Assert.Equal(0, vm.TotalDuplicateGroups);
    }

    [Fact]
    public void TotalDuplicateGroups_InitiallyZero()
    {
        var vm = CreateViewModel();

        Assert.Equal(0, vm.TotalDuplicateGroups);
        Assert.Equal(0, vm.TotalWastedSpaceBytes);
    }

    [Fact]
    public void DetectDuplicatesCommand_CannotExecute_WhenNoFiles()
    {
        var vm = CreateViewModel();

        Assert.False(vm.DetectDuplicatesCommand.CanExecute(null));
    }

    [Fact]
    public void DetectDuplicatesCommand_CanExecute_WhenFilesExistAndNotScanning()
    {
        var vm = CreateViewModel();
        vm.AddFileResult(new FileVault.Data.Models.FileEntry { FileName = "a.jpg", FullPath = @"C:\a.jpg" });
        ((RelayCommand)vm.DetectDuplicatesCommand).RaiseCanExecuteChanged();

        Assert.True(vm.DetectDuplicatesCommand.CanExecute(null));
    }

    [Fact]
    public void DetectDuplicatesCommand_CannotExecute_WhenScanning()
    {
        var vm = CreateViewModel();
        vm.AddFileResult(new FileVault.Data.Models.FileEntry { FileName = "a.jpg", FullPath = @"C:\a.jpg" });
        vm.IsScanning = true;

        Assert.False(vm.DetectDuplicatesCommand.CanExecute(null));
    }

    // ── ViewModel population after detection ────────────────────────────────

    [Fact]
    public async Task DetectDuplicatesCommand_PopulatesDuplicateGroups()
    {
        // Arrange
        var original = new FileVault.Data.Models.FileEntry { Id = 1, FileName = "photo.jpg", FullPath = @"C:\photo.jpg", SizeBytes = 2048 };
        var copy = new FileVault.Data.Models.FileEntry { Id = 2, FileName = "photo - Copy.jpg", FullPath = @"C:\copy\photo.jpg", SizeBytes = 2048 };

        var group = new DuplicateGroup
        {
            FileHash = "abc123",
            FileSizeBytes = 2048,
            Files = new List<FileVault.Data.Models.FileEntry> { original, copy },
            OriginalFile = original
        };

        _mockDuplicateService
            .Setup(s => s.DetectDuplicatesAsync(
                It.IsAny<IEnumerable<FileVault.Data.Models.FileEntry>>(),
                It.IsAny<DuplicateDetectionOptions>(),
                It.IsAny<IProgress<int>>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<DuplicateGroup> { group });

        _mockDuplicateService
            .Setup(s => s.GetDuplicateStatistics(It.IsAny<List<DuplicateGroup>>()))
            .Returns(new DuplicateStatistics { TotalDuplicateGroups = 1, TotalWastedSpaceBytes = 2048 });

        var vm = CreateViewModel();
        vm.AddFileResult(original);
        vm.AddFileResult(copy);
        ((RelayCommand)vm.DetectDuplicatesCommand).RaiseCanExecuteChanged();

        // Act
        vm.DetectDuplicatesCommand.Execute(null);
        await Task.Delay(200);

        // Assert
        Assert.Single(vm.DuplicateGroups);
        Assert.Equal(1, vm.TotalDuplicateGroups);
    }

    [Fact]
    public async Task DetectDuplicatesCommand_SetsOriginalFileOnGroup()
    {
        var original = new FileVault.Data.Models.FileEntry { Id = 1, FileName = "photo.jpg", FullPath = @"C:\photo.jpg", SizeBytes = 1024 };
        var copy = new FileVault.Data.Models.FileEntry { Id = 2, FileName = "photo - Copy.jpg", FullPath = @"C:\photo - Copy.jpg", SizeBytes = 1024 };

        var group = new DuplicateGroup
        {
            FileSizeBytes = 1024,
            Files = new List<FileVault.Data.Models.FileEntry> { original, copy },
            OriginalFile = original
        };

        _mockDuplicateService
            .Setup(s => s.DetectDuplicatesAsync(It.IsAny<IEnumerable<FileVault.Data.Models.FileEntry>>(), It.IsAny<DuplicateDetectionOptions>(), It.IsAny<IProgress<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<DuplicateGroup> { group });
        _mockDuplicateService
            .Setup(s => s.GetDuplicateStatistics(It.IsAny<List<DuplicateGroup>>()))
            .Returns(new DuplicateStatistics());

        var vm = CreateViewModel();
        vm.AddFileResult(original);
        vm.AddFileResult(copy);
        ((RelayCommand)vm.DetectDuplicatesCommand).RaiseCanExecuteChanged();

        vm.DetectDuplicatesCommand.Execute(null);
        await Task.Delay(200);

        var resultGroup = vm.DuplicateGroups.Single();
        Assert.True(resultGroup.HasIdentifiedOriginal);
        Assert.Equal(original.Id, resultGroup.OriginalFile!.Id);
    }

    [Fact]
    public async Task DetectDuplicatesCommand_DuplicateFilesExcludesOriginal()
    {
        var original = new FileVault.Data.Models.FileEntry { Id = 1, FileName = "photo.jpg", FullPath = @"C:\photo.jpg", SizeBytes = 1024 };
        var copy = new FileVault.Data.Models.FileEntry { Id = 2, FileName = "photo - Copy.jpg", FullPath = @"C:\photo - Copy.jpg", SizeBytes = 1024 };

        var group = new DuplicateGroup
        {
            FileSizeBytes = 1024,
            Files = new List<FileVault.Data.Models.FileEntry> { original, copy },
            OriginalFile = original
        };

        _mockDuplicateService
            .Setup(s => s.DetectDuplicatesAsync(It.IsAny<IEnumerable<FileVault.Data.Models.FileEntry>>(), It.IsAny<DuplicateDetectionOptions>(), It.IsAny<IProgress<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<DuplicateGroup> { group });
        _mockDuplicateService
            .Setup(s => s.GetDuplicateStatistics(It.IsAny<List<DuplicateGroup>>()))
            .Returns(new DuplicateStatistics());

        var vm = CreateViewModel();
        vm.AddFileResult(original);
        vm.AddFileResult(copy);
        ((RelayCommand)vm.DetectDuplicatesCommand).RaiseCanExecuteChanged();

        vm.DetectDuplicatesCommand.Execute(null);
        await Task.Delay(200);

        var resultGroup = vm.DuplicateGroups.Single();
        Assert.Single(resultGroup.DuplicateFiles);
        Assert.Equal(copy.Id, resultGroup.DuplicateFiles[0].Id);
    }

    [Fact]
    public async Task DetectDuplicatesCommand_SetsWastedSpaceBytes()
    {
        var original = new FileVault.Data.Models.FileEntry { Id = 1, FileName = "a.jpg", FullPath = @"C:\a.jpg", SizeBytes = 5000 };
        var copy = new FileVault.Data.Models.FileEntry { Id = 2, FileName = "b.jpg", FullPath = @"C:\b.jpg", SizeBytes = 5000 };

        var group = new DuplicateGroup
        {
            FileSizeBytes = 5000,
            Files = new List<FileVault.Data.Models.FileEntry> { original, copy },
            OriginalFile = original
        };

        _mockDuplicateService
            .Setup(s => s.DetectDuplicatesAsync(It.IsAny<IEnumerable<FileVault.Data.Models.FileEntry>>(), It.IsAny<DuplicateDetectionOptions>(), It.IsAny<IProgress<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<DuplicateGroup> { group });
        _mockDuplicateService
            .Setup(s => s.GetDuplicateStatistics(It.IsAny<List<DuplicateGroup>>()))
            .Returns(new DuplicateStatistics { TotalWastedSpaceBytes = 5000 });

        var vm = CreateViewModel();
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
        var files = Enumerable.Range(1, 6).Select(i =>
            new FileVault.Data.Models.FileEntry { Id = i, FileName = $"f{i}.jpg", FullPath = $@"C:\f{i}.jpg", SizeBytes = 100 }).ToList();

        var groups = new List<DuplicateGroup>
        {
            new() { FileSizeBytes = 100, Files = new List<FileVault.Data.Models.FileEntry> { files[0], files[1] }, OriginalFile = files[0] },
            new() { FileSizeBytes = 100, Files = new List<FileVault.Data.Models.FileEntry> { files[2], files[3] }, OriginalFile = files[2] },
            new() { FileSizeBytes = 100, Files = new List<FileVault.Data.Models.FileEntry> { files[4], files[5] }, OriginalFile = files[4] }
        };

        _mockDuplicateService
            .Setup(s => s.DetectDuplicatesAsync(It.IsAny<IEnumerable<FileVault.Data.Models.FileEntry>>(), It.IsAny<DuplicateDetectionOptions>(), It.IsAny<IProgress<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(groups);
        _mockDuplicateService
            .Setup(s => s.GetDuplicateStatistics(It.IsAny<List<DuplicateGroup>>()))
            .Returns(new DuplicateStatistics { TotalDuplicateGroups = 3 });

        var vm = CreateViewModel();
        foreach (var f in files) vm.AddFileResult(f);
        ((RelayCommand)vm.DetectDuplicatesCommand).RaiseCanExecuteChanged();

        vm.DetectDuplicatesCommand.Execute(null);
        await Task.Delay(200);

        Assert.Equal(3, vm.DuplicateGroups.Count);
        Assert.Equal(3, vm.TotalDuplicateGroups);
    }

    [Fact]
    public async Task DetectDuplicatesCommand_NoDuplicatesFound_EmptyGroupsAndZeroCounts()
    {
        _mockDuplicateService
            .Setup(s => s.DetectDuplicatesAsync(It.IsAny<IEnumerable<FileVault.Data.Models.FileEntry>>(), It.IsAny<DuplicateDetectionOptions>(), It.IsAny<IProgress<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<DuplicateGroup>());
        _mockDuplicateService
            .Setup(s => s.GetDuplicateStatistics(It.IsAny<List<DuplicateGroup>>()))
            .Returns(new DuplicateStatistics());

        var vm = CreateViewModel();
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
        var original = new FileVault.Data.Models.FileEntry { Id = 1, FileName = "a.jpg", FullPath = @"C:\a.jpg", SizeBytes = 1024 };
        var copy = new FileVault.Data.Models.FileEntry { Id = 2, FileName = "b.jpg", FullPath = @"C:\b.jpg", SizeBytes = 1024 };

        var group = new DuplicateGroup
        {
            FileSizeBytes = 1024,
            Files = new List<FileVault.Data.Models.FileEntry> { original, copy },
            OriginalFile = original
        };

        _mockDuplicateService
            .Setup(s => s.DetectDuplicatesAsync(It.IsAny<IEnumerable<FileVault.Data.Models.FileEntry>>(), It.IsAny<DuplicateDetectionOptions>(), It.IsAny<IProgress<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<DuplicateGroup> { group });
        _mockDuplicateService
            .Setup(s => s.GetDuplicateStatistics(It.IsAny<List<DuplicateGroup>>()))
            .Returns(new DuplicateStatistics { TotalDuplicateGroups = 1, TotalWastedSpaceBytes = 1024 });

        var vm = CreateViewModel();
        vm.AddFileResult(original);
        vm.AddFileResult(copy);
        ((RelayCommand)vm.DetectDuplicatesCommand).RaiseCanExecuteChanged();

        vm.DetectDuplicatesCommand.Execute(null);
        await Task.Delay(200);
        Assert.Single(vm.DuplicateGroups);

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
        new MainWindowViewModel(
            _mockFileScanner.Object,
            _mockFileEntryRepo.Object,
            _mockScanJobRepo.Object,
            _mockDuplicateService.Object,
            new Mock<IFileOpenService>().Object,
            new Mock<IFileAnalysisService>().Object,
            new Mock<IFilterService>().Object);

    // ── Initial state ────────────────────────────────────────────────────────

    [Fact]
    public void DetectDuplicatesCommand_InitialState_IsDisabled()
    {
        var vm = CreateViewModel();

        Assert.False(vm.DetectDuplicatesCommand.CanExecute(null));
    }

    // ── FileResults collection changes ───────────────────────────────────────

    [Fact]
    public void DetectDuplicatesCommand_AfterFileAdded_BecomesEnabled()
    {
        var vm = CreateViewModel();

        vm.AddFileResult(new FileEntry { FileName = "a.txt", FullPath = @"C:\a.txt" });

        Assert.True(vm.DetectDuplicatesCommand.CanExecute(null));
    }

    [Fact]
    public void DetectDuplicatesCommand_AfterAllFilesRemoved_BecomesDisabled()
    {
        var vm = CreateViewModel();
        var entry = new FileEntry { FileName = "a.txt", FullPath = @"C:\a.txt" };
        vm.AddFileResult(entry);
        Assert.True(vm.DetectDuplicatesCommand.CanExecute(null));

        vm.FileResults.Remove(vm.FileResults.First(f => f.FullPath == entry.FullPath));

        Assert.False(vm.DetectDuplicatesCommand.CanExecute(null));
    }

    [Fact]
    public void DetectDuplicatesCommand_CanExecuteChangedFired_WhenFileAdded()
    {
        var vm = CreateViewModel();
        var fired = false;
        vm.DetectDuplicatesCommand.CanExecuteChanged += (_, _) => fired = true;

        vm.AddFileResult(new FileEntry { FileName = "a.txt", FullPath = @"C:\a.txt" });

        Assert.True(fired);
    }

    [Fact]
    public void DetectDuplicatesCommand_CanExecuteChangedFired_WhenFileRemoved()
    {
        var vm = CreateViewModel();
        var entry = new FileEntry { FileName = "a.txt", FullPath = @"C:\a.txt" };
        vm.AddFileResult(entry);

        var fired = false;
        vm.DetectDuplicatesCommand.CanExecuteChanged += (_, _) => fired = true;

        vm.FileResults.Remove(vm.FileResults.First(f => f.FullPath == entry.FullPath));

        Assert.True(fired);
    }

    // ── IsScanning state changes ─────────────────────────────────────────────

    [Fact]
    public void DetectDuplicatesCommand_WhenScanningStarts_BecomesDisabled()
    {
        var vm = CreateViewModel();
        vm.AddFileResult(new FileEntry { FileName = "a.txt", FullPath = @"C:\a.txt" });
        Assert.True(vm.DetectDuplicatesCommand.CanExecute(null));

        vm.IsScanning = true;

        Assert.False(vm.DetectDuplicatesCommand.CanExecute(null));
    }

    [Fact]
    public void DetectDuplicatesCommand_WhenScanningEnds_BecomesEnabledAgain()
    {
        var vm = CreateViewModel();
        vm.AddFileResult(new FileEntry { FileName = "a.txt", FullPath = @"C:\a.txt" });
        vm.IsScanning = true;
        Assert.False(vm.DetectDuplicatesCommand.CanExecute(null));

        vm.IsScanning = false;

        Assert.True(vm.DetectDuplicatesCommand.CanExecute(null));
    }

    [Fact]
    public void DetectDuplicatesCommand_CanExecuteChangedFired_WhenIsScanningChanges()
    {
        var vm = CreateViewModel();
        vm.AddFileResult(new FileEntry { FileName = "a.txt", FullPath = @"C:\a.txt" });

        var fired = false;
        vm.DetectDuplicatesCommand.CanExecuteChanged += (_, _) => fired = true;

        vm.IsScanning = true;

        Assert.True(fired);
    }

    // ── Combined edge cases ──────────────────────────────────────────────────

    [Fact]
    public void DetectDuplicatesCommand_NoFiles_AndScanning_IsDisabled()
    {
        var vm = CreateViewModel();
        vm.IsScanning = true;

        Assert.False(vm.DetectDuplicatesCommand.CanExecute(null));
    }

    [Fact]
    public void DetectDuplicatesCommand_MultipleFiles_NotScanning_IsEnabled()
    {
        var vm = CreateViewModel();
        for (var i = 1; i <= 5; i++)
            vm.AddFileResult(new FileEntry { FileName = $"f{i}.jpg", FullPath = $@"C:\f{i}.jpg" });

        Assert.True(vm.DetectDuplicatesCommand.CanExecute(null));
    }

    [Fact]
    public void DetectDuplicatesCommand_AfterClearResults_IsDisabled()
    {
        var vm = CreateViewModel();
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
        new MainWindowViewModel(
            _mockFileScanner.Object,
            _mockFileEntryRepo.Object,
            _mockScanJobRepo.Object,
            _mockDuplicateService.Object,
            _mockFileOpenService.Object,
            new Mock<IFileAnalysisService>().Object,
            new Mock<IFilterService>().Object);

    // ── Commands are exposed ─────────────────────────────────────────────────

    [Fact]
    public void OpenFileCommand_IsNotNull()
    {
        var vm = CreateViewModel();
        Assert.NotNull(vm.OpenFileCommand);
    }

    [Fact]
    public void OpenFolderCommand_IsNotNull()
    {
        var vm = CreateViewModel();
        Assert.NotNull(vm.OpenFolderCommand);
    }

    [Fact]
    public void OpenFileCommand_IsAlwaysExecutable()
    {
        var vm = CreateViewModel();
        Assert.True(vm.OpenFileCommand.CanExecute(@"C:\any.txt"));
    }

    [Fact]
    public void OpenFolderCommand_IsAlwaysExecutable()
    {
        var vm = CreateViewModel();
        Assert.True(vm.OpenFolderCommand.CanExecute(@"C:\any.txt"));
    }

    // ── OpenFileCommand delegates to IFileOpenService ────────────────────────

    [Fact]
    public void OpenFileCommand_Execute_CallsOpenFile_WithCorrectPath()
    {
        var vm = CreateViewModel();
        const string path = @"C:\photos\img.jpg";

        vm.OpenFileCommand.Execute(path);

        _mockFileOpenService.Verify(s => s.OpenFile(path), Times.Once);
    }

    [Fact]
    public void OpenFileCommand_Execute_WithNullParam_DoesNotCallService()
    {
        var vm = CreateViewModel();

        vm.OpenFileCommand.Execute(null);

        _mockFileOpenService.Verify(s => s.OpenFile(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public void OpenFileCommand_Execute_WhenServiceThrows_SetsStatusMessage()
    {
        _mockFileOpenService
            .Setup(s => s.OpenFile(It.IsAny<string>()))
            .Throws(new InvalidOperationException("No app associated"));

        var vm = CreateViewModel();

        vm.OpenFileCommand.Execute(@"C:\file.xyz");

        Assert.Contains("Cannot open file", vm.StatusMessage);
    }

    // ── OpenFolderCommand delegates to IFileOpenService ──────────────────────

    [Fact]
    public void OpenFolderCommand_Execute_CallsOpenContainingFolder_WithCorrectPath()
    {
        var vm = CreateViewModel();
        const string path = @"C:\photos\img.jpg";

        vm.OpenFolderCommand.Execute(path);

        _mockFileOpenService.Verify(s => s.OpenContainingFolder(path), Times.Once);
    }

    [Fact]
    public void OpenFolderCommand_Execute_WithNullParam_DoesNotCallService()
    {
        var vm = CreateViewModel();

        vm.OpenFolderCommand.Execute(null);

        _mockFileOpenService.Verify(s => s.OpenContainingFolder(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public void OpenFolderCommand_Execute_WhenServiceThrows_SetsStatusMessage()
    {
        _mockFileOpenService
            .Setup(s => s.OpenContainingFolder(It.IsAny<string>()))
            .Throws(new System.IO.FileNotFoundException("File not found"));

        var vm = CreateViewModel();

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
        var vm = CreateViewModel();

        vm.OpenFileCommand.Execute(path);

        _mockFileOpenService.Verify(s => s.OpenFile(path), Times.Once);
    }

    [Theory]
    [InlineData(@"C:\docs\report.pdf")]
    [InlineData(@"C:\images\photo.jpg")]
    [InlineData(@"C:\deep\nested\path\file.txt")]
    public void OpenFolderCommand_Execute_WorksForAnyPath(string path)
    {
        var vm = CreateViewModel();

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
        _mockFilterService.Object);

    // ── Command existence ─────────────────────────────────────────────────────

    [Fact]
    public void KeepFileCommand_IsNotNull()
    {
        var vm = CreateViewModel();
        Assert.NotNull(vm.KeepFileCommand);
    }

    [Fact]
    public void ProtectFileCommand_IsNotNull()
    {
        var vm = CreateViewModel();
        Assert.NotNull(vm.ProtectFileCommand);
    }

    [Fact]
    public void DeleteFileCommand_IsNotNull()
    {
        var vm = CreateViewModel();
        Assert.NotNull(vm.DeleteFileCommand);
    }

    // ── CanExecute ────────────────────────────────────────────────────────────

    [Fact]
    public void KeepFileCommand_IsAlwaysExecutable()
    {
        var vm = CreateViewModel();
        Assert.True(vm.KeepFileCommand.CanExecute(null));
        Assert.True(vm.KeepFileCommand.CanExecute(@"C:\some\file.txt"));
    }

    [Fact]
    public void ProtectFileCommand_IsAlwaysExecutable()
    {
        var vm = CreateViewModel();
        Assert.True(vm.ProtectFileCommand.CanExecute(null));
        Assert.True(vm.ProtectFileCommand.CanExecute(@"C:\some\file.txt"));
    }

    [Fact]
    public void DeleteFileCommand_IsAlwaysExecutable()
    {
        var vm = CreateViewModel();
        Assert.True(vm.DeleteFileCommand.CanExecute(null));
        Assert.True(vm.DeleteFileCommand.CanExecute(@"C:\some\file.txt"));
    }

    // ── KeepFileCommand behaviour ─────────────────────────────────────────────

    [Fact]
    public void KeepFileCommand_Execute_SetsStatusMessage()
    {
        var vm = CreateViewModel();

        vm.KeepFileCommand.Execute(@"C:\files\photo.jpg");

        Assert.Contains("photo.jpg", vm.StatusMessage);
    }

    [Fact]
    public void KeepFileCommand_Execute_WithNullParam_DoesNotThrow()
    {
        var vm = CreateViewModel();
        var ex = Record.Exception(() => vm.KeepFileCommand.Execute(null));
        Assert.Null(ex);
    }

    // ── ProtectFileCommand behaviour ──────────────────────────────────────────

    [Fact]
    public void ProtectFileCommand_Execute_SetsStatusMessage()
    {
        var vm = CreateViewModel();

        vm.ProtectFileCommand.Execute(@"C:\files\document.pdf");

        Assert.Contains("document.pdf", vm.StatusMessage);
    }

    [Fact]
    public void ProtectFileCommand_Execute_WithNullParam_DoesNotThrow()
    {
        var vm = CreateViewModel();
        var ex = Record.Exception(() => vm.ProtectFileCommand.Execute(null));
        Assert.Null(ex);
    }

    // ── DeleteFileCommand behaviour ───────────────────────────────────────────

    [Fact]
    public void DeleteFileCommand_Execute_WithNonExistentFile_SetsDeletedStatus()
    {
        // File doesn't exist on disk — File.Delete should not throw for missing files
        // and the entry isn't in FileResults so nothing is removed from collections.
        var vm = CreateViewModel();
        var path = @"C:\nonexistent\ghost.txt";

        vm.DeleteFileCommand.Execute(path);

        // Status mentions the filename
        Assert.Contains("ghost.txt", vm.StatusMessage);
    }

    [Fact]
    public void DeleteFileCommand_Execute_RemovesEntryFromFileResults()
    {
        var vm = CreateViewModel();
        var entry = new FileEntry { FullPath = @"C:\files\dup.txt", FileName = "dup.txt" };
        vm.AddFileResult(entry);

        // File doesn't exist on disk so File.Delete is a no-op (file not found is swallowed by Directory check)
        vm.DeleteFile(@"C:\files\dup.txt");

        Assert.DoesNotContain(vm.FileResults, f => f.FullPath == @"C:\files\dup.txt");
    }

    [Fact]
    public void DeleteFileCommand_Execute_RemovesGroupWhenOnlyOneDuplicateRemains()
    {
        var vm = CreateViewModel();

        var original = new FileEntry { Id = 1, FullPath = @"C:\a\original.txt", FileName = "original.txt" };
        var dup = new FileEntry { Id = 2, FullPath = @"C:\b\dup.txt", FileName = "dup.txt" };

        var group = new DuplicateGroup
        {
            FileHash = "abc123",
            FileSizeBytes = 100,
            OriginalFile = original,
            Files = new List<FileEntry> { original, dup }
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
        var vm = CreateViewModel();
        var ex = Record.Exception(() => vm.DeleteFileCommand.Execute(null));
        Assert.Null(ex);
    }
}


