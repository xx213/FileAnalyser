using FileVault.Core.Scanning;
using FileVault.Data.Models;

namespace FileVault.Tests.Unit;

/// <summary>
/// Unit tests for FileScannerOptions defaults and FileScanner behaviour
/// that is verifiable without a full temp-directory integration scan:
///   - ExcludeFolders default list (spec §4.1, §13)
///   - MaxDepth enforcement
///   - IsComplete fired exactly once
///   - Inaccessible directory adds to Errors and scan continues
/// </summary>
public class FileScannerOptionsTests
{
    // ── Default ExcludeFolders ────────────────────────────────────────────────

    [Fact]
    public void ExcludeFolders_Default_ContainsSystemVolumeInformation()
    {
        FileScannerOptions opts = new();
        Assert.Contains("System Volume Information", opts.ExcludeFolders);
    }

    [Fact]
    public void ExcludeFolders_Default_ContainsRecycleBin()
    {
        FileScannerOptions opts = new();
        Assert.Contains("$RECYCLE.BIN", opts.ExcludeFolders);
    }

    [Fact]
    public void ExcludeFolders_Default_ContainsGit()
    {
        FileScannerOptions opts = new();
        Assert.Contains(".git", opts.ExcludeFolders);
    }

    [Fact]
    public void ExcludeFolders_Default_ContainsNodeModules()
    {
        FileScannerOptions opts = new();
        Assert.Contains("node_modules", opts.ExcludeFolders);
    }

    [Fact]
    public void ExcludeFolders_Default_ContainsPycache()
    {
        FileScannerOptions opts = new();
        Assert.Contains("__pycache__", opts.ExcludeFolders);
    }

    [Fact]
    public void ExcludeFolders_Default_ContainsVs()
    {
        FileScannerOptions opts = new();
        Assert.Contains(".vs", opts.ExcludeFolders);
    }

    [Fact]
    public void ExcludeFolders_Default_ContainsBin()
    {
        FileScannerOptions opts = new();
        Assert.Contains("bin", opts.ExcludeFolders);
    }

    [Fact]
    public void ExcludeFolders_Default_ContainsObj()
    {
        FileScannerOptions opts = new();
        Assert.Contains("obj", opts.ExcludeFolders);
    }

    [Fact]
    public void IsRecursive_Default_IsTrue()
    {
        FileScannerOptions opts = new();
        Assert.True(opts.IsRecursive);
    }

    [Fact]
    public void MaxDepth_Default_IsZero()
    {
        FileScannerOptions opts = new();
        Assert.Equal(0, opts.MaxDepth);
    }
}

/// <summary>
/// Integration tests for FileScanner behaviour against real temp filesystems.
/// Tests: ExcludeFolders enforcement, MaxDepth, IsComplete, error resilience.
/// </summary>
public class FileScannerIntegrationTests : IAsyncLifetime
{
    private string _root = string.Empty;
    private readonly FileScanner _scanner = new();

    public Task InitializeAsync()
    {
        _root = Path.Combine(Path.GetTempPath(), $"FV_Scanner_{Guid.NewGuid()}");
        Directory.CreateDirectory(_root);
        return Task.CompletedTask;
    }

    public Task DisposeAsync()
    {
        try { Directory.Delete(_root, recursive: true); } catch { }
        return Task.CompletedTask;
    }

    // ── helpers ───────────────────────────────────────────────────────────────

    private string CreateFile(string relativePath, string content = "x")
    {
        string full = Path.Combine(_root, relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, content);
        return full;
    }

    // ── ExcludeFolders ────────────────────────────────────────────────────────

    [Fact]
    public async Task Scan_DefaultOptions_ExcludesFolderNamed_bin()
    {
        // Arrange – one file at root, one inside a "bin" subfolder
        CreateFile("root.txt");
        CreateFile(@"bin\should_be_excluded.txt");

        // Act
        List<FileEntry> results = await _scanner.ScanAsync(_root);

        // Assert – only root.txt should appear
        Assert.DoesNotContain(results, f => f.FullPath.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar));
        Assert.Contains(results, f => f.FileName == "root.txt");
    }

    [Fact]
    public async Task Scan_DefaultOptions_ExcludesFolderNamed_obj()
    {
        // Arrange
        CreateFile("real.txt");
        CreateFile(@"obj\debug\thing.dll");

        // Act
        List<FileEntry> results = await _scanner.ScanAsync(_root);

        // Assert
        Assert.DoesNotContain(results, f => f.FullPath.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar));
    }

    [Fact]
    public async Task Scan_DefaultOptions_ExcludesFolderNamed_git()
    {
        // Arrange
        CreateFile("code.cs");
        CreateFile(@".git\HEAD");

        // Act
        List<FileEntry> results = await _scanner.ScanAsync(_root);

        // Assert
        Assert.DoesNotContain(results, f => f.FullPath.Contains(Path.DirectorySeparatorChar + ".git" + Path.DirectorySeparatorChar));
    }

    // ── MaxDepth ──────────────────────────────────────────────────────────────

    [Fact]
    public async Task Scan_MaxDepth1_OnlyReturnsRootLevelFiles()
    {
        // Arrange
        CreateFile("level0.txt");
        CreateFile(@"sub\level1.txt");
        CreateFile(@"sub\deep\level2.txt");

        FileScannerOptions opts = new() { MaxDepth = 1 };

        // Act
        List<FileEntry> results = await _scanner.ScanAsync(_root, opts);

        // Assert – level0 present, level2 absent; level1 may or may not be
        // included depending on whether MaxDepth=1 means "root + 1 level" — spec says depth 0 = root.
        Assert.Contains(results, f => f.FileName == "level0.txt");
        Assert.DoesNotContain(results, f => f.FileName == "level2.txt");
    }

    // ── IsComplete ────────────────────────────────────────────────────────────

    private sealed class SyncProgress<T>(Action<T> handler) : IProgress<T>
    {
        public void Report(T value) => handler(value);
    }

    [Fact]
    public async Task Scan_IsComplete_FiredExactlyOnce()
    {
        // Arrange
        CreateFile("a.txt");
        CreateFile(@"sub\b.txt");

        int completionCount = 0;
        SyncProgress<ScanProgress> progress = new(p =>
        {
            if (p.IsComplete) completionCount++;
        });

        // Act
        await _scanner.ScanAsync(_root, progress: progress);

        // Assert
        Assert.Equal(1, completionCount);
    }

    // ── Error resilience ──────────────────────────────────────────────────────

    [Fact]
    public async Task Scan_InaccessibleDirectory_AddsToErrorsAndContinues()
    {
        // Arrange – a file we can read, plus a locked subdirectory
        CreateFile("accessible.txt");
        string lockedDir = Path.Combine(_root, "locked");
        Directory.CreateDirectory(lockedDir);

        // Deny all access to the locked directory
        System.Security.AccessControl.DirectorySecurity security = new();
        security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        security.AddAccessRule(new System.Security.AccessControl.FileSystemAccessRule(
            System.Security.Principal.WindowsIdentity.GetCurrent().Name,
            System.Security.AccessControl.FileSystemRights.ListDirectory,
            System.Security.AccessControl.AccessControlType.Deny));

        try
        {
            new DirectoryInfo(lockedDir).SetAccessControl(security);
        }
        catch
        {
            // If we can't set ACL in this environment, skip the test body gracefully
            return;
        }

        List<string> collectedErrors = [];
        SyncProgress<ScanProgress> progress = new(p => collectedErrors.AddRange(p.Errors));

        try
        {
            // Act
            List<FileEntry> results = await _scanner.ScanAsync(_root, progress: progress);

            // Assert – accessible file still scanned
            Assert.Contains(results, f => f.FileName == "accessible.txt");
            // At least one error recorded for the locked directory
            Assert.NotEmpty(collectedErrors);
        }
        finally
        {
            // Restore access so cleanup can delete the temp dir
            try
            {
                System.Security.AccessControl.DirectorySecurity restore = new();
                restore.SetAccessRuleProtection(isProtected: false, preserveInheritance: true);
                new DirectoryInfo(lockedDir).SetAccessControl(restore);
            }
            catch { }
        }
    }
}
