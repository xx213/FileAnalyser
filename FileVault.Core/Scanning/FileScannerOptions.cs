namespace FileVault.Core.Scanning;

/// <summary>
/// Configuration options for the FileScanner service.
/// Controls behavior of file discovery and filtering.
/// </summary>
public class FileScannerOptions
{
    /// <summary>
    /// Gets or sets whether to scan subdirectories recursively.
    /// Default: true
    /// </summary>
    public bool IsRecursive { get; set; } = true;

    /// <summary>
    /// Gets or sets the maximum depth of recursive scanning.
    /// Only used if IsRecursive is true. 0 = unlimited.
    /// Default: 0 (unlimited)
    /// </summary>
    public int MaxDepth { get; set; } = 0;

    /// <summary>
    /// Gets or sets file extensions to include.
    /// If empty, all extensions are included. Use with leading dot: ".txt", ".pdf"
    /// Default: empty list (all files)
    /// </summary>
    public List<string> IncludeExtensions { get; set; } = new();

    /// <summary>
    /// Gets or sets file extensions to exclude.
    /// Use with leading dot: ".tmp", ".bak". Takes precedence over IncludeExtensions.
    /// Default: empty list (nothing excluded)
    /// </summary>
    public List<string> ExcludeExtensions { get; set; } = new();

    /// <summary>
    /// Gets or sets folder names to exclude from scanning.
    /// Example: "System Volume Information", "$RECYCLE.BIN", "node_modules"
    /// Default: common system folders
    /// </summary>
    public List<string> ExcludeFolders { get; set; } = new()
    {
        "System Volume Information",
        "$RECYCLE.BIN",
        ".git",
        "node_modules",
        "__pycache__",
        ".vs",
        "bin",
        "obj"
    };

    /// <summary>
    /// Gets or sets the minimum file size to include (in bytes).
    /// Files smaller than this will be skipped. 0 = no minimum.
    /// Default: 0
    /// </summary>
    public long MinFileSizeBytes { get; set; } = 0;

    /// <summary>
    /// Gets or sets the maximum file size to include (in bytes).
    /// Files larger than this will be skipped. 0 = no maximum.
    /// Default: 0 (no limit)
    /// </summary>
    public long MaxFileSizeBytes { get; set; } = 0;

    /// <summary>
    /// Gets or sets whether to follow symbolic links.
    /// Default: false
    /// </summary>
    public bool FollowSymbolicLinks { get; set; } = false;

    /// <summary>
    /// Gets or sets whether to attempt detection of cloud-based files.
    /// Default: true
    /// </summary>
    public bool DetectCloudFiles { get; set; } = true;

    /// <summary>
    /// Gets or sets the batch size for database operations.
    /// Files are inserted in batches to improve performance.
    /// Default: 500
    /// </summary>
    public int BatchSize { get; set; } = 500;

    /// <summary>
    /// Gets or sets whether to skip hidden files (starting with . on Unix, hidden attribute on Windows).
    /// Default: false (include hidden files)
    /// </summary>
    public bool SkipHiddenFiles { get; set; } = false;

    /// <summary>
    /// Gets or sets whether to skip read-only files.
    /// Default: false (include read-only files)
    /// </summary>
    public bool SkipReadOnlyFiles { get; set; } = false;
}
