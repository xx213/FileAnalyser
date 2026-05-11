using FileVault.Data.Context;
using FileVault.Data.Models;
using FileVault.Data.Repositories;
using Microsoft.EntityFrameworkCore;

namespace FileVault.Tests.Unit;

/// <summary>
/// Unit tests for ScanJobRepository.
/// Tests all CRUD operations and status filtering using in-memory database.
/// </summary>
public class ScanJobRepositoryTests : IAsyncLifetime
{
    private DbContextOptions<FileVaultContext> _options = null!;
    private FileVaultContext _context = null!;
    private ScanJobRepository _repository = null!;

    public async Task InitializeAsync()
    {
        _options = new DbContextOptionsBuilder<FileVaultContext>()
            .UseInMemoryDatabase(databaseName: $"FileVaultTest_{Guid.NewGuid()}")
            .Options;

        _context = new FileVaultContext(_options);
        _repository = new ScanJobRepository(_context);

        _ = await _context.Database.EnsureCreatedAsync();
    }

    public async Task DisposeAsync()
    {
        _ = await _context.Database.EnsureDeletedAsync();
        await _context.DisposeAsync();
    }

    [Fact]
    public async Task T01_AddAsync_WithValidScanJob_SavesSuccessfully()
    {
        // Arrange
        ScanJob scanJob = new()
        {
            StartPath = "/test",
            Status = "Running",
            TotalFilesFound = 0,
            IsRecursive = true
        };

        // Act
        await _repository.AddAsync(scanJob);

        // Assert
        ScanJob? saved = await _repository.GetByIdAsync(scanJob.Id);
        Assert.NotNull(saved);
        Assert.Equal("/test", saved.StartPath);
        Assert.Equal("Running", saved.Status);
    }

    [Fact]
    public async Task T02_GetByIdAsync_WithValidId_ReturnsScanJob()
    {
        // Arrange
        ScanJob scanJob = new() { StartPath = "/path1", Status = "Running" };
        await _repository.AddAsync(scanJob);

        // Act
        ScanJob? retrieved = await _repository.GetByIdAsync(scanJob.Id);

        // Assert
        Assert.NotNull(retrieved);
        Assert.Equal(scanJob.Id, retrieved.Id);
        Assert.Equal("/path1", retrieved.StartPath);
    }

    [Fact]
    public async Task T03_GetAllAsync_WithMultipleScanJobs_ReturnsAll()
    {
        // Arrange
        List<ScanJob> jobs =
        [
            new ScanJob { StartPath = "/path1", Status = "Completed", TotalFilesFound = 10 },
            new ScanJob { StartPath = "/path2", Status = "Running", TotalFilesFound = 0 },
            new ScanJob { StartPath = "/path3", Status = "Completed", TotalFilesFound = 25 }
        ];

        foreach (ScanJob job in jobs)
        {
            await _repository.AddAsync(job);
        }

        // Act
        List<ScanJob> all = await _repository.GetAllAsync();

        // Assert
        Assert.Equal(3, all.Count);
    }

    [Fact]
    public async Task T04_GetLatestAsync_WithMultipleScanJobs_ReturnsNewest()
    {
        // Arrange
        ScanJob job1 = new() { StartPath = "/path1", Status = "Completed", StartedAt = DateTime.UtcNow.AddHours(-2) };
        ScanJob job2 = new() { StartPath = "/path2", Status = "Completed", StartedAt = DateTime.UtcNow.AddHours(-1) };
        ScanJob job3 = new() { StartPath = "/path3", Status = "Running", StartedAt = DateTime.UtcNow };

        await _repository.AddAsync(job1);
        await Task.Delay(10);
        await _repository.AddAsync(job2);
        await Task.Delay(10);
        await _repository.AddAsync(job3);

        // Act
        ScanJob? latest = await _repository.GetLatestAsync();

        // Assert
        Assert.NotNull(latest);
        Assert.Equal(job3.Id, latest.Id);
    }

    [Fact]
    public async Task T05_GetByStartPathAsync_WithValidPath_ReturnsScanJobs()
    {
        // Arrange
        ScanJob job1 = new() { StartPath = "/documents", Status = "Completed", TotalFilesFound = 50 };
        ScanJob job2 = new() { StartPath = "/documents", Status = "Completed", TotalFilesFound = 75 };
        ScanJob job3 = new() { StartPath = "/pictures", Status = "Completed", TotalFilesFound = 30 };

        await _repository.AddAsync(job1);
        await _repository.AddAsync(job2);
        await _repository.AddAsync(job3);

        // Act
        List<ScanJob> results = await _repository.GetByStartPathAsync("/documents");

        // Assert
        Assert.Equal(2, results.Count);
        Assert.All(results, j => Assert.Equal("/documents", j.StartPath));
    }

    [Fact]
    public async Task T06_GetCompletedAsync_WithMixedStatus_ReturnsOnlyCompleted()
    {
        // Arrange
        ScanJob completed1 = new() { StartPath = "/path1", Status = "Completed", TotalFilesFound = 10 };
        ScanJob running = new() { StartPath = "/path2", Status = "Running", TotalFilesFound = 0 };
        ScanJob completed2 = new() { StartPath = "/path3", Status = "Completed", TotalFilesFound = 25 };

        await _repository.AddAsync(completed1);
        await _repository.AddAsync(running);
        await _repository.AddAsync(completed2);

        // Act
        List<ScanJob> completed = await _repository.GetCompletedAsync();

        // Assert
        Assert.Equal(2, completed.Count);
        Assert.All(completed, j => Assert.Equal("Completed", j.Status));
    }

    [Fact]
    public async Task T07_GetRunningAsync_WithMixedStatus_ReturnsOnlyRunning()
    {
        // Arrange
        ScanJob completed = new() { StartPath = "/path1", Status = "Completed", TotalFilesFound = 10 };
        ScanJob running1 = new() { StartPath = "/path2", Status = "Running", TotalFilesFound = 0 };
        ScanJob running2 = new() { StartPath = "/path3", Status = "Running", TotalFilesFound = 5 };

        await _repository.AddAsync(completed);
        await _repository.AddAsync(running1);
        await _repository.AddAsync(running2);

        // Act
        List<ScanJob> running = await _repository.GetRunningAsync();

        // Assert
        Assert.Equal(2, running.Count);
        Assert.All(running, j => Assert.Equal("Running", j.Status));
    }

    [Fact]
    public async Task T08_UpdateAsync_WithValidScanJob_UpdatesSuccessfully()
    {
        // Arrange
        ScanJob scanJob = new() { StartPath = "/test", Status = "Running", TotalFilesFound = 0 };
        await _repository.AddAsync(scanJob);

        // Act
        scanJob.Status = "Completed";
        scanJob.TotalFilesFound = 100;
        scanJob.CompletedAt = DateTime.UtcNow;
        await _repository.UpdateAsync(scanJob);
        ScanJob? updated = await _repository.GetByIdAsync(scanJob.Id);

        // Assert
        Assert.NotNull(updated);
        Assert.Equal("Completed", updated.Status);
        Assert.Equal(100, updated.TotalFilesFound);
    }

    [Fact]
    public async Task T09_DeleteAsync_WithValidId_RemovesScanJob()
    {
        // Arrange
        ScanJob scanJob = new() { StartPath = "/test", Status = "Running" };
        await _repository.AddAsync(scanJob);
        long id = scanJob.Id;

        // Act
        await _repository.DeleteAsync(id);
        ScanJob? deleted = await _repository.GetByIdAsync(id);

        // Assert
        Assert.Null(deleted);
    }

    [Fact]
    public async Task T10_GetCountAsync_WithMultipleScanJobs_ReturnsCorrectCount()
    {
        // Arrange
        List<ScanJob> jobs =
        [
            new ScanJob { StartPath = "/path1", Status = "Completed" },
            new ScanJob { StartPath = "/path2", Status = "Running" },
            new ScanJob { StartPath = "/path3", Status = "Completed" }
        ];

        foreach (ScanJob job in jobs)
        {
            await _repository.AddAsync(job);
        }

        // Act
        int count = await _repository.GetCountAsync();

        // Assert
        Assert.Equal(3, count);
    }

    [Fact]
    public async Task T11_GetTotalFilesScannedAsync_WithMultipleScanJobs_ReturnsTotalSum()
    {
        // Arrange
        List<ScanJob> jobs =
        [
            new ScanJob { StartPath = "/path1", Status = "Completed", TotalFilesFound = 100 },
            new ScanJob { StartPath = "/path2", Status = "Completed", TotalFilesFound = 250 },
            new ScanJob { StartPath = "/path3", Status = "Completed", TotalFilesFound = 150 }
        ];

        foreach (ScanJob job in jobs)
        {
            await _repository.AddAsync(job);
        }

        // Act
        long total = await _repository.GetTotalFilesScannedAsync();

        // Assert
        Assert.Equal(500, total);
    }

    [Fact]
    public async Task T12_DeleteAsync_WithCascade_RemovesFileEntries()
    {
        // Arrange
        ScanJob scanJob = new() { StartPath = "/test", Status = "Running" };
        await _repository.AddAsync(scanJob);

        FileEntryRepository fileRepo = new(_context);
        FileEntry entry = new()
        {
            FileName = "test.txt",
            FullPath = "/test/test.txt",
            DirectoryPath = "/test",
            FileType = ".txt",
            SizeBytes = 100,
            LastModified = DateTime.UtcNow,
            ScanJobId = scanJob.Id
        };
        await fileRepo.AddAsync(entry);

        // Act
        await _repository.DeleteAsync(scanJob.Id);
        FileEntry? deletedEntry = await fileRepo.GetByIdAsync(entry.Id);

        // Assert
        Assert.Null(deletedEntry); // Cascade delete should remove the file entry
    }
}
