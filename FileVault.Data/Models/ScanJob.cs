namespace FileVault.Data.Models;

/// <summary>
/// Represents a file scanning operation/session.
/// Tracks when a scan started, completed, and how many files were found.
/// </summary>
public class ScanJob
{
    /// <summary>Unique identifier for the scan job.</summary>
    public int Id { get; set; }

    /// <summary>Root directory path that was scanned.</summary>
    public string StartPath { get; set; } = string.Empty;

    /// <summary>When the scan started.</summary>
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;

    /// <summary>When the scan completed (null if still running).</summary>
    public DateTime? CompletedAt { get; set; }

    /// <summary>Status of the scan (Running, Completed, Cancelled, Failed).</summary>
    public string Status { get; set; } = "Running";

    /// <summary>Total number of files discovered in this scan.</summary>
    public int TotalFilesFound { get; set; } = 0;

    /// <summary>Whether the scan was recursive (included subfolders).</summary>
    public bool IsRecursive { get; set; } = true;

    /// <summary>Navigation property: Files found in this scan.</summary>
    public virtual ICollection<FileEntry> FileEntries { get; set; } = new List<FileEntry>();
}
