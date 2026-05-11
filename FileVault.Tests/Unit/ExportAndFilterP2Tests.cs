using FileVault.Core.Services;
using FileVault.Data.Models;
using System.Text.Json;

namespace FileVault.Tests.Unit;

/// <summary>
/// P2 ExportService edge-case tests — items 23-24 from TESTPLAN.md.
/// CSV field escaping and deduplicated library file count.
/// </summary>
public class ExportServiceP2Tests : IAsyncLifetime
{
    private readonly ExportService _sut = new();
    private string _sourceRoot = string.Empty;
    private string _destRoot = string.Empty;

    public Task InitializeAsync()
    {
        _sourceRoot = Path.Combine(Path.GetTempPath(), $"FV_ExpSrc_{Guid.NewGuid()}");
        _destRoot = Path.Combine(Path.GetTempPath(), $"FV_ExpDst_{Guid.NewGuid()}");
        Directory.CreateDirectory(_sourceRoot);
        Directory.CreateDirectory(_destRoot);
        return Task.CompletedTask;
    }

    public Task DisposeAsync()
    {
        try { Directory.Delete(_sourceRoot, recursive: true); } catch { }
        try { Directory.Delete(_destRoot, recursive: true); } catch { }
        return Task.CompletedTask;
    }

    // ── helpers ───────────────────────────────────────────────────────────────

    private FileEntry MakeRealFile(string fileName, string content = "x")
    {
        string fullPath = Path.Combine(_sourceRoot, fileName);
        File.WriteAllText(fullPath, content);
        return new FileEntry
        {
            FileName = fileName,
            FullPath = fullPath,
            FileType = Path.GetExtension(fileName),
            DirectoryPath = _sourceRoot,
            SizeBytes = content.Length,
            LastModified = DateTime.UtcNow
        };
    }

    private static FileEntry MakeVirtualFile(string name, long size = 1024) => new()
    {
        FileName = name,
        FullPath = $@"C:\VirtualDir\{name}",
        FileType = Path.GetExtension(name),
        DirectoryPath = @"C:\VirtualDir",
        SizeBytes = size,
        LastModified = DateTime.UtcNow
    };

    // ── P2 item 23: CSV escaping when FullPath contains a comma ──────────────

    [Fact]
    public async Task ExportToCsv_PathContainsComma_FieldIsQuoted()
    {
        // Arrange — virtual file with a comma in the path (no real file needed)
        List<FileEntry> files =
        [
            new FileEntry
            {
                FileName = "report.txt",
                FullPath = @"C:\Users\Rob, Mann\report.txt",
                FileType = ".txt",
                DirectoryPath = @"C:\Users\Rob, Mann",
                SizeBytes = 100,
                LastModified = DateTime.UtcNow
            }
        ];

        string outputPath = Path.Combine(_sourceRoot, "out.csv");

        // Act
        await _sut.ExportToCsvAsync(files, outputPath);

        // Assert — the CSV line contains a quoted field wrapping the comma path
        string csv = await File.ReadAllTextAsync(outputPath);
        Assert.Contains("\"C:\\Users\\Rob, Mann\\report.txt\"", csv);
    }

    [Fact]
    public async Task ExportToCsv_PathContainsDoubleQuote_FieldIsEscapedAndQuoted()
    {
        List<FileEntry> files =
        [
            new FileEntry
            {
                FileName = "say\"hello\".txt",
                FullPath = @"C:\Files\say""hello"".txt",
                FileType = ".txt",
                DirectoryPath = @"C:\Files",
                SizeBytes = 50,
                LastModified = DateTime.UtcNow
            }
        ];

        string outputPath = Path.Combine(_sourceRoot, "out_quotes.csv");
        await _sut.ExportToCsvAsync(files, outputPath);

        string csv = await File.ReadAllTextAsync(outputPath);
        // Embedded double-quotes should be escaped as "" inside a quoted field
        Assert.Contains("\"\"", csv);
    }

    [Fact]
    public async Task ExportToCsv_PlainPath_FieldIsNotQuoted()
    {
        List<FileEntry> files =
        [
            new FileEntry
            {
                FileName = "plain.txt",
                FullPath = @"C:\Files\plain.txt",
                FileType = ".txt",
                DirectoryPath = @"C:\Files",
                SizeBytes = 50,
                LastModified = DateTime.UtcNow
            }
        ];

        string outputPath = Path.Combine(_sourceRoot, "out_plain.csv");
        await _sut.ExportToCsvAsync(files, outputPath);

        string csv = await File.ReadAllTextAsync(outputPath);
        // No commas or quotes in path — field should NOT be wrapped in quotes
        string dataLine = csv.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
                             .Skip(1) // skip header
                             .First();
        Assert.Contains(@"C:\Files\plain.txt", dataLine);
        Assert.DoesNotContain("\"C:\\Files\\plain.txt\"", dataLine);
    }

    // ── P2 item 24: ExportDeduplicatedLibrary produces originals + non-duplicates ──

    [Fact]
    public async Task ExportDeduplicatedLibrary_ProducesOriginalsAndUniqueFiles()
    {
        // Arrange: 4 files — 1 unique, 1 original, 2 duplicates
        // Expected output: unique + original = 2 files copied
        FileEntry unique = MakeRealFile("unique.txt", "UNIQUE_CONTENT_ONLY_HERE");
        FileEntry original = MakeRealFile("original.txt", "SAME_CONTENT_DUPLICATE");
        FileEntry dup1 = MakeRealFile("dup1.txt", "SAME_CONTENT_DUPLICATE");
        FileEntry dup2 = MakeRealFile("dup2.txt", "SAME_CONTENT_DUPLICATE");

        DuplicateGroup group = new()
        {
            OriginalFile = original,
            Files = [original, dup1, dup2]
        };

        List<FileEntry> allFiles = [unique, original, dup1, dup2];
        List<DuplicateGroup> groups = [group];

        // Act
        await _sut.ExportDeduplicatedLibraryToFolderAsync(
            allFiles, groups, _sourceRoot, _destRoot);

        // Assert: only unique.txt and original.txt copied
        string[] copiedFiles = Directory.GetFiles(_destRoot, "*", SearchOption.AllDirectories);
        Assert.Equal(2, copiedFiles.Length);
        Assert.Contains(copiedFiles, f => Path.GetFileName(f) == "unique.txt");
        Assert.Contains(copiedFiles, f => Path.GetFileName(f) == "original.txt");
    }

    [Fact]
    public async Task ExportDeduplicatedLibrary_NoDuplicates_CopiesAllFiles()
    {
        // Arrange: 3 unique files — no duplicate groups
        FileEntry f1 = MakeRealFile("a.txt", "AAA");
        FileEntry f2 = MakeRealFile("b.txt", "BBB");
        FileEntry f3 = MakeRealFile("c.txt", "CCC");

        List<FileEntry> allFiles = [f1, f2, f3];
        List<DuplicateGroup> groups = [];

        // Act
        await _sut.ExportDeduplicatedLibraryToFolderAsync(
            allFiles, groups, _sourceRoot, _destRoot);

        // Assert: all 3 files copied
        string[] copiedFiles = Directory.GetFiles(_destRoot, "*", SearchOption.AllDirectories);
        Assert.Equal(3, copiedFiles.Length);
    }
}

/// <summary>
/// P2 FilterService edge-case tests — items 21-22 from TESTPLAN.md.
/// Conflicting CloudFilesOnly + LocalFilesOnly, and LocalFilesOnly filtering.
/// </summary>
public class FilterServiceP2Tests
{
    private readonly IFilterService _service = new FilterService();

    private static FileEntry MakeFile(string name, bool isCloud) => new()
    {
        FileName = name,
        FullPath = $@"C:\Test\{name}",
        FileType = ".txt",
        SizeBytes = 100,
        IsCloudFile = isCloud,
        IsOnDisk = !isCloud
    };

    // ── P2 item 21: CloudFilesOnly + LocalFilesOnly throws ArgumentException ──

    [Fact]
    public async Task ApplyFilters_CloudOnlyAndLocalOnlyBothTrue_ThrowsArgumentException()
    {
        List<FileEntry> files = [MakeFile("a.txt", isCloud: true), MakeFile("b.txt", isCloud: false)];
        FilterCriteria criteria = new() { CloudFilesOnly = true, LocalFilesOnly = true };

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.ApplyFiltersAsync(files, criteria));
    }

    // ── P2 item 22: LocalFilesOnly excludes cloud files ───────────────────────

    [Fact]
    public async Task ApplyFilters_LocalFilesOnly_ExcludesCloudFiles()
    {
        List<FileEntry> files =
        [
            MakeFile("local.txt", isCloud: false),
            MakeFile("cloud.txt", isCloud: true)
        ];
        FilterCriteria criteria = new() { LocalFilesOnly = true };

        List<FileEntry> result = await _service.ApplyFiltersAsync(files, criteria);

        Assert.Single(result);
        Assert.Equal("local.txt", result[0].FileName);
    }

    [Fact]
    public async Task ApplyFilters_CloudFilesOnly_ExcludesLocalFiles()
    {
        List<FileEntry> files =
        [
            MakeFile("local.txt", isCloud: false),
            MakeFile("cloud.txt", isCloud: true)
        ];
        FilterCriteria criteria = new() { CloudFilesOnly = true };

        List<FileEntry> result = await _service.ApplyFiltersAsync(files, criteria);

        Assert.Single(result);
        Assert.Equal("cloud.txt", result[0].FileName);
    }
}
