using FileVault.Data.Context;
using FileVault.Data.Models;
using FileVault.Data.Repositories;
using Microsoft.EntityFrameworkCore;

namespace FileVault.Tests.Unit;

/// <summary>
/// Unit tests for FileEntryRepository.
/// Tests all CRUD operations using in-memory SQLite database.
/// </summary>
public class FileEntryRepositoryTests : IAsyncLifetime
{
    private DbContextOptions<FileVaultContext> _options = null!;
    private FileVaultContext _context = null!;
    private FileEntryRepository _repository = null!;

    public async Task InitializeAsync()
    {
        // Create in-memory database options
        _options = new DbContextOptionsBuilder<FileVaultContext>()
            .UseInMemoryDatabase(databaseName: $"FileVaultTest_{Guid.NewGuid()}")
            .Options;

        // Create context and repository
        _context = new FileVaultContext(_options);
        _repository = new FileEntryRepository(_context);

        // Ensure database is created
        await _context.Database.EnsureCreatedAsync();
    }

    public async Task DisposeAsync()
    {
        await _context.Database.EnsureDeletedAsync();
        await _context.DisposeAsync();
    }

    [Fact]
    public async Task T01_AddAsync_WithValidEntry_SavesSuccessfully()
    {
        // Arrange
        var scanJob = new ScanJob { StartPath = "/test", Status = "Running" };
        await _context.ScanJobs.AddAsync(scanJob);
        await _context.SaveChangesAsync();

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

        // Act
        await _repository.AddAsync(entry);

        // Assert
        var saved = await _repository.GetByIdAsync(entry.Id);
        Assert.NotNull(saved);
        Assert.Equal("test.txt", saved.FileName);
        Assert.Equal("/test/test.txt", saved.FullPath);
    }

    [Fact]
    public async Task T02_GetByIdAsync_WithValidId_ReturnsEntry()
    {
        // Arrange
        var scanJob = new ScanJob { StartPath = "/test", Status = "Running" };
        await _context.ScanJobs.AddAsync(scanJob);
        await _context.SaveChangesAsync();

        var entry = new FileEntry
        {
            FileName = "document.pdf",
            FullPath = "/test/document.pdf",
            DirectoryPath = "/test",
            FileType = ".pdf",
            SizeBytes = 5000,
            LastModified = DateTime.UtcNow,
            ScanJobId = scanJob.Id
        };
        await _repository.AddAsync(entry);

        // Act
        var retrieved = await _repository.GetByIdAsync(entry.Id);

        // Assert
        Assert.NotNull(retrieved);
        Assert.Equal(entry.Id, retrieved.Id);
        Assert.Equal("document.pdf", retrieved.FileName);
    }

    [Fact]
    public async Task T03_GetAllAsync_WithMultipleEntries_ReturnsAll()
    {
        // Arrange
        var scanJob = new ScanJob { StartPath = "/test", Status = "Running" };
        await _context.ScanJobs.AddAsync(scanJob);
        await _context.SaveChangesAsync();

        var entries = new List<FileEntry>
        {
            new FileEntry { FileName = "file1.txt", FullPath = "/test/file1.txt", DirectoryPath = "/test", FileType = ".txt", SizeBytes = 100, LastModified = DateTime.UtcNow, ScanJobId = scanJob.Id },
            new FileEntry { FileName = "file2.txt", FullPath = "/test/file2.txt", DirectoryPath = "/test", FileType = ".txt", SizeBytes = 200, LastModified = DateTime.UtcNow, ScanJobId = scanJob.Id },
            new FileEntry { FileName = "file3.txt", FullPath = "/test/file3.txt", DirectoryPath = "/test", FileType = ".txt", SizeBytes = 300, LastModified = DateTime.UtcNow, ScanJobId = scanJob.Id }
        };

        // Act
        await _repository.AddRangeAsync(entries);
        var all = await _repository.GetAllAsync();

        // Assert
        Assert.NotEmpty(all);
        Assert.Equal(3, all.Count);
    }

    [Fact]
    public async Task T04_GetByScanJobAsync_WithValidScanJobId_ReturnsEntriesForJob()
    {
        // Arrange
        var scanJob1 = new ScanJob { StartPath = "/path1", Status = "Running" };
        var scanJob2 = new ScanJob { StartPath = "/path2", Status = "Running" };
        await _context.ScanJobs.AddAsync(scanJob1);
        await _context.ScanJobs.AddAsync(scanJob2);
        await _context.SaveChangesAsync();

        var entries1 = new List<FileEntry>
        {
            new FileEntry { FileName = "file1.txt", FullPath = "/path1/file1.txt", DirectoryPath = "/path1", FileType = ".txt", SizeBytes = 100, LastModified = DateTime.UtcNow, ScanJobId = scanJob1.Id },
            new FileEntry { FileName = "file2.txt", FullPath = "/path1/file2.txt", DirectoryPath = "/path1", FileType = ".txt", SizeBytes = 200, LastModified = DateTime.UtcNow, ScanJobId = scanJob1.Id }
        };

        await _repository.AddRangeAsync(entries1);

        // Act
        var results = await _repository.GetByScanJobAsync(scanJob1.Id);

        // Assert
        Assert.Equal(2, results.Count);
        Assert.All(results, e => Assert.Equal(scanJob1.Id, e.ScanJobId));
    }

    [Fact]
    public async Task T05_ExistsAsync_WithExistingPath_ReturnsTrue()
    {
        // Arrange
        var scanJob = new ScanJob { StartPath = "/test", Status = "Running" };
        await _context.ScanJobs.AddAsync(scanJob);
        await _context.SaveChangesAsync();

        var entry = new FileEntry
        {
            FileName = "exists.txt",
            FullPath = "/test/exists.txt",
            DirectoryPath = "/test",
            FileType = ".txt",
            SizeBytes = 100,
            LastModified = DateTime.UtcNow,
            ScanJobId = scanJob.Id
        };
        await _repository.AddAsync(entry);

        // Act
        var exists = await _repository.ExistsAsync("/test/exists.txt");

        // Assert
        Assert.True(exists);
    }

    [Fact]
    public async Task T06_ExistsAsync_WithNonExistentPath_ReturnsFalse()
    {
        // Act
        var exists = await _repository.ExistsAsync("/nonexistent/path.txt");

        // Assert
        Assert.False(exists);
    }

    [Fact]
    public async Task T07_UpdateAsync_WithValidEntry_UpdatesSuccessfully()
    {
        // Arrange
        var scanJob = new ScanJob { StartPath = "/test", Status = "Running" };
        await _context.ScanJobs.AddAsync(scanJob);
        await _context.SaveChangesAsync();

        var entry = new FileEntry
        {
            FileName = "original.txt",
            FullPath = "/test/original.txt",
            DirectoryPath = "/test",
            FileType = ".txt",
            SizeBytes = 100,
            LastModified = DateTime.UtcNow,
            ScanJobId = scanJob.Id
        };
        await _repository.AddAsync(entry);

        // Act
        entry.SizeBytes = 200;
        await _repository.UpdateAsync(entry);
        var updated = await _repository.GetByIdAsync(entry.Id);

        // Assert
        Assert.NotNull(updated);
        Assert.Equal(200, updated.SizeBytes);
    }

    [Fact]
    public async Task T08_DeleteAsync_WithValidId_RemovesEntry()
    {
        // Arrange
        var scanJob = new ScanJob { StartPath = "/test", Status = "Running" };
        await _context.ScanJobs.AddAsync(scanJob);
        await _context.SaveChangesAsync();

        var entry = new FileEntry
        {
            FileName = "delete.txt",
            FullPath = "/test/delete.txt",
            DirectoryPath = "/test",
            FileType = ".txt",
            SizeBytes = 100,
            LastModified = DateTime.UtcNow,
            ScanJobId = scanJob.Id
        };
        await _repository.AddAsync(entry);
        var id = entry.Id;

        // Act
        await _repository.DeleteAsync(id);
        var deleted = await _repository.GetByIdAsync(id);

        // Assert
        Assert.Null(deleted);
    }

    [Fact]
    public async Task T09_GetCountByScanJobAsync_WithValidScanJobId_ReturnsCorrectCount()
    {
        // Arrange
        var scanJob = new ScanJob { StartPath = "/test", Status = "Running" };
        await _context.ScanJobs.AddAsync(scanJob);
        await _context.SaveChangesAsync();

        var entries = new List<FileEntry>
        {
            new FileEntry { FileName = "file1.txt", FullPath = "/test/file1.txt", DirectoryPath = "/test", FileType = ".txt", SizeBytes = 100, LastModified = DateTime.UtcNow, ScanJobId = scanJob.Id },
            new FileEntry { FileName = "file2.txt", FullPath = "/test/file2.txt", DirectoryPath = "/test", FileType = ".txt", SizeBytes = 200, LastModified = DateTime.UtcNow, ScanJobId = scanJob.Id },
            new FileEntry { FileName = "file3.txt", FullPath = "/test/file3.txt", DirectoryPath = "/test", FileType = ".txt", SizeBytes = 300, LastModified = DateTime.UtcNow, ScanJobId = scanJob.Id }
        };
        await _repository.AddRangeAsync(entries);

        // Act
        var count = await _repository.GetCountByScanJobAsync(scanJob.Id);

        // Assert
        Assert.Equal(3, count);
    }

    [Fact]
    public async Task T10_GetByFullPathAsync_WithValidPath_ReturnsEntry()
    {
        // Arrange
        var scanJob = new ScanJob { StartPath = "/test", Status = "Running" };
        await _context.ScanJobs.AddAsync(scanJob);
        await _context.SaveChangesAsync();

        var entry = new FileEntry
        {
            FileName = "specific.txt",
            FullPath = "/test/specific.txt",
            DirectoryPath = "/test",
            FileType = ".txt",
            SizeBytes = 100,
            LastModified = DateTime.UtcNow,
            ScanJobId = scanJob.Id
        };
        await _repository.AddAsync(entry);

        // Act
        var result = await _repository.GetByFullPathAsync("/test/specific.txt");

        // Assert
        Assert.NotNull(result);
        Assert.Equal("specific.txt", result.FileName);
    }
}
