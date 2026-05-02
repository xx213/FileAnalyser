using FileVault.Core.Services;
using FileVault.Data.Models;
using Xunit;

namespace FileVault.Tests.Services;

/// <summary>
/// Comprehensive tests for IDuplicateDetectionService.
/// Tests duplicate detection algorithm, hashing, and statistics.
/// </summary>
public class DuplicateDetectionServiceTests : IDisposable
{
    private readonly IDuplicateDetectionService _service;
    private readonly string _testDirectory;

    public DuplicateDetectionServiceTests()
    {
        _service = new DuplicateDetectionService();
        _testDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(_testDirectory);
    }

    public void Dispose()
    {
        if (Directory.Exists(_testDirectory))
            Directory.Delete(_testDirectory, true);
    }

    /// <summary>
    /// Test: Empty collection returns no duplicates.
    /// </summary>
    [Fact]
    public async Task DetectDuplicatesAsync_EmptyCollection_ReturnsEmpty()
    {
        // Arrange
        var files = new List<FileEntry>();

        // Act
        var result = await _service.DetectDuplicatesAsync(files);

        // Assert
        Assert.Empty(result);
    }

    /// <summary>
    /// Test: Single file returns no duplicates.
    /// </summary>
    [Fact]
    public async Task DetectDuplicatesAsync_SingleFile_ReturnsEmpty()
    {
        // Arrange
        var files = new List<FileEntry>
        {
            CreateFileEntry("file1.txt")
        };

        // Act
        var result = await _service.DetectDuplicatesAsync(files);

        // Assert
        Assert.Empty(result);
    }

    /// <summary>
    /// Test: Files with different sizes are not duplicates.
    /// </summary>
    [Fact]
    public async Task DetectDuplicatesAsync_DifferentSizes_ReturnsEmpty()
    {
        // Arrange
        var files = new List<FileEntry>
        {
            CreateFileEntry("file1.txt", 100),
            CreateFileEntry("file2.txt", 200),
            CreateFileEntry("file3.txt", 300)
        };

        // Act
        var result = await _service.DetectDuplicatesAsync(files);

        // Assert
        Assert.Empty(result);
    }

    /// <summary>
    /// Test: Files with same size but different content are not duplicates.
    /// </summary>
    [Fact]
    public async Task DetectDuplicatesAsync_SameSizeDifferentContent_ReturnsEmpty()
    {
        // Arrange
        var file1 = Path.Combine(_testDirectory, "file1.txt");
        var file2 = Path.Combine(_testDirectory, "file2.txt");

        File.WriteAllText(file1, "Content A");
        File.WriteAllText(file2, "Content B");

        var files = new List<FileEntry>
        {
            new() { FileName = "file1.txt", FullPath = file1, SizeBytes = 9 },
            new() { FileName = "file2.txt", FullPath = file2, SizeBytes = 9 }
        };

        // Act
        var result = await _service.DetectDuplicatesAsync(files);

        // Assert
        Assert.Empty(result);
    }

    /// <summary>
    /// Test: Two identical files are detected as duplicates.
    /// </summary>
    [Fact]
    public async Task DetectDuplicatesAsync_TwoIdenticalFiles_ReturnsDuplicate()
    {
        // Arrange
        var file1 = Path.Combine(_testDirectory, "file1.txt");
        var file2 = Path.Combine(_testDirectory, "file2.txt");
        var content = "Identical Content";

        File.WriteAllText(file1, content);
        File.WriteAllText(file2, content);

        var files = new List<FileEntry>
        {
            new() { FileName = "file1.txt", FullPath = file1, SizeBytes = content.Length },
            new() { FileName = "file2.txt", FullPath = file2, SizeBytes = content.Length }
        };

        // Act
        var result = await _service.DetectDuplicatesAsync(files);

        // Assert
        Assert.Single(result);
        Assert.Equal(2, result[0].Files.Count);
        Assert.Equal(content.Length, result[0].FileSizeBytes);
    }

    /// <summary>
    /// Test: Three identical files are detected as single duplicate group.
    /// </summary>
    [Fact]
    public async Task DetectDuplicatesAsync_ThreeIdenticalFiles_ReturnsSingleGroup()
    {
        // Arrange
        var content = "Identical Content";
        var files = CreateIdenticalFiles(_testDirectory, 3, content);

        // Act
        var result = await _service.DetectDuplicatesAsync(files);

        // Assert
        Assert.Single(result);
        Assert.Equal(3, result[0].Files.Count);
        Assert.Equal(2, result[0].DuplicateCount); // 3 files = 2 duplicates
    }

    /// <summary>
    /// Test: Multiple duplicate groups are detected correctly.
    /// </summary>
    [Fact]
    public async Task DetectDuplicatesAsync_MultipleDuplicateGroups_ReturnsMultipleGroups()
    {
        // Arrange
        var files = new List<FileEntry>();

        // Group 1: 2 identical files (content A)
        var contentA = "Content A";
        files.AddRange(CreateIdenticalFiles(_testDirectory, 2, contentA, "groupA_"));

        // Group 2: 3 identical files (content B)
        var contentB = "Content B Different";
        files.AddRange(CreateIdenticalFiles(_testDirectory, 3, contentB, "groupB_"));

        // Non-duplicate
        var fileNoDup = Path.Combine(_testDirectory, "noduplicate.txt");
        File.WriteAllText(fileNoDup, "Unique");
        files.Add(new() { FileName = "noduplicate.txt", FullPath = fileNoDup, SizeBytes = 6 });

        // Act
        var result = await _service.DetectDuplicatesAsync(files);

        // Assert
        Assert.Equal(2, result.Count);
        Assert.Contains(result, g => g.Files.Count == 2);
        Assert.Contains(result, g => g.Files.Count == 3);
    }

    /// <summary>
    /// Test: Inaccessible files are skipped gracefully.
    /// </summary>
    [Fact]
    public async Task DetectDuplicatesAsync_InaccessibleFiles_SkipsGracefully()
    {
        // Arrange
        var content = "Identical Content";
        var file1 = Path.Combine(_testDirectory, "file1.txt");
        var file2 = Path.Combine(_testDirectory, "nonexistent.txt");

        File.WriteAllText(file1, content);

        var files = new List<FileEntry>
        {
            new() { FileName = "file1.txt", FullPath = file1, SizeBytes = content.Length },
            new() { FileName = "nonexistent.txt", FullPath = file2, SizeBytes = content.Length }
        };

        // Act
        var result = await _service.DetectDuplicatesAsync(files);

        // Assert - Should not throw, just skip the missing file
        Assert.Empty(result);
    }

    /// <summary>
    /// Test: Progress is reported during duplicate detection.
    /// </summary>
    [Fact]
    public async Task DetectDuplicatesAsync_WithProgress_ReportsProgress()
    {
        // Arrange
        var files = CreateIdenticalFiles(_testDirectory, 3, "Content");
        var progressReports = new List<int>();
        var progress = new Progress<int>(p => progressReports.Add(p));

        // Act
        var result = await _service.DetectDuplicatesAsync(files, null, progress);

        // Assert
        Assert.NotEmpty(progressReports);
        Assert.True(progressReports.Any(p => p > 0 && p < 100));
        Assert.Contains(100, progressReports); // Should end at 100%
    }

    /// <summary>
    /// Test: Cancellation token is respected.
    /// </summary>
    [Fact]
    public async Task DetectDuplicatesAsync_WithCancellation_ThrowsOperationCanceledException()
    {
        // Arrange
        var files = CreateIdenticalFiles(_testDirectory, 10, "Content");
        var cts = new CancellationTokenSource();
        cts.Cancel();

        // Act & Assert
        await Assert.ThrowsAsync<OperationCanceledException>(
            () => _service.DetectDuplicatesAsync(files, null, null, cts.Token)
        );
    }

    /// <summary>
    /// Test: CalculateFileHashAsync produces consistent hash.
    /// </summary>
    [Fact]
    public async Task CalculateFileHashAsync_SameFile_ProducesSameHash()
    {
        // Arrange
        var filePath = Path.Combine(_testDirectory, "test.txt");
        File.WriteAllText(filePath, "Test Content");

        // Act
        var hash1 = await _service.CalculateFileHashAsync(filePath);
        var hash2 = await _service.CalculateFileHashAsync(filePath);

        // Assert
        Assert.Equal(hash1, hash2);
        Assert.NotEmpty(hash1);
        Assert.Equal(32, hash1.Length); // MD5 is 32 hex characters
    }

    /// <summary>
    /// Test: Different files produce different hashes.
    /// </summary>
    [Fact]
    public async Task CalculateFileHashAsync_DifferentFiles_ProduceDifferentHashes()
    {
        // Arrange
        var file1 = Path.Combine(_testDirectory, "file1.txt");
        var file2 = Path.Combine(_testDirectory, "file2.txt");
        File.WriteAllText(file1, "Content A");
        File.WriteAllText(file2, "Content B");

        // Act
        var hash1 = await _service.CalculateFileHashAsync(file1);
        var hash2 = await _service.CalculateFileHashAsync(file2);

        // Assert
        Assert.NotEqual(hash1, hash2);
    }

    /// <summary>
    /// Test: CalculateFileHashAsync throws for non-existent file.
    /// </summary>
    [Fact]
    public async Task CalculateFileHashAsync_NonExistentFile_ThrowsFileNotFoundException()
    {
        // Arrange
        var filePath = Path.Combine(_testDirectory, "nonexistent.txt");

        // Act & Assert
        await Assert.ThrowsAsync<FileNotFoundException>(
            () => _service.CalculateFileHashAsync(filePath)
        );
    }

    /// <summary>
    /// Test: GetDuplicateStatistics empty groups returns zero statistics.
    /// </summary>
    [Fact]
    public void GetDuplicateStatistics_EmptyGroups_ReturnsZeroStatistics()
    {
        // Arrange
        var groups = new List<DuplicateGroup>();

        // Act
        var stats = _service.GetDuplicateStatistics(groups);

        // Assert
        Assert.Equal(0, stats.TotalDuplicateGroups);
        Assert.Equal(0, stats.TotalDuplicateFiles);
        Assert.Equal(0, stats.TotalWastedSpaceBytes);
        Assert.Equal(0, stats.DuplicatePercentage);
    }

    /// <summary>
    /// Test: GetDuplicateStatistics calculates correct statistics.
    /// </summary>
    [Fact]
    public void GetDuplicateStatistics_ValidGroups_ReturnsCorrectStatistics()
    {
        // Arrange
        var groups = new List<DuplicateGroup>
        {
            new()
            {
                FileHash = "hash1",
                FileSizeBytes = 1000,
                Files = new List<FileEntry>
                {
                    new() { FileName = "file1.txt" },
                    new() { FileName = "file2.txt" },
                    new() { FileName = "file3.txt" }
                }
            },
            new()
            {
                FileHash = "hash2",
                FileSizeBytes = 2000,
                Files = new List<FileEntry>
                {
                    new() { FileName = "file4.txt" },
                    new() { FileName = "file5.txt" }
                }
            }
        };

        // Act
        var stats = _service.GetDuplicateStatistics(groups);

        // Assert
        Assert.Equal(2, stats.TotalDuplicateGroups);
        Assert.Equal(3, stats.TotalDuplicateFiles); // (3-1) + (2-1)
        Assert.Equal(4000, stats.TotalWastedSpaceBytes); // 1000*2 + 2000*1
        Assert.Equal(3, stats.LargestGroupSize);
    }

    /// <summary>
    /// Test: FormattedWastedSpace displays correct human-readable format.
    /// </summary>
    [Theory]
    [InlineData(512, "512 Bytes")]
    [InlineData(1024, "1.00 KB")]
    [InlineData(1048576, "1.00 MB")]
    [InlineData(1073741824, "1.00 GB")]
    public void FormattedWastedSpace_VariousSizes_DisplaysCorrectFormat(long bytes, string expected)
    {
        // Arrange
        var stats = new DuplicateStatistics { TotalWastedSpaceBytes = bytes };

        // Act
        var formatted = stats.FormattedWastedSpace;

        // Assert
        Assert.Equal(expected, formatted);
    }

    // Helper methods

    private FileEntry CreateFileEntry(string fileName, long sizeBytes = 100)
    {
        return new FileEntry
        {
            FileName = fileName,
            FullPath = Path.Combine(_testDirectory, fileName),
            SizeBytes = sizeBytes,
            DirectoryPath = _testDirectory
        };
    }

    private List<FileEntry> CreateIdenticalFiles(
        string directory,
        int count,
        string content,
        string prefix = "")
    {
        var files = new List<FileEntry>();

        for (int i = 0; i < count; i++)
        {
            var filePath = Path.Combine(directory, $"{prefix}file{i}.txt");
            File.WriteAllText(filePath, content);
            files.Add(new()
            {
                FileName = $"{prefix}file{i}.txt",
                FullPath = filePath,
                SizeBytes = content.Length,
                DirectoryPath = directory
            });
        }

        return files;
    }
}
