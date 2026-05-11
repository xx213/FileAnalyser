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
        _ = await _context.Database.EnsureCreatedAsync();
    }

    public async Task DisposeAsync()
    {
        _ = await _context.Database.EnsureDeletedAsync();
        await _context.DisposeAsync();
    }

    [Fact]
    public async Task T01_AddAsync_WithValidEntry_SavesSuccessfully()
    {
        // Arrange
        ScanJob scanJob = new() { StartPath = "/test", Status = "Running" };
        _ = await _context.ScanJobs.AddAsync(scanJob);
        _ = await _context.SaveChangesAsync();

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

        // Act
        await _repository.AddAsync(entry);

        // Assert
        FileEntry? saved = await _repository.GetByIdAsync(entry.Id);
        Assert.NotNull(saved);
        Assert.Equal("test.txt", saved.FileName);
        Assert.Equal("/test/test.txt", saved.FullPath);
    }

    [Fact]
    public async Task T02_GetByIdAsync_WithValidId_ReturnsEntry()
    {
        // Arrange
        ScanJob scanJob = new() { StartPath = "/test", Status = "Running" };
        _ = await _context.ScanJobs.AddAsync(scanJob);
        _ = await _context.SaveChangesAsync();

        FileEntry entry = new()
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
        FileEntry? retrieved = await _repository.GetByIdAsync(entry.Id);

        // Assert
        Assert.NotNull(retrieved);
        Assert.Equal(entry.Id, retrieved.Id);
        Assert.Equal("document.pdf", retrieved.FileName);
    }

    [Fact]
    public async Task T03_GetAllAsync_WithMultipleEntries_ReturnsAll()
    {
        // Arrange
        ScanJob scanJob = new() { StartPath = "/test", Status = "Running" };
        _ = await _context.ScanJobs.AddAsync(scanJob);
        _ = await _context.SaveChangesAsync();

        List<FileEntry> entries =
        [
            new FileEntry { FileName = "file1.txt", FullPath = "/test/file1.txt", DirectoryPath = "/test", FileType = ".txt", SizeBytes = 100, LastModified = DateTime.UtcNow, ScanJobId = scanJob.Id },
            new FileEntry { FileName = "file2.txt", FullPath = "/test/file2.txt", DirectoryPath = "/test", FileType = ".txt", SizeBytes = 200, LastModified = DateTime.UtcNow, ScanJobId = scanJob.Id },
            new FileEntry { FileName = "file3.txt", FullPath = "/test/file3.txt", DirectoryPath = "/test", FileType = ".txt", SizeBytes = 300, LastModified = DateTime.UtcNow, ScanJobId = scanJob.Id }
        ];

        // Act
        await _repository.AddRangeAsync(entries);
        List<FileEntry> all = await _repository.GetAllAsync();

        // Assert
        Assert.NotEmpty(all);
        Assert.Equal(3, all.Count);
    }

    [Fact]
    public async Task T04_GetByScanJobAsync_WithValidScanJobId_ReturnsEntriesForJob()
    {
        // Arrange
        ScanJob scanJob1 = new() { StartPath = "/path1", Status = "Running" };
        ScanJob scanJob2 = new() { StartPath = "/path2", Status = "Running" };
        _ = await _context.ScanJobs.AddAsync(scanJob1);
        _ = await _context.ScanJobs.AddAsync(scanJob2);
        _ = await _context.SaveChangesAsync();

        List<FileEntry> entries1 =
        [
            new FileEntry { FileName = "file1.txt", FullPath = "/path1/file1.txt", DirectoryPath = "/path1", FileType = ".txt", SizeBytes = 100, LastModified = DateTime.UtcNow, ScanJobId = scanJob1.Id },
            new FileEntry { FileName = "file2.txt", FullPath = "/path1/file2.txt", DirectoryPath = "/path1", FileType = ".txt", SizeBytes = 200, LastModified = DateTime.UtcNow, ScanJobId = scanJob1.Id }
        ];

        await _repository.AddRangeAsync(entries1);

        // Act
        List<FileEntry> results = await _repository.GetByScanJobAsync(scanJob1.Id);

        // Assert
        Assert.Equal(2, results.Count);
        Assert.All(results, e => Assert.Equal(scanJob1.Id, e.ScanJobId));
    }

    [Fact]
    public async Task T05_ExistsAsync_WithExistingPath_ReturnsTrue()
    {
        // Arrange
        ScanJob scanJob = new() { StartPath = "/test", Status = "Running" };
        _ = await _context.ScanJobs.AddAsync(scanJob);
        _ = await _context.SaveChangesAsync();

        FileEntry entry = new()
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
        bool exists = await _repository.ExistsAsync("/test/exists.txt");

        // Assert
        Assert.True(exists);
    }

    [Fact]
    public async Task T06_ExistsAsync_WithNonExistentPath_ReturnsFalse()
    {
        // Act
        bool exists = await _repository.ExistsAsync("/nonexistent/path.txt");

        // Assert
        Assert.False(exists);
    }

    [Fact]
    public async Task T07_UpdateAsync_WithValidEntry_UpdatesSuccessfully()
    {
        // Arrange
        ScanJob scanJob = new() { StartPath = "/test", Status = "Running" };
        _ = await _context.ScanJobs.AddAsync(scanJob);
        _ = await _context.SaveChangesAsync();

        FileEntry entry = new()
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
        FileEntry? updated = await _repository.GetByIdAsync(entry.Id);

        // Assert
        Assert.NotNull(updated);
        Assert.Equal(200, updated.SizeBytes);
    }

    [Fact]
    public async Task T08_DeleteAsync_WithValidId_RemovesEntry()
    {
        // Arrange
        ScanJob scanJob = new() { StartPath = "/test", Status = "Running" };
        _ = await _context.ScanJobs.AddAsync(scanJob);
        _ = await _context.SaveChangesAsync();

        FileEntry entry = new()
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
        long id = entry.Id;

        // Act
        await _repository.DeleteAsync(id);
        FileEntry? deleted = await _repository.GetByIdAsync(id);

        // Assert
        Assert.Null(deleted);
    }

    [Fact]
    public async Task T09_GetCountByScanJobAsync_WithValidScanJobId_ReturnsCorrectCount()
    {
        // Arrange
        ScanJob scanJob = new() { StartPath = "/test", Status = "Running" };
        _ = await _context.ScanJobs.AddAsync(scanJob);
        _ = await _context.SaveChangesAsync();

        List<FileEntry> entries =
        [
            new FileEntry { FileName = "file1.txt", FullPath = "/test/file1.txt", DirectoryPath = "/test", FileType = ".txt", SizeBytes = 100, LastModified = DateTime.UtcNow, ScanJobId = scanJob.Id },
            new FileEntry { FileName = "file2.txt", FullPath = "/test/file2.txt", DirectoryPath = "/test", FileType = ".txt", SizeBytes = 200, LastModified = DateTime.UtcNow, ScanJobId = scanJob.Id },
            new FileEntry { FileName = "file3.txt", FullPath = "/test/file3.txt", DirectoryPath = "/test", FileType = ".txt", SizeBytes = 300, LastModified = DateTime.UtcNow, ScanJobId = scanJob.Id }
        ];
        await _repository.AddRangeAsync(entries);

        // Act
        int count = await _repository.GetCountByScanJobAsync(scanJob.Id);

        // Assert
        Assert.Equal(3, count);
    }

    [Fact]
    public async Task T10_GetByFullPathAsync_WithValidPath_ReturnsEntry()
    {
        // Arrange
        ScanJob scanJob = new() { StartPath = "/test", Status = "Running" };
        _ = await _context.ScanJobs.AddAsync(scanJob);
        _ = await _context.SaveChangesAsync();

        FileEntry entry = new()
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
        FileEntry? result = await _repository.GetByFullPathAsync("/test/specific.txt");

        // Assert
        Assert.NotNull(result);
        Assert.Equal("specific.txt", result.FileName);
    }
}
