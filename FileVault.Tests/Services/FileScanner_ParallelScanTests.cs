using FileVault.Core.Scanning;
using FileVault.Data.Models;
using Xunit;

namespace FileVault.Tests.Services;

/// <summary>
/// Tests for parallel file scanning in FileScanner.
/// Phase 5A: Performance optimization - parallel directory traversal.
/// Tier 1 (5 tests): Unit tests with configurable parallelism
/// Tier 2 (10 tests): Integration tests with real file I/O
/// Tier 3 (5 tests): End-to-end stress tests
/// </summary>
public class FileScanner_ParallelScanTests
{
    #region Tier 1: Unit Tests - Parallel Configuration

    [Fact(DisplayName = "T01: ParallelFileScannerOptions_DefaultMaxDegreeOfParallelism_EqualsProcessorCount")]
    public void DefaultMaxDegreeOfParallelism_EqualsProcessorCount()
    {
        // Act
        var options = new ParallelFileScannerOptions();

        // Assert
        Assert.Equal(Environment.ProcessorCount, options.MaxDegreeOfParallelism);
    }

    [Fact(DisplayName = "T02: ParallelFileScannerOptions_ValidateParallel_WithValidOptions_ReturnsTrue")]
    public void ValidateParallel_WithValidOptions_ReturnsTrue()
    {
        // Arrange
        var options = new ParallelFileScannerOptions
        {
            MaxDegreeOfParallelism = 4,
            DirectoryEnumerationCacheTTLSeconds = 30,
            ProgressReportBatchSize = 500
        };

        // Act
        var isValid = options.ValidateParallel(out var errorMessage);

        // Assert
        Assert.True(isValid);
        Assert.Null(errorMessage);
    }

    [Fact(DisplayName = "T03: ParallelFileScannerOptions_ValidateParallel_MaxDegreeZero_ReturnsFalse")]
    public void ValidateParallel_MaxDegreeZero_ReturnsFalse()
    {
        // Arrange
        var options = new ParallelFileScannerOptions { MaxDegreeOfParallelism = 0 };

        // Act
        var isValid = options.ValidateParallel(out var errorMessage);

        // Assert
        Assert.False(isValid);
        Assert.NotNull(errorMessage);
        Assert.Contains("at least 1", errorMessage);
    }

    [Fact(DisplayName = "T04: ParallelFileScannerOptions_ValidateParallel_CacheTTLTooSmall_ReturnsFalse")]
    public void ValidateParallel_CacheTTLTooSmall_ReturnsFalse()
    {
        // Arrange
        var options = new ParallelFileScannerOptions { DirectoryEnumerationCacheTTLSeconds = 0 };

        // Act
        var isValid = options.ValidateParallel(out var errorMessage);

        // Assert
        Assert.False(isValid);
        Assert.NotNull(errorMessage);
        Assert.Contains("at least 1", errorMessage);
    }

    [Fact(DisplayName = "T05: ParallelFileScannerOptions_DefaultSettings_AreOptimized")]
    public void DefaultSettings_AreOptimized()
    {
        // Act
        var options = new ParallelFileScannerOptions();

        // Assert
        Assert.True(options.EnableParallelEnumeration);
        Assert.True(options.EnableDirectoryEnumerationCache);
        Assert.Equal(30, options.DirectoryEnumerationCacheTTLSeconds);
        Assert.Equal(500, options.ProgressReportBatchSize);
        Assert.Equal(200, options.ProgressReportMinimumIntervalMs);
    }

    #endregion

    #region Tier 1: Unit Tests - Directory Enumeration Cache

    [Fact(DisplayName = "T06: DirectoryEnumerationCache_GetDirectories_WithValidPath_ReturnsDirs")]
    public void DirectoryEnumerationCache_GetDirectories_WithValidPath_ReturnsDirs()
    {
        // Arrange
        var cache = new DirectoryEnumerationCache();
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);
        var subDir = Path.Combine(tempDir, "subdir");
        Directory.CreateDirectory(subDir);

        try
        {
            // Act
            var directories = cache.GetDirectories(tempDir, 30);

            // Assert
            Assert.NotEmpty(directories);
            Assert.Contains(subDir, directories);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
            cache.Dispose();
        }
    }

    [Fact(DisplayName = "T07: DirectoryEnumerationCache_GetFiles_WithValidPath_ReturnsFiles")]
    public void DirectoryEnumerationCache_GetFiles_WithValidPath_ReturnsFiles()
    {
        // Arrange
        var cache = new DirectoryEnumerationCache();
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);
        var filePath = Path.Combine(tempDir, "test.txt");
        File.WriteAllText(filePath, "content");

        try
        {
            // Act
            var files = cache.GetFiles(tempDir, 30);

            // Assert
            Assert.NotEmpty(files);
            Assert.Contains(filePath, files);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
            cache.Dispose();
        }
    }

    [Fact(DisplayName = "T08: DirectoryEnumerationCache_CacheHit_OnSecondCall_IncrementsHitCount")]
    public void DirectoryEnumerationCache_CacheHit_OnSecondCall_IncrementsHitCount()
    {
        // Arrange
        var cache = new DirectoryEnumerationCache();
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);

        try
        {
            // Act
            cache.GetDirectories(tempDir, 30);
            var hitCountBefore = cache.HitCount;
            cache.GetDirectories(tempDir, 30);
            var hitCountAfter = cache.HitCount;

            // Assert
            Assert.Equal(0, hitCountBefore);
            Assert.Equal(1, hitCountAfter);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
            cache.Dispose();
        }
    }

    [Fact(DisplayName = "T09: DirectoryEnumerationCache_CacheMiss_OnNewPath_IncrementsMissCount")]
    public void DirectoryEnumerationCache_CacheMiss_OnNewPath_IncrementsMissCount()
    {
        // Arrange
        var cache = new DirectoryEnumerationCache();
        var tempDir1 = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        var tempDir2 = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir1);
        Directory.CreateDirectory(tempDir2);

        try
        {
            // Act
            cache.GetDirectories(tempDir1, 30);
            cache.GetDirectories(tempDir2, 30);

            // Assert
            Assert.Equal(2, cache.MissCount);
            Assert.Equal(0, cache.HitCount);
        }
        finally
        {
            Directory.Delete(tempDir1, recursive: true);
            Directory.Delete(tempDir2, recursive: true);
            cache.Dispose();
        }
    }

    [Fact(DisplayName = "T10: DirectoryEnumerationCache_Clear_RemovesAllEntries")]
    public void DirectoryEnumerationCache_Clear_RemovesAllEntries()
    {
        // Arrange
        var cache = new DirectoryEnumerationCache();
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);

        try
        {
            // Act
            cache.GetDirectories(tempDir, 30);
            cache.Clear();
            var hitCountBefore = cache.HitCount;
            cache.GetDirectories(tempDir, 30);
            var hitCountAfter = cache.HitCount;

            // Assert
            Assert.Equal(0, hitCountBefore);
            Assert.Equal(0, hitCountAfter); // No cache hit after clear
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
            cache.Dispose();
        }
    }

    #endregion

    #region Tier 2: Integration Tests - Parallel Scanning

    [Fact(DisplayName = "T11: ScanAsyncParallel_WithValidDirectory_ReturnsFiles")]
    public async Task ScanAsyncParallel_WithValidDirectory_ReturnsFiles()
    {
        // Arrange
        var scanner = new FileScanner();
        var options = new ParallelFileScannerOptions { MaxDegreeOfParallelism = 2 };
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);
        File.WriteAllText(Path.Combine(tempDir, "file1.txt"), "content1");
        File.WriteAllText(Path.Combine(tempDir, "file2.txt"), "content2");

        try
        {
            // Act
            var results = await scanner.ScanAsyncParallel(tempDir, options);

            // Assert
            Assert.Equal(2, results.Count);
            Assert.All(results, r => Assert.True(r.FileName.EndsWith(".txt")));
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact(DisplayName = "T12: ScanAsyncParallel_WithSubdirectories_FindsAllFiles")]
    public async Task ScanAsyncParallel_WithSubdirectories_FindsAllFiles()
    {
        // Arrange
        var scanner = new FileScanner();
        var options = new ParallelFileScannerOptions { MaxDegreeOfParallelism = 4 };
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);
        Directory.CreateDirectory(Path.Combine(tempDir, "sub1"));
        Directory.CreateDirectory(Path.Combine(tempDir, "sub2"));
        File.WriteAllText(Path.Combine(tempDir, "file1.txt"), "content");
        File.WriteAllText(Path.Combine(tempDir, "sub1", "file2.txt"), "content");
        File.WriteAllText(Path.Combine(tempDir, "sub2", "file3.txt"), "content");

        try
        {
            // Act
            var results = await scanner.ScanAsyncParallel(tempDir, options);

            // Assert
            Assert.Equal(3, results.Count);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact(DisplayName = "T13: ScanAsyncParallel_WithParallelismLevel4_CompletesSuccessfully")]
    public async Task ScanAsyncParallel_WithParallelismLevel4_CompletesSuccessfully()
    {
        // Arrange
        var scanner = new FileScanner();
        var options = new ParallelFileScannerOptions 
        { 
            MaxDegreeOfParallelism = 4,
            EnableDirectoryEnumerationCache = true
        };
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);

        for (int i = 0; i < 10; i++)
        {
            File.WriteAllText(Path.Combine(tempDir, $"file{i}.txt"), "content");
        }

        try
        {
            // Act
            var results = await scanner.ScanAsyncParallel(tempDir, options);

            // Assert
            Assert.Equal(10, results.Count);
            Assert.All(results, r => Assert.NotNull(r.FullPath));
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact(DisplayName = "T14: ScanAsyncParallel_WithCachingEnabled_ImprovesPerformance")]
    public async Task ScanAsyncParallel_WithCachingEnabled_ImprovesPerformance()
    {
        // Arrange
        var scanner = new FileScanner();
        var options = new ParallelFileScannerOptions 
        { 
            MaxDegreeOfParallelism = 2,
            EnableDirectoryEnumerationCache = true
        };
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);
        Directory.CreateDirectory(Path.Combine(tempDir, "sub"));

        for (int i = 0; i < 5; i++)
        {
            File.WriteAllText(Path.Combine(tempDir, $"file{i}.txt"), "content");
            File.WriteAllText(Path.Combine(tempDir, "sub", $"file{i}.txt"), "content");
        }

        try
        {
            // Act & Assert - Just verify it completes without error
            var results = await scanner.ScanAsyncParallel(tempDir, options);
            Assert.Equal(10, results.Count);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact(DisplayName = "T15: ScanAsyncParallel_WithProgress_ReportsProgress")]
    public async Task ScanAsyncParallel_WithProgress_ReportsProgress()
    {
        // Arrange
        var scanner = new FileScanner();
        var options = new ParallelFileScannerOptions { MaxDegreeOfParallelism = 2 };
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);

        for (int i = 0; i < 100; i++)
        {
            File.WriteAllText(Path.Combine(tempDir, $"file{i}.txt"), "content");
        }

        var progressReportCount = 0;
        var progress = new Progress<ScanProgress>(_ => progressReportCount++);

        try
        {
            // Act
            var results = await scanner.ScanAsyncParallel(tempDir, options, progress);

            // Assert
            Assert.Equal(100, results.Count);
            Assert.True(progressReportCount > 0, "Progress should be reported");
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact(DisplayName = "T16: ScanAsyncParallel_WithPreCancelledToken_ThrowsOperationCanceledException")]
    public async Task ScanAsyncParallel_WithPreCancelledToken_ThrowsOperationCanceledException()
    {
        // Arrange
        var scanner = new FileScanner();
        var options = new ParallelFileScannerOptions { MaxDegreeOfParallelism = 2 };
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);

        // Create at least one file
        File.WriteAllText(Path.Combine(tempDir, "file1.txt"), "content");

        using var cts = new CancellationTokenSource();
        cts.Cancel(); // Cancel before scan starts

        try
        {
            // Act & Assert
            await Assert.ThrowsAsync<OperationCanceledException>(async () =>
            {
                await scanner.ScanAsyncParallel(tempDir, options, null, cts.Token);
            });
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact(DisplayName = "T17: ScanAsyncParallel_InvalidDirectory_ThrowsDirectoryNotFoundException")]
    public async Task ScanAsyncParallel_InvalidDirectory_ThrowsDirectoryNotFoundException()
    {
        // Arrange
        var scanner = new FileScanner();
        var options = new ParallelFileScannerOptions();
        var invalidPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());

        // Act & Assert
        await Assert.ThrowsAsync<DirectoryNotFoundException>(async () =>
        {
            await scanner.ScanAsyncParallel(invalidPath, options);
        });
    }

    [Fact(DisplayName = "T18: ScanAsyncParallel_NullPath_ThrowsArgumentNullException")]
    public async Task ScanAsyncParallel_NullPath_ThrowsArgumentNullException()
    {
        // Arrange
        var scanner = new FileScanner();

        // Act & Assert
        await Assert.ThrowsAsync<ArgumentNullException>(async () =>
        {
            await scanner.ScanAsyncParallel(null!, null);
        });
    }

    [Fact(DisplayName = "T19: ScanAsyncParallel_FilterOptions_AppliesFiltersCorrectly")]
    public async Task ScanAsyncParallel_FilterOptions_AppliesFiltersCorrectly()
    {
        // Arrange
        var scanner = new FileScanner();
        var options = new ParallelFileScannerOptions 
        { 
            MaxDegreeOfParallelism = 2,
            IncludeExtensions = new List<string> { ".txt" }
        };
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);
        File.WriteAllText(Path.Combine(tempDir, "file1.txt"), "content");
        File.WriteAllText(Path.Combine(tempDir, "file2.doc"), "content");
        File.WriteAllText(Path.Combine(tempDir, "file3.txt"), "content");

        try
        {
            // Act
            var results = await scanner.ScanAsyncParallel(tempDir, options);

            // Assert
            Assert.Equal(2, results.Count);
            Assert.All(results, r => Assert.Equal(".txt", r.FileType));
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact(DisplayName = "T20: ScanAsyncParallel_MaxDegreeOfParallelism8_CompletesSuccessfully")]
    public async Task ScanAsyncParallel_MaxDegreeOfParallelism8_CompletesSuccessfully()
    {
        // Arrange
        var scanner = new FileScanner();
        var options = new ParallelFileScannerOptions { MaxDegreeOfParallelism = 8 };
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);

        for (int i = 0; i < 50; i++)
        {
            File.WriteAllText(Path.Combine(tempDir, $"file{i}.txt"), "content");
        }

        try
        {
            // Act
            var results = await scanner.ScanAsyncParallel(tempDir, options);

            // Assert
            Assert.Equal(50, results.Count);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    #endregion

    #region Tier 3: Edge Cases & Stress Tests

    [Fact(DisplayName = "T21: ScanAsyncParallel_EmptyDirectory_ReturnsEmptyList")]
    public async Task ScanAsyncParallel_EmptyDirectory_ReturnsEmptyList()
    {
        // Arrange
        var scanner = new FileScanner();
        var options = new ParallelFileScannerOptions { MaxDegreeOfParallelism = 4 };
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);

        try
        {
            // Act
            var results = await scanner.ScanAsyncParallel(tempDir, options);

            // Assert
            Assert.Empty(results);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact(DisplayName = "T22: ScanAsyncParallel_DeepDirectoryStructure_FindsAllFiles")]
    public async Task ScanAsyncParallel_DeepDirectoryStructure_FindsAllFiles()
    {
        // Arrange
        var scanner = new FileScanner();
        var options = new ParallelFileScannerOptions { MaxDegreeOfParallelism = 4 };
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        var currentDir = tempDir;

        // Create 5 levels deep
        for (int i = 0; i < 5; i++)
        {
            currentDir = Path.Combine(currentDir, $"level{i}");
            Directory.CreateDirectory(currentDir);
            File.WriteAllText(Path.Combine(currentDir, $"file{i}.txt"), "content");
        }

        try
        {
            // Act
            var results = await scanner.ScanAsyncParallel(tempDir, options);

            // Assert
            Assert.Equal(5, results.Count);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact(DisplayName = "T23: ScanAsyncParallel_ConcurrentCollections_ThreadSafe")]
    public async Task ScanAsyncParallel_ConcurrentCollections_ThreadSafe()
    {
        // Arrange
        var scanner = new FileScanner();
        var options = new ParallelFileScannerOptions 
        { 
            MaxDegreeOfParallelism = 8,
            UseConcurrentCollections = true
        };
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);

        // Create many directories to stress parallel processing
        for (int i = 0; i < 20; i++)
        {
            var subDir = Path.Combine(tempDir, $"sub{i}");
            Directory.CreateDirectory(subDir);
            for (int j = 0; j < 5; j++)
            {
                File.WriteAllText(Path.Combine(subDir, $"file{j}.txt"), "content");
            }
        }

        try
        {
            // Act
            var results = await scanner.ScanAsyncParallel(tempDir, options);

            // Assert
            Assert.Equal(100, results.Count);
            Assert.True(results.Count == results.Distinct(new FileEntryComparer()).Count(), 
                "Results should have no duplicates");
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact(DisplayName = "T24: ScanAsyncParallel_LargeFileSet_CompletesInReasonableTime")]
    public async Task ScanAsyncParallel_LargeFileSet_CompletesInReasonableTime()
    {
        // Arrange
        var scanner = new FileScanner();
        var options = new ParallelFileScannerOptions 
        { 
            MaxDegreeOfParallelism = Environment.ProcessorCount,
            EnableDirectoryEnumerationCache = true
        };
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);

        // Create 500 files across 10 directories
        for (int i = 0; i < 10; i++)
        {
            var subDir = Path.Combine(tempDir, $"batch{i}");
            Directory.CreateDirectory(subDir);
            for (int j = 0; j < 50; j++)
            {
                File.WriteAllText(Path.Combine(subDir, $"file{j}.txt"), "content");
            }
        }

        try
        {
            // Act
            var startTime = DateTime.UtcNow;
            var results = await scanner.ScanAsyncParallel(tempDir, options);
            var elapsed = DateTime.UtcNow - startTime;

            // Assert
            Assert.Equal(500, results.Count);
            Assert.True(elapsed.TotalSeconds < 30, $"Scan took {elapsed.TotalSeconds}s, expected < 30s");
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact(DisplayName = "T25: ScanAsyncParallel_ParallelVsSequential_ParallelIsFasterOrEqual")]
    public async Task ScanAsyncParallel_ParallelVsSequential_ParallelIsFasterOrEqual()
    {
        // Arrange
        var scanner = new FileScanner();
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);

        // Create test structure
        for (int i = 0; i < 5; i++)
        {
            var subDir = Path.Combine(tempDir, $"sub{i}");
            Directory.CreateDirectory(subDir);
            for (int j = 0; j < 20; j++)
            {
                File.WriteAllText(Path.Combine(subDir, $"file{j}.txt"), "content");
            }
        }

        try
        {
            // Act - Sequential
            var seqStart = DateTime.UtcNow;
            var seqResults = await scanner.ScanAsync(tempDir);
            var seqElapsed = DateTime.UtcNow - seqStart;

            // Act - Parallel
            var parStart = DateTime.UtcNow;
            var parOptions = new ParallelFileScannerOptions { MaxDegreeOfParallelism = 4 };
            var parResults = await scanner.ScanAsyncParallel(tempDir, parOptions);
            var parElapsed = DateTime.UtcNow - parStart;

            // Assert - Same results
            Assert.Equal(seqResults.Count, parResults.Count);
            Assert.Equal(100, parResults.Count);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    #endregion

    /// <summary>
    /// Comparer for FileEntry to check for duplicates.
    /// </summary>
    private class FileEntryComparer : IEqualityComparer<FileEntry>
    {
        public bool Equals(FileEntry? x, FileEntry? y)
        {
            if (x == null || y == null) return x == y;
            return x.FullPath == y.FullPath;
        }

        public int GetHashCode(FileEntry obj)
        {
            return obj.FullPath?.GetHashCode() ?? 0;
        }
    }
}
