namespace FileVault.Core.Services;

/// <summary>
/// Configuration options for duplicate file detection algorithm.
/// Allows customization of detection criteria and behavior.
/// </summary>
public class DuplicateDetectionOptions
{
    /// <summary>
    /// Gets or sets whether to run a metadata-only prefilter stage before full duplicate confirmation.
    /// This stage uses non-downloaded information such as file size and local metadata to identify candidate duplicates.
    /// </summary>
    public bool EnableQuickPrefilter { get; set; } = true;

    /// <summary>
    /// Gets or sets the detection method to use.
    /// </summary>
    public DuplicateDetectionMethod DetectionMethod { get; set; } = DuplicateDetectionMethod.ExactMatch;

    /// <summary>
    /// Gets or sets whether to compare file sizes first (optimization).
    /// </summary>
    public bool CompareSizeFirst { get; set; } = true;

    /// <summary>
    /// Gets or sets the similarity threshold for fuzzy matching (0-100).
    /// Only used when DetectionMethod is Similarity.
    /// </summary>
    public int SimilarityThreshold { get; set; } = 95;

    /// <summary>
    /// Gets or sets whether to ignore cloud files in duplicate detection.
    /// </summary>
    public bool IgnoreCloudFiles { get; set; } = false;

    /// <summary>
    /// Gets or sets whether to follow symlinks during scanning.
    /// </summary>
    public bool FollowSymlinks { get; set; } = false;

    /// <summary>
    /// Gets or sets the maximum file size to hash (in bytes).
    /// 0 = no limit. Used for performance optimization.
    /// </summary>
    public long MaxFileSizeToHash { get; set; } = 0; // No limit by default

    /// <summary>
    /// Gets or sets whether to use fast hashing (SHA1 instead of MD5).
    /// SHA1 is slightly faster but MD5 is widely supported.
    /// </summary>
    public bool UseFastHashing { get; set; } = false;

    /// <summary>
    /// Gets or sets file extensions to include (null = all files).
    /// Example: new[] { ".txt", ".pdf", ".docx" }
    /// </summary>
    public string[]? IncludeExtensions { get; set; }

    /// <summary>
    /// Gets or sets file extensions to exclude.
    /// Example: new[] { ".tmp", ".log", ".lock" }
    /// </summary>
    public string[]? ExcludeExtensions { get; set; }

    /// <summary>
    /// Gets or sets the minimum file size to consider (in bytes).
    /// Useful for ignoring very small files.
    /// </summary>
    public long MinFileSizeBytes { get; set; } = 0;

    /// <summary>
    /// Gets or sets the minimum number of files in a same-size group before a quick-hash sub-pass is used.
    /// </summary>
    public int LargeDuplicateGroupThreshold { get; set; } = 25;

    /// <summary>
    /// Validates the options for logical consistency.
    /// </summary>
    public bool Validate(out string? errorMessage)
    {
        errorMessage = null;

        if (SimilarityThreshold is < 0 or > 100)
        {
            errorMessage = "Similarity threshold must be between 0 and 100";
            return false;
        }

        if (MinFileSizeBytes < 0)
        {
            errorMessage = "Minimum file size cannot be negative";
            return false;
        }

        if (LargeDuplicateGroupThreshold < 2)
        {
            errorMessage = "Large duplicate group threshold must be at least 2";
            return false;
        }

        if (MaxFileSizeToHash < 0)
        {
            errorMessage = "Maximum file size cannot be negative";
            return false;
        }

        if (MaxFileSizeToHash > 0 && MaxFileSizeToHash < MinFileSizeBytes)
        {
            errorMessage = "Maximum file size cannot be less than minimum file size";
            return false;
        }

        return true;
    }
}

/// <summary>
/// Duplicate detection algorithm methods.
/// </summary>
public enum DuplicateDetectionMethod
{
    /// <summary>
    /// Exact match: Files must have identical size and content hash.
    /// Fastest method, most reliable.
    /// </summary>
    ExactMatch = 0,

    /// <summary>
    /// Quick hash: Only compares first and last 64KB of files.
    /// Faster for large files, may have false positives.
    /// </summary>
    QuickHash = 1,

    /// <summary>
    /// Fuzzy matching: Files are considered duplicates if similarity > threshold.
    /// Slowest method, detects near-duplicates.
    /// </summary>
    Similarity = 2
}
