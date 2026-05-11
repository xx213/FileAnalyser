using FileVault.Data.Context;
using FileVault.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace FileVault.Data.Repositories;

/// <summary>
/// Repository implementation for ScanJob entity.
/// Handles all database operations for scan jobs using Entity Framework Core.
/// </summary>
public class ScanJobRepository : IScanJobRepository
{
    private readonly FileVaultContext _context;

    /// <summary>
    /// Initializes a new instance of the ScanJobRepository class.
    /// </summary>
    public ScanJobRepository(FileVaultContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));
    }

    /// <summary>
    /// Gets a scan job by its ID.
    /// </summary>
    public async Task<ScanJob?> GetByIdAsync(long id)
    {
        return await _context.ScanJobs
            .Include(s => s.FileEntries)
            .FirstOrDefaultAsync(s => s.Id == id);
    }

    /// <summary>
    /// Gets all scan jobs from the database.
    /// </summary>
    public async Task<List<ScanJob>> GetAllAsync()
    {
        return await _context.ScanJobs
            .Include(s => s.FileEntries)
            .OrderByDescending(s => s.StartedAt)
            .ToListAsync();
    }

    /// <summary>
    /// Gets the most recent scan job.
    /// </summary>
    public async Task<ScanJob?> GetLatestAsync()
    {
        return await _context.ScanJobs
            .Include(s => s.FileEntries)
            .OrderByDescending(s => s.StartedAt)
            .FirstOrDefaultAsync();
    }

    /// <summary>
    /// Gets all scan jobs for a specific path.
    /// </summary>
    public async Task<List<ScanJob>> GetByStartPathAsync(string startPath)
    {
        return string.IsNullOrWhiteSpace(startPath)
            ? []
            : await _context.ScanJobs
            .Where(s => s.StartPath == startPath)
            .Include(s => s.FileEntries)
            .OrderByDescending(s => s.StartedAt)
            .ToListAsync();
    }

    /// <summary>
    /// Gets all completed scan jobs.
    /// </summary>
    public async Task<List<ScanJob>> GetCompletedAsync()
    {
        return await _context.ScanJobs
            .Where(s => s.Status == "Completed")
            .Include(s => s.FileEntries)
            .OrderByDescending(s => s.CompletedAt)
            .ToListAsync();
    }

    /// <summary>
    /// Gets all running (incomplete) scan jobs.
    /// </summary>
    public async Task<List<ScanJob>> GetRunningAsync()
    {
        return await _context.ScanJobs
            .Where(s => s.Status == "Running")
            .Include(s => s.FileEntries)
            .OrderByDescending(s => s.StartedAt)
            .ToListAsync();
    }

    /// <summary>
    /// Adds a new scan job to the database.
    /// </summary>
    public async Task AddAsync(ScanJob scanJob)
    {
        if (scanJob == null)
        {
            throw new ArgumentNullException(nameof(scanJob));
        }

        _ = await _context.ScanJobs.AddAsync(scanJob);
        _ = await _context.SaveChangesAsync();
    }

    /// <summary>
    /// Updates an existing scan job.
    /// </summary>
    public async Task UpdateAsync(ScanJob scanJob)
    {
        if (scanJob == null)
        {
            throw new ArgumentNullException(nameof(scanJob));
        }

        _ = _context.ScanJobs.Update(scanJob);
        _ = await _context.SaveChangesAsync();
    }

    /// <summary>
    /// Deletes a scan job by its ID (cascades to FileEntries).
    /// </summary>
    public async Task DeleteAsync(long id)
    {
        ScanJob? scanJob = await _context.ScanJobs.FindAsync(id);
        if (scanJob != null)
        {
            _ = _context.ScanJobs.Remove(scanJob);
            _ = await _context.SaveChangesAsync();
        }
    }

    /// <summary>
    /// Gets the count of all scan jobs.
    /// </summary>
    public async Task<int> GetCountAsync()
    {
        return await _context.ScanJobs.CountAsync();
    }

    /// <summary>
    /// Gets the total number of files found across all scans.
    /// </summary>
    public async Task<long> GetTotalFilesScannedAsync()
    {
        return await _context.ScanJobs
            .SumAsync(s => (long)s.TotalFilesFound);
    }
}
