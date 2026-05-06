using FileVault.Core.Services;
using FileVault.Data.Models;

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
        _ = Directory.CreateDirectory(_testDirectory);
    }

    public void Dispose()
    {
        if (Directory.Exists(_testDirectory))
        {
            Directory.Delete(_testDirectory, true);
        }
    }

    /// <summary>
    /// Test: Empty collection returns no duplicates.
    /// </summary>
    [Fact]
    public async Task DetectDuplicatesAsync_EmptyCollection_ReturnsEmpty()
    {
        // Arrange
        List<FileEntry> files = [];

        // Act
        List<DuplicateGroup> result = await _service.DetectDuplicatesAsync(files);

        // Assert
        Assert.Empty(result);
    }

    [Fact]
    public async Task DetectDuplicatesAsync_QuickPrefilterWithCloudIgnore_ReturnsMetadataCandidatesWithoutFullConfirmation()
    {
        FileEntry file1 = CreateFileEntry("cloud1.txt", 100);
        file1.IsCloudFile = true;
        FileEntry file2 = CreateFileEntry("cloud2.txt", 100);
        file2.IsCloudFile = true;

        List<FileEntry> files = [file1, file2];

        DuplicateDetectionOptions options = new()
        {
            EnableQuickPrefilter = true,
            IgnoreCloudFiles = true
        };

        List<DuplicateGroup> result = await _service.DetectDuplicatesAsync(files, options);

        _ = Assert.Single(result);
        Assert.True(result[0].IsQuickPrefilterCandidate);
        Assert.False(result[0].IsFullyConfirmed);
        Assert.Equal(2, result[0].Files.Count);
    }

    [Fact]
    public async Task DetectDuplicatesAsync_FullIdentification_SetsFullyConfirmed()
    {
        string file1 = Path.Combine(_testDirectory, "full1.txt");
        string file2 = Path.Combine(_testDirectory, "full2.txt");
        const string content = "full duplicate content";
        File.WriteAllText(file1, content);
        File.WriteAllText(file2, content);

        List<FileEntry> files =
        [
            new() { FileName = "full1.txt", FullPath = file1, SizeBytes = content.Length, DirectoryPath = _testDirectory },
            new() { FileName = "full2.txt", FullPath = file2, SizeBytes = content.Length, DirectoryPath = _testDirectory }
        ];

        DuplicateDetectionOptions options = new()
        {
            EnableQuickPrefilter = true,
            IgnoreCloudFiles = false
        };

        List<DuplicateGroup> result = await _service.DetectDuplicatesAsync(files, options);

        _ = Assert.Single(result);
        Assert.True(result[0].IsQuickPrefilterCandidate);
        Assert.True(result[0].IsFullyConfirmed);
    }

    /// <summary>
    /// Test: Single file returns no duplicates.
    /// </summary>
    [Fact]
    public async Task DetectDuplicatesAsync_SingleFile_ReturnsEmpty()
    {
        // Arrange
        List<FileEntry> files =
        [
            CreateFileEntry("file1.txt")
        ];

        // Act
        List<DuplicateGroup> result = await _service.DetectDuplicatesAsync(files);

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
        List<FileEntry> files =
        [
            CreateFileEntry("file1.txt", 100),
            CreateFileEntry("file2.txt", 200),
            CreateFileEntry("file3.txt", 300)
        ];

        // Act
        List<DuplicateGroup> result = await _service.DetectDuplicatesAsync(files);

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
        string file1 = Path.Combine(_testDirectory, "file1.txt");
        string file2 = Path.Combine(_testDirectory, "file2.txt");

        File.WriteAllText(file1, "Content A");
        File.WriteAllText(file2, "Content B");

        List<FileEntry> files =
        [
            new() { FileName = "file1.txt", FullPath = file1, SizeBytes = 9 },
            new() { FileName = "file2.txt", FullPath = file2, SizeBytes = 9 }
        ];

        // Act
        List<DuplicateGroup> result = await _service.DetectDuplicatesAsync(files);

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
        string file1 = Path.Combine(_testDirectory, "file1.txt");
        string file2 = Path.Combine(_testDirectory, "file2.txt");
        string content = "Identical Content";

        File.WriteAllText(file1, content);
        File.WriteAllText(file2, content);

        List<FileEntry> files =
        [
            new() { FileName = "file1.txt", FullPath = file1, SizeBytes = content.Length },
            new() { FileName = "file2.txt", FullPath = file2, SizeBytes = content.Length }
        ];

        // Act
        List<DuplicateGroup> result = await _service.DetectDuplicatesAsync(files);

        // Assert
        _ = Assert.Single(result);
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
        string content = "Identical Content";
        List<FileEntry> files = CreateIdenticalFiles(_testDirectory, 3, content);

        // Act
        List<DuplicateGroup> result = await _service.DetectDuplicatesAsync(files);

        // Assert
        _ = Assert.Single(result);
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
        List<FileEntry> files = [];

        // Group 1: 2 identical files (content A)
        string contentA = "Content A";
        files.AddRange(CreateIdenticalFiles(_testDirectory, 2, contentA, "groupA_"));

        // Group 2: 3 identical files (content B)
        string contentB = "Content B Different";
        files.AddRange(CreateIdenticalFiles(_testDirectory, 3, contentB, "groupB_"));

        // Non-duplicate
        string fileNoDup = Path.Combine(_testDirectory, "noduplicate.txt");
        File.WriteAllText(fileNoDup, "Unique");
        files.Add(new() { FileName = "noduplicate.txt", FullPath = fileNoDup, SizeBytes = 6 });

        // Act
        List<DuplicateGroup> result = await _service.DetectDuplicatesAsync(files);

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
        string content = "Identical Content";
        string file1 = Path.Combine(_testDirectory, "file1.txt");
        string file2 = Path.Combine(_testDirectory, "nonexistent.txt");

        File.WriteAllText(file1, content);

        List<FileEntry> files =
        [
            new() { FileName = "file1.txt", FullPath = file1, SizeBytes = content.Length },
            new() { FileName = "nonexistent.txt", FullPath = file2, SizeBytes = content.Length }
        ];

        // Act
        List<DuplicateGroup> result = await _service.DetectDuplicatesAsync(files);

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
        List<FileEntry> files = CreateIdenticalFiles(_testDirectory, 3, "Content");
        List<DuplicateDetectionProgressInfo> progressReports = [];
        Progress<DuplicateDetectionProgressInfo> progress = new(p => progressReports.Add(p));

        // Act
        List<DuplicateGroup> result = await _service.DetectDuplicatesAsync(files, null, progress);

        // Assert
        Assert.NotEmpty(progressReports);
        Assert.Contains(progressReports, p => p.Percentage is > 0 and < 100);
        Assert.Contains(progressReports, p => p.Percentage == 100);
    }

    /// <summary>
    /// Test: Cancellation token is respected.
    /// </summary>
    [Fact]
    public async Task DetectDuplicatesAsync_WithCancellation_ThrowsOperationCanceledException()
    {
        // Arrange
        List<FileEntry> files = CreateIdenticalFiles(_testDirectory, 10, "Content");
        CancellationTokenSource cts = new();
        cts.Cancel();

        // Act & Assert
        _ = await Assert.ThrowsAsync<OperationCanceledException>(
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
        string filePath = Path.Combine(_testDirectory, "test.txt");
        File.WriteAllText(filePath, "Test Content");

        // Act
        string hash1 = await _service.CalculateFileHashAsync(filePath);
        string hash2 = await _service.CalculateFileHashAsync(filePath);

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
        string file1 = Path.Combine(_testDirectory, "file1.txt");
        string file2 = Path.Combine(_testDirectory, "file2.txt");
        File.WriteAllText(file1, "Content A");
        File.WriteAllText(file2, "Content B");

        // Act
        string hash1 = await _service.CalculateFileHashAsync(file1);
        string hash2 = await _service.CalculateFileHashAsync(file2);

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
        string filePath = Path.Combine(_testDirectory, "nonexistent.txt");

        // Act & Assert
        _ = await Assert.ThrowsAsync<FileNotFoundException>(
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
        List<DuplicateGroup> groups = [];

        // Act
        DuplicateStatistics stats = _service.GetDuplicateStatistics(groups);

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
        List<DuplicateGroup> groups =
        [
            new()
            {
                FileHash = "hash1",
                FileSizeBytes = 1000,
                Files =
                [
                    new() { FileName = "file1.txt" },
                    new() { FileName = "file2.txt" },
                    new() { FileName = "file3.txt" }
                ]
            },
            new()
            {
                FileHash = "hash2",
                FileSizeBytes = 2000,
                Files =
                [
                    new() { FileName = "file4.txt" },
                    new() { FileName = "file5.txt" }
                ]
            }
        ];

        // Act
        DuplicateStatistics stats = _service.GetDuplicateStatistics(groups);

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
        DuplicateStatistics stats = new() { TotalWastedSpaceBytes = bytes };

        // Act
        string formatted = stats.FormattedWastedSpace;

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

    /// <summary>
    /// <summary>
    /// Test: Original file is identified by shortest base file name (no suffixes).
    /// </summary>
    [Fact]
    public async Task DetectDuplicatesAsync_MultipleFilesWithSuffixes_IdentifiesShortestBaseNameAsOriginal()
    {
        // Arrange
        string content = "duplicate content";
        string fileOriginal = Path.Combine(_testDirectory, "file.txt");
        string fileCopy = Path.Combine(_testDirectory, "file-copy.txt");
        string fileAsdf = Path.Combine(_testDirectory, "file-asdf.txt");
        File.WriteAllText(fileOriginal, content);
        File.WriteAllText(fileCopy, content);
        File.WriteAllText(fileAsdf, content);
        List<FileEntry> files =
        [
            new() { Id = 1, FileName = "file.txt", FullPath = fileOriginal, SizeBytes = content.Length, DirectoryPath = _testDirectory, LastModified = DateTime.UtcNow.AddMinutes(-10) },
            new() { Id = 2, FileName = "file-copy.txt", FullPath = fileCopy, SizeBytes = content.Length, DirectoryPath = _testDirectory, LastModified = DateTime.UtcNow.AddMinutes(-5) },
            new() { Id = 3, FileName = "file-asdf.txt", FullPath = fileAsdf, SizeBytes = content.Length, DirectoryPath = _testDirectory, LastModified = DateTime.UtcNow.AddMinutes(-1) }
        ];
        // Act
        List<DuplicateGroup> duplicates = await _service.DetectDuplicatesAsync(files);
        // Assert
        _ = Assert.Single(duplicates);
        Assert.NotNull(duplicates[0].OriginalFile);
        Assert.Equal("file.txt", duplicates[0].OriginalFile!.FileName);
        Assert.Equal(3, duplicates[0].Files.Count);
        Assert.Equal(2, duplicates[0].DuplicateFiles.Count);
    }

    /// <summary>
    /// Test: OriginalFile property is set for all duplicate groups.
    /// </summary>
    [Fact]
    public async Task DetectDuplicatesAsync_WithDuplicates_SetsOriginalFileForAllGroups()
    {
        // Arrange
        List<FileEntry> files = CreateIdenticalFiles(_testDirectory, 3, "test content");

        // Act
        List<DuplicateGroup> duplicates = await _service.DetectDuplicatesAsync(files);

        // Assert
        _ = Assert.Single(duplicates);
        Assert.True(duplicates[0].HasIdentifiedOriginal);
        Assert.NotNull(duplicates[0].OriginalFile);
    }

    /// <summary>
    /// Test: DuplicateFiles list excludes the original file.
    /// </summary>
    [Fact]
    public async Task DetectDuplicatesAsync_WithDuplicates_DuplicateFilesExcludesOriginal()
    {
        // Arrange
        string file1Path = Path.Combine(_testDirectory, "file1.txt");
        string file2Path = Path.Combine(_testDirectory, "file2.txt");
        string file3Path = Path.Combine(_testDirectory, "file3.txt");
        string file4Path = Path.Combine(_testDirectory, "file4.txt");
        const string content = "content";

        File.WriteAllText(file1Path, content);
        File.WriteAllText(file2Path, content);
        File.WriteAllText(file3Path, content);
        File.WriteAllText(file4Path, content);

        List<FileEntry> files =
        [
            new() { Id = 1, FileName = "file1.txt", FullPath = file1Path, SizeBytes = content.Length, DirectoryPath = _testDirectory },
            new() { Id = 2, FileName = "file2.txt", FullPath = file2Path, SizeBytes = content.Length, DirectoryPath = _testDirectory },
            new() { Id = 3, FileName = "file3.txt", FullPath = file3Path, SizeBytes = content.Length, DirectoryPath = _testDirectory },
            new() { Id = 4, FileName = "file4.txt", FullPath = file4Path, SizeBytes = content.Length, DirectoryPath = _testDirectory }
        ];

        // Act
        List<DuplicateGroup> duplicates = await _service.DetectDuplicatesAsync(files);

        // Assert
        _ = Assert.Single(duplicates);
        DuplicateGroup group = duplicates[0];

        Assert.Equal(4, group.Files.Count);
        Assert.Equal(3, group.DuplicateFiles.Count);
        Assert.DoesNotContain(group.OriginalFile, group.DuplicateFiles);
    }

    /// <summary>
    /// Test: Original file uses alphabetical order when dates are identical.
    /// </summary>
    [Fact]
    public async Task DetectDuplicatesAsync_SameDateFiles_UsesAlphabeticalOrder()
    {
        // Arrange
        string file1Path = Path.Combine(_testDirectory, "z_file.txt");
        string file2Path = Path.Combine(_testDirectory, "a_file.txt");
        const string content = "content";

        File.WriteAllText(file1Path, content);
        File.WriteAllText(file2Path, content);

        DateTime sameTime = DateTime.UtcNow;
        File.SetLastWriteTimeUtc(file1Path, sameTime);
        File.SetLastWriteTimeUtc(file2Path, sameTime);

        // Create in alphabetical order so a_file is added first to group
        List<FileEntry> files =
        [
            new() { Id = 2, FileName = "a_file.txt", FullPath = file2Path, SizeBytes = content.Length, DirectoryPath = _testDirectory, LastModified = sameTime },
            new() { Id = 1, FileName = "z_file.txt", FullPath = file1Path, SizeBytes = content.Length, DirectoryPath = _testDirectory, LastModified = sameTime }
        ];

        // Act
        List<DuplicateGroup> duplicates = await _service.DetectDuplicatesAsync(files);

        // Assert
        _ = Assert.Single(duplicates);
        // Original should be a_file since it comes first alphabetically (and both have same date)
        Assert.Equal("a_file.txt", duplicates[0].OriginalFile!.FileName);
    }

    /// <summary>
    /// Test: Multiple duplicate groups each have correct original identified.
    /// </summary>
    [Fact]
    public async Task DetectDuplicatesAsync_MultipleDuplicateGroups_IdentifiesOriginalForEach()
    {
        // Arrange
        List<FileEntry> group1Files = CreateIdenticalFiles(_testDirectory, 2, "content1", "group1_");
        List<FileEntry> group2Files = CreateIdenticalFiles(_testDirectory, 3, "content2", "group2_");
        List<FileEntry> allFiles = group1Files.Concat(group2Files).ToList();

        // Act
        List<DuplicateGroup> duplicates = await _service.DetectDuplicatesAsync(allFiles);

        // Assert
        Assert.Equal(2, duplicates.Count);

        foreach (DuplicateGroup group in duplicates)
        {
            Assert.NotNull(group.OriginalFile);
            Assert.True(group.HasIdentifiedOriginal);
            Assert.Contains(group.OriginalFile, group.Files);
            Assert.DoesNotContain(group.OriginalFile, group.DuplicateFiles);
        }
    }

    // Helper methods

    private List<FileEntry> CreateIdenticalFiles(
        string directory,
        int count,
        string content,
        string prefix = "")
    {
        List<FileEntry> files = [];

        for (int i = 0; i < count; i++)
        {
            string filePath = Path.Combine(directory, $"{prefix}file{i}.txt");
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

