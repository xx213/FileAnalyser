namespace FileVault.Core.Scanning;

/// <summary>
/// Configuration options for parallel file scanning.
/// Extends FileScannerOptions with parallel processing settings.
/// </summary>
public class ParallelFileScannerOptions : FileScannerOptions
{
    /// <summary>
    /// Gets or sets the maximum degree of parallelism.
    /// Default: Environment.ProcessorCount (number of CPU cores)
    /// Recommended: 4-8 for optimal performance on most systems
    /// Note: Higher values may degrade performance on slow storage (HDD/Network)
    /// </summary>
    public int MaxDegreeOfParallelism { get; set; } = Environment.ProcessorCount;

    /// <summary>
    /// Gets or sets whether to use parallel directory enumeration.
    /// When true, subdirectories are scanned concurrently.
    /// Default: true
    /// </summary>
    public bool EnableParallelEnumeration { get; set; } = true;

    /// <summary>
    /// Gets or sets the directory enumeration cache time-to-live (TTL) in seconds.
    /// Cached directory listings are reused within this timeframe.
    /// Default: 30 seconds
    /// Recommended: 30-60 seconds for most scenarios
    /// Note: Shorter TTL = more accurate but slower; Longer TTL = faster but stale data
    /// </summary>
    public int DirectoryEnumerationCacheTTLSeconds { get; set; } = 30;

    /// <summary>
    /// Gets or sets whether to enable directory enumeration caching.
    /// When true, directory listings are cached to avoid repeated enumeration.
    /// Default: true
    /// </summary>
    public bool EnableDirectoryEnumerationCache { get; set; } = true;

    /// <summary>
    /// Gets or sets the batch size for progress reporting.
    /// Progress is reported every N files processed.
    /// Default: 500 (lower than non-parallel 50 to reduce UI churn)
    /// Recommended: 500-1000 for large scans
    /// </summary>
    public int ProgressReportBatchSize { get; set; } = 500;

    /// <summary>
    /// Gets or sets the minimum time between progress reports (milliseconds).
    /// Progress is reported at least this often, regardless of batch size.
    /// Default: 200 milliseconds
    /// Recommended: 100-500 milliseconds
    /// </summary>
    public int ProgressReportMinimumIntervalMs { get; set; } = 200;

    /// <summary>
    /// Gets or sets whether to use concurrent collections for thread-safe result gathering.
    /// When true, uses ConcurrentBag<T> instead of List<T> to avoid lock contention.
    /// Default: true
    /// </summary>
    public bool UseConcurrentCollections { get; set; } = true;

    /// <summary>
    /// Validates the parallel scanner options.
    /// </summary>
    public bool ValidateParallel(out string? errorMessage)
    {
        // Validate base options first
        if (!ValidateBase(out errorMessage))
        {
            return false;
        }

        // Validate parallelism settings
        if (MaxDegreeOfParallelism < 1)
        {
            errorMessage = "MaxDegreeOfParallelism must be at least 1";
            return false;
        }

        if (MaxDegreeOfParallelism > Environment.ProcessorCount * 2)
        {
            errorMessage = $"MaxDegreeOfParallelism ({MaxDegreeOfParallelism}) exceeds " +
                $"recommended maximum ({Environment.ProcessorCount * 2})";
            return false;
        }

        // Validate cache TTL
        if (DirectoryEnumerationCacheTTLSeconds < 1)
        {
            errorMessage = "DirectoryEnumerationCacheTTLSeconds must be at least 1";
            return false;
        }

        // Validate progress reporting
        if (ProgressReportBatchSize < 1)
        {
            errorMessage = "ProgressReportBatchSize must be at least 1";
            return false;
        }

        if (ProgressReportMinimumIntervalMs < 0)
        {
            errorMessage = "ProgressReportMinimumIntervalMs must be non-negative";
            return false;
        }

        errorMessage = null;
        return true;
    }

    /// <summary>
    /// Validates base FileScannerOptions properties.
    /// </summary>
    private bool ValidateBase(out string? errorMessage)
    {
        // Validate extension lists
        if (IncludeExtensions != null && IncludeExtensions.Any(e => !e.StartsWith(".")))
        {
            errorMessage = "Include extensions must start with a dot (e.g., '.txt')";
            return false;
        }

        if (ExcludeExtensions != null && ExcludeExtensions.Any(e => !e.StartsWith(".")))
        {
            errorMessage = "Exclude extensions must start with a dot (e.g., '.txt')";
            return false;
        }

        // Validate file size constraints
        if (MinFileSizeBytes < 0)
        {
            errorMessage = "MinFileSizeBytes must be non-negative";
            return false;
        }

        if (MaxFileSizeBytes > 0 && MaxFileSizeBytes < MinFileSizeBytes)
        {
            errorMessage = "MaxFileSizeBytes must be greater than MinFileSizeBytes";
            return false;
        }

        // Validate batch size
        if (BatchSize < 1)
        {
            errorMessage = "BatchSize must be at least 1";
            return false;
        }

        errorMessage = null;
        return true;
    }
}
