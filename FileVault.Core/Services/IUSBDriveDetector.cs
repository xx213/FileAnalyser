namespace FileVault.Core.Services;

using FileVault.Core.Models;

/// <summary>
/// Service for detecting and monitoring storage drives on the system.
/// Supports internal drives, USB drives, cloud-synced drives, and network drives.
/// </summary>
public interface IUSBDriveDetector
{
    /// <summary>
    /// Gets all attached storage drives currently visible on the system.
    /// </summary>
    Task<List<DriveInfo>> GetAllDrivesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets information about a specific drive by drive letter.
    /// </summary>
    Task<DriveInfo?> GetDriveInfoAsync(string driveLetter, CancellationToken cancellationToken = default);

    /// <summary>
    /// Counts files and folders on a drive (can be slow for large drives).
    /// Returns a task that updates the FolderCount and FileCount.
    /// </summary>
    Task<(long folderCount, long fileCount)> CountDriveContentsAsync(
        string driveLetter,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Starts real-time monitoring for drive changes (plug/unplug events).
    /// Raises DriveDetected and DriveRemoved events.
    /// </summary>
    void StartMonitoring();

    /// <summary>
    /// Stops real-time monitoring.
    /// </summary>
    void StopMonitoring();

    /// <summary>
    /// Fired when a new drive is detected/plugged in.
    /// </summary>
    event EventHandler<DriveDetectionEventArgs>? DriveDetected;

    /// <summary>
    /// Fired when a drive is removed/unplugged.
    /// </summary>
    event EventHandler<DriveDetectionEventArgs>? DriveRemoved;
}

/// <summary>
/// Event arguments for drive detection events.
/// </summary>
public class DriveDetectionEventArgs : EventArgs
{
    public DriveDetectionEventArgs(DriveInfo drive)
    {
        Drive = drive ?? throw new ArgumentNullException(nameof(drive));
    }

    /// <summary>
    /// The detected or removed drive.
    /// </summary>
    public DriveInfo Drive { get; }

    /// <summary>
    /// Timestamp of the event.
    /// </summary>
    public DateTime Timestamp { get; } = DateTime.UtcNow;
}
