using FileVault.Core.Scanning;
using FileVault.Core.Services;
using FileVault.Data.Models;
using FileVault.Data.Repositories;
using FileVault.Desktop.ViewModels;
using Moq;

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
            _filterServiceMock.Object,
            new Mock<IDiskTypeDetector>().Object,
            new Mock<IBatchCopyService>().Object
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
        List<string> changedProperties = [];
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
        List<FileEntry> files =
        [
            new FileEntry { FileName = "report.txt" },
            new FileEntry { FileName = "data.csv" }
        ];
        List<FileEntry> filtered = [files[0]];

        _ = _filterServiceMock
            .Setup(x => x.ApplyFiltersAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<FilterCriteria>(), It.IsAny<IProgress<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(filtered);

        // Add files to ViewModel
        foreach (FileEntry file in files)
        {
            _viewModel.FileResults.Add(new FileEntryViewModel(file));
        }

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
        List<FileEntry> files =
        [
            new FileEntry { FileName = "small.txt", SizeBytes = 100 },
            new FileEntry { FileName = "large.txt", SizeBytes = 10000 }
        ];
        List<FileEntry> filtered = [files[1]];

        _ = _filterServiceMock
            .Setup(x => x.ApplyFiltersAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<FilterCriteria>(), It.IsAny<IProgress<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(filtered);

        foreach (FileEntry file in files)
        {
            _viewModel.FileResults.Add(new FileEntryViewModel(file));
        }

        _viewModel.MinSizeFilter = 5000;

        // Act
        await _viewModel.ApplyFiltersAsync();

        // Assert
        _ = Assert.Single(_viewModel.FilteredResults);
    }

    [Fact]
    public async Task T37_ApplyFiltersAsync_MultipleCriteria_AppliesAll()
    {
        // Arrange
        List<FileEntry> files =
        [
            new FileEntry { FileName = "report.txt", SizeBytes = 2000, IsCloudFile = false },
            new FileEntry { FileName = "report.pdf", SizeBytes = 5000, IsCloudFile = true },
            new FileEntry { FileName = "data.csv", SizeBytes = 1000, IsCloudFile = false }
        ];
        List<FileEntry> filtered = [files[0]];

        _ = _filterServiceMock
            .Setup(x => x.ApplyFiltersAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<FilterCriteria>(), It.IsAny<IProgress<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(filtered);

        foreach (FileEntry file in files)
        {
            _viewModel.AddFileResult(file);
        }

        _viewModel.NameFilter = "report*";
        _viewModel.MinSizeFilter = 1000;
        _viewModel.LocalFilesOnly = true;

        // Act
        await _viewModel.ApplyFiltersAsync();

        // Assert
        _ = Assert.Single(_viewModel.FilteredResults);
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
        List<FileEntry> files =
        [
            new FileEntry { FileName = "file1.txt" },
            new FileEntry { FileName = "file2.txt" }
        ];
        List<FileEntry> filtered = [files[0]];

        _ = _filterServiceMock
            .Setup(x => x.ApplyFiltersAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<FilterCriteria>(), It.IsAny<IProgress<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(filtered);

        foreach (FileEntry file in files)
        {
            _viewModel.AddFileResult(file);
        }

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
        List<FileEntry> files = [new FileEntry { FileName = "file.txt" }];
        CancellationTokenSource cts = new();

        _ = _filterServiceMock
            .Setup(x => x.ApplyFiltersAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<FilterCriteria>(), It.IsAny<IProgress<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(files);

        _viewModel.AddFileResult(files[0]);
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
        _ = _filterServiceMock
            .Setup(x => x.ApplyFiltersAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<FilterCriteria>(), It.IsAny<IProgress<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync([]);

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
        FilterCriteria criteria = _viewModel.FilterCriteria;
        Assert.NotNull(criteria);
    }

    [Fact]
    public async Task T43_ApplyFiltersAsync_MultipleApplications_ReplacesPreviousResults()
    {
        // Arrange
        List<FileEntry> files =
        [
            new FileEntry { FileName = "report.txt" },
            new FileEntry { FileName = "summary.txt" }
        ];

        List<FileEntry> filtered1 = [files[0]];
        List<FileEntry> filtered2 = [files[1]];

        _ = _filterServiceMock
            .SetupSequence(x => x.ApplyFiltersAsync(It.IsAny<IEnumerable<FileEntry>>(), It.IsAny<FilterCriteria>(), It.IsAny<IProgress<int>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(filtered1)
            .ReturnsAsync(filtered2);

        foreach (FileEntry file in files)
        {
            _viewModel.AddFileResult(file);
        }

        // Act
        _viewModel.NameFilter = "report*";
        await _viewModel.ApplyFiltersAsync();
        int firstCount = _viewModel.FilteredResults.Count;

        _viewModel.NameFilter = "summary*";
        await _viewModel.ApplyFiltersAsync();
        int secondCount = _viewModel.FilteredResults.Count;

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
        List<string> extensions = _viewModel.ExtensionFilter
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

    #region Advanced Filter UI Property Tests

    [Fact]
    public void MinSizeFilter_Default_IsZero()
    {
        Assert.Equal(0, _viewModel.MinSizeFilter);
    }

    [Fact]
    public void MaxSizeFilter_Default_IsZero()
    {
        Assert.Equal(0, _viewModel.MaxSizeFilter);
    }

    [Fact]
    public void CloudFilesOnly_Default_IsFalse()
    {
        Assert.False(_viewModel.CloudFilesOnly);
    }

    [Fact]
    public void LocalFilesOnly_Default_IsFalse()
    {
        Assert.False(_viewModel.LocalFilesOnly);
    }

    [Fact]
    public void MinSizeFilter_SetValue_RaisesPropertyChanged()
    {
        bool raised = false;
        _viewModel.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(_viewModel.MinSizeFilter)) { raised = true; } };

        _viewModel.MinSizeFilter = 1024;

        Assert.True(raised);
        Assert.Equal(1024, _viewModel.MinSizeFilter);
    }

    [Fact]
    public void MaxSizeFilter_SetValue_RaisesPropertyChanged()
    {
        bool raised = false;
        _viewModel.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(_viewModel.MaxSizeFilter)) { raised = true; } };

        _viewModel.MaxSizeFilter = 1048576;

        Assert.True(raised);
        Assert.Equal(1048576, _viewModel.MaxSizeFilter);
    }

    [Fact]
    public void FromDate_SetValue_RaisesPropertyChanged()
    {
        bool raised = false;
        _viewModel.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(_viewModel.FromDate)) { raised = true; } };
        DateTime date = new(2024, 1, 1);

        _viewModel.FromDate = date;

        Assert.True(raised);
        Assert.Equal(date, _viewModel.FromDate);
    }

    [Fact]
    public void ToDate_SetValue_RaisesPropertyChanged()
    {
        bool raised = false;
        _viewModel.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(_viewModel.ToDate)) { raised = true; } };
        DateTime date = new(2024, 12, 31);

        _viewModel.ToDate = date;

        Assert.True(raised);
        Assert.Equal(date, _viewModel.ToDate);
    }

    [Fact]
    public void CloudFilesOnly_SetTrue_RaisesPropertyChanged()
    {
        bool raised = false;
        _viewModel.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(_viewModel.CloudFilesOnly)) { raised = true; } };

        _viewModel.CloudFilesOnly = true;

        Assert.True(raised);
        Assert.True(_viewModel.CloudFilesOnly);
    }

    [Fact]
    public void LocalFilesOnly_SetTrue_RaisesPropertyChanged()
    {
        bool raised = false;
        _viewModel.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(_viewModel.LocalFilesOnly)) { raised = true; } };

        _viewModel.LocalFilesOnly = true;

        Assert.True(raised);
        Assert.True(_viewModel.LocalFilesOnly);
    }

    [Fact]
    public void ClearFilters_ResetsAllAdvancedFilterProperties()
    {
        _viewModel.MinSizeFilter = 500;
        _viewModel.MaxSizeFilter = 999999;
        _viewModel.FromDate = new DateTime(2020, 1, 1);
        _viewModel.ToDate = new DateTime(2024, 12, 31);
        _viewModel.CloudFilesOnly = true;
        _viewModel.LocalFilesOnly = true;

        _viewModel.ClearFilters();

        Assert.Equal(0, _viewModel.MinSizeFilter);
        Assert.Equal(0, _viewModel.MaxSizeFilter);
        Assert.Null(_viewModel.FromDate);
        Assert.Null(_viewModel.ToDate);
        Assert.False(_viewModel.CloudFilesOnly);
        Assert.False(_viewModel.LocalFilesOnly);
    }

    [Fact]
    public void FilterCriteria_WithMinSize_HasActiveFilters()
    {
        _viewModel.MinSizeFilter = 1024;

        Assert.True(_viewModel.FilterCriteria.HasActiveFilters);
    }

    [Fact]
    public void FilterCriteria_WithDateRange_HasActiveFilters()
    {
        _viewModel.FromDate = new DateTime(2023, 1, 1);

        Assert.True(_viewModel.FilterCriteria.HasActiveFilters);
    }

    [Fact]
    public void FilterCriteria_WithCloudFilesOnly_HasActiveFilters()
    {
        _viewModel.CloudFilesOnly = true;

        Assert.True(_viewModel.FilterCriteria.HasActiveFilters);
    }

    #endregion
}


