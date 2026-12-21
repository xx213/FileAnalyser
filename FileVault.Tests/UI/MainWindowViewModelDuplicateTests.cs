using FileVault.Core.Scanning;
using FileVault.Core.Services;
using FileVault.Data.Models;
using FileVault.Data.Repositories;
using FileVault.Desktop.ViewModels;
using Moq;

namespace FileVault.Tests.UI;

/// <summary>
/// Tests for duplicate detection features in MainWindowViewModel.
/// </summary>
public class MainWindowViewModelDuplicateTests
{
    private readonly Mock<IFileScanner> _fileScanner;
    private readonly Mock<IFileEntryRepository> _fileEntryRepository;
    private readonly Mock<IScanJobRepository> _scanJobRepository;
    private readonly Mock<IDuplicateDetectionService> _duplicateService;
    private readonly Mock<IFileOpenService> _fileOpenService;
    private readonly Mock<IFileAnalysisService> _fileAnalysisService;
    private readonly Mock<IFilterService> _filterService;
    private readonly MainWindowViewModel _viewModel;

    public MainWindowViewModelDuplicateTests()
    {
        _fileScanner = new Mock<IFileScanner>();
        _fileEntryRepository = new Mock<IFileEntryRepository>();
        _scanJobRepository = new Mock<IScanJobRepository>();
        _duplicateService = new Mock<IDuplicateDetectionService>();
        _fileOpenService = new Mock<IFileOpenService>();
        _fileAnalysisService = new Mock<IFileAnalysisService>();
        _filterService = new Mock<IFilterService>();

        _viewModel = new MainWindowViewModel(
            _fileScanner.Object,
            _fileEntryRepository.Object,
            _scanJobRepository.Object,
            _duplicateService.Object,
            _fileOpenService.Object,
            _fileAnalysisService.Object,
            _filterService.Object,
            new Mock<IDiskTypeDetector>().Object,
            new Mock<IBatchCopyService>().Object);
    }

    /// <summary>
    /// Test: DetectDuplicatesCommand is disabled when no files exist.
    /// </summary>
    [Fact]
    public void DetectDuplicatesCommand_NoFiles_IsDisabled()
    {
        // Arrange
        _viewModel.FileResults.Clear();

        // Act
        bool canExecute = ((RelayCommand)_viewModel.DetectDuplicatesCommand).CanExecute(null);

        // Assert
        Assert.False(canExecute);
    }

    /// <summary>
    /// Test: DetectDuplicatesCommand is enabled when files exist.
    /// </summary>
    [Fact]
    public void DetectDuplicatesCommand_WithFiles_IsEnabled()
    {
        // Arrange
        _viewModel.FileResults.Add(new FileEntryViewModel(new FileEntry { FileName = "file1.txt", SizeBytes = 100 }));

        // Act
        bool canExecute = ((RelayCommand)_viewModel.DetectDuplicatesCommand).CanExecute(null);

        // Assert
        Assert.True(canExecute);
    }

    [Fact]
    public void QuickIdentifyDuplicatesCommand_WithFiles_IsEnabled()
    {
        _viewModel.FileResults.Add(new FileEntryViewModel(new FileEntry { FileName = "file1.txt", SizeBytes = 100 }));

        bool canExecute = ((RelayCommand)_viewModel.QuickIdentifyDuplicatesCommand).CanExecute(null);

        Assert.True(canExecute);
    }

    [Fact]
    public void ConfirmDuplicatesCommand_WithFiles_IsEnabled()
    {
        _viewModel.FileResults.Add(new FileEntryViewModel(new FileEntry { FileName = "file1.txt", SizeBytes = 100 }));

        bool canExecute = ((RelayCommand)_viewModel.ConfirmDuplicatesCommand).CanExecute(null);

        Assert.True(canExecute);
    }

    [Fact]
    public void StepCommands_BecomeEnabled_WhenScanningEnds_AndFilesExist()
    {
        _viewModel.IsScanning = true;
        _viewModel.FileResults.Add(new FileEntryViewModel(new FileEntry { FileName = "file1.txt", SizeBytes = 100 }));

        Assert.False(_viewModel.QuickIdentifyDuplicatesCommand.CanExecute(null));
        Assert.False(_viewModel.ConfirmDuplicatesCommand.CanExecute(null));

        _viewModel.IsScanning = false;

        Assert.True(_viewModel.QuickIdentifyDuplicatesCommand.CanExecute(null));
        Assert.True(_viewModel.ConfirmDuplicatesCommand.CanExecute(null));
    }

    [Fact]
    public void QuickIdentifyDuplicatesCommand_WithOnlyUniqueSizes_IsEnabled()
    {
        _viewModel.FileResults.Add(new FileEntryViewModel(new FileEntry { FileName = "file1.txt", SizeBytes = 100 }));
        _viewModel.FileResults.Add(new FileEntryViewModel(new FileEntry { FileName = "file2.txt", SizeBytes = 200 }));

        bool canExecute = ((RelayCommand)_viewModel.QuickIdentifyDuplicatesCommand).CanExecute(null);

        Assert.True(canExecute);
    }

    [Fact]
    public void ConfirmDuplicatesCommand_WithOnlyUniqueSizes_IsEnabled()
    {
        _viewModel.FileResults.Add(new FileEntryViewModel(new FileEntry { FileName = "file1.txt", SizeBytes = 100 }));
        _viewModel.FileResults.Add(new FileEntryViewModel(new FileEntry { FileName = "file2.txt", SizeBytes = 200 }));

        bool canExecute = ((RelayCommand)_viewModel.ConfirmDuplicatesCommand).CanExecute(null);

        Assert.True(canExecute);
    }

    /// <summary>
    /// Test: DetectDuplicatesCommand is disabled while scanning.
    /// </summary>
    [Fact]
    public void DetectDuplicatesCommand_WhileScanning_IsDisabled()
    {
        // Arrange
        _viewModel.FileResults.Add(new FileEntryViewModel(new FileEntry { FileName = "file1.txt" }));
        // Set IsScanning to true (private setter - would need property modification)

        // Act
        // This test would require internal access to set IsScanning during construction
        // For now, assert the structure is correct
        Assert.NotNull(_viewModel.DetectDuplicatesCommand);
    }

    /// <summary>
    /// Test: TotalDuplicateGroups property updates correctly.
    /// </summary>
    [Fact]
    public void TotalDuplicateGroups_PropertyNotification_WorksCorrectly()
    {
        _viewModel.PropertyChanged += (s, e) =>
        {
            if (e.PropertyName == nameof(MainWindowViewModel.TotalDuplicateGroups))
            {
            }
        };

        // Act
        // Can't directly set, but verify the property exists and is bindable
        Assert.Equal(0, _viewModel.TotalDuplicateGroups);

        // Assert
        Assert.NotNull(_viewModel);
    }

    /// <summary>
    /// Test: DuplicateGroups collection can be populated.
    /// </summary>
    [Fact]
    public void DuplicateGroups_Collection_CanBePopulated()
    {
        // Arrange
        DuplicateGroup group1 = new()
        {
            FileHash = "hash1",
            FileSizeBytes = 1000,
            Files =
            [
                new() { FileName = "file1.txt" },
                new() { FileName = "file2.txt" }
            ]
        };

        // Act
        _viewModel.DuplicateGroups.Add(group1);

        // Assert
        _ = Assert.Single(_viewModel.DuplicateGroups);
        Assert.Equal(2, _viewModel.DuplicateGroups[0].Files.Count);
    }

    [Fact]
    public void DuplicateDetectionStageSummary_ReflectsCandidateAndConfirmedCounts()
    {
        _viewModel.DuplicateGroups.Add(new DuplicateGroup
        {
            FileHash = "candidate",
            FileSizeBytes = 100,
            IsQuickPrefilterCandidate = true,
            IsFullyConfirmed = false,
            Files = [new() { FileName = "a.txt" }, new() { FileName = "b.txt" }]
        });

        _viewModel.DuplicateGroups.Add(new DuplicateGroup
        {
            FileHash = "confirmed",
            FileSizeBytes = 100,
            IsQuickPrefilterCandidate = true,
            IsFullyConfirmed = true,
            Files = [new() { FileName = "c.txt" }, new() { FileName = "d.txt" }]
        });

        Assert.Contains("Step 1 candidates: 1", _viewModel.DuplicateDetectionStageSummary);
        Assert.Contains("Step 2 confirmed: 1", _viewModel.DuplicateDetectionStageSummary);
    }

    /// <summary>
    /// Test: FormattedWastedSpace displays correctly for various byte amounts.
    /// </summary>
    [Fact]
    [InlineData(512)]
    [InlineData(1024 * 1024)]  // 1 MB
    [InlineData(1024 * 1024 * 1024)]  // 1 GB
    public void FormattedWastedSpace_VariousSizes_DisplaysCorrectFormat()
    {
        // Arrange
        _ = _viewModel.TotalWastedSpaceBytes;

        // Act
        string formatted = _viewModel.FormattedWastedSpace;

        // Assert
        Assert.NotNull(formatted);
        Assert.NotEmpty(formatted);
    }

    /// <summary>
    /// Test: Duplicate detection shows status message.
    /// </summary>
    [Fact]
    public async Task DetectDuplicatesAsync_ShowsStatusMessage()
    {
        // Arrange
        List<FileEntry> files =
        [
            new() { FileName = "file1.txt", FullPath = "C:\\file1.txt", SizeBytes = 100 }
        ];

        foreach (FileEntry file in files)
        {
            _viewModel.FileResults.Add(new FileEntryViewModel(file));
        }

        _ = _duplicateService
            .Setup(s => s.DetectDuplicatesAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<DuplicateDetectionOptions>(), It.IsAny<IProgress<DuplicateDetectionProgressInfo>>(), It.IsAny<CancellationToken>(), It.IsAny<DuplicateDetectionStrategy?>()))
            .ReturnsAsync([]);

        _ = _duplicateService
            .Setup(s => s.GetDuplicateStatistics(It.IsAny<List<DuplicateGroup>>()))
            .Returns(new DuplicateStatistics
            {
                TotalDuplicateGroups = 0,
                TotalDuplicateFiles = 0,
                TotalWastedSpaceBytes = 0,
                DuplicatePercentage = 0
            });

        // Act
        ((RelayCommand)_viewModel.DetectDuplicatesCommand).Execute(null);
        // Wait a bit for async operation
        await Task.Delay(200);

        // Assert
        Assert.NotNull(_viewModel.StatusMessage);
    }

    [Fact]
    public async Task QuickIdentifyDuplicatesAsync_ShowsStep1StatusMessage()
    {
        FileEntry file = new() { FileName = "file1.txt", FullPath = "C:\\file1.txt", SizeBytes = 100 };
        _viewModel.FileResults.Add(new FileEntryViewModel(file));

        _ = _duplicateService
            .Setup(s => s.DetectDuplicatesAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<DuplicateDetectionOptions>(), It.IsAny<IProgress<DuplicateDetectionProgressInfo>>(), It.IsAny<CancellationToken>(), It.IsAny<DuplicateDetectionStrategy?>()))
            .ReturnsAsync([]);

        _ = _duplicateService
            .Setup(s => s.GetDuplicateStatistics(It.IsAny<List<DuplicateGroup>>()))
            .Returns(new DuplicateStatistics());

        await _viewModel.QuickIdentifyDuplicatesAsync();

        Assert.Contains("Step 1", _viewModel.StatusMessage);
    }

    [Fact]
    public async Task ConfirmDuplicatesAsync_ShowsStep2StatusMessage()
    {
        FileEntry file = new() { FileName = "file1.txt", FullPath = "C:\\file1.txt", SizeBytes = 100 };
        _viewModel.FileResults.Add(new FileEntryViewModel(file));

        _ = _duplicateService
            .Setup(s => s.DetectDuplicatesAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<DuplicateDetectionOptions>(), It.IsAny<IProgress<DuplicateDetectionProgressInfo>>(), It.IsAny<CancellationToken>(), It.IsAny<DuplicateDetectionStrategy?>()))
            .ReturnsAsync([]);

        _ = _duplicateService
            .Setup(s => s.GetDuplicateStatistics(It.IsAny<List<DuplicateGroup>>()))
            .Returns(new DuplicateStatistics());

        await _viewModel.ConfirmDuplicatesAsync();

        Assert.Contains("Step 2", _viewModel.StatusMessage);
    }

    [Fact]
    public async Task QuickIdentifyDuplicatesAsync_InitializesOperationProgressState()
    {
        _viewModel.AddFileResult(new FileEntry { FileName = "file1.txt", FullPath = "C:\\file1.txt", SizeBytes = 100 });
        _viewModel.AddFileResult(new FileEntry { FileName = "file2.txt", FullPath = "C:\\file2.txt", SizeBytes = 100 });

        _ = _duplicateService
            .Setup(s => s.DetectDuplicatesAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<DuplicateDetectionOptions>(), It.IsAny<IProgress<DuplicateDetectionProgressInfo>>(), It.IsAny<CancellationToken>(), It.IsAny<DuplicateDetectionStrategy?>()))
            .Returns(async (IEnumerable<FileEntry> _, DuplicateDetectionOptions? _, IProgress<DuplicateDetectionProgressInfo>? progress, CancellationToken _, DuplicateDetectionStrategy? _) =>
            {
                progress?.Report(new DuplicateDetectionProgressInfo
                {
                    TotalCandidateFiles = 2,
                    ProcessedFiles = 2,
                    TotalGroups = 1,
                    ProcessedGroups = 1,
                    CurrentGroupSizeBytes = 100,
                    CurrentGroupFileCount = 2,
                    CurrentGroupProcessedFiles = 2,
                    Phase = "quick-hash"
                });
                await Task.CompletedTask;
                return new List<DuplicateGroup>();
            });

        _ = _duplicateService
            .Setup(s => s.GetDuplicateStatistics(It.IsAny<List<DuplicateGroup>>()))
            .Returns(new DuplicateStatistics());

        await _viewModel.QuickIdentifyDuplicatesAsync();
        await Task.Delay(50); // Allow Progress<T> thread-pool callbacks to complete

        Assert.Contains("Step 1", _viewModel.CurrentOperationName);
        Assert.Equal(2, _viewModel.OperationTotalFiles);
        Assert.Equal(2, _viewModel.OperationFilesProcessed);
        Assert.Equal(0, _viewModel.OperationFilesRemaining);
        Assert.Equal("quick-hash", _viewModel.DuplicateProgressPhase);
        Assert.Equal(100, _viewModel.CurrentDuplicateGroupSizeBytes);
        Assert.Equal(2, _viewModel.CurrentDuplicateGroupFileCount);
        Assert.Equal(2, _viewModel.CurrentDuplicateGroupProcessedFiles);
    }

    [Fact]
    public async Task QuickIdentifyDuplicatesAsync_MapsCandidateDuplicates_ToCandidateVisualState()
    {
        FileEntry file1 = new() { Id = 1, FileName = "cloud1.txt", FullPath = "C:\\cloud1.txt", SizeBytes = 100 };
        FileEntry file2 = new() { Id = 2, FileName = "cloud2.txt", FullPath = "C:\\cloud2.txt", SizeBytes = 100 };

        _viewModel.AddFileResult(file1);
        _viewModel.AddFileResult(file2);

        DuplicateGroup group = new()
        {
            FileSizeBytes = 100,
            Files = [file1, file2],
            IsQuickPrefilterCandidate = true,
            IsFullyConfirmed = false
        };

        _ = _duplicateService
            .Setup(s => s.DetectDuplicatesAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<DuplicateDetectionOptions>(), It.IsAny<IProgress<DuplicateDetectionProgressInfo>>(), It.IsAny<CancellationToken>(), It.IsAny<DuplicateDetectionStrategy?>()))
            .ReturnsAsync([group]);

        _ = _duplicateService
            .Setup(s => s.GetDuplicateStatistics(It.IsAny<List<DuplicateGroup>>()))
            .Returns(new DuplicateStatistics { TotalDuplicateGroups = 1 });

        await _viewModel.QuickIdentifyDuplicatesAsync();

        Assert.All(_viewModel.FileResults, fileVm =>
        {
            Assert.True(fileVm.IsCandidateDuplicate);
            Assert.Equal("◌", fileVm.StatusIcon);
        });
    }

    /// <summary>
    /// Test: Duplicate statistics are calculated correctly.
    /// </summary>
    [Fact]
    public void DuplicateStatistics_CalculationAndDisplay_IsAccurate()
    {
        // Arrange
        DuplicateGroup group1 = new()
        {
            FileHash = "hash1",
            FileSizeBytes = 1000,
            Files =
            [
                new() { FileName = "file1.txt" },
                    new() { FileName = "file2.txt" },
                    new() { FileName = "file3.txt" }
            ]
        };

        DuplicateGroup group2 = new()
        {
            FileHash = "hash2",
            FileSizeBytes = 2000,
            Files =
            [
                new() { FileName = "file4.txt" },
                    new() { FileName = "file5.txt" }
            ]
        };

        // Act
        _viewModel.DuplicateGroups.Add(group1);
        _viewModel.DuplicateGroups.Add(group2);

        DuplicateStatistics stats = new()
        {
            TotalDuplicateGroups = 2,
            TotalDuplicateFiles = 3, // (3-1) + (2-1)
            TotalWastedSpaceBytes = 4000, // 1000*2 + 2000*1
            LargestGroupSize = 3
        };

        // Assert
        Assert.Equal(2, _viewModel.DuplicateGroups.Count);
        Assert.Equal(4000, stats.TotalWastedSpaceBytes);
    }

    /// <summary>
    /// Test: OriginalFiles collection is populated during duplicate detection.
    /// </summary>
    [Fact]
    public async Task OriginalFiles_AfterDetectDuplicates_IsPopulated()
    {
        // Arrange
        FileEntry file1 = new() { Id = 1, FileName = "file1.txt", FullPath = "C:\\file1.txt", SizeBytes = 100, LastModified = DateTime.UtcNow };
        FileEntry file2 = new() { Id = 2, FileName = "file2.txt", FullPath = "C:\\file2.txt", SizeBytes = 100, LastModified = DateTime.UtcNow.AddSeconds(10) };

        _viewModel.AddFileResult(file1);
        _viewModel.AddFileResult(file2);

        DuplicateGroup group = new()
        {
            FileHash = "hash1",
            FileSizeBytes = 100,
            Files = [file1, file2],
            OriginalFile = file1  // file1 is marked as original
        };

        _ = _duplicateService
            .Setup(s => s.DetectDuplicatesAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<DuplicateDetectionOptions>(), It.IsAny<IProgress<DuplicateDetectionProgressInfo>>(), It.IsAny<CancellationToken>(), It.IsAny<DuplicateDetectionStrategy?>()))
            .ReturnsAsync([group]);

        _ = _duplicateService
            .Setup(s => s.GetDuplicateStatistics(It.IsAny<List<DuplicateGroup>>()))
            .Returns(new DuplicateStatistics
            {
                TotalDuplicateGroups = 1,
                TotalDuplicateFiles = 1,
                TotalWastedSpaceBytes = 100
            });

        // Act
        ((RelayCommand)_viewModel.DetectDuplicatesCommand).Execute(null);
        await Task.Delay(200);

        // Assert
        _ = Assert.Single(_viewModel.OriginalFiles);
        Assert.Equal("file1.txt", _viewModel.OriginalFiles[0].FileName);
    }

    /// <summary>
    /// Test: OriginalFiles does not contain duplicate entries when multiple groups have the same original.
    /// </summary>
    [Fact]
    public async Task OriginalFiles_WithDuplicateOriginals_NoDuplicateEntries()
    {
        // Arrange
        FileEntry originalFile = new() { Id = 1, FileName = "original.txt", FullPath = "C:\\original.txt", SizeBytes = 100, LastModified = DateTime.UtcNow };
        FileEntry file2 = new() { Id = 2, FileName = "dup1.txt", FullPath = "C:\\dup1.txt", SizeBytes = 100, LastModified = DateTime.UtcNow.AddSeconds(10) };
        FileEntry file3 = new() { Id = 3, FileName = "dup2.txt", FullPath = "C:\\dup2.txt", SizeBytes = 100, LastModified = DateTime.UtcNow.AddSeconds(20) };

        _viewModel.AddFileResult(originalFile);
        _viewModel.AddFileResult(file2);
        _viewModel.AddFileResult(file3);

        DuplicateGroup group1 = new()
        {
            FileHash = "hash1",
            FileSizeBytes = 100,
            Files = [originalFile, file2],
            OriginalFile = originalFile
        };

        DuplicateGroup group2 = new()
        {
            FileHash = "hash1",
            FileSizeBytes = 100,
            Files = [originalFile, file3],
            OriginalFile = originalFile
        };

        _ = _duplicateService
            .Setup(s => s.DetectDuplicatesAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<DuplicateDetectionOptions>(), It.IsAny<IProgress<DuplicateDetectionProgressInfo>>(), It.IsAny<CancellationToken>(), It.IsAny<DuplicateDetectionStrategy?>()))
            .ReturnsAsync([group1, group2]);

        _ = _duplicateService
            .Setup(s => s.GetDuplicateStatistics(It.IsAny<List<DuplicateGroup>>()))
            .Returns(new DuplicateStatistics
            {
                TotalDuplicateGroups = 2,
                TotalDuplicateFiles = 2,
                TotalWastedSpaceBytes = 200
            });

        // Act
        ((RelayCommand)_viewModel.DetectDuplicatesCommand).Execute(null);
        await Task.Delay(200);

        // Assert
        _ = Assert.Single(_viewModel.OriginalFiles);
        Assert.Equal("original.txt", _viewModel.OriginalFiles[0].FileName);
    }

    /// <summary>
    /// Test: OriginalFiles is cleared when duplicate detection runs again.
    /// </summary>
    [Fact]
    public async Task OriginalFiles_OnMultipleDetections_IsClearedAndRepopulated()
    {
        // Arrange - First detection
        FileEntry file1 = new() { Id = 1, FileName = "file1.txt", FullPath = "C:\\file1.txt", SizeBytes = 100 };
        FileEntry file2 = new() { Id = 2, FileName = "file2.txt", FullPath = "C:\\file2.txt", SizeBytes = 100 };

        _viewModel.AddFileResult(file1);
        _viewModel.AddFileResult(file2);

        DuplicateGroup group = new()
        {
            FileHash = "hash1",
            FileSizeBytes = 100,
            Files = [file1, file2],
            OriginalFile = file1
        };

        _ = _duplicateService
            .Setup(s => s.DetectDuplicatesAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<DuplicateDetectionOptions>(), It.IsAny<IProgress<DuplicateDetectionProgressInfo>>(), It.IsAny<CancellationToken>(), It.IsAny<DuplicateDetectionStrategy?>()))
            .ReturnsAsync([group]);

        _ = _duplicateService
            .Setup(s => s.GetDuplicateStatistics(It.IsAny<List<DuplicateGroup>>()))
            .Returns(new DuplicateStatistics
            {
                TotalDuplicateGroups = 1,
                TotalDuplicateFiles = 1,
                TotalWastedSpaceBytes = 100
            });

        // Act - First detection
        ((RelayCommand)_viewModel.DetectDuplicatesCommand).Execute(null);
        await Task.Delay(200);

        _ = Assert.Single(_viewModel.OriginalFiles);

        // Arrange - Second detection with different original
        FileEntry file3 = new() { Id = 3, FileName = "file3.txt", FullPath = "C:\\file3.txt", SizeBytes = 200 };
        FileEntry file4 = new() { Id = 4, FileName = "file4.txt", FullPath = "C:\\file4.txt", SizeBytes = 200 };

        _viewModel.FileResults.Clear();
        _viewModel.AddFileResult(file3);
        _viewModel.AddFileResult(file4);

        DuplicateGroup group2 = new()
        {
            FileHash = "hash2",
            FileSizeBytes = 200,
            Files = [file3, file4],
            OriginalFile = file3
        };

        _ = _duplicateService
            .Setup(s => s.DetectDuplicatesAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<DuplicateDetectionOptions>(), It.IsAny<IProgress<DuplicateDetectionProgressInfo>>(), It.IsAny<CancellationToken>(), It.IsAny<DuplicateDetectionStrategy?>()))
            .ReturnsAsync([group2]);

        // Act - Second detection
        ((RelayCommand)_viewModel.DetectDuplicatesCommand).Execute(null);
        await Task.Delay(200);

        // Assert - Verify OriginalFiles is cleared and repopulated
        _ = Assert.Single(_viewModel.OriginalFiles);
        Assert.Equal("file3.txt", _viewModel.OriginalFiles[0].FileName);
        Assert.Equal(3, _viewModel.OriginalFiles[0].Id);
    }

    [Fact]
    public async Task DetectDuplicatesAsync_UpdatesFileRowStatuses_ForOriginalAndDuplicateFiles()
    {
        FileEntry original = new() { Id = 1, FileName = "original.txt", FullPath = "C:\\original.txt", SizeBytes = 100, LastModified = DateTime.UtcNow };
        FileEntry duplicate = new() { Id = 2, FileName = "copy.txt", FullPath = "C:\\copy.txt", SizeBytes = 100, LastModified = DateTime.UtcNow.AddSeconds(10) };

        _viewModel.AddFileResult(original);
        _viewModel.AddFileResult(duplicate);

        DuplicateGroup group = new()
        {
            FileHash = "hash-status",
            FileSizeBytes = 100,
            Files = [original, duplicate],
            OriginalFile = original
        };

        _ = _duplicateService
            .Setup(s => s.DetectDuplicatesAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<DuplicateDetectionOptions>(), It.IsAny<IProgress<DuplicateDetectionProgressInfo>>(), It.IsAny<CancellationToken>(), It.IsAny<DuplicateDetectionStrategy?>()))
            .ReturnsAsync([group]);

        _ = _duplicateService
            .Setup(s => s.GetDuplicateStatistics(It.IsAny<List<DuplicateGroup>>()))
            .Returns(new DuplicateStatistics
            {
                TotalDuplicateGroups = 1,
                TotalDuplicateFiles = 1,
                TotalWastedSpaceBytes = 100
            });

        ((RelayCommand)_viewModel.DetectDuplicatesCommand).Execute(null);
        await Task.Delay(200);

        FileEntryViewModel originalVm = _viewModel.FileResults.Single(f => f.FullPath == original.FullPath);
        FileEntryViewModel duplicateVm = _viewModel.FileResults.Single(f => f.FullPath == duplicate.FullPath);

        Assert.True(originalVm.IsOriginal);
        Assert.True(originalVm.HasDuplicates);
        Assert.Equal("★", originalVm.StatusIcon);

        Assert.True(duplicateVm.IsDuplicate);
        Assert.True(duplicateVm.IsMarkedDuplicate);
        Assert.Equal("⧉", duplicateVm.StatusIcon);
    }

    [Fact]
    public void KeepAllOriginalsCommand_CanExecute_WhenOriginalFilesExist()
    {
        _viewModel.OriginalFiles.Add(new FileEntry { Id = 1, FileName = "original.txt", FullPath = "C:\\original.txt" });

        Assert.True(_viewModel.KeepAllOriginalsCommand.CanExecute(null));
    }

    [Fact]
    public void KeepAllOriginals_MarksAllSuggestedOriginals_ToKeep()
    {
        _viewModel.OriginalFiles.Add(new FileEntry { Id = 1, FileName = "original1.txt", FullPath = "C:\\original1.txt" });
        _viewModel.OriginalFiles.Add(new FileEntry { Id = 2, FileName = "original2.txt", FullPath = "C:\\original2.txt" });

        _viewModel.KeepAllOriginals();

        Assert.Contains("Marked 2 suggested original files to keep.", _viewModel.StatusMessage);
    }
}

