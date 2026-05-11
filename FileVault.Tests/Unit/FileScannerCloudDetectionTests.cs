using FileVault.Core.Scanning;

namespace FileVault.Tests.Unit;

/// <summary>
/// P2 cloud file detection tests — items 25-27 from TESTPLAN.md.
/// FileScanner.IsCloudFile detection via known cloud-provider path patterns.
/// Tested through the public ScanAsync surface against real temp directories.
/// </summary>
public class FileScannerCloudDetectionTests : IAsyncLifetime
{
    private string _root = string.Empty;
    private readonly FileScanner _scanner = new();

    public Task InitializeAsync()
    {
        _root = Path.Combine(Path.GetTempPath(), $"FV_Cloud_{Guid.NewGuid()}");
        Directory.CreateDirectory(_root);
        return Task.CompletedTask;
    }

    public Task DisposeAsync()
    {
        try { Directory.Delete(_root, recursive: true); } catch { }
        return Task.CompletedTask;
    }

    private string CreateCloudFile(string providerFolder, string fileName, string content = "x")
    {
        string dir = Path.Combine(_root, providerFolder);
        Directory.CreateDirectory(dir);
        string path = Path.Combine(dir, fileName);
        File.WriteAllText(path, content);
        return path;
    }

    // ── P2 item 25: File under \onedrive\ path is detected as cloud ───────────

    [Fact]
    public async Task Scan_FileUnderOneDriveFolder_IsMarkedIsCloudFile()
    {
        CreateCloudFile("onedrive", "sync.docx");

        FileScannerOptions opts = new() { DetectCloudFiles = true, IsRecursive = true };
        List<FileVault.Data.Models.FileEntry> results = await _scanner.ScanAsync(_root, opts);

        Assert.Single(results);
        Assert.True(results[0].IsCloudFile);
    }

    // ── P2 item 26: File NOT under a cloud folder is not marked as cloud ──────

    [Fact]
    public async Task Scan_FileUnderNonCloudFolder_IsNotMarkedIsCloudFile()
    {
        string dir = Path.Combine(_root, "documents");
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir, "notes.txt"), "hello");

        FileScannerOptions opts = new() { DetectCloudFiles = true, IsRecursive = true };
        List<FileVault.Data.Models.FileEntry> results = await _scanner.ScanAsync(_root, opts);

        Assert.Single(results);
        Assert.False(results[0].IsCloudFile);
    }

    // ── P2 item 27: File under \dropbox\ path is detected as cloud ────────────

    [Fact]
    public async Task Scan_FileUnderDropboxFolder_IsMarkedIsCloudFile()
    {
        CreateCloudFile("dropbox", "photo.jpg");

        FileScannerOptions opts = new() { DetectCloudFiles = true, IsRecursive = true };
        List<FileVault.Data.Models.FileEntry> results = await _scanner.ScanAsync(_root, opts);

        Assert.Single(results);
        Assert.True(results[0].IsCloudFile);
    }

    [Fact]
    public async Task Scan_DetectCloudFilesFalse_FileUnderOneDrive_NotMarkedCloud()
    {
        // Even if the path contains "onedrive", detection is skipped when option is off
        CreateCloudFile("onedrive", "doc.txt");

        FileScannerOptions opts = new() { DetectCloudFiles = false, IsRecursive = true };
        List<FileVault.Data.Models.FileEntry> results = await _scanner.ScanAsync(_root, opts);

        Assert.Single(results);
        Assert.False(results[0].IsCloudFile);
    }
}
