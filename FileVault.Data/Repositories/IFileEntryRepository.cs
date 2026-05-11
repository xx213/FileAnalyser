using FileVault.Data.Models;

namespace FileVault.Data.Repositories;

/// <summary>
/// Repository interface for FileEntry entity.
/// Provides abstraction for data access operations on file entries.
/// </summary>
public interface IFileEntryRepository
{
    /// <summary>
    /// Gets a file entry by its ID.
    /// </summary>
    Task<FileEntry?> GetByIdAsync(long id);

    /// <summary>
    /// Gets all file entries from the database.
    /// </summary>
    Task<List<FileEntry>> GetAllAsync();

    /// <summary>
    /// Gets all file entries for a specific scan job.
    /// </summary>
    Task<List<FileEntry>> GetByScanJobAsync(long scanJobId);

    /// <summary>
    /// Gets a file entry by its full path.
    /// </summary>
    Task<FileEntry?> GetByFullPathAsync(string fullPath);

    /// <summary>
    /// Adds a new file entry to the database.
    /// </summary>
    Task AddAsync(FileEntry entry);

    /// <summary>
    /// Adds multiple file entries to the database in batch.
    /// </summary>
    Task AddRangeAsync(IEnumerable<FileEntry> entries);

    /// <summary>
    /// Updates an existing file entry.
    /// </summary>
    Task UpdateAsync(FileEntry entry);

    /// <summary>
    /// Deletes a file entry by its ID.
    /// </summary>
    Task DeleteAsync(long id);

    /// <summary>
    /// Checks if a file entry exists by full path.
    /// </summary>
    Task<bool> ExistsAsync(string fullPath);

    /// <summary>
    /// Gets the count of file entries for a specific scan job.
    /// </summary>
    Task<int> GetCountByScanJobAsync(long scanJobId);
}
