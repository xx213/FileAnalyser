namespace FileVault.Core.Services;

/// <summary>
/// The physical storage technology of a drive.
/// </summary>
public enum DriveStorageType
{
    /// <summary>Type could not be determined.</summary>
    Unknown,

    /// <summary>Spinning hard disk drive — has seek penalty, benefits from sequential access.</summary>
    HDD,

    /// <summary>SATA solid-state drive — no seek penalty.</summary>
    SSD,

    /// <summary>NVMe solid-state drive — no seek penalty, highest parallelism.</summary>
    NVMe,

    /// <summary>Network path (UNC or mapped drive) — latency dominated by network, not seek time.</summary>
    Network
}

/// <summary>
/// Detects the physical storage type for a given path.
/// </summary>
public interface IDiskTypeDetector
{
    /// <summary>
    /// Returns the storage type for the drive that hosts <paramref name="path"/>.
    /// Results are cached per drive root so repeated calls are cheap.
    /// </summary>
    DriveStorageType DetectForPath(string path);
}
