namespace FileVault.Core.Services;

using FileVault.Core.Models;

/// <summary>
/// Cross-platform drive detection using polling on System.IO.DriveInfo.
/// Detects internal, USB, cloud-synced, and network drives.
/// Provides periodic monitoring via background Task.
/// </summary>
public class DriveDetectorService : IUSBDriveDetector, IDisposable
{
    private CancellationTokenSource? _monitoringCts;
    private Task? _monitoringTask;
    private bool _isMonitoring = false;
    private bool _disposed = false;
    private readonly object _syncLock = new();
    private readonly HashSet<string> _previousDrives = [];
    private readonly TimeSpan _pollInterval = TimeSpan.FromSeconds(2);

    public event EventHandler<DriveDetectionEventArgs>? DriveDetected;
    public event EventHandler<DriveDetectionEventArgs>? DriveRemoved;

    /// <summary>
    /// Gets all attached drives currently visible on the system.
    /// </summary>
    public async Task<List<DriveInfo>> GetAllDrivesAsync(CancellationToken cancellationToken = default)
    {
        List<DriveInfo> drives = [];

        await Task.Run(() =>
        {
            try
            {
                System.IO.DriveInfo[] systemDrives = System.IO.DriveInfo.GetDrives();

                foreach (var sysDrive in systemDrives)
                {
                    try
                    {
                        DriveInfo driveInfo = new()
                        {
                            Id = GenerateDriveId(sysDrive.Name),
                            DriveLetter = sysDrive.Name,
                            VolumeName = sysDrive.VolumeLabel ?? "",
                            TotalBytes = sysDrive.TotalSize,
                            FreeBytes = sysDrive.AvailableFreeSpace,
                            UsedBytes = sysDrive.TotalSize - sysDrive.AvailableFreeSpace,
                            DriveType = DetectDriveType(sysDrive),
                            SerialNumber = GetDriveSerialNumberOrId(sysDrive.Name),
                            LastUpdated = DateTime.UtcNow
                        };

                        drives.Add(driveInfo);
                    }
                    catch
                    {
                        // Skip drives that raise errors
                    }
                }
            }
            catch
            {
                // Silently fail if drive enumeration fails
            }
        }, cancellationToken);

        return drives;
    }

    /// <summary>
    /// Gets information about a specific drive by drive letter.
    /// </summary>
    public async Task<DriveInfo?> GetDriveInfoAsync(string driveLetter, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(driveLetter))
            return null;

        return await Task.Run(() =>
        {
            try
            {
                string normalizedLetter = driveLetter.TrimEnd('\\', '/') + "\\";
                var sysDrive = System.IO.DriveInfo.GetDrives()
                    .FirstOrDefault(d => d.Name == normalizedLetter);

                if (sysDrive == null)
                    return null;

                return new DriveInfo
                {
                    Id = GenerateDriveId(normalizedLetter),
                    DriveLetter = normalizedLetter,
                    VolumeName = sysDrive.VolumeLabel ?? "",
                    TotalBytes = sysDrive.TotalSize,
                    FreeBytes = sysDrive.AvailableFreeSpace,
                    UsedBytes = sysDrive.TotalSize - sysDrive.AvailableFreeSpace,
                    DriveType = DetectDriveType(sysDrive),
                    SerialNumber = GetDriveSerialNumberOrId(normalizedLetter),
                    LastUpdated = DateTime.UtcNow
                };
            }
            catch
            {
                return null;
            }
        }, cancellationToken);
    }

    /// <summary>
    /// Counts files and folders on a drive (can be slow for large drives).
    /// </summary>
    public async Task<(long folderCount, long fileCount)> CountDriveContentsAsync(
        string driveLetter,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(driveLetter) || !System.IO.DriveInfo.GetDrives()
            .Any(d => d.Name.StartsWith(driveLetter.TrimEnd('\\', '/'))))
        {
            return (0, 0);
        }

        return await Task.Run(() =>
        {
            long folderCount = 0;
            long fileCount = 0;

            try
            {
                var rootDir = new DirectoryInfo(driveLetter);
                CountContentsRecursive(rootDir, ref folderCount, ref fileCount, cancellationToken);
            }
            catch
            {
                // If enumeration fails, return what we have
            }

            return (folderCount, fileCount);
        }, cancellationToken);
    }

    /// <summary>
    /// Starts periodic polling for drive changes.
    /// </summary>
    public void StartMonitoring()
    {
        lock (_syncLock)
        {
            if (_isMonitoring || _disposed)
                return;

            _monitoringCts = new CancellationTokenSource();
            _monitoringTask = MonitorDrivesAsync(_monitoringCts.Token);
            _isMonitoring = true;
        }
    }

    /// <summary>
    /// Stops periodic monitoring.
    /// </summary>
    public void StopMonitoring()
    {
        lock (_syncLock)
        {
            if (!_isMonitoring)
                return;

            _monitoringCts?.Cancel();
            try
            {
                _monitoringTask?.Wait(TimeSpan.FromSeconds(5));
            }
            catch
            {
                // Ignore cancellation exceptions
            }

            _monitoringCts?.Dispose();
            _monitoringCts = null;
            _isMonitoring = false;
        }
    }

    private async Task MonitorDrivesAsync(CancellationToken cancellationToken)
    {
        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                await Task.Delay(_pollInterval, cancellationToken);

                try
                {
                    var currentDrives = System.IO.DriveInfo.GetDrives()
                        .Select(d => d.Name)
                        .ToHashSet(StringComparer.OrdinalIgnoreCase);

                    // Detect new drives
                    var newDrives = currentDrives.Except(_previousDrives, StringComparer.OrdinalIgnoreCase).ToList();
                    foreach (var drivePath in newDrives)
                    {
                        try
                        {
                            var driveInfo = await GetDriveInfoAsync(drivePath, cancellationToken);
                            if (driveInfo != null)
                            {
                                DriveDetected?.Invoke(this, new DriveDetectionEventArgs(driveInfo));
                            }
                        }
                        catch
                        {
                            // Silently handle errors
                        }
                    }

                    // Detect removed drives
                    var removedDrives = _previousDrives.Except(currentDrives, StringComparer.OrdinalIgnoreCase).ToList();
                    foreach (var drivePath in removedDrives)
                    {
                        try
                        {
                            var removedDrive = new DriveInfo
                            {
                                Id = GenerateDriveId(drivePath),
                                DriveLetter = drivePath,
                                VolumeName = "Removed",
                                DriveType = DriveType.Unknown
                            };

                            DriveRemoved?.Invoke(this, new DriveDetectionEventArgs(removedDrive));
                        }
                        catch
                        {
                            // Silently handle errors
                        }
                    }

                    _previousDrives.Clear();
                    _previousDrives.UnionWith(currentDrives);
                }
                catch
                {
                    // Silently handle polling errors
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Expected when monitoring is stopped
        }
    }

    private DriveType DetectDriveType(System.IO.DriveInfo drive)
    {
        try
        {
            // Check if it's a network drive
            if (drive.DriveType == System.IO.DriveType.Network)
                return DriveType.Network;

            // Check if it's a removable drive (USB, SD card, etc.)
            if (drive.DriveType == System.IO.DriveType.Removable)
                return DriveType.USB;

            // Check if it's cloud-synced based on path/volume name
            string volumeName = (drive.VolumeLabel ?? "").ToLowerInvariant();
            string path = drive.Name.ToLowerInvariant();

            if (volumeName.Contains("onedrive") || volumeName.Contains("dropbox") || 
                volumeName.Contains("gdrive") || volumeName.Contains("sync") ||
                path.Contains("onedrive") || path.Contains("dropbox") || path.Contains("gdrive"))
            {
                return DriveType.CloudSync;
            }

            // Default to internal
            return DriveType.Internal;
        }
        catch
        {
            return DriveType.Unknown;
        }
    }

    private string GenerateDriveId(string driveLetter)
    {
        return $"drive_{driveLetter?.GetHashCode() ?? 0:x8}";
    }

    private string GetDriveSerialNumberOrId(string driveLetter)
    {
        // Use drive letter as simple stable ID since WMI is not available in .NET
        return driveLetter.TrimEnd('\\', '/');
    }

    private void CountContentsRecursive(DirectoryInfo dir, ref long folders, ref long files, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            var subdirs = dir.GetDirectories();
            folders += subdirs.Length;

            var fileinfos = dir.GetFiles();
            files += fileinfos.Length;

            foreach (var subdir in subdirs)
            {
                CountContentsRecursive(subdir, ref folders, ref files, cancellationToken);
            }
        }
        catch
        {
            // Silently skip directories we can't access
        }
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        StopMonitoring();
        _disposed = true;
        GC.SuppressFinalize(this);
    }
}
