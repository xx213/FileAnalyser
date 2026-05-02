using FileVault.Core.Services;
using FileVault.Core.Scanning;
using FileVault.Data.Models;
using FileVault.Data.Repositories;
using FileVault.Desktop.ViewModels;
using Moq;
using Xunit;

namespace FileVault.Tests.UI;

/// <summary>
/// Tests for file analysis integration in MainWindowViewModel.
/// Validates statistics display and analysis updates.
/// </summary>
public class MainWindowViewModelStatisticsTests
{
    private readonly MainWindowViewModel _viewModel;
    private readonly Mock<IFileScanner> _fileScannerMock;
    private readonly Mock<IFileEntryRepository> _fileRepositoryMock;
    private readonly Mock<IScanJobRepository> _scanJobRepositoryMock;
    private readonly Mock<IDuplicateDetectionService> _duplicateServiceMock;
    private readonly Mock<IFileOpenService> _fileOpenServiceMock;
    private readonly Mock<IFileAnalysisService> _analysisServiceMock;
    private readonly Mock<IFilterService> _filterServiceMock;

    public MainWindowViewModelStatisticsTests()
    {
        _fileScannerMock = new Mock<IFileScanner>();
        _fileRepositoryMock = new Mock<IFileEntryRepository>();
        _scanJobRepositoryMock = new Mock<IScanJobRepository>();
        _duplicateServiceMock = new Mock<IDuplicateDetectionService>();
        _fileOpenServiceMock = new Mock<IFileOpenService>();
        _analysisServiceMock = new Mock<IFileAnalysisService>();
        _filterServiceMock = new Mock<IFilterService>();

        _viewModel = new MainWindowViewModel(
            _fileScannerMock.Object,
            _fileRepositoryMock.Object,
            _scanJobRepositoryMock.Object,
            _duplicateServiceMock.Object,
            _fileOpenServiceMock.Object,
            _analysisServiceMock.Object,
            _filterServiceMock.Object
        );
    }

    #region Tier 1: Basic Statistics Properties

    [Fact]
    public void T26_FileStatistics_InitialValues_AreDefault()
    {
        // Act & Assert
        Assert.NotNull(_viewModel.FileStatistics);
        Assert.Equal(0, _viewModel.FileStatistics.TotalFileCount);
        Assert.Equal(0, _viewModel.FileStatistics.TotalBytes);
        Assert.Equal(0, _viewModel.FileStatistics.UniqueFileTypes);
    }

    [Fact]
    public void T27_FileTypeStatistics_InitialState_IsEmpty()
    {
        // Act & Assert
        Assert.NotNull(_viewModel.FileTypeStatistics);
        Assert.Empty(_viewModel.FileTypeStatistics);
    }

    [Fact]
    public void T28_SizeRangeStatistics_InitialState_IsEmpty()
    {
        // Act & Assert
        Assert.NotNull(_viewModel.SizeRangeStatistics);
        Assert.Empty(_viewModel.SizeRangeStatistics);
    }

    [Fact]
    public void T29_LargestFiles_InitialState_IsEmpty()
    {
        // Act & Assert
        Assert.NotNull(_viewModel.LargestFiles);
        Assert.Empty(_viewModel.LargestFiles);
    }

    [Fact]
    public void T30_ShowAdvancedStatistics_ToggleProperty_Works()
    {
        // Arrange
        Assert.False(_viewModel.ShowAdvancedStatistics);

        // Act
        _viewModel.ShowAdvancedStatistics = true;

        // Assert
        Assert.True(_viewModel.ShowAdvancedStatistics);
    }

    [Fact]
    public void T31_PropertyChanged_OnStatisticsUpdate_RaisesEvent()
    {
        // Arrange
        var changedProperties = new List<string>();
        _viewModel.PropertyChanged += (s, e) => changedProperties.Add(e.PropertyName);

        // Act
        _viewModel.ShowAdvancedStatistics = true;

        // Assert
        Assert.Contains(nameof(_viewModel.ShowAdvancedStatistics), changedProperties);
    }

    #endregion

    #region Tier 2: Statistics Analysis Integration

    [Fact]
    public async Task T32_AnalyzeStatisticsAsync_UpdatesFileStatistics()
    {
        // Arrange
        var files = new List<FileEntry>
        {
            new FileEntry { FileName = "file1.txt", SizeBytes = 1024 },
            new FileEntry { FileName = "file2.txt", SizeBytes = 2048 }
        };

        var expectedStats = new FileStatistics
        {
            TotalFileCount = 2,
            TotalBytes = 3072,
            AverageFileSize = 1536,
            UniqueFileTypes = 1,
            FormattedTotalBytes = "3.00 KB"
        };

        _analysisServiceMock
            .Setup(x => x.AnalyzeFilesAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<IProgress<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedStats);

        // Act
        await _viewModel.AnalyzeStatisticsAsync(files);

        // Assert
        Assert.Equal(expectedStats.TotalFileCount, _viewModel.FileStatistics.TotalFileCount);
        Assert.Equal(expectedStats.TotalBytes, _viewModel.FileStatistics.TotalBytes);
        _analysisServiceMock.Verify(
            x => x.AnalyzeFilesAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<IProgress<int>>(), It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Fact]
    public async Task T33_AnalyzeStatisticsAsync_UpdatesFileTypeStatistics()
    {
        // Arrange
        var files = new List<FileEntry>
        {
            new FileEntry { FileName = "file.txt", SizeBytes = 100 }
        };

        var expectedFileStats = new FileStatistics { TotalFileCount = 1, TotalBytes = 100 };
        var expectedTypeStats = new Dictionary<string, FileTypeStatistics>
        {
            { ".txt", new FileTypeStatistics { Extension = ".txt", FileCount = 1, TotalBytes = 100 } }
        };

        _analysisServiceMock
            .Setup(x => x.AnalyzeFilesAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<IProgress<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedFileStats);

        _analysisServiceMock
            .Setup(x => x.GetStatisticsByTypeAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedTypeStats);

        // Act
        await _viewModel.AnalyzeStatisticsAsync(files);

        // Assert
        Assert.NotEmpty(_viewModel.FileTypeStatistics);
        Assert.Contains(".txt", _viewModel.FileTypeStatistics.Keys);
    }

    [Fact]
    public async Task T34_AnalyzeStatisticsAsync_PopulatesLargestFiles()
    {
        // Arrange
        var files = new List<FileEntry>
        {
            new FileEntry { FileName = "large.txt", SizeBytes = 1000 },
            new FileEntry { FileName = "small.txt", SizeBytes = 100 }
        };

        var expectedStats = new FileStatistics { TotalFileCount = 2, TotalBytes = 1100 };
        var largestFiles = new List<FileEntry> { files[0] };

        _analysisServiceMock
            .Setup(x => x.AnalyzeFilesAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<IProgress<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedStats);

        _analysisServiceMock
            .Setup(x => x.GetLargestFiles(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<int>()))
            .Returns(largestFiles);

        // Act
        await _viewModel.AnalyzeStatisticsAsync(files);

        // Assert
        Assert.NotEmpty(_viewModel.LargestFiles);
    }

    [Fact]
    public async Task T35_AnalyzeStatisticsAsync_WithCancellation_Completes()
    {
        // Arrange
        var files = new List<FileEntry> { new FileEntry { FileName = "file.txt", SizeBytes = 100 } };
        var cts = new CancellationTokenSource();

        _analysisServiceMock
            .Setup(x => x.AnalyzeFilesAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<IProgress<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FileStatistics());

        // Act - should not throw
        await _viewModel.AnalyzeStatisticsAsync(files, cts.Token);

        // Assert
        _analysisServiceMock.Verify(
            x => x.AnalyzeFilesAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<IProgress<int>>(), It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Fact]
    public async Task T36_AnalyzeStatisticsAsync_HandlesEmptyFiles()
    {
        // Arrange
        var files = new List<FileEntry>();
        var expectedStats = new FileStatistics { TotalFileCount = 0, TotalBytes = 0 };

        _analysisServiceMock
            .Setup(x => x.AnalyzeFilesAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<IProgress<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedStats);

        // Act
        await _viewModel.AnalyzeStatisticsAsync(files);

        // Assert
        Assert.Equal(0, _viewModel.FileStatistics.TotalFileCount);
    }

    #endregion

    #region Tier 3: Edge Cases & State Management

    [Fact]
    public async Task T37_AnalyzeStatisticsAsync_MultipleCalls_ReplacesPreviousResults()
    {
        // Arrange
        var files1 = new List<FileEntry> { new FileEntry { FileName = "file1.txt", SizeBytes = 100 } };
        var files2 = new List<FileEntry> { new FileEntry { FileName = "file2.txt", SizeBytes = 200 } };

        var stats1 = new FileStatistics { TotalFileCount = 1, TotalBytes = 100 };
        var stats2 = new FileStatistics { TotalFileCount = 1, TotalBytes = 200 };

        _analysisServiceMock
            .SetupSequence(x => x.AnalyzeFilesAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<IProgress<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(stats1)
            .ReturnsAsync(stats2);

        // Act
        await _viewModel.AnalyzeStatisticsAsync(files1);
        var firstTotal = _viewModel.FileStatistics.TotalBytes;

        await _viewModel.AnalyzeStatisticsAsync(files2);
        var secondTotal = _viewModel.FileStatistics.TotalBytes;

        // Assert
        Assert.Equal(100, firstTotal);
        Assert.Equal(200, secondTotal);
    }

    [Fact]
    public async Task T38_AnalyzeStatisticsAsync_SizeRangeStats_ArePopulated()
    {
        // Arrange
        var files = new List<FileEntry> { new FileEntry { FileName = "file.txt", SizeBytes = 1024 * 1024 } };
        var expectedStats = new FileStatistics { TotalFileCount = 1 };
        var sizeRanges = new Dictionary<string, SizeRangeStatistics>
        {
            { "1 MB - 10 MB", new SizeRangeStatistics { RangeLabel = "1 MB - 10 MB", FileCount = 1 } }
        };

        _analysisServiceMock
            .Setup(x => x.AnalyzeFilesAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<IProgress<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(expectedStats);

        _analysisServiceMock
            .Setup(x => x.GetSizeRanges(It.IsAny<IEnumerable<FileEntry>>()))
            .Returns(sizeRanges);

        // Act
        await _viewModel.AnalyzeStatisticsAsync(files);

        // Assert
        Assert.NotEmpty(_viewModel.SizeRangeStatistics);
    }

    [Fact]
    public void T39_ToggleAdvancedStatistics_TogglesProperty()
    {
        // Arrange
        var initialState = _viewModel.ShowAdvancedStatistics;

        // Act
        _viewModel.ShowAdvancedStatistics = !initialState;

        // Assert
        Assert.NotEqual(initialState, _viewModel.ShowAdvancedStatistics);
    }

    [Fact]
    public async Task T40_AnalyzeStatisticsAsync_PreservesUserPreferences()
    {
        // Arrange
        var files = new List<FileEntry> { new FileEntry { FileName = "file.txt", SizeBytes = 100 } };
        _viewModel.ShowAdvancedStatistics = true;

        _analysisServiceMock
            .Setup(x => x.AnalyzeFilesAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<IProgress<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new FileStatistics());

        // Act
        await _viewModel.AnalyzeStatisticsAsync(files);

        // Assert
        Assert.True(_viewModel.ShowAdvancedStatistics); // Preference preserved
    }

    #endregion
}
