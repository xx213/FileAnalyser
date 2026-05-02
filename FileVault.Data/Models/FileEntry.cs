namespace FileVault.Data.Models;

/// <summary>
/// Represents a file discovered during folder scanning.
/// </summary>
public class FileEntry
{
    public int Id { get; set; }

    /// <summary>Full path to the file</summary>
    public string FullPath { get; set; } = string.Empty;

    /// <summary>File name only (e.g., "document.pdf")</summary>
    public string FileName { get; set; } = string.Empty;

    /// <summary>File extension (e.g., ".pdf")</summary>
    public string FileType { get; set; } = string.Empty;

    /// <summary>File size in bytes</summary>
    public long SizeBytes { get; set; }

    /// <summary>When file was discovered</summary>
    public DateTime DiscoveredAt { get; set; } = DateTime.UtcNow;

    /// <summary>File last modified timestamp</summary>
    public DateTime LastModified { get; set; }

    /// <summary>Is file stored in cloud (OneDrive, etc)</summary>
    public bool IsCloudFile { get; set; }

    /// <summary>Cloud provider (OneDrive, GoogleDrive, etc)</summary>
    public string? CloudProvider { get; set; }

    /// <summary>Is file physically present on disk</summary>
    public bool IsOnDisk { get; set; }

    /// <summary>Parent directory path</summary>
    public string DirectoryPath { get; set; } = string.Empty;

    /// <summary>Foreign key: ID of the scan job that discovered this file.</summary>
    public int ScanJobId { get; set; }

    /// <summary>Navigation property: The scan job that discovered this file.</summary>
    public virtual ScanJob ScanJob { get; set; } = null!;

    /// <summary>Navigation property: Analysis results for this file.</summary>
    public virtual ICollection<FileAnalysis> Analyses { get; set; } = new List<FileAnalysis>();
}
