namespace FileVault.Core.Services;

/// <summary>
/// Encodes the I/O strategy that <see cref="DuplicateDetectionService"/> should use
/// when hashing files.  Derived from <see cref="DriveStorageType"/> by the caller —
/// the service itself has no knowledge of drive types.
/// </summary>
public sealed record DuplicateDetectionStrategy
{
    /// <summary>
    /// Maximum number of concurrent file-hash operations.
    /// Higher values help SSD/NVMe; HDD benefits from 1 (sequential).
    /// </summary>
    public int MaxDegreeOfParallelism { get; init; } = 4;

    /// <summary>
    /// When true the service sorts each size group's files by <see cref="Data.Models.FileEntry.FullPath"/>
    /// before hashing, reducing random seeks on spinning disks.
    /// </summary>
    public bool SortGroupFilesByPath { get; init; } = false;

    // ── Factory helpers ───────────────────────────────────────────────────────

    /// <summary>Returns the optimal strategy for a given storage type.</summary>
    public static DuplicateDetectionStrategy For(DriveStorageType driveType) => driveType switch
    {
        DriveStorageType.HDD     => new() { MaxDegreeOfParallelism = 1, SortGroupFilesByPath = true  },
        DriveStorageType.SSD     => new() { MaxDegreeOfParallelism = 4, SortGroupFilesByPath = false },
        DriveStorageType.NVMe    => new() { MaxDegreeOfParallelism = 8, SortGroupFilesByPath = false },
        DriveStorageType.Network => new() { MaxDegreeOfParallelism = 2, SortGroupFilesByPath = false },
        _                        => new() { MaxDegreeOfParallelism = 1, SortGroupFilesByPath = true  }
    };

    /// <summary>
    /// Default strategy used when no drive type is provided.
    /// Equivalent to HDD-safe settings (parallelism = 1, sorted paths) so that
    /// an undetected drive is never treated as SSD and hammered with parallel I/O.
    /// </summary>
    public static DuplicateDetectionStrategy Default => For(DriveStorageType.Unknown);
}
