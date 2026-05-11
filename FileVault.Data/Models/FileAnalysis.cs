namespace FileVault.Data.Models;

/// <summary>
/// Represents analysis results for a file.
/// Stores things like duplicate detection, categorization, metadata analysis.
/// </summary>
public class FileAnalysis
{
    /// <summary>Unique identifier for the analysis result.</summary>
    public long Id { get; set; }

    /// <summary>Foreign key: ID of the file being analyzed.</summary>
    public long FileEntryId { get; set; }

    /// <summary>Type of analysis performed (Duplicate, Category, Metadata, etc.).</summary>
    public string AnalysisType { get; set; } = string.Empty;

    /// <summary>Result of the analysis (JSON, category name, match ID, etc.).</summary>
    public string Result { get; set; } = string.Empty;

    /// <summary>When this analysis was performed.</summary>
    public DateTime AnalyzedAt { get; set; } = DateTime.UtcNow;

    /// <summary>Navigation property: The file being analyzed.</summary>
    public virtual FileEntry FileEntry { get; set; } = null!;
}
