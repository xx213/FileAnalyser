namespace FileVault.Core.Models;

/// <summary>
/// Enumerates types of storage drives.
/// </summary>
public enum DriveType
{
    /// <summary>Local internal drive (C:, D:, etc.)</summary>
    Internal = 0,

    /// <summary>USB flash drive or external USB storage</summary>
    USB = 1,

    /// <summary>External hard drive (USB-connected)</summary>
    ExternalHDD = 2,

    /// <summary>External SSD (USB-connected)</summary>
    ExternalSSD = 3,

    /// <summary>SD card or USB card reader</summary>
    SDCard = 4,

    /// <summary>Cloud-synced drive (OneDrive, Dropbox, etc.)</summary>
    CloudSync = 5,

    /// <summary>Network-mapped drive (\\server\share)</summary>
    Network = 6,

    /// <summary>Unknown or undetectable type</summary>
    Unknown = 7
}

/// <summary>
/// Represents information about a storage drive on the system.
/// </summary>
public class DriveInfo : IEquatable<DriveInfo>
{
    /// <summary>
    /// Unique identifier for this drive (e.g., serial number or drive path hash).
    /// </summary>
    public string Id { get; init; } = string.Empty;

    /// <summary>
    /// Drive letter (e.g., "C:\", "E:\").
    /// </summary>
    public string DriveLetter { get; init; } = string.Empty;

    /// <summary>
    /// Volume/drive name (e.g., "Windows", "USB_BACKUP", "OneDrive").
    /// </summary>
    public string VolumeName { get; init; } = string.Empty;

    /// <summary>
    /// Total capacity in bytes.
    /// </summary>
    public long TotalBytes { get; init; }

    /// <summary>
    /// Used space in bytes.
    /// </summary>
    public long UsedBytes { get; init; }

    /// <summary>
    /// Available free space in bytes.
    /// </summary>
    public long FreeBytes { get; init; }

    /// <summary>
    /// Number of folders/directories on the drive.
    /// Only populated on-demand (can be expensive).
    /// </summary>
    public long FolderCount { get; init; }

    /// <summary>
    /// Number of files on the drive.
    /// Only populated on-demand (can be expensive).
    /// </summary>
    public long FileCount { get; init; }

    /// <summary>
    /// Drive type classification.
    /// </summary>
    public DriveType DriveType { get; init; } = DriveType.Unknown;

    /// <summary>
    /// Serial number or unique drive identifier.
    /// </summary>
    public string? SerialNumber { get; init; }

    /// <summary>
    /// Full UNC path for network drives (e.g., \\server\share).
    /// </summary>
    public string? NetworkPath { get; init; }

    /// <summary>
    /// Cloud provider name if CloudSync (e.g., "OneDrive", "Dropbox").
    /// </summary>
    public string? CloudProvider { get; init; }

    /// <summary>
    /// Timestamp when drive info was last updated.
    /// </summary>
    public DateTime LastUpdated { get; init; } = DateTime.UtcNow;

    /// <summary>
    /// Gets or sets whether file/folder counts are available and should be displayed.
    /// </summary>
    public bool ShowFileCounts => FolderCount > 0 || FileCount > 0;

    /// <summary>
    /// Gets the percentage of drive space used (0-100).
    /// </summary>
    public double PercentageUsed => TotalBytes > 0 ? (UsedBytes * 100.0) / TotalBytes : 0;

    /// <summary>
    /// Gets whether this drive is removable (USB, SD card, external).
    /// </summary>
    public bool IsRemovable => DriveType is DriveType.USB or DriveType.ExternalHDD or DriveType.ExternalSSD or DriveType.SDCard;

    /// <summary>
    /// Gets whether this drive is network-based.
    /// </summary>
    public bool IsNetwork => DriveType == DriveType.Network;

    /// <summary>
    /// Gets whether this drive is cloud-synced.
    /// </summary>
    public bool IsCloud => DriveType == DriveType.CloudSync;

    /// <summary>
    /// Gets a user-friendly display name for the drive type.
    /// </summary>
    public string DriveTypeLabel => DriveType switch
    {
        DriveType.Internal => "Internal Drive",
        DriveType.USB => "USB Drive",
        DriveType.ExternalHDD => "External HDD",
        DriveType.ExternalSSD => "External SSD",
        DriveType.SDCard => "SD Card",
        DriveType.CloudSync => "Cloud Drive",
        DriveType.Network => "Network Drive",
        _ => "Unknown Drive"
    };

    /// <summary>
    /// Gets a user-friendly icon code for the drive type.
    /// </summary>
    public string DriveTypeIcon => DriveType switch
    {
        DriveType.Internal => "💾",
        DriveType.USB => "🔌",
        DriveType.ExternalHDD => "📦",
        DriveType.ExternalSSD => "⚡",
        DriveType.SDCard => "📷",
        DriveType.CloudSync => "☁️",
        DriveType.Network => "🌐",
        _ => "❓"
    };

    public bool Equals(DriveInfo? other)
    {
        if (other is null) return false;
        return Id == other.Id && DriveLetter == other.DriveLetter;
    }

    public override bool Equals(object? obj) => Equals(obj as DriveInfo);

    public override int GetHashCode() => HashCode.Combine(Id, DriveLetter);

    public override string ToString() => $"{DriveLetter} ({VolumeName}) - {FreeBytes / (1024 * 1024)}MB free";
}
