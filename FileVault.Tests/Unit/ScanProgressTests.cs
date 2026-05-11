using FileVault.Core.Scanning;
using FileVault.Data.Models;

namespace FileVault.Tests.Unit;

/// <summary>
/// Unit tests for ScanProgress.Clone() mutation safety.
/// Verifies that cloned snapshots are independent of the original instance,
/// protecting against cross-thread mutation races in progress callbacks.
/// </summary>
public class ScanProgressTests
{
    // ── helpers ───────────────────────────────────────────────────────────────

    private static FileEntry MakeEntry(string name) => new()
    {
        FileName = name,
        FullPath = $@"C:\test\{name}",
        FileType = ".txt",
        SizeBytes = 100,
        LastModified = DateTime.UtcNow
    };

    // ── Clone – NewFiles isolation ────────────────────────────────────────────

    [Fact]
    public void Clone_AfterMutation_NewFiles_OriginalUnaffected()
    {
        // Arrange
        ScanProgress original = new();
        original.NewFiles.Add(MakeEntry("a.txt"));

        // Act
        ScanProgress snapshot = original.Clone();
        original.NewFiles.Add(MakeEntry("b.txt")); // mutate original after clone

        // Assert: snapshot still has only one file
        Assert.Single(snapshot.NewFiles);
        Assert.Equal("a.txt", snapshot.NewFiles[0].FileName);
    }

    [Fact]
    public void Clone_AfterMutation_NewFiles_CloneUnaffected()
    {
        // Arrange
        ScanProgress original = new();
        original.NewFiles.Add(MakeEntry("a.txt"));
        ScanProgress snapshot = original.Clone();

        // Act – mutate the clone, should not affect original
        snapshot.NewFiles.Add(MakeEntry("c.txt"));

        // Assert: original still has only one file
        Assert.Single(original.NewFiles);
    }

    // ── Clone – Errors isolation ──────────────────────────────────────────────

    [Fact]
    public void Clone_AfterMutation_Errors_OriginalUnaffected()
    {
        // Arrange
        ScanProgress original = new();
        original.Errors.Add(@"C:\restricted\dir1");

        // Act
        ScanProgress snapshot = original.Clone();
        original.Errors.Add(@"C:\restricted\dir2"); // mutate original after clone

        // Assert
        Assert.Single(snapshot.Errors);
        Assert.Equal(@"C:\restricted\dir1", snapshot.Errors[0]);
    }

    [Fact]
    public void Clone_AfterMutation_Errors_CloneUnaffected()
    {
        // Arrange
        ScanProgress original = new();
        original.Errors.Add(@"C:\restricted\dir1");
        ScanProgress snapshot = original.Clone();

        // Act
        snapshot.Errors.Add(@"C:\restricted\dir3");

        // Assert
        Assert.Single(original.Errors);
    }

    // ── Clone – scalar field copy ─────────────────────────────────────────────

    [Fact]
    public void Clone_CopiesAllScalarProperties()
    {
        // Arrange
        ScanProgress original = new()
        {
            FilesScanned = 42,
            FoldersScanned = 7,
            CurrentPath = @"C:\some\path",
            TotalBytes = 123456,
            Percentage = 55.5,
            Elapsed = TimeSpan.FromSeconds(10),
            EstimatedRemaining = TimeSpan.FromSeconds(5),
            ErrorMessage = "oops",
            IsComplete = true
        };

        // Act
        ScanProgress snapshot = original.Clone();

        // Assert
        Assert.Equal(42, snapshot.FilesScanned);
        Assert.Equal(7, snapshot.FoldersScanned);
        Assert.Equal(@"C:\some\path", snapshot.CurrentPath);
        Assert.Equal(123456, snapshot.TotalBytes);
        Assert.Equal(55.5, snapshot.Percentage);
        Assert.Equal(TimeSpan.FromSeconds(10), snapshot.Elapsed);
        Assert.Equal(TimeSpan.FromSeconds(5), snapshot.EstimatedRemaining);
        Assert.Equal("oops", snapshot.ErrorMessage);
        Assert.True(snapshot.IsComplete);
    }

    [Fact]
    public void Clone_MutatingScalar_DoesNotAffectSnapshot()
    {
        // Arrange
        ScanProgress original = new() { FilesScanned = 10 };
        ScanProgress snapshot = original.Clone();

        // Act
        original.FilesScanned = 999;

        // Assert – snapshot is a value-copy, unaffected
        Assert.Equal(10, snapshot.FilesScanned);
    }
}
