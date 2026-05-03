namespace FileVault.Core.Scanning;

/// <summary>
/// Represents progress information during a file scanning operation.
/// Used with IProgress<ScanProgress> for real-time UI updates.
/// </summary>
public class ScanProgress
{
    /// <summary>
    /// Gets or sets the current number of files scanned.
    /// </summary>
    public int FilesScanned { get; set; }

    /// <summary>
    /// Gets or sets the current number of folders scanned.
    /// </summary>
    public int FoldersScanned { get; set; }

    /// <summary>
    /// Gets or sets the current scanning directory path.
    /// </summary>
    public string CurrentPath { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets the total bytes scanned so far.
    /// </summary>
    public long TotalBytes { get; set; }

    /// <summary>
    /// Gets or sets the completion percentage (0-100).
    /// Note: This is estimated based on elapsed time or known directory count.
    /// </summary>
    public double Percentage { get; set; }

    /// <summary>
    /// Gets or sets the elapsed time since scan started.
    /// </summary>
    public TimeSpan Elapsed { get; set; }

    /// <summary>
    /// Gets or sets the estimated remaining time (if calculation is possible).
    /// </summary>
    public TimeSpan? EstimatedRemaining { get; set; }

    /// <summary>
    /// Gets or sets any error message that occurred during scanning.
    /// </summary>
    public string? ErrorMessage { get; set; }

    /// <summary>
    /// Gets or sets whether the scan has completed.
    /// </summary>
    public bool IsComplete { get; set; }

    /// <summary>
    /// Gets or sets the most recently discovered file entry (for live streaming to UI).
    /// </summary>
    public FileVault.Data.Models.FileEntry? LatestFile { get; set; }

    /// <summary>
    /// Calculates files scanned per second.
    /// </summary>
    public double FilesPerSecond => Elapsed.TotalSeconds > 0 ? FilesScanned / Elapsed.TotalSeconds : 0;

    /// <summary>
    /// Calculates bytes scanned per second (useful for estimating time remaining).
    /// </summary>
    public double BytesPerSecond => Elapsed.TotalSeconds > 0 ? TotalBytes / Elapsed.TotalSeconds : 0;
}
