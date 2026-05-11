using FileVault.Core.Services;
using FileVault.Data.Models;

namespace FileVault.Tests.Unit;

/// <summary>
/// Unit tests for DuplicateDetectionOptions.Validate() and
/// DuplicateDetectionService filtering / OriginalFile heuristic.
/// P1 items 8-11 from TESTPLAN.md.
/// </summary>
public class DuplicateDetectionOptionsValidateTests
{
    // ── Validate() happy path ─────────────────────────────────────────────────

    [Fact]
    public void Validate_DefaultOptions_ReturnsTrue()
    {
        DuplicateDetectionOptions opts = new();
        bool result = opts.Validate(out string? error);
        Assert.True(result);
        Assert.Null(error);
    }

    // ── SimilarityThreshold ───────────────────────────────────────────────────

    [Fact]
    public void Validate_SimilarityThresholdAbove100_ReturnsFalse()
    {
        DuplicateDetectionOptions opts = new() { SimilarityThreshold = 101 };
        bool result = opts.Validate(out string? error);
        Assert.False(result);
        Assert.NotNull(error);
    }

    [Fact]
    public void Validate_SimilarityThresholdBelow0_ReturnsFalse()
    {
        DuplicateDetectionOptions opts = new() { SimilarityThreshold = -1 };
        bool result = opts.Validate(out string? error);
        Assert.False(result);
        Assert.NotNull(error);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(50)]
    [InlineData(100)]
    public void Validate_SimilarityThresholdAtBoundary_ReturnsTrue(int threshold)
    {
        DuplicateDetectionOptions opts = new() { SimilarityThreshold = threshold };
        bool result = opts.Validate(out string? error);
        Assert.True(result);
        Assert.Null(error);
    }

    // ── MinFileSizeBytes ──────────────────────────────────────────────────────

    [Fact]
    public void Validate_NegativeMinFileSizeBytes_ReturnsFalse()
    {
        DuplicateDetectionOptions opts = new() { MinFileSizeBytes = -1 };
        bool result = opts.Validate(out string? error);
        Assert.False(result);
        Assert.NotNull(error);
    }

    [Fact]
    public void Validate_ZeroMinFileSizeBytes_ReturnsTrue()
    {
        DuplicateDetectionOptions opts = new() { MinFileSizeBytes = 0 };
        bool result = opts.Validate(out string? error);
        Assert.True(result);
        Assert.Null(error);
    }

    // ── LargeDuplicateGroupThreshold ──────────────────────────────────────────

    [Fact]
    public void Validate_LargeDuplicateGroupThresholdOf1_ReturnsFalse()
    {
        DuplicateDetectionOptions opts = new() { LargeDuplicateGroupThreshold = 1 };
        bool result = opts.Validate(out string? error);
        Assert.False(result);
        Assert.NotNull(error);
    }

    [Fact]
    public void Validate_LargeDuplicateGroupThresholdOf2_ReturnsTrue()
    {
        DuplicateDetectionOptions opts = new() { LargeDuplicateGroupThreshold = 2 };
        bool result = opts.Validate(out string? error);
        Assert.True(result);
        Assert.Null(error);
    }

    // ── MaxFileSizeToHash ─────────────────────────────────────────────────────

    [Fact]
    public void Validate_NegativeMaxFileSizeToHash_ReturnsFalse()
    {
        DuplicateDetectionOptions opts = new() { MaxFileSizeToHash = -1 };
        bool result = opts.Validate(out string? error);
        Assert.False(result);
        Assert.NotNull(error);
    }

    [Fact]
    public void Validate_MaxFileSizeLessThanMin_ReturnsFalse()
    {
        DuplicateDetectionOptions opts = new()
        {
            MinFileSizeBytes = 500,
            MaxFileSizeToHash = 100
        };
        bool result = opts.Validate(out string? error);
        Assert.False(result);
        Assert.NotNull(error);
    }

    [Fact]
    public void Validate_MaxFileSizeEqualToMin_ReturnsTrue()
    {
        DuplicateDetectionOptions opts = new()
        {
            MinFileSizeBytes = 100,
            MaxFileSizeToHash = 100
        };
        bool result = opts.Validate(out string? error);
        Assert.True(result);
        Assert.Null(error);
    }

    [Fact]
    public void Validate_ZeroMaxFileSizeToHash_MeansNoLimit_ReturnsTrue()
    {
        // MaxFileSizeToHash=0 means "no limit" — should always pass even with a large MinFileSizeBytes
        DuplicateDetectionOptions opts = new()
        {
            MinFileSizeBytes = 999_999,
            MaxFileSizeToHash = 0
        };
        bool result = opts.Validate(out string? error);
        Assert.True(result);
        Assert.Null(error);
    }
}

/// <summary>
/// Integration tests for DuplicateDetectionService using real temp files.
/// P1 items 10-11 from TESTPLAN.md.
/// </summary>
public class DuplicateDetectionServiceIntegrationTests : IAsyncLifetime
{
    private string _root = string.Empty;
    private readonly DuplicateDetectionService _service = new();

    public Task InitializeAsync()
    {
        _root = Path.Combine(Path.GetTempPath(), $"FV_DupSvc_{Guid.NewGuid()}");
        Directory.CreateDirectory(_root);
        return Task.CompletedTask;
    }

    public Task DisposeAsync()
    {
        try { Directory.Delete(_root, recursive: true); } catch { }
        return Task.CompletedTask;
    }

    // ── helpers ───────────────────────────────────────────────────────────────

    private FileEntry MakeEntry(string fileName, long sizeBytes, DateTime lastModified, string? content = null)
    {
        string fullPath = Path.Combine(_root, fileName);
        File.WriteAllText(fullPath, content ?? new string('x', (int)Math.Min(sizeBytes, 1024)));
        return new FileEntry
        {
            FileName = fileName,
            FullPath = fullPath,
            FileType = Path.GetExtension(fileName),
            SizeBytes = sizeBytes,
            LastModified = lastModified
        };
    }

    // ── MaxFileSizeToHash filtering (P1 item 10) ──────────────────────────────

    [Fact]
    public async Task DetectDuplicates_MaxFileSizeToHash_SkipsOversizedFiles()
    {
        // Arrange — two files with identical content but size > MaxFileSizeToHash
        string content = "DUPLICATE_CONTENT_HERE";
        FileEntry large1 = MakeEntry("large1.txt", 2000, DateTime.UtcNow, content);
        FileEntry large2 = MakeEntry("large2.txt", 2000, DateTime.UtcNow, content);
        List<FileEntry> files = [large1, large2];

        DuplicateDetectionOptions opts = new()
        {
            MaxFileSizeToHash = 1000,  // both files are 2000 bytes — above the limit
            EnableQuickPrefilter = false
        };

        // Act
        List<DuplicateGroup> groups = await _service.DetectDuplicatesAsync(files, opts);

        // Assert — no duplicates found because files were filtered out
        Assert.Empty(groups);
    }

    [Fact]
    public async Task DetectDuplicates_MaxFileSizeToHashZero_NoLimitApplied()
    {
        // Arrange — MaxFileSizeToHash=0 means no limit; identical files should be found
        string content = "IDENTICAL_CONTENT_NO_LIMIT";
        FileEntry f1 = MakeEntry("nolimit1.txt", content.Length, DateTime.UtcNow, content);
        FileEntry f2 = MakeEntry("nolimit2.txt", content.Length, DateTime.UtcNow, content);
        List<FileEntry> files = [f1, f2];

        DuplicateDetectionOptions opts = new()
        {
            MaxFileSizeToHash = 0,
            EnableQuickPrefilter = false
        };

        // Act
        List<DuplicateGroup> groups = await _service.DetectDuplicatesAsync(files, opts);

        // Assert
        Assert.NotEmpty(groups);
        Assert.Single(groups);
        Assert.Equal(2, groups[0].Files.Count);
    }

    // ── OriginalFile heuristic (P1 item 11) ──────────────────────────────────

    [Fact]
    public async Task DetectDuplicates_OriginalFile_ShortestBaseNameWins()
    {
        // Arrange — "img" (3 chars) vs "image-backup" base is "image" (5 chars): "img" wins
        string content = "SAME_IMAGE_BYTES_1234567890";
        DateTime sharedDate = new(2023, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        FileEntry original = MakeEntry("img.jpg", content.Length, sharedDate, content);
        FileEntry duplicate = MakeEntry("image-backup.jpg", content.Length, sharedDate, content);
        List<FileEntry> files = [original, duplicate];

        DuplicateDetectionOptions opts = new() { EnableQuickPrefilter = false };

        // Act
        List<DuplicateGroup> groups = await _service.DetectDuplicatesAsync(files, opts);

        // Assert
        Assert.Single(groups);
        Assert.NotNull(groups[0].OriginalFile);
        Assert.Equal("img.jpg", groups[0].OriginalFile!.FileName);
    }

    [Fact]
    public async Task DetectDuplicates_OriginalFile_EarliestLastModifiedWinsOnBaseNameTie()
    {
        // Arrange — "notes-a" and "notes-b" both have base name "notes" (same length);
        // tie broken by LastModified: the older file is the original.
        string content = "REPORT_CONTENT_SAME_BYTES_12";
        FileEntry newer = MakeEntry("notes-a.docx", content.Length, new DateTime(2024, 6, 1, 0, 0, 0, DateTimeKind.Utc), content);
        FileEntry older = MakeEntry("notes-b.docx", content.Length, new DateTime(2022, 1, 1, 0, 0, 0, DateTimeKind.Utc), content);
        List<FileEntry> files = [newer, older];

        DuplicateDetectionOptions opts = new() { EnableQuickPrefilter = false };

        // Act
        List<DuplicateGroup> groups = await _service.DetectDuplicatesAsync(files, opts);

        // Assert — older file (notes-b, 2022) is the original
        Assert.Single(groups);
        Assert.NotNull(groups[0].OriginalFile);
        Assert.Equal("notes-b.docx", groups[0].OriginalFile!.FileName);
    }
}
