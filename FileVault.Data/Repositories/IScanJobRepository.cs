using FileVault.Data.Models;

namespace FileVault.Data.Repositories;

/// <summary>
/// Repository interface for ScanJob entity.
/// Provides abstraction for data access operations on scan jobs.
/// </summary>
public interface IScanJobRepository
{
    /// <summary>
    /// Gets a scan job by its ID.
    /// </summary>
    Task<ScanJob?> GetByIdAsync(long id);

    /// <summary>
    /// Gets all scan jobs from the database.
    /// </summary>
    Task<List<ScanJob>> GetAllAsync();

    /// <summary>
    /// Gets the most recent scan job.
    /// </summary>
    Task<ScanJob?> GetLatestAsync();

    /// <summary>
    /// Gets all scan jobs for a specific path.
    /// </summary>
    Task<List<ScanJob>> GetByStartPathAsync(string startPath);

    /// <summary>
    /// Gets all completed scan jobs.
    /// </summary>
    Task<List<ScanJob>> GetCompletedAsync();

    /// <summary>
    /// Gets all running (incomplete) scan jobs.
    /// </summary>
    Task<List<ScanJob>> GetRunningAsync();

    /// <summary>
    /// Adds a new scan job to the database.
    /// </summary>
    Task AddAsync(ScanJob scanJob);

    /// <summary>
    /// Updates an existing scan job.
    /// </summary>
    Task UpdateAsync(ScanJob scanJob);

    /// <summary>
    /// Deletes a scan job by its ID (cascades to FileEntries).
    /// </summary>
    Task DeleteAsync(long id);

    /// <summary>
    /// Gets the count of all scan jobs.
    /// </summary>
    Task<int> GetCountAsync();

    /// <summary>
    /// Gets the total number of files found across all scans.
    /// </summary>
    Task<long> GetTotalFilesScannedAsync();
}
