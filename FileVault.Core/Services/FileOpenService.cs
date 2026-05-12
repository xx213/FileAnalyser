using System.Diagnostics;

namespace FileVault.Core.Services;

/// <summary>
/// Implementation of file opening service for Windows/Desktop platforms.
/// </summary>
public class FileOpenService : IFileOpenService
{
    /// <summary>
    /// Opens a file with its default associated application.
    /// </summary>
    public void OpenFile(string filePath)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException($"File not found: {filePath}");
        }

        try
        {
            // Use Process.Start to open with default application
            ProcessStartInfo psi = new()
            {
                FileName = filePath,
                UseShellExecute = true
            };

            _ = Process.Start(psi);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Cannot open file: {filePath}", ex);
        }
    }

    /// <summary>
    /// Opens the file's containing folder in Windows Explorer.
    /// </summary>
    public void OpenContainingFolder(string filePath)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException($"File not found: {filePath}");
        }

        try
        {
            string? folderPath = Path.GetDirectoryName(filePath);
            if (string.IsNullOrEmpty(folderPath))
            {
                folderPath = Path.GetPathRoot(filePath);
            }

            ProcessStartInfo psi = new()
            {
                FileName = "explorer.exe",
                Arguments = $"/select,\"{filePath}\"",
                UseShellExecute = true
            };

            _ = Process.Start(psi);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Cannot open folder: {Path.GetDirectoryName(filePath)}", ex);
        }
    }

    /// <summary>
    /// Gets whether a file can be opened.
    /// </summary>
    public bool CanOpenFile(string filePath)
    {
        if (string.IsNullOrEmpty(filePath))
        {
            return false;
        }

        try
        {
            return File.Exists(filePath);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Opens a folder in Windows Explorer.
    /// </summary>
    public void OpenFolder(string folderPath)
    {
        try
        {
            ProcessStartInfo psi = new()
            {
                FileName = "explorer.exe",
                Arguments = $"\"{folderPath}\"",
                UseShellExecute = true
            };
            _ = Process.Start(psi);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Cannot open folder: {folderPath}", ex);
        }
    }
}
