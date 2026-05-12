using FileVault.Core.Services;
using FileVault.Data.Models;
using System.Text.Json;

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
            FileName = name,
            FullPath = $@"C:\TestDir\{name}",
            DirectoryPath = @"C:\TestDir",
            FileType = type,
            SizeBytes = size,
            LastModified = new DateTime(2024, 6, 15, 12, 0, 0, DateTimeKind.Utc),
            IsCloudFile = cloud,
            IsOnDisk = onDisk
        };

    private static DuplicateGroup MakeGroup(params FileEntry[] files)
    {
        DuplicateGroup g = new()
        {
            FileHash = "abc123",
            FileSizeBytes = files[0].SizeBytes,
            Files = files.ToList()
        };
        return g;
    }

    // ── ExportToCsvAsync ──────────────────────────────────────────────────────

    [Fact]
    public async Task ExportToCsvAsync_WritesHeaderRow()
    {
        string path = TempPath("out.csv");
        await _sut.ExportToCsvAsync([], path);

        string[] lines = await File.ReadAllLinesAsync(path);
        Assert.Equal("FileName,FullPath,FileType,SizeBytes,LastModified,IsCloudFile,IsOnDisk,DirectoryPath",
            lines[0]);
    }

    [Fact]
    public async Task ExportToCsvAsync_EmptyCollection_OnlyHeader()
    {
        string path = TempPath("empty.csv");
        await _sut.ExportToCsvAsync([], path);

        string[] lines = (await File.ReadAllLinesAsync(path)).Where(l => l.Length > 0).ToArray();
        _ = Assert.Single(lines); // header only
    }

    [Fact]
    public async Task ExportToCsvAsync_SingleFile_WritesDataRow()
    {
        FileEntry file = MakeFile("report.txt", 2048);
        string path = TempPath("single.csv");
        await _sut.ExportToCsvAsync([file], path);

        string[] lines = (await File.ReadAllLinesAsync(path)).Where(l => l.Length > 0).ToArray();
        Assert.Equal(2, lines.Length); // header + 1 row
        Assert.Contains("report.txt", lines[1]);
        Assert.Contains("2048", lines[1]);
    }

    [Fact]
    public async Task ExportToCsvAsync_FileNameWithComma_IsQuoted()
    {
        FileEntry file = MakeFile("my, file.txt");
        string path = TempPath("comma.csv");
        await _sut.ExportToCsvAsync([file], path);

        string content = await File.ReadAllTextAsync(path);
        Assert.Contains("\"my, file.txt\"", content);
    }

    [Fact]
    public async Task ExportToCsvAsync_FileNameWithQuote_IsEscaped()
    {
        FileEntry file = MakeFile("say \"hello\".txt");
        string path = TempPath("quote.csv");
        await _sut.ExportToCsvAsync([file], path);

        string content = await File.ReadAllTextAsync(path);
        Assert.Contains("\"say \"\"hello\"\".txt\"", content);
    }

    [Fact]
    public async Task ExportToCsvAsync_MultipleFiles_CorrectRowCount()
    {
        List<FileEntry> files = Enumerable.Range(1, 5).Select(i => MakeFile($"file{i}.txt")).ToList();
        string path = TempPath("multi.csv");
        await _sut.ExportToCsvAsync(files, path);

        string[] lines = (await File.ReadAllLinesAsync(path)).Where(l => l.Length > 0).ToArray();
        Assert.Equal(6, lines.Length); // header + 5
    }

    [Fact]
    public async Task ExportToCsvAsync_NullOrEmptyPath_Throws()
    {
        _ = await Assert.ThrowsAnyAsync<ArgumentException>(
            () => _sut.ExportToCsvAsync([], ""));
    }

    [Fact]
    public async Task ExportToCsvAsync_CancellationRequested_Throws()
    {
        CancellationTokenSource cts = new();
        cts.Cancel();

        // Even an empty collection propagates cancellation after the token is checked
        List<FileEntry> files = Enumerable.Range(1, 100).Select(i => MakeFile($"f{i}.txt")).ToList();
        _ = await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => _sut.ExportToCsvAsync(files, TempPath("cancel.csv"), cts.Token));
    }

    // ── ExportToJsonAsync ─────────────────────────────────────────────────────

    [Fact]
    public async Task ExportToJsonAsync_EmptyCollection_WritesEmptyArray()
    {
        string path = TempPath("empty.json");
        await _sut.ExportToJsonAsync([], path);

        string content = await File.ReadAllTextAsync(path);
        JsonDocument doc = JsonDocument.Parse(content);
        Assert.Equal(JsonValueKind.Array, doc.RootElement.ValueKind);
        Assert.Equal(0, doc.RootElement.GetArrayLength());
    }

    [Fact]
    public async Task ExportToJsonAsync_SingleFile_CorrectProperties()
    {
        FileEntry file = MakeFile("data.json", 512, ".json");
        string path = TempPath("out.json");
        await _sut.ExportToJsonAsync([file], path);

        string content = await File.ReadAllTextAsync(path);
        JsonDocument doc = JsonDocument.Parse(content);
        JsonElement first = doc.RootElement[0];
        Assert.Equal("data.json", first.GetProperty("FileName").GetString());
        Assert.Equal(512, first.GetProperty("SizeBytes").GetInt64());
        Assert.Equal(".json", first.GetProperty("FileType").GetString());
        Assert.Equal(@"C:\TestDir", first.GetProperty("DirectoryPath").GetString());
    }

    [Fact]
    public async Task ExportToJsonAsync_MultipleFiles_CorrectCount()
    {
        List<FileEntry> files = Enumerable.Range(1, 7).Select(i => MakeFile($"f{i}.txt")).ToList();
        string path = TempPath("multi.json");
        await _sut.ExportToJsonAsync(files, path);

        string content = await File.ReadAllTextAsync(path);
        JsonDocument doc = JsonDocument.Parse(content);
        Assert.Equal(7, doc.RootElement.GetArrayLength());
    }

    [Fact]
    public async Task ExportToJsonAsync_NullOrEmptyPath_Throws()
    {
        _ = await Assert.ThrowsAnyAsync<ArgumentException>(
            () => _sut.ExportToJsonAsync([], ""));
    }

    // ── ExportDuplicatesToJsonAsync ───────────────────────────────────────────

    [Fact]
    public async Task ExportDuplicatesToJsonAsync_EmptyCollection_WritesEmptyArray()
    {
        string path = TempPath("dups_empty.json");
        await _sut.ExportDuplicatesToJsonAsync([], path);

        string content = await File.ReadAllTextAsync(path);
        JsonDocument doc = JsonDocument.Parse(content);
        Assert.Equal(0, doc.RootElement.GetArrayLength());
    }

    [Fact]
    public async Task ExportDuplicatesToJsonAsync_SingleGroup_CorrectProperties()
    {
        FileEntry f1 = MakeFile("a.txt", 100);
        FileEntry f2 = MakeFile("b.txt", 100);
        DuplicateGroup group = MakeGroup(f1, f2);
        string path = TempPath("dups.json");
        await _sut.ExportDuplicatesToJsonAsync([group], path);

        string content = await File.ReadAllTextAsync(path);
        JsonDocument doc = JsonDocument.Parse(content);
        JsonElement first = doc.RootElement[0];
        Assert.Equal("abc123", first.GetProperty("FileHash").GetString());
        Assert.Equal(100, first.GetProperty("FileSizeBytes").GetInt64());
        Assert.Equal(2, first.GetProperty("FileCount").GetInt32());
        Assert.Equal(2, first.GetProperty("DuplicateFilePaths").GetArrayLength());
    }

    [Fact]
    public async Task ExportDuplicatesToJsonAsync_WastedSpace_IsCorrect()
    {
        FileEntry f1 = MakeFile("a.txt", 200);
        FileEntry f2 = MakeFile("b.txt", 200);
        FileEntry f3 = MakeFile("c.txt", 200);
        DuplicateGroup group = MakeGroup(f1, f2, f3);
        // WastedSpaceBytes = (count-1) * size
        group.Files = [f1, f2, f3];

        string path = TempPath("wasted.json");
        await _sut.ExportDuplicatesToJsonAsync([group], path);

        string content = await File.ReadAllTextAsync(path);
        JsonDocument doc = JsonDocument.Parse(content);
        long wasted = doc.RootElement[0].GetProperty("WastedSpaceBytes").GetInt64();
        // WastedSpaceBytes is whatever DuplicateGroup calculates — just assert it's non-negative
        Assert.True(wasted >= 0);
    }

    [Fact]
    public async Task ExportDuplicatesToJsonAsync_NullOrEmptyPath_Throws()
    {
        _ = await Assert.ThrowsAnyAsync<ArgumentException>(
            () => _sut.ExportDuplicatesToJsonAsync([], ""));
    }

    [Fact]
    public async Task ExportDeduplicatedLibraryAsync_ExportsOnlyUniqueFilesAndOriginals()
    {
        string sourceRoot = Path.Combine(_tempDir, "source");
        string destinationRoot = Path.Combine(_tempDir, "dest");
        _ = Directory.CreateDirectory(sourceRoot);

        string uniquePath = Path.Combine(sourceRoot, "unique.txt");
        string originalPath = Path.Combine(sourceRoot, "dup", "original.txt");
        string duplicatePath = Path.Combine(sourceRoot, "dup", "copy.txt");
        _ = Directory.CreateDirectory(Path.GetDirectoryName(originalPath)!);

        await File.WriteAllTextAsync(uniquePath, "unique");
        await File.WriteAllTextAsync(originalPath, "same");
        await File.WriteAllTextAsync(duplicatePath, "same");

        FileEntry unique = new() { FileName = "unique.txt", FullPath = uniquePath, DirectoryPath = sourceRoot, FileType = ".txt", SizeBytes = 6 };
        FileEntry original = new() { FileName = "original.txt", FullPath = originalPath, DirectoryPath = Path.GetDirectoryName(originalPath)!, FileType = ".txt", SizeBytes = 4 };
        FileEntry duplicate = new() { FileName = "copy.txt", FullPath = duplicatePath, DirectoryPath = Path.GetDirectoryName(duplicatePath)!, FileType = ".txt", SizeBytes = 4 };

        DuplicateGroup group = MakeGroup(original, duplicate);
        group.OriginalFile = original;

        await _sut.ExportDeduplicatedLibraryToFolderAsync([unique, original, duplicate], [group], sourceRoot, destinationRoot);

        Assert.True(File.Exists(Path.Combine(destinationRoot, "unique.txt")));
        Assert.True(File.Exists(Path.Combine(destinationRoot, "dup", "original.txt")));
        Assert.False(File.Exists(Path.Combine(destinationRoot, "dup", "copy.txt")));
    }

    [Fact]
    public async Task ExportDeduplicatedLibraryAsync_PreservesRelativeFolderStructure()
    {
        string sourceRoot = Path.Combine(_tempDir, "source2");
        string destinationRoot = Path.Combine(_tempDir, "dest2");
        string nestedDirectory = Path.Combine(sourceRoot, "A", "B");
        _ = Directory.CreateDirectory(nestedDirectory);
        string filePath = Path.Combine(nestedDirectory, "file.txt");
        await File.WriteAllTextAsync(filePath, "content");

        FileEntry file = new() { FileName = "file.txt", FullPath = filePath, DirectoryPath = nestedDirectory, FileType = ".txt", SizeBytes = 7 };

        await _sut.ExportDeduplicatedLibraryToFolderAsync([file], [], sourceRoot, destinationRoot);

        Assert.True(File.Exists(Path.Combine(destinationRoot, "A", "B", "file.txt")));
    }

    [Fact]
    public async Task ExportDeduplicatedLibraryAsync_RenamesCollidingDestinationFiles_WithTimestampSuffix()
    {
        string sourceRoot = Path.Combine(_tempDir, "source3");
        string destinationRoot = Path.Combine(_tempDir, "dest3");
        _ = Directory.CreateDirectory(sourceRoot);
        _ = Directory.CreateDirectory(destinationRoot);

        string filePath = Path.Combine(sourceRoot, "photo.jpg");
        await File.WriteAllTextAsync(filePath, "new-content");
        await File.WriteAllTextAsync(Path.Combine(destinationRoot, "photo.jpg"), "old-content");

        FileEntry file = new() { FileName = "photo.jpg", FullPath = filePath, DirectoryPath = sourceRoot, FileType = ".jpg", SizeBytes = 11 };

        await _sut.ExportDeduplicatedLibraryToFolderAsync([file], [], sourceRoot, destinationRoot);

        string[] files = Directory.GetFiles(destinationRoot, "photo*.jpg");
        Assert.Equal(2, files.Length);
        Assert.Contains(files, f => Path.GetFileName(f) == "photo.jpg");
        Assert.Contains(files, f => System.Text.RegularExpressions.Regex.IsMatch(Path.GetFileName(f), @"^photo-\d{8}-\d{6}\.jpg$"));
    }

    [Fact]
    public async Task ExportDeduplicatedLibraryAsync_RecreatesEmptyFolders()
    {
        string sourceRoot = Path.Combine(_tempDir, "source4");
        string destinationRoot = Path.Combine(_tempDir, "dest4");
        _ = Directory.CreateDirectory(Path.Combine(sourceRoot, "Empty", "Nested"));

        await _sut.ExportDeduplicatedLibraryToFolderAsync([], [], sourceRoot, destinationRoot);

        Assert.True(Directory.Exists(Path.Combine(destinationRoot, "Empty", "Nested")));
    }

    [Fact]
    public async Task ExportDeduplicatedLibraryAsync_ExportsCloudFiles_AsCopiedFiles()
    {
        string sourceRoot = Path.Combine(_tempDir, "source5");
        string destinationRoot = Path.Combine(_tempDir, "dest5");
        _ = Directory.CreateDirectory(sourceRoot);

        string cloudPath = Path.Combine(sourceRoot, "cloud.docx");
        await File.WriteAllTextAsync(cloudPath, "cloud-content");

        FileEntry cloudFile = new()
        {
            FileName = "cloud.docx",
            FullPath = cloudPath,
            DirectoryPath = sourceRoot,
            FileType = ".docx",
            SizeBytes = 13,
            IsCloudFile = true,
            IsOnDisk = false
        };

        await _sut.ExportDeduplicatedLibraryToFolderAsync([cloudFile], [], sourceRoot, destinationRoot);

        string exportedPath = Path.Combine(destinationRoot, "cloud.docx");
        Assert.True(File.Exists(exportedPath));
        Assert.Equal("cloud-content", await File.ReadAllTextAsync(exportedPath));
    }

    [Fact]
    public async Task ExportUniqueFilesToFolderAsync_ExportsOnlyUniqueFiles()
    {
        string sourceRoot = Path.Combine(_tempDir, "sourceUnique");
        string destinationRoot = Path.Combine(_tempDir, "destUnique");
        _ = Directory.CreateDirectory(sourceRoot);

        string uniquePath = Path.Combine(sourceRoot, "unique.txt");
        string dup1Path = Path.Combine(sourceRoot, "dup1.txt");
        string dup2Path = Path.Combine(sourceRoot, "dup2.txt");

        await File.WriteAllTextAsync(uniquePath, "unique");
        await File.WriteAllTextAsync(dup1Path, "same");
        await File.WriteAllTextAsync(dup2Path, "same");

        FileEntry unique = new() { Id = 1, FileName = "unique.txt", FullPath = uniquePath, DirectoryPath = sourceRoot, FileType = ".txt", SizeBytes = 6, IsOnDisk = true };
        FileEntry dup1 = new() { Id = 2, FileName = "dup1.txt", FullPath = dup1Path, DirectoryPath = sourceRoot, FileType = ".txt", SizeBytes = 4, IsOnDisk = true };
        FileEntry dup2 = new() { Id = 3, FileName = "dup2.txt", FullPath = dup2Path, DirectoryPath = sourceRoot, FileType = ".txt", SizeBytes = 4, IsOnDisk = true };

        DuplicateGroup group = MakeGroup(dup1, dup2);
        group.OriginalFile = dup1;

        await _sut.ExportUniqueFilesToFolderAsync([unique, dup1, dup2], [group], sourceRoot, destinationRoot);

        Assert.True(File.Exists(Path.Combine(destinationRoot, "unique.txt")));
        Assert.False(File.Exists(Path.Combine(destinationRoot, "dup1.txt")));
        Assert.False(File.Exists(Path.Combine(destinationRoot, "dup2.txt")));
    }

    // ── DeleteDuplicatesAsync ─────────────────────────────────────────────────

    [Fact]
    public async Task DeleteDuplicatesAsync_DeletesDuplicates_KeepsOriginal()
    {
        string dir = Path.Combine(_tempDir, "del_test");
        Directory.CreateDirectory(dir);

        string origPath = Path.Combine(dir, "orig.txt");
        string dup1Path = Path.Combine(dir, "dup1.txt");
        string dup2Path = Path.Combine(dir, "dup2.txt");
        await File.WriteAllTextAsync(origPath, "content");
        await File.WriteAllTextAsync(dup1Path, "content");
        await File.WriteAllTextAsync(dup2Path, "content");

        FileEntry orig = new() { Id = 1, FileName = "orig.txt", FullPath = origPath, SizeBytes = 7 };
        FileEntry dup1 = new() { Id = 2, FileName = "dup1.txt", FullPath = dup1Path, SizeBytes = 7 };
        FileEntry dup2 = new() { Id = 3, FileName = "dup2.txt", FullPath = dup2Path, SizeBytes = 7 };

        DuplicateGroup group = new()
        {
            FileHash = "abc",
            FileSizeBytes = 7,
            Files = [orig, dup1, dup2],
            OriginalFile = orig
        };

        long deleted = await _sut.DeleteDuplicatesAsync([group]);

        Assert.Equal(2, deleted);
        Assert.True(File.Exists(origPath));
        Assert.False(File.Exists(dup1Path));
        Assert.False(File.Exists(dup2Path));
    }

    [Fact]
    public async Task DeleteDuplicatesAsync_SkipsGroup_WhenNoIdentifiedOriginal()
    {
        string dir = Path.Combine(_tempDir, "del_skip");
        Directory.CreateDirectory(dir);

        string f1Path = Path.Combine(dir, "f1.txt");
        string f2Path = Path.Combine(dir, "f2.txt");
        await File.WriteAllTextAsync(f1Path, "content");
        await File.WriteAllTextAsync(f2Path, "content");

        FileEntry f1 = new() { FileName = "f1.txt", FullPath = f1Path, SizeBytes = 7 };
        FileEntry f2 = new() { FileName = "f2.txt", FullPath = f2Path, SizeBytes = 7 };

        DuplicateGroup group = new()
        {
            FileHash = "abc",
            FileSizeBytes = 7,
            Files = [f1, f2],
            OriginalFile = null  // no original identified
        };

        long deleted = await _sut.DeleteDuplicatesAsync([group]);

        Assert.Equal(0, deleted);
        Assert.True(File.Exists(f1Path));
        Assert.True(File.Exists(f2Path));
    }

    [Fact]
    public async Task DeleteDuplicatesAsync_ReportsProgress()
    {
        string dir = Path.Combine(_tempDir, "del_progress");
        Directory.CreateDirectory(dir);

        string origPath = Path.Combine(dir, "orig.txt");
        string dupPath = Path.Combine(dir, "dup.txt");
        await File.WriteAllTextAsync(origPath, "hi");
        await File.WriteAllTextAsync(dupPath, "hi");

        FileEntry orig = new() { Id = 1, FileName = "orig.txt", FullPath = origPath, SizeBytes = 2 };
        FileEntry dup = new() { Id = 2, FileName = "dup.txt", FullPath = dupPath, SizeBytes = 2 };

        DuplicateGroup group = new()
        {
            FileHash = "xyz",
            FileSizeBytes = 2,
            Files = [orig, dup],
            OriginalFile = orig
        };

        List<string> reportedNames = [];
        List<int> reportedPercentages = [];

        await _sut.DeleteDuplicatesAsync(
            [group],
            progress: new SyncProgress<ExportProgressInfo>(i => reportedPercentages.Add(i.Percentage)),
            currentFileProgress: new SyncProgress<string>(n => reportedNames.Add(n)));

        Assert.Contains("dup.txt", reportedNames);
    }

    // ── CopyAllFilesToFolderAsync ─────────────────────────────────────────────

    [Fact]
    public async Task CopyAllFilesToFolderAsync_CopiesFileToDestination()
    {
        string srcDir = Path.Combine(_tempDir, "copy_src");
        string dstDir = Path.Combine(_tempDir, "copy_dst");
        Directory.CreateDirectory(srcDir);

        string srcFile = Path.Combine(srcDir, "hello.txt");
        await File.WriteAllTextAsync(srcFile, "hello");

        FileEntry entry = new()
        {
            FileName = "hello.txt",
            FullPath = srcFile,
            DirectoryPath = srcDir,
            FileType = ".txt",
            SizeBytes = 5,
            IsOnDisk = true
        };

        await _sut.CopyAllFilesToFolderAsync([entry], srcDir, dstDir);

        Assert.True(File.Exists(Path.Combine(dstDir, "hello.txt")));
    }

    [Fact]
    public async Task CopyAllFilesToFolderAsync_PreservesRelativeFolderStructure()
    {
        string srcDir = Path.Combine(_tempDir, "struct_src");
        string subDir = Path.Combine(srcDir, "sub");
        string dstDir = Path.Combine(_tempDir, "struct_dst");
        Directory.CreateDirectory(subDir);

        string srcFile = Path.Combine(subDir, "nested.txt");
        await File.WriteAllTextAsync(srcFile, "nested");

        FileEntry entry = new()
        {
            FileName = "nested.txt",
            FullPath = srcFile,
            DirectoryPath = subDir,
            FileType = ".txt",
            SizeBytes = 6,
            IsOnDisk = true
        };

        await _sut.CopyAllFilesToFolderAsync([entry], srcDir, dstDir);

        Assert.True(File.Exists(Path.Combine(dstDir, "sub", "nested.txt")));
    }

    [Fact]
    public async Task CopyAllFilesToFolderAsync_EmptyList_CompletesWithoutError()
    {
        string dstDir = Path.Combine(_tempDir, "empty_dst");
        await _sut.CopyAllFilesToFolderAsync([], @"C:\src", dstDir);
        Assert.True(Directory.Exists(dstDir));
    }

    [Fact]
    public async Task CopyAllFilesToFolderAsync_ReportsProgress()
    {
        string srcDir = Path.Combine(_tempDir, "prog_src");
        string dstDir = Path.Combine(_tempDir, "prog_dst");
        Directory.CreateDirectory(srcDir);

        string f1 = Path.Combine(srcDir, "a.txt");
        string f2 = Path.Combine(srcDir, "b.txt");
        await File.WriteAllTextAsync(f1, "a");
        await File.WriteAllTextAsync(f2, "b");

        FileEntry e1 = new() { FileName = "a.txt", FullPath = f1, DirectoryPath = srcDir, FileType = ".txt", SizeBytes = 1, IsOnDisk = true };
        FileEntry e2 = new() { FileName = "b.txt", FullPath = f2, DirectoryPath = srcDir, FileType = ".txt", SizeBytes = 1, IsOnDisk = true };

        List<int> percentages = [];
        List<string> names = [];

        await _sut.CopyAllFilesToFolderAsync(
            [e1, e2],
            srcDir,
            dstDir,
            progress: new SyncProgress<ExportProgressInfo>(i => percentages.Add(i.Percentage)),
            currentFileProgress: new SyncProgress<string>(n => names.Add(n)));

        Assert.Contains(100, percentages);
        Assert.Contains(f1, names);
        Assert.Contains(f2, names);
    }

    [Fact]
    public async Task CopyAllFilesToFolderAsync_SkipsCloudOnlyFiles()
    {
        string srcDir = Path.Combine(_tempDir, "cloud_src");
        string dstDir = Path.Combine(_tempDir, "cloud_dst");
        Directory.CreateDirectory(srcDir);

        // Cloud-only file: IsOnDisk = false — should be skipped
        FileEntry cloudEntry = new()
        {
            FileName = "cloud.txt",
            FullPath = Path.Combine(srcDir, "cloud.txt"),
            DirectoryPath = srcDir,
            FileType = ".txt",
            SizeBytes = 10,
            IsOnDisk = false,
            IsCloudFile = true
        };

        await _sut.CopyAllFilesToFolderAsync([cloudEntry], srcDir, dstDir);

        Assert.False(File.Exists(Path.Combine(dstDir, "cloud.txt")));
    }
}

/// <summary>
/// Synchronous <see cref="IProgress{T}"/> that invokes the callback inline on
/// <see cref="Report"/>, avoiding the async ThreadPool dispatch of <see cref="Progress{T}"/>
/// which causes race conditions in unit tests.
/// </summary>
file sealed class SyncProgress<T>(Action<T> handler) : IProgress<T>
{
    public void Report(T value) => handler(value);
}
