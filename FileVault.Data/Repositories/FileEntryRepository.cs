using FileVault.Data.Context;
using FileVault.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace FileVault.Data.Repositories;

/// <summary>
/// Repository implementation for FileEntry entity.
/// Handles all database operations for file entries using Entity Framework Core.
/// </summary>
public class FileEntryRepository : IFileEntryRepository
{
    private readonly FileVaultContext _context;

    /// <summary>
    /// Initializes a new instance of the FileEntryRepository class.
    /// </summary>
    public FileEntryRepository(FileVaultContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    /// <summary>
    /// Gets a file entry by its ID.
    /// </summary>
    public async Task<FileEntry?> GetByIdAsync(long id)
    {
        return await _context.FileEntries
            .Include(f => f.ScanJob)
            .Include(f => f.Analyses)
            .FirstOrDefaultAsync(f => f.Id == id);
    }

    /// <summary>
    /// Gets all file entries from the database.
    /// </summary>
    public async Task<List<FileEntry>> GetAllAsync()
    {
        return await _context.FileEntries
            .Include(f => f.ScanJob)
            .Include(f => f.Analyses)
            .ToListAsync();
    }

    /// <summary>
    /// Gets all file entries for a specific scan job.
    /// </summary>
    public async Task<List<FileEntry>> GetByScanJobAsync(long scanJobId)
    {
        return await _context.FileEntries
            .Where(f => f.ScanJobId == scanJobId)
            .Include(f => f.ScanJob)
            .Include(f => f.Analyses)
            .ToListAsync();
    }

    /// <summary>
    /// Gets a file entry by its full path.
    /// </summary>
    public async Task<FileEntry?> GetByFullPathAsync(string fullPath)
    {
        return string.IsNullOrWhiteSpace(fullPath)
            ? null
            : await _context.FileEntries
            .Include(f => f.ScanJob)
            .Include(f => f.Analyses)
            .FirstOrDefaultAsync(f => f.FullPath == fullPath);
    }

    /// <summary>
    /// Adds a new file entry to the database.
    /// </summary>
    public async Task AddAsync(FileEntry entry)
    {
        if (entry == null)
        {
            throw new ArgumentNullException(nameof(entry));
        }

        _ = await _context.FileEntries.AddAsync(entry);
        _ = await _context.SaveChangesAsync();
    }

    /// <summary>
    /// Adds multiple file entries to the database in batch.
    /// </summary>
    public async Task AddRangeAsync(IEnumerable<FileEntry> entries)
    {
        if (entries == null)
        {
            throw new ArgumentNullException(nameof(entries));
        }

        List<FileEntry> entriesList = entries.ToList();
        if (!entriesList.Any())
        {
            return;
        }

        await _context.FileEntries.AddRangeAsync(entriesList);
        _ = await _context.SaveChangesAsync();
    }

    /// <summary>
    /// Updates an existing file entry.
    /// </summary>
    public async Task UpdateAsync(FileEntry entry)
    {
        if (entry == null)
        {
            throw new ArgumentNullException(nameof(entry));
        }

        _ = _context.FileEntries.Update(entry);
        _ = await _context.SaveChangesAsync();
    }

    /// <summary>
    /// Deletes a file entry by its ID.
    /// </summary>
    public async Task DeleteAsync(long id)
    {
        FileEntry? entry = await _context.FileEntries.FindAsync(id);
        if (entry != null)
        {
            _ = _context.FileEntries.Remove(entry);
            _ = await _context.SaveChangesAsync();
        }
    }

    /// <summary>
    /// Checks if a file entry exists by full path.
    /// </summary>
    public async Task<bool> ExistsAsync(string fullPath)
    {
        return !string.IsNullOrWhiteSpace(fullPath) && await _context.FileEntries
            .AnyAsync(f => f.FullPath == fullPath);
    }

    /// <summary>
    /// Gets the count of file entries for a specific scan job.
    /// </summary>
    public async Task<int> GetCountByScanJobAsync(long scanJobId)
    {
        return await _context.FileEntries
            .CountAsync(f => f.ScanJobId == scanJobId);
    }
}
