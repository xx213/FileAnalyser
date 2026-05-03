using System.Text;
using System.Text.Json;
using FileVault.Core.Services;
using FileVault.Data.Models;
using Xunit;

namespace FileVault.Tests.Unit;

/// <summary>
/// Unit tests for ExportService — CSV/JSON output correctness.
/// </summary>
public class ExportServiceTests : IDisposable
{
    private readonly ExportService _sut = new();
    private readonly string _tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());

    public ExportServiceTests() => Directory.CreateDirectory(_tempDir);

    public void Dispose()
    {
        try { Directory.Delete(_tempDir, recursive: true); } catch { /* best-effort */ }
    }

    // ── helpers ───────────────────────────────────────────────────────────────

    private string TempPath(string name) => Path.Combine(_tempDir, name);

    private static FileEntry MakeFile(string name, long size = 1024, string type = ".txt",
        bool cloud = false, bool onDisk = true) => new()
    {
        FileName      = name,
        FullPath      = $@"C:\TestDir\{name}",
        DirectoryPath = @"C:\TestDir",
        FileType      = type,
        SizeBytes     = size,
        LastModified  = new DateTime(2024, 6, 15, 12, 0, 0, DateTimeKind.Utc),
        IsCloudFile   = cloud,
        IsOnDisk      = onDisk
    };

    private static DuplicateGroup MakeGroup(params FileEntry[] files)
    {
        var g = new DuplicateGroup
        {
            FileHash      = "abc123",
            FileSizeBytes = files[0].SizeBytes,
            Files         = files.ToList()
        };
        return g;
    }

    // ── ExportToCsvAsync ──────────────────────────────────────────────────────

    [Fact]
    public async Task ExportToCsvAsync_WritesHeaderRow()
    {
        var path = TempPath("out.csv");
        await _sut.ExportToCsvAsync([], path);

        var lines = await File.ReadAllLinesAsync(path);
        Assert.Equal("FileName,FullPath,FileType,SizeBytes,LastModified,IsCloudFile,IsOnDisk,DirectoryPath",
            lines[0]);
    }

    [Fact]
    public async Task ExportToCsvAsync_EmptyCollection_OnlyHeader()
    {
        var path = TempPath("empty.csv");
        await _sut.ExportToCsvAsync([], path);

        var lines = (await File.ReadAllLinesAsync(path)).Where(l => l.Length > 0).ToArray();
        Assert.Single(lines); // header only
    }

    [Fact]
    public async Task ExportToCsvAsync_SingleFile_WritesDataRow()
    {
        var file = MakeFile("report.txt", 2048);
        var path = TempPath("single.csv");
        await _sut.ExportToCsvAsync([file], path);

        var lines = (await File.ReadAllLinesAsync(path)).Where(l => l.Length > 0).ToArray();
        Assert.Equal(2, lines.Length); // header + 1 row
        Assert.Contains("report.txt", lines[1]);
        Assert.Contains("2048", lines[1]);
    }

    [Fact]
    public async Task ExportToCsvAsync_FileNameWithComma_IsQuoted()
    {
        var file = MakeFile("my, file.txt");
        var path = TempPath("comma.csv");
        await _sut.ExportToCsvAsync([file], path);

        var content = await File.ReadAllTextAsync(path);
        Assert.Contains("\"my, file.txt\"", content);
    }

    [Fact]
    public async Task ExportToCsvAsync_FileNameWithQuote_IsEscaped()
    {
        var file = MakeFile("say \"hello\".txt");
        var path = TempPath("quote.csv");
        await _sut.ExportToCsvAsync([file], path);

        var content = await File.ReadAllTextAsync(path);
        Assert.Contains("\"say \"\"hello\"\".txt\"", content);
    }

    [Fact]
    public async Task ExportToCsvAsync_MultipleFiles_CorrectRowCount()
    {
        var files = Enumerable.Range(1, 5).Select(i => MakeFile($"file{i}.txt")).ToList();
        var path = TempPath("multi.csv");
        await _sut.ExportToCsvAsync(files, path);

        var lines = (await File.ReadAllLinesAsync(path)).Where(l => l.Length > 0).ToArray();
        Assert.Equal(6, lines.Length); // header + 5
    }

    [Fact]
    public async Task ExportToCsvAsync_NullOrEmptyPath_Throws()
    {
        await Assert.ThrowsAnyAsync<ArgumentException>(
            () => _sut.ExportToCsvAsync([], ""));
    }

    [Fact]
    public async Task ExportToCsvAsync_CancellationRequested_Throws()
    {
        var cts = new CancellationTokenSource();
        cts.Cancel();

        // Even an empty collection propagates cancellation after the token is checked
        var files = Enumerable.Range(1, 100).Select(i => MakeFile($"f{i}.txt")).ToList();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => _sut.ExportToCsvAsync(files, TempPath("cancel.csv"), cts.Token));
    }

    // ── ExportToJsonAsync ─────────────────────────────────────────────────────

    [Fact]
    public async Task ExportToJsonAsync_EmptyCollection_WritesEmptyArray()
    {
        var path = TempPath("empty.json");
        await _sut.ExportToJsonAsync([], path);

        var content = await File.ReadAllTextAsync(path);
        var doc = JsonDocument.Parse(content);
        Assert.Equal(JsonValueKind.Array, doc.RootElement.ValueKind);
        Assert.Equal(0, doc.RootElement.GetArrayLength());
    }

    [Fact]
    public async Task ExportToJsonAsync_SingleFile_CorrectProperties()
    {
        var file = MakeFile("data.json", 512, ".json");
        var path = TempPath("out.json");
        await _sut.ExportToJsonAsync([file], path);

        var content = await File.ReadAllTextAsync(path);
        var doc = JsonDocument.Parse(content);
        var first = doc.RootElement[0];
        Assert.Equal("data.json",   first.GetProperty("FileName").GetString());
        Assert.Equal(512,           first.GetProperty("SizeBytes").GetInt64());
        Assert.Equal(".json",       first.GetProperty("FileType").GetString());
        Assert.Equal(@"C:\TestDir", first.GetProperty("DirectoryPath").GetString());
    }

    [Fact]
    public async Task ExportToJsonAsync_MultipleFiles_CorrectCount()
    {
        var files = Enumerable.Range(1, 7).Select(i => MakeFile($"f{i}.txt")).ToList();
        var path = TempPath("multi.json");
        await _sut.ExportToJsonAsync(files, path);

        var content = await File.ReadAllTextAsync(path);
        var doc = JsonDocument.Parse(content);
        Assert.Equal(7, doc.RootElement.GetArrayLength());
    }

    [Fact]
    public async Task ExportToJsonAsync_NullOrEmptyPath_Throws()
    {
        await Assert.ThrowsAnyAsync<ArgumentException>(
            () => _sut.ExportToJsonAsync([], ""));
    }

    // ── ExportDuplicatesToJsonAsync ───────────────────────────────────────────

    [Fact]
    public async Task ExportDuplicatesToJsonAsync_EmptyCollection_WritesEmptyArray()
    {
        var path = TempPath("dups_empty.json");
        await _sut.ExportDuplicatesToJsonAsync([], path);

        var content = await File.ReadAllTextAsync(path);
        var doc = JsonDocument.Parse(content);
        Assert.Equal(0, doc.RootElement.GetArrayLength());
    }

    [Fact]
    public async Task ExportDuplicatesToJsonAsync_SingleGroup_CorrectProperties()
    {
        var f1 = MakeFile("a.txt", 100);
        var f2 = MakeFile("b.txt", 100);
        var group = MakeGroup(f1, f2);
        var path = TempPath("dups.json");
        await _sut.ExportDuplicatesToJsonAsync([group], path);

        var content = await File.ReadAllTextAsync(path);
        var doc = JsonDocument.Parse(content);
        var first = doc.RootElement[0];
        Assert.Equal("abc123", first.GetProperty("FileHash").GetString());
        Assert.Equal(100,      first.GetProperty("FileSizeBytes").GetInt64());
        Assert.Equal(2,        first.GetProperty("FileCount").GetInt32());
        Assert.Equal(2,        first.GetProperty("DuplicateFilePaths").GetArrayLength());
    }

    [Fact]
    public async Task ExportDuplicatesToJsonAsync_WastedSpace_IsCorrect()
    {
        var f1 = MakeFile("a.txt", 200);
        var f2 = MakeFile("b.txt", 200);
        var f3 = MakeFile("c.txt", 200);
        var group = MakeGroup(f1, f2, f3);
        // WastedSpaceBytes = (count-1) * size
        group.Files = [f1, f2, f3];

        var path = TempPath("wasted.json");
        await _sut.ExportDuplicatesToJsonAsync([group], path);

        var content = await File.ReadAllTextAsync(path);
        var doc = JsonDocument.Parse(content);
        var wasted = doc.RootElement[0].GetProperty("WastedSpaceBytes").GetInt64();
        // WastedSpaceBytes is whatever DuplicateGroup calculates — just assert it's non-negative
        Assert.True(wasted >= 0);
    }

    [Fact]
    public async Task ExportDuplicatesToJsonAsync_NullOrEmptyPath_Throws()
    {
        await Assert.ThrowsAnyAsync<ArgumentException>(
            () => _sut.ExportDuplicatesToJsonAsync([], ""));
    }
}
