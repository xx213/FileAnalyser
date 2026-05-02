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

        await _context.Database.EnsureCreatedAsync();
    }

    public async Task DisposeAsync()
    {
        await _context.Database.EnsureDeletedAsync();
        await _context.DisposeAsync();
    }

    [Fact]
    public async Task T01_AddAsync_WithValidScanJob_SavesSuccessfully()
    {
        // Arrange
        var scanJob = new ScanJob
        {
            StartPath = "/test",
            Status = "Running",
            TotalFilesFound = 0,
            IsRecursive = true
        };

        // Act
        await _repository.AddAsync(scanJob);

        // Assert
        var saved = await _repository.GetByIdAsync(scanJob.Id);
        Assert.NotNull(saved);
        Assert.Equal("/test", saved.StartPath);
        Assert.Equal("Running", saved.Status);
    }

    [Fact]
    public async Task T02_GetByIdAsync_WithValidId_ReturnsScanJob()
    {
        // Arrange
        var scanJob = new ScanJob { StartPath = "/path1", Status = "Running" };
        await _repository.AddAsync(scanJob);

        // Act
        var retrieved = await _repository.GetByIdAsync(scanJob.Id);

        // Assert
        Assert.NotNull(retrieved);
        Assert.Equal(scanJob.Id, retrieved.Id);
        Assert.Equal("/path1", retrieved.StartPath);
    }

    [Fact]
    public async Task T03_GetAllAsync_WithMultipleScanJobs_ReturnsAll()
    {
        // Arrange
        var jobs = new List<ScanJob>
        {
            new ScanJob { StartPath = "/path1", Status = "Completed", TotalFilesFound = 10 },
            new ScanJob { StartPath = "/path2", Status = "Running", TotalFilesFound = 0 },
            new ScanJob { StartPath = "/path3", Status = "Completed", TotalFilesFound = 25 }
        };

        foreach (var job in jobs)
            await _repository.AddAsync(job);

        // Act
        var all = await _repository.GetAllAsync();

        // Assert
        Assert.Equal(3, all.Count);
    }

    [Fact]
    public async Task T04_GetLatestAsync_WithMultipleScanJobs_ReturnsNewest()
    {
        // Arrange
        var job1 = new ScanJob { StartPath = "/path1", Status = "Completed", StartedAt = DateTime.UtcNow.AddHours(-2) };
        var job2 = new ScanJob { StartPath = "/path2", Status = "Completed", StartedAt = DateTime.UtcNow.AddHours(-1) };
        var job3 = new ScanJob { StartPath = "/path3", Status = "Running", StartedAt = DateTime.UtcNow };

        await _repository.AddAsync(job1);
        await Task.Delay(10);
        await _repository.AddAsync(job2);
        await Task.Delay(10);
        await _repository.AddAsync(job3);

        // Act
        var latest = await _repository.GetLatestAsync();

        // Assert
        Assert.NotNull(latest);
        Assert.Equal(job3.Id, latest.Id);
    }

    [Fact]
    public async Task T05_GetByStartPathAsync_WithValidPath_ReturnsScanJobs()
    {
        // Arrange
        var job1 = new ScanJob { StartPath = "/documents", Status = "Completed", TotalFilesFound = 50 };
        var job2 = new ScanJob { StartPath = "/documents", Status = "Completed", TotalFilesFound = 75 };
        var job3 = new ScanJob { StartPath = "/pictures", Status = "Completed", TotalFilesFound = 30 };

        await _repository.AddAsync(job1);
        await _repository.AddAsync(job2);
        await _repository.AddAsync(job3);

        // Act
        var results = await _repository.GetByStartPathAsync("/documents");

        // Assert
        Assert.Equal(2, results.Count);
        Assert.All(results, j => Assert.Equal("/documents", j.StartPath));
    }

    [Fact]
    public async Task T06_GetCompletedAsync_WithMixedStatus_ReturnsOnlyCompleted()
    {
        // Arrange
        var completed1 = new ScanJob { StartPath = "/path1", Status = "Completed", TotalFilesFound = 10 };
        var running = new ScanJob { StartPath = "/path2", Status = "Running", TotalFilesFound = 0 };
        var completed2 = new ScanJob { StartPath = "/path3", Status = "Completed", TotalFilesFound = 25 };

        await _repository.AddAsync(completed1);
        await _repository.AddAsync(running);
        await _repository.AddAsync(completed2);

        // Act
        var completed = await _repository.GetCompletedAsync();

        // Assert
        Assert.Equal(2, completed.Count);
        Assert.All(completed, j => Assert.Equal("Completed", j.Status));
    }

    [Fact]
    public async Task T07_GetRunningAsync_WithMixedStatus_ReturnsOnlyRunning()
    {
        // Arrange
        var completed = new ScanJob { StartPath = "/path1", Status = "Completed", TotalFilesFound = 10 };
        var running1 = new ScanJob { StartPath = "/path2", Status = "Running", TotalFilesFound = 0 };
        var running2 = new ScanJob { StartPath = "/path3", Status = "Running", TotalFilesFound = 5 };

        await _repository.AddAsync(completed);
        await _repository.AddAsync(running1);
        await _repository.AddAsync(running2);

        // Act
        var running = await _repository.GetRunningAsync();

        // Assert
        Assert.Equal(2, running.Count);
        Assert.All(running, j => Assert.Equal("Running", j.Status));
    }

    [Fact]
    public async Task T08_UpdateAsync_WithValidScanJob_UpdatesSuccessfully()
    {
        // Arrange
        var scanJob = new ScanJob { StartPath = "/test", Status = "Running", TotalFilesFound = 0 };
        await _repository.AddAsync(scanJob);

        // Act
        scanJob.Status = "Completed";
        scanJob.TotalFilesFound = 100;
        scanJob.CompletedAt = DateTime.UtcNow;
        await _repository.UpdateAsync(scanJob);
        var updated = await _repository.GetByIdAsync(scanJob.Id);

        // Assert
        Assert.NotNull(updated);
        Assert.Equal("Completed", updated.Status);
        Assert.Equal(100, updated.TotalFilesFound);
    }

    [Fact]
    public async Task T09_DeleteAsync_WithValidId_RemovesScanJob()
    {
        // Arrange
        var scanJob = new ScanJob { StartPath = "/test", Status = "Running" };
        await _repository.AddAsync(scanJob);
        var id = scanJob.Id;

        // Act
        await _repository.DeleteAsync(id);
        var deleted = await _repository.GetByIdAsync(id);

        // Assert
        Assert.Null(deleted);
    }

    [Fact]
    public async Task T10_GetCountAsync_WithMultipleScanJobs_ReturnsCorrectCount()
    {
        // Arrange
        var jobs = new List<ScanJob>
        {
            new ScanJob { StartPath = "/path1", Status = "Completed" },
            new ScanJob { StartPath = "/path2", Status = "Running" },
            new ScanJob { StartPath = "/path3", Status = "Completed" }
        };

        foreach (var job in jobs)
            await _repository.AddAsync(job);

        // Act
        var count = await _repository.GetCountAsync();

        // Assert
        Assert.Equal(3, count);
    }

    [Fact]
    public async Task T11_GetTotalFilesScannedAsync_WithMultipleScanJobs_ReturnsTotalSum()
    {
        // Arrange
        var jobs = new List<ScanJob>
        {
            new ScanJob { StartPath = "/path1", Status = "Completed", TotalFilesFound = 100 },
            new ScanJob { StartPath = "/path2", Status = "Completed", TotalFilesFound = 250 },
            new ScanJob { StartPath = "/path3", Status = "Completed", TotalFilesFound = 150 }
        };

        foreach (var job in jobs)
            await _repository.AddAsync(job);

        // Act
        var total = await _repository.GetTotalFilesScannedAsync();

        // Assert
        Assert.Equal(500, total);
    }

    [Fact]
    public async Task T12_DeleteAsync_WithCascade_RemovesFileEntries()
    {
        // Arrange
        var scanJob = new ScanJob { StartPath = "/test", Status = "Running" };
        await _repository.AddAsync(scanJob);

        var fileRepo = new FileEntryRepository(_context);
        var entry = new FileEntry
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
        var deletedEntry = await fileRepo.GetByIdAsync(entry.Id);

        // Assert
        Assert.Null(deletedEntry); // Cascade delete should remove the file entry
    }
}
