namespace FileVault.Core.Services;

/// <summary>
/// Service for opening and viewing files.
/// </summary>
public interface IFileOpenService
{
    /// <summary>
    /// Opens a file with its default associated application.
    /// </summary>
    /// <param name="filePath">Full path to the file to open.</param>
    /// <exception cref="FileNotFoundException">Thrown when the file does not exist.</exception>
    /// <exception cref="InvalidOperationException">Thrown when no associated application is found.</exception>
    void OpenFile(string filePath);

    /// <summary>
    /// Opens the file's containing folder in Windows Explorer.
    /// </summary>
    /// <param name="filePath">Full path to the file.</param>
    /// <exception cref="FileNotFoundException">Thrown when the file does not exist.</exception>
    void OpenContainingFolder(string filePath);

    /// <summary>
    /// Gets whether a file can be opened (exists and is accessible).
    /// </summary>
    /// <param name="filePath">Full path to the file.</param>
    /// <returns>True if the file can be opened; otherwise, false.</returns>
    bool CanOpenFile(string filePath);

    /// <summary>
    /// Opens a folder in Windows Explorer.
    /// </summary>
    /// <param name="folderPath">Full path to the folder to open.</param>
    void OpenFolder(string folderPath);
}
