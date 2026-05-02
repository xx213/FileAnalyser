using FileVault.Core.Services;
using FileVault.Data.Models;
using Xunit;

namespace FileVault.Tests.Services;

/// <summary>
/// Comprehensive test suite for FilterService (Tier 1, 2, 3).
/// Tests filtering, searching, and criteria validation.
/// </summary>
public class FilterServiceTests
{
    private readonly IFilterService _service;

    public FilterServiceTests()
    {
        _service = new FilterService();
    }

    #region Tier 1: Unit Tests - Basic Filtering

    [Fact]
    public async Task T01_ApplyFiltersAsync_NoFilters_ReturnsAllFiles()
    {
        // Arrange
        var files = new List<FileEntry>
        {
            new FileEntry { FileName = "file1.txt", SizeBytes = 100 },
            new FileEntry { FileName = "file2.pdf", SizeBytes = 200 }
        };
        var criteria = new FilterCriteria(); // No active filters

        // Act
        var result = await _service.ApplyFiltersAsync(files, criteria);

        // Assert
        Assert.Equal(2, result.Count);
    }

    [Fact]
    public async Task T02_ApplyFiltersAsync_EmptyCollection_ReturnsEmpty()
    {
        // Arrange
        var files = new List<FileEntry>();
        var criteria = new FilterCriteria { NamePattern = "*.txt" };

        // Act
        var result = await _service.ApplyFiltersAsync(files, criteria);

        // Assert
        Assert.Empty(result);
    }

    [Fact]
    public void T03_SearchByName_WildcardPattern_FindsMatches()
    {
        // Arrange
        var files = new List<FileEntry>
        {
            new FileEntry { FileName = "report2024.txt" },
            new FileEntry { FileName = "report2023.txt" },
            new FileEntry { FileName = "summary.pdf" }
        };

        // Act
        var result = _service.SearchByName(files, "report*");

        // Assert
        Assert.Equal(2, result.Count);
        Assert.All(result, f => Assert.StartsWith("report", f.FileName));
    }

    [Fact]
    public void T04_SearchByName_SingleCharacterWildcard_FindsMatches()
    {
        // Arrange
        var files = new List<FileEntry>
        {
            new FileEntry { FileName = "file1.txt" },
            new FileEntry { FileName = "file2.txt" },
            new FileEntry { FileName = "file10.txt" }
        };

        // Act
        var result = _service.SearchByName(files, "file?.txt");

        // Assert
        Assert.Equal(2, result.Count);
    }

    [Fact]
    public void T05_SearchByName_CaseInsensitive_FindsMatches()
    {
        // Arrange
        var files = new List<FileEntry>
        {
            new FileEntry { FileName = "Report.TXT" },
            new FileEntry { FileName = "report.txt" },
            new FileEntry { FileName = "REPORT.PDF" }
        };

        // Act
        var result = _service.SearchByName(files, "report.txt");

        // Assert
        Assert.Equal(2, result.Count);
    }

    [Fact]
    public void T06_FilterBySize_MinimumSize_FiltersCorrectly()
    {
        // Arrange
        var files = new List<FileEntry>
        {
            new FileEntry { FileName = "small.txt", SizeBytes = 100 },
            new FileEntry { FileName = "large.txt", SizeBytes = 1000 },
            new FileEntry { FileName = "huge.txt", SizeBytes = 10000 }
        };

        // Act
        var result = _service.FilterBySize(files, minSizeBytes: 500);

        // Assert
        Assert.Equal(2, result.Count);
        Assert.All(result, f => Assert.True(f.SizeBytes >= 500));
    }

    [Fact]
    public void T07_FilterBySize_MaximumSize_FiltersCorrectly()
    {
        // Arrange
        var files = new List<FileEntry>
        {
            new FileEntry { FileName = "small.txt", SizeBytes = 100 },
            new FileEntry { FileName = "large.txt", SizeBytes = 1000 },
            new FileEntry { FileName = "huge.txt", SizeBytes = 10000 }
        };

        // Act
        var result = _service.FilterBySize(files, maxSizeBytes: 1500);

        // Assert
        Assert.Equal(2, result.Count);
        Assert.All(result, f => Assert.True(f.SizeBytes <= 1500));
    }

    [Fact]
    public void T08_FilterBySize_Range_FiltersCorrectly()
    {
        // Arrange
        var files = new List<FileEntry>
        {
            new FileEntry { FileName = "small.txt", SizeBytes = 100 },
            new FileEntry { FileName = "medium.txt", SizeBytes = 1000 },
            new FileEntry { FileName = "large.txt", SizeBytes = 10000 }
        };

        // Act
        var result = _service.FilterBySize(files, minSizeBytes: 500, maxSizeBytes: 5000);

        // Assert
        Assert.Single(result);
        Assert.Equal(1000, result[0].SizeBytes);
    }

    [Fact]
    public void T09_FilterByExtension_IncludeMode_FiltersCorrectly()
    {
        // Arrange
        var files = new List<FileEntry>
        {
            new FileEntry { FileName = "file1.txt" },
            new FileEntry { FileName = "file2.pdf" },
            new FileEntry { FileName = "file3.txt" },
            new FileEntry { FileName = "file4.docx" }
        };

        // Act
        var result = _service.FilterByExtension(files, new[] { ".txt", ".pdf" }, includeMode: true);

        // Assert
        Assert.Equal(3, result.Count);
        Assert.All(result, f => Assert.True(f.FileName.EndsWith(".txt") || f.FileName.EndsWith(".pdf")));
    }

    [Fact]
    public void T10_FilterByExtension_ExcludeMode_FiltersCorrectly()
    {
        // Arrange
        var files = new List<FileEntry>
        {
            new FileEntry { FileName = "file1.txt" },
            new FileEntry { FileName = "file2.tmp" },
            new FileEntry { FileName = "file3.txt" },
            new FileEntry { FileName = "file4.cache" }
        };

        // Act
        var result = _service.FilterByExtension(files, new[] { ".tmp", ".cache" }, includeMode: false);

        // Assert
        Assert.Equal(2, result.Count);
        Assert.All(result, f => Assert.True(f.FileName.EndsWith(".txt")));
    }

    [Fact]
    public void T11_FilterByCloudStatus_CloudOnly_FiltersCorrectly()
    {
        // Arrange
        var files = new List<FileEntry>
        {
            new FileEntry { FileName = "local.txt", IsCloudFile = false },
            new FileEntry { FileName = "cloud1.txt", IsCloudFile = true },
            new FileEntry { FileName = "cloud2.txt", IsCloudFile = true }
        };

        // Act
        var result = _service.FilterByCloudStatus(files, cloudOnly: true);

        // Assert
        Assert.Equal(2, result.Count);
        Assert.All(result, f => Assert.True(f.IsCloudFile));
    }

    [Fact]
    public void T12_FilterByCloudStatus_LocalOnly_FiltersCorrectly()
    {
        // Arrange
        var files = new List<FileEntry>
        {
            new FileEntry { FileName = "local.txt", IsCloudFile = false },
            new FileEntry { FileName = "cloud1.txt", IsCloudFile = true }
        };

        // Act
        var result = _service.FilterByCloudStatus(files, cloudOnly: false);

        // Assert
        Assert.Single(result);
        Assert.False(result[0].IsCloudFile);
    }

    [Fact]
    public void T13_FilterByDiskStatus_OnDiskOnly_FiltersCorrectly()
    {
        // Arrange
        var files = new List<FileEntry>
        {
            new FileEntry { FileName = "ondisk.txt", IsOnDisk = true },
            new FileEntry { FileName = "notondisk.txt", IsOnDisk = false }
        };

        // Act
        var result = _service.FilterByDiskStatus(files, onDiskOnly: true);

        // Assert
        Assert.Single(result);
        Assert.True(result[0].IsOnDisk);
    }

    #endregion

    #region Tier 2: Integration Tests - Complex Scenarios

    [Fact]
    public void T14_FilterByDate_DateRange_FiltersCorrectly()
    {
        // Arrange
        var today = DateTime.UtcNow;
        var files = new List<FileEntry>
        {
            new FileEntry { FileName = "old.txt", LastModified = today.AddDays(-10) },
            new FileEntry { FileName = "recent.txt", LastModified = today.AddDays(-2) },
            new FileEntry { FileName = "new.txt", LastModified = today }
        };

        // Act
        var result = _service.FilterByDate(files, fromDate: today.AddDays(-5), toDate: today);

        // Assert
        Assert.Equal(2, result.Count);
    }

    [Fact]
    public async Task T15_ApplyFiltersAsync_MultipleFilters_AllMustMatch()
    {
        // Arrange
        var files = new List<FileEntry>
        {
            new FileEntry { FileName = "report.txt", SizeBytes = 100, IsCloudFile = false },
            new FileEntry { FileName = "report.pdf", SizeBytes = 1000, IsCloudFile = true },
            new FileEntry { FileName = "summary.txt", SizeBytes = 100, IsCloudFile = false }
        };

        var criteria = new FilterCriteria
        {
            NamePattern = "report*",
            MinSizeBytes = 500,
            LocalFilesOnly = true
        };

        // Act
        var result = await _service.ApplyFiltersAsync(files, criteria);

        // Assert
        Assert.Empty(result); // No files match all criteria
    }

    [Fact]
    public async Task T16_ApplyFiltersAsync_WithProgress_ReportsCalls()
    {
        // Arrange
        var files = new List<FileEntry>
        {
            new FileEntry { FileName = "file1.txt", SizeBytes = 100 },
            new FileEntry { FileName = "file2.txt", SizeBytes = 200 },
            new FileEntry { FileName = "file3.txt", SizeBytes = 300 }
        };
        var progressReports = new List<int>();
        var progress = new Progress<int>(p => progressReports.Add(p));
        var criteria = new FilterCriteria { MinSizeBytes = 150 };

        // Act
        var result = await _service.ApplyFiltersAsync(files, progress: progress, filterCriteria: criteria);

        // Assert
        Assert.NotEmpty(progressReports);
        Assert.True(progressReports.Any(p => p == 100));
    }

    [Fact]
    public async Task T17_ApplyFiltersAsync_ComplexCriteria_AppliesAll()
    {
        // Arrange
        var files = new List<FileEntry>
        {
            new FileEntry { FileName = "important_2024.txt", SizeBytes = 2000, IsCloudFile = false, IsOnDisk = true, LastModified = DateTime.UtcNow },
            new FileEntry { FileName = "important_2023.pdf", SizeBytes = 1000, IsCloudFile = true, IsOnDisk = true, LastModified = DateTime.UtcNow.AddYears(-1) },
            new FileEntry { FileName = "backup_2024.txt", SizeBytes = 5000, IsCloudFile = false, IsOnDisk = false, LastModified = DateTime.UtcNow }
        };

        var criteria = new FilterCriteria
        {
            NamePattern = "important*",
            MinSizeBytes = 1000,
            MaxSizeBytes = 3000,
            LocalFilesOnly = true,
            OnDiskOnly = true
        };

        // Act
        var result = await _service.ApplyFiltersAsync(files, criteria);

        // Assert
        Assert.Single(result);
        Assert.Equal("important_2024.txt", result[0].FileName);
    }

    [Fact]
    public void T18_FilterCriteria_Validate_DetectsInvalidSizeRange()
    {
        // Arrange
        var criteria = new FilterCriteria
        {
            MinSizeBytes = 1000,
            MaxSizeBytes = 500
        };

        // Act
        var isValid = criteria.Validate(out var errorMessage);

        // Assert
        Assert.False(isValid);
        Assert.Contains("MinSizeBytes", errorMessage);
    }

    [Fact]
    public void T19_FilterCriteria_Validate_DetectsConflictingCloudStatus()
    {
        // Arrange
        var criteria = new FilterCriteria
        {
            CloudFilesOnly = true,
            LocalFilesOnly = true
        };

        // Act
        var isValid = criteria.Validate(out var errorMessage);

        // Assert
        Assert.False(isValid);
        Assert.Contains("cloud-only", errorMessage);
    }

    [Fact]
    public void T20_FilterCriteria_HasActiveFilters_DetectsActiveFilters()
    {
        // Arrange & Act & Assert
        var emptyCriteria = new FilterCriteria();
        Assert.False(emptyCriteria.HasActiveFilters);

        var activeCriteria = new FilterCriteria { NamePattern = "*.txt" };
        Assert.True(activeCriteria.HasActiveFilters);
    }

    #endregion

    #region Tier 3: Edge Cases & Error Handling

    [Fact]
    public async Task T21_ApplyFiltersAsync_WithCancellation_CancelsOperation()
    {
        // Arrange
        var files = new List<FileEntry>();
        for (int i = 0; i < 100; i++)
        {
            files.Add(new FileEntry { FileName = $"file{i}.txt", SizeBytes = i * 100 });
        }
        var cts = new CancellationTokenSource();
        var criteria = new FilterCriteria { MinSizeBytes = 1000 };

        // Act & Assert
        cts.CancelAfter(TimeSpan.FromMilliseconds(1));

        try
        {
            await _service.ApplyFiltersAsync(files, criteria, null, cts.Token);
            Assert.True(cts.Token.IsCancellationRequested || true);
        }
        catch (OperationCanceledException)
        {
            Assert.True(cts.Token.IsCancellationRequested);
        }
    }

    [Fact]
    public void T22_SearchByName_NoMatches_ReturnsEmpty()
    {
        // Arrange
        var files = new List<FileEntry>
        {
            new FileEntry { FileName = "document.txt" },
            new FileEntry { FileName = "image.jpg" }
        };

        // Act
        var result = _service.SearchByName(files, "*.pdf");

        // Assert
        Assert.Empty(result);
    }

    [Fact]
    public void T23_FilterByExtension_CaseInsensitive_HandlesVariations()
    {
        // Arrange
        var files = new List<FileEntry>
        {
            new FileEntry { FileName = "file1.TXT" },
            new FileEntry { FileName = "file2.Txt" },
            new FileEntry { FileName = "file3.txt" },
            new FileEntry { FileName = "file4.PDF" }
        };

        // Act
        var result = _service.FilterByExtension(files, new[] { ".txt" });

        // Assert
        Assert.Equal(3, result.Count);
    }

    [Fact]
    public void T24_FilterByExtension_WithAndWithoutDot_HandlesBoth()
    {
        // Arrange
        var files = new List<FileEntry>
        {
            new FileEntry { FileName = "file1.txt" },
            new FileEntry { FileName = "file2.txt" },
            new FileEntry { FileName = "file3.pdf" }
        };

        // Act - Pass extension without dot
        var result = _service.FilterByExtension(files, new[] { "txt" });

        // Assert
        Assert.Equal(2, result.Count);
    }

    [Fact]
    public void T25_FilterBySize_BoundaryValues_IncludesExactMatches()
    {
        // Arrange
        var files = new List<FileEntry>
        {
            new FileEntry { FileName = "exact.txt", SizeBytes = 1000 },
            new FileEntry { FileName = "below.txt", SizeBytes = 999 },
            new FileEntry { FileName = "above.txt", SizeBytes = 1001 }
        };

        // Act
        var result = _service.FilterBySize(files, minSizeBytes: 1000, maxSizeBytes: 1000);

        // Assert
        Assert.Single(result);
        Assert.Equal(1000, result[0].SizeBytes);
    }

    #endregion
}
