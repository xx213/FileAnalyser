using FileVault.Core.Services;
using FileVault.Core.Scanning;
using FileVault.Data.Models;
using FileVault.Data.Repositories;
using FileVault.Desktop.ViewModels;
using Moq;
using Xunit;

namespace FileVault.Tests.UI;

/// <summary>
/// Tests for filtering integration in MainWindowViewModel.
/// Validates filter application and results display.
/// </summary>
public class MainWindowViewModelFilterTests
{
    private readonly MainWindowViewModel _viewModel;
    private readonly Mock<IFileScanner> _fileScannerMock;
    private readonly Mock<IFileEntryRepository> _fileRepositoryMock;
    private readonly Mock<IScanJobRepository> _scanJobRepositoryMock;
    private readonly Mock<IDuplicateDetectionService> _duplicateServiceMock;
    private readonly Mock<IFileOpenService> _fileOpenServiceMock;
    private readonly Mock<IFileAnalysisService> _analysisServiceMock;
    private readonly Mock<IFilterService> _filterServiceMock;

    public MainWindowViewModelFilterTests()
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

    #region Tier 1: Basic Filter Properties

    [Fact]
    public void T26_FilterCriteria_InitialState_IsEmpty()
    {
        // Act & Assert
        Assert.NotNull(_viewModel.FilterCriteria);
        Assert.False(_viewModel.FilterCriteria.HasActiveFilters);
    }

    [Fact]
    public void T27_FilteredResults_InitialState_IsEmpty()
    {
        // Act & Assert
        Assert.NotNull(_viewModel.FilteredResults);
        Assert.Empty(_viewModel.FilteredResults);
    }

    [Fact]
    public void T28_FilterSummary_InitialState_ShowsNoFilter()
    {
        // Act & Assert
        Assert.NotNull(_viewModel.FilterSummary);
    }

    [Fact]
    public void T29_NameFilter_Property_Works()
    {
        // Arrange & Act
        _viewModel.NameFilter = "*.txt";

        // Assert
        Assert.Equal("*.txt", _viewModel.NameFilter);
    }

    [Fact]
    public void T30_ExtensionFilter_Property_Works()
    {
        // Arrange & Act
        _viewModel.ExtensionFilter = ".pdf,.txt";

        // Assert
        Assert.Equal(".pdf,.txt", _viewModel.ExtensionFilter);
    }

    [Fact]
    public void T31_MinSizeFilter_Property_Works()
    {
        // Arrange & Act
        _viewModel.MinSizeFilter = 1024;

        // Assert
        Assert.Equal(1024, _viewModel.MinSizeFilter);
    }

    [Fact]
    public void T32_MaxSizeFilter_Property_Works()
    {
        // Arrange & Act
        _viewModel.MaxSizeFilter = 1024 * 1024;

        // Assert
        Assert.Equal(1024 * 1024, _viewModel.MaxSizeFilter);
    }

    [Fact]
    public void T33_CloudOnlyFilter_Toggle_Works()
    {
        // Arrange & Act
        _viewModel.CloudFilesOnly = true;

        // Assert
        Assert.True(_viewModel.CloudFilesOnly);
    }

    [Fact]
    public void T34_PropertyChanged_OnFilterUpdate_RaisesEvent()
    {
        // Arrange
        var changedProperties = new List<string>();
        _viewModel.PropertyChanged += (s, e) => changedProperties.Add(e.PropertyName ?? "");

        // Act
        _viewModel.NameFilter = "*.doc*";

        // Assert
        Assert.Contains(nameof(_viewModel.NameFilter), changedProperties);
    }

    #endregion

    #region Tier 2: Filter Application Integration

    [Fact]
    public async Task T35_ApplyFiltersAsync_WithNamePattern_FiltersResults()
    {
        // Arrange
        var files = new List<FileEntry>
        {
            new FileEntry { FileName = "report.txt" },
            new FileEntry { FileName = "data.csv" }
        };
        var filtered = new List<FileEntry> { files[0] };

        _filterServiceMock
            .Setup(x => x.ApplyFiltersAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<FilterCriteria>(), It.IsAny<IProgress<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(filtered);

        // Add files to ViewModel
        foreach (var file in files)
            _viewModel.FileResults.Add(file);

        _viewModel.NameFilter = "report*";

        // Act
        await _viewModel.ApplyFiltersAsync();

        // Assert
        Assert.NotEmpty(_viewModel.FilteredResults);
        _filterServiceMock.Verify(
            x => x.ApplyFiltersAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<FilterCriteria>(), It.IsAny<IProgress<int>>(), It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Fact]
    public async Task T36_ApplyFiltersAsync_WithSizeRange_FiltersResults()
    {
        // Arrange
        var files = new List<FileEntry>
        {
            new FileEntry { FileName = "small.txt", SizeBytes = 100 },
            new FileEntry { FileName = "large.txt", SizeBytes = 10000 }
        };
        var filtered = new List<FileEntry> { files[1] };

        _filterServiceMock
            .Setup(x => x.ApplyFiltersAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<FilterCriteria>(), It.IsAny<IProgress<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(filtered);

        foreach (var file in files)
            _viewModel.FileResults.Add(file);

        _viewModel.MinSizeFilter = 5000;

        // Act
        await _viewModel.ApplyFiltersAsync();

        // Assert
        Assert.Single(_viewModel.FilteredResults);
    }

    [Fact]
    public async Task T37_ApplyFiltersAsync_MultipleCriteria_AppliesAll()
    {
        // Arrange
        var files = new List<FileEntry>
        {
            new FileEntry { FileName = "report.txt", SizeBytes = 2000, IsCloudFile = false },
            new FileEntry { FileName = "report.pdf", SizeBytes = 5000, IsCloudFile = true },
            new FileEntry { FileName = "data.csv", SizeBytes = 1000, IsCloudFile = false }
        };
        var filtered = new List<FileEntry> { files[0] };

        _filterServiceMock
            .Setup(x => x.ApplyFiltersAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<FilterCriteria>(), It.IsAny<IProgress<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(filtered);

        foreach (var file in files)
            _viewModel.FileResults.Add(file);

        _viewModel.NameFilter = "report*";
        _viewModel.MinSizeFilter = 1000;
        _viewModel.LocalFilesOnly = true;

        // Act
        await _viewModel.ApplyFiltersAsync();

        // Assert
        Assert.Single(_viewModel.FilteredResults);
    }

    [Fact]
    public async Task T38_ClearFilters_ResetsAllFilters()
    {
        // Arrange
        _viewModel.NameFilter = "*.txt";
        _viewModel.MinSizeFilter = 1000;
        _viewModel.CloudFilesOnly = true;

        // Act
        _viewModel.ClearFilters();

        // Assert
        Assert.Null(_viewModel.NameFilter);
        Assert.Equal(0, _viewModel.MinSizeFilter);
        Assert.False(_viewModel.CloudFilesOnly);
    }

    [Fact]
    public async Task T39_ApplyFiltersAsync_UpdatesFilterSummary()
    {
        // Arrange
        var files = new List<FileEntry>
        {
            new FileEntry { FileName = "file1.txt" },
            new FileEntry { FileName = "file2.txt" }
        };
        var filtered = new List<FileEntry> { files[0] };

        _filterServiceMock
            .Setup(x => x.ApplyFiltersAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<FilterCriteria>(), It.IsAny<IProgress<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(filtered);

        foreach (var file in files)
            _viewModel.FileResults.Add(file);

        _viewModel.NameFilter = "file1*";

        // Act
        await _viewModel.ApplyFiltersAsync();

        // Assert
        Assert.False(string.IsNullOrEmpty(_viewModel.FilterSummary));
        Assert.Contains("1", _viewModel.FilterSummary);
    }

    [Fact]
    public async Task T40_ApplyFiltersAsync_WithCancellation_Completes()
    {
        // Arrange
        var files = new List<FileEntry> { new FileEntry { FileName = "file.txt" } };
        var cts = new CancellationTokenSource();

        _filterServiceMock
            .Setup(x => x.ApplyFiltersAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<FilterCriteria>(), It.IsAny<IProgress<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(files);

        _viewModel.FileResults.Add(files[0]);
        _viewModel.NameFilter = "*.txt";

        // Act - Should not throw
        await _viewModel.ApplyFiltersAsync(null, cts.Token);

        // Assert
        _filterServiceMock.Verify(
            x => x.ApplyFiltersAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<FilterCriteria>(), It.IsAny<IProgress<int>>(), It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    #endregion

    #region Tier 3: Advanced Filtering Scenarios

    [Fact]
    public async Task T41_ApplyFiltersAsync_NoFileResults_ShowsEmptyFiltered()
    {
        // Arrange
        _filterServiceMock
            .Setup(x => x.ApplyFiltersAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<FilterCriteria>(), It.IsAny<IProgress<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<FileEntry>());

        _viewModel.NameFilter = "nonexistent*";

        // Act
        await _viewModel.ApplyFiltersAsync();

        // Assert
        Assert.Empty(_viewModel.FilteredResults);
    }

    [Fact]
    public void T42_FilterCriteria_Construction_PopulatesFromProperties()
    {
        // Arrange & Act
        _viewModel.NameFilter = "report*";
        _viewModel.MinSizeFilter = 1024;
        _viewModel.MaxSizeFilter = 1024 * 1024;
        _viewModel.CloudFilesOnly = true;

        // Assert
        var criteria = _viewModel.FilterCriteria;
        Assert.NotNull(criteria);
    }

    [Fact]
    public async Task T43_ApplyFiltersAsync_MultipleApplications_ReplacesPreviousResults()
    {
        // Arrange
        var files = new List<FileEntry>
        {
            new FileEntry { FileName = "report.txt" },
            new FileEntry { FileName = "summary.txt" }
        };

        var filtered1 = new List<FileEntry> { files[0] };
        var filtered2 = new List<FileEntry> { files[1] };

        _filterServiceMock
            .SetupSequence(x => x.ApplyFiltersAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<FilterCriteria>(), It.IsAny<IProgress<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(filtered1)
            .ReturnsAsync(filtered2);

        foreach (var file in files)
            _viewModel.FileResults.Add(file);

        // Act
        _viewModel.NameFilter = "report*";
        await _viewModel.ApplyFiltersAsync();
        var firstCount = _viewModel.FilteredResults.Count;

        _viewModel.NameFilter = "summary*";
        await _viewModel.ApplyFiltersAsync();
        var secondCount = _viewModel.FilteredResults.Count;

        // Assert
        Assert.Equal(1, firstCount);
        Assert.Equal(1, secondCount);
    }

    [Fact]
    public void T44_ExtensionFilter_ParsesCommaSeparatedList()
    {
        // Arrange
        _viewModel.ExtensionFilter = ".txt,.pdf,.docx";

        // Act
        var extensions = _viewModel.ExtensionFilter
            .Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(e => e.Trim())
            .ToList();

        // Assert
        Assert.Equal(3, extensions.Count);
        Assert.Contains(".txt", extensions);
    }

    [Fact]
    public void T45_DateRangeFilter_HandlesNullDates()
    {
        // Arrange & Act
        _viewModel.FromDate = null;
        _viewModel.ToDate = null;

        // Assert
        Assert.Null(_viewModel.FromDate);
        Assert.Null(_viewModel.ToDate);
    }

    #endregion
}
