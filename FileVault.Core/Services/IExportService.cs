using FileVault.Data.Models;

namespace FileVault.Core.Services;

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
        IProgress<int>? progress = null,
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
        IProgress<int>? progress = null,
        CancellationToken cancellationToken = default);
}
