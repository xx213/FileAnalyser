using FileVault.Data.Models;

namespace FileVault.Core.Services;

/// <summary>
/// Exact progress information for export folder operations.
/// </summary>
public sealed class ExportProgressInfo
{
    public long ProcessedFiles { get; init; }
    public long TotalFiles { get; init; }
    public int Percentage => TotalFiles <= 0 ? 100 : (int)(ProcessedFiles * 100 / TotalFiles);
}

/// <summary>
/// Service for exporting file scan results to external formats.
/// </summary>
public interface IExportService
{
    /// <summary>
    /// Exports a collection of file entries to a CSV file.
    /// </summary>
    /// <param name="files">Files to export.</param>
    /// <param name="filePath">Full destination path (e.g., "C:\export.csv").</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task ExportToCsvAsync(
        IEnumerable<FileEntry> files,
        string filePath,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Exports a collection of file entries to a JSON file.
    /// </summary>
    /// <param name="files">Files to export.</param>
    /// <param name="filePath">Full destination path (e.g., "C:\export.json").</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task ExportToJsonAsync(
        IEnumerable<FileEntry> files,
        string filePath,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Exports duplicate groups to a JSON file.
    /// </summary>
    /// <param name="groups">Duplicate groups to export.</param>
    /// <param name="filePath">Full destination path.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task ExportDuplicatesToJsonAsync(
        IEnumerable<DuplicateGroup> groups,
        string filePath,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Copies the original files from duplicate groups to a destination folder, preserving folder structure.
    /// </summary>
    /// <param name="duplicateGroups">Duplicate groups to process.</param>
    /// <param name="sourceRoot">The root folder of the original scan (for relative path calculation).</param>
    /// <param name="destinationRoot">The destination folder to copy originals to.</param>
    /// <param name="progress">Optional progress reporter (0-100).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task ExportOriginalsToFolderAsync(
        IEnumerable<DuplicateGroup> duplicateGroups,
        string sourceRoot,
        string destinationRoot,
        IProgress<ExportProgressInfo>? progress = null,
        IProgress<string>? currentFileProgress = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Copies files that are not part of any duplicate group to a destination folder, preserving folder structure.
    /// </summary>
    /// <param name="files">All scanned files.</param>
    /// <param name="duplicateGroups">Duplicate groups used to exclude non-unique files.</param>
    /// <param name="sourceRoot">The root scanned folder.</param>
    /// <param name="destinationRoot">The destination folder.</param>
    /// <param name="progress">Optional progress reporter (0-100).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task ExportUniqueFilesToFolderAsync(
        IEnumerable<FileEntry> files,
        IEnumerable<DuplicateGroup> duplicateGroups,
        string sourceRoot,
        string destinationRoot,
        IProgress<ExportProgressInfo>? progress = null,
        IProgress<string>? currentFileProgress = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Copies a deduplicated library to a destination folder, including identified originals and files that are unique.
    /// Recreates the source folder structure, including empty folders, and renames colliding files using a timestamp suffix.
    /// </summary>
    /// <param name="files">All scanned files.</param>
    /// <param name="duplicateGroups">Duplicate groups with identified originals.</param>
    /// <param name="sourceRoot">The root scanned folder.</param>
    /// <param name="destinationRoot">The destination folder.</param>
    /// <param name="progress">Optional progress reporter (0-100).</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task ExportDeduplicatedLibraryToFolderAsync(
        IEnumerable<FileEntry> files,
        IEnumerable<DuplicateGroup> duplicateGroups,
        string sourceRoot,
        string destinationRoot,
        IProgress<ExportProgressInfo>? progress = null,
        IProgress<string>? currentFileProgress = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes duplicate files from their current locations on disk, keeping the identified original in each group.
    /// Files with no identified original are left untouched.
    /// </summary>
    /// <param name="duplicateGroups">Duplicate groups to process.</param>
    /// <param name="progress">Optional progress reporter.</param>
    /// <param name="currentFileProgress">Optional per-file name reporter.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The number of files deleted.</returns>
    Task<long> DeleteDuplicatesAsync(
        IEnumerable<DuplicateGroup> duplicateGroups,
        IProgress<ExportProgressInfo>? progress = null,
        IProgress<string>? currentFileProgress = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Copies all scanned files to a destination folder, preserving the folder structure
    /// relative to <paramref name="sourceRoot"/>. Useful after a scan — no duplicate
    /// detection is required before calling this method.
    /// </summary>
    /// <param name="files">All scanned files to copy.</param>
    /// <param name="sourceRoot">The root folder used as the base for relative path calculation.</param>
    /// <param name="destinationRoot">The destination folder to copy files into.</param>
    /// <param name="progress">Optional progress reporter.</param>
    /// <param name="currentFileProgress">Optional per-file name reporter.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task CopyAllFilesToFolderAsync(
        IEnumerable<FileEntry> files,
        string sourceRoot,
        string destinationRoot,
        IProgress<ExportProgressInfo>? progress = null,
        IProgress<string>? currentFileProgress = null,
        CancellationToken cancellationToken = default);
}
