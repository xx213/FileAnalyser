using FileVault.Core.Scanning;
using FileVault.Data.Context;
using FileVault.Data.Models;
using FileVault.Data.Repositories;
using Microsoft.EntityFrameworkCore;

namespace FileVault.Tests.Unit;

/// <summary>
/// P3 tests — items 31-33 from TESTPLAN.md.
/// Item 31: FileScanner symlinks not followed when FollowSymbolicLinks = false.
/// Item 32: FileEntryRepository.GetAllAsync case-sensitivity for FileType.
/// Item 33: ScanJobRepository.GetCompletedAsync does not return Failed jobs.
/// </summary>

// ── P3 item 31: FileScanner symlinks ─────────────────────────────────────────

public class FileScannerSymlinkTests : IAsyncLifetime
{
    private string _root = string.Empty;
    private readonly FileScanner _scanner = new();

    public Task InitializeAsync()
    {
        _root = Path.Combine(Path.GetTempPath(), $"FV_Sym_{Guid.NewGuid()}");
        Directory.CreateDirectory(_root);
        return Task.CompletedTask;
    }

    public Task DisposeAsync()
    {
        try { Directory.Delete(_root, recursive: true); } catch { }
        return Task.CompletedTask;
    }

    [Fact]
    public async Task Scan_FollowSymbolicLinksFalse_DefaultValue_IsCorrect()
    {
        // Verify the default is false — no symlinks followed unless opted in
        FileScannerOptions opts = new();
        Assert.False(opts.FollowSymbolicLinks);
    }

    [Fact]
    public async Task Scan_RealDirectory_NoSymlinks_ReturnsNormalFiles()
    {
        // Arrange — create a plain file (no symlinks)
        File.WriteAllText(Path.Combine(_root, "plain.txt"), "hello");

        FileScannerOptions opts = new() { FollowSymbolicLinks = false };
        List<FileEntry> results = await _scanner.ScanAsync(_root, opts);

        Assert.Single(results);
        Assert.Equal("plain.txt", results[0].FileName);
    }

    [Fact]
    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    public async Task Scan_SymlinkDirectory_NotFollowed_WhenOptionFalse()
    {
        // Arrange — create a real directory with a file, and a symlink to it
        string realDir = Path.Combine(_root, "real_dir");
        Directory.CreateDirectory(realDir);
        File.WriteAllText(Path.Combine(realDir, "hidden.txt"), "in real dir");

        // Create a top-level file too
        File.WriteAllText(Path.Combine(_root, "visible.txt"), "at root");

        string symlinkDir = Path.Combine(_root, "link_dir");
        bool symlinkCreated = false;
        try
        {
            Directory.CreateSymbolicLink(symlinkDir, realDir);
            symlinkCreated = true;
        }
        catch (UnauthorizedAccessException)
        {
            return;
        }
        catch (IOException)
        {
            // Missing SeCreateSymbolicLinkPrivilege — skip gracefully
            return;
        }

        if (!symlinkCreated) return;

        FileScannerOptions opts = new() { FollowSymbolicLinks = false, IsRecursive = true };
        List<FileEntry> results = await _scanner.ScanAsync(_root, opts);

        // Only visible.txt at root + hidden.txt from the REAL dir scan
        // The symlink dir should NOT be followed — so hidden.txt should only appear once (from real_dir)
        // and link_dir should be skipped entirely.
        Assert.DoesNotContain(results, f => f.DirectoryPath != null &&
            f.DirectoryPath.Contains("link_dir", StringComparison.OrdinalIgnoreCase));
    }
}

// ── P3 item 32: FileEntryRepository — GetAllAsync returns entries regardless of FileType case ──

public class FileEntryRepositoryP3Tests : IAsyncLifetime
{
    private DbContextOptions<FileVaultContext> _options = null!;
    private FileVaultContext _context = null!;
    private FileEntryRepository _repository = null!;

    public async Task InitializeAsync()
    {
        _options = new DbContextOptionsBuilder<FileVaultContext>()
            .UseInMemoryDatabase($"FV_Repo_P3_{Guid.NewGuid()}")
            .Options;
        _context = new FileVaultContext(_options);
        _repository = new FileEntryRepository(_context);
        await _context.Database.EnsureCreatedAsync();
    }

    public async Task DisposeAsync()
    {
        await _context.Database.EnsureDeletedAsync();
        await _context.DisposeAsync();
    }

    private async Task<ScanJob> SeedScanJobAsync()
    {
        ScanJob job = new() { StartPath = @"C:\Test", Status = "Completed" };
        await _context.ScanJobs.AddAsync(job);
        await _context.SaveChangesAsync();
        return job;
    }

    [Fact]
    public async Task GetAllAsync_ReturnsEntriesWithMixedCaseFileType()
    {
        // Arrange — add entries with upper and lower case extensions
        ScanJob job = await SeedScanJobAsync();
        await _repository.AddRangeAsync(
        [
            new FileEntry { FileName = "doc.PDF", FullPath = @"C:\doc.PDF", FileType = ".PDF", SizeBytes = 100, ScanJobId = job.Id },
            new FileEntry { FileName = "doc.pdf", FullPath = @"C:\doc.pdf", FileType = ".pdf", SizeBytes = 100, ScanJobId = job.Id }
        ]);

        // Act
        List<FileEntry> all = await _repository.GetAllAsync();

        // Assert — both are stored and retrieved regardless of case
        Assert.Equal(2, all.Count);
        Assert.Contains(all, f => f.FileType == ".PDF");
        Assert.Contains(all, f => f.FileType == ".pdf");
    }

    [Fact]
    public async Task GetByScanJobAsync_ReturnsOnlyEntriesForThatJob()
    {
        // Arrange
        ScanJob job1 = new() { StartPath = @"C:\A", Status = "Completed" };
        ScanJob job2 = new() { StartPath = @"C:\B", Status = "Completed" };
        await _context.ScanJobs.AddRangeAsync(job1, job2);
        await _context.SaveChangesAsync();

        await _repository.AddRangeAsync(
        [
            new FileEntry { FileName = "a.txt", FullPath = @"C:\A\a.txt", FileType = ".txt", ScanJobId = job1.Id },
            new FileEntry { FileName = "b.txt", FullPath = @"C:\B\b.txt", FileType = ".txt", ScanJobId = job2.Id }
        ]);

        // Act
        List<FileEntry> forJob1 = await _repository.GetByScanJobAsync(job1.Id);

        // Assert
        Assert.Single(forJob1);
        Assert.Equal("a.txt", forJob1[0].FileName);
    }
}

// ── P3 item 33: ScanJobRepository.GetCompletedAsync excludes Failed jobs ─────

public class ScanJobRepositoryP3Tests : IAsyncLifetime
{
    private DbContextOptions<FileVaultContext> _options = null!;
    private FileVaultContext _context = null!;
    private ScanJobRepository _repository = null!;

    public async Task InitializeAsync()
    {
        _options = new DbContextOptionsBuilder<FileVaultContext>()
            .UseInMemoryDatabase($"FV_ScanJob_P3_{Guid.NewGuid()}")
            .Options;
        _context = new FileVaultContext(_options);
        _repository = new ScanJobRepository(_context);
        await _context.Database.EnsureCreatedAsync();
    }

    public async Task DisposeAsync()
    {
        await _context.Database.EnsureDeletedAsync();
        await _context.DisposeAsync();
    }

    [Fact]
    public async Task GetCompletedAsync_DoesNotReturnFailedJobs()
    {
        // Arrange
        await _repository.AddAsync(new ScanJob { StartPath = @"C:\A", Status = "Completed" });
        await _repository.AddAsync(new ScanJob { StartPath = @"C:\B", Status = "Failed" });
        await _repository.AddAsync(new ScanJob { StartPath = @"C:\C", Status = "Running" });

        // Act
        List<ScanJob> completed = await _repository.GetCompletedAsync();

        // Assert — only the Completed one returned
        Assert.Single(completed);
        Assert.Equal("Completed", completed[0].Status);
        Assert.DoesNotContain(completed, j => j.Status == "Failed");
    }

    [Fact]
    public async Task GetRunningAsync_DoesNotReturnCompletedOrFailedJobs()
    {
        await _repository.AddAsync(new ScanJob { StartPath = @"C:\A", Status = "Running" });
        await _repository.AddAsync(new ScanJob { StartPath = @"C:\B", Status = "Completed" });
        await _repository.AddAsync(new ScanJob { StartPath = @"C:\C", Status = "Failed" });

        List<ScanJob> running = await _repository.GetRunningAsync();

        Assert.Single(running);
        Assert.Equal("Running", running[0].Status);
    }

    [Fact]
    public async Task GetCompletedAsync_EmptyDatabase_ReturnsEmptyList()
    {
        List<ScanJob> completed = await _repository.GetCompletedAsync();
        Assert.Empty(completed);
    }
}
