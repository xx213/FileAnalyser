using FileVault.Core.Scanning;
using FileVault.Core.Services;
using FileVault.Data.Models;
using FileVault.Data.Repositories;
using FileVault.Desktop.ViewModels;
using Moq;

namespace FileVault.Tests.Unit;

/// <summary>
/// Unit tests for ViewModel Undo/Redo delete commands.
/// </summary>
public class MainWindowViewModelUndoRedoTests
{
    // ── factory helpers ───────────────────────────────────────────────────────

    private static MainWindowViewModel CreateVm()
    {
        return new MainWindowViewModel(
            new Mock<IFileScanner>().Object,
            new Mock<IFileEntryRepository>().Object,
            new Mock<IScanJobRepository>().Object,
            new Mock<IDuplicateDetectionService>().Object,
            new Mock<IFileOpenService>().Object,
            new Mock<IFileAnalysisService>().Object,
            new Mock<IFilterService>().Object,
            new Mock<IDiskTypeDetector>().Object,
            new Mock<IBatchCopyService>().Object);
    }

    private static FileEntry MakeFile(string name = "a.txt", long size = 100) => new()
    {
        Id = name.GetHashCode(),
        FileName = name,
        FullPath = $@"C:\Dir\{name}",
        DirectoryPath = @"C:\Dir",
        FileType = ".txt",
        SizeBytes = size,
        LastModified = DateTime.UtcNow
    };

    private static DuplicateGroup MakeGroup(params FileEntry[] files) => new()
    {
        FileHash = string.Join("+", files.Select(f => f.FileName)),
        FileSizeBytes = files[0].SizeBytes,
        Files = files.ToList(),
        OriginalFile = files[0]
    };

    // Helper: add file + group to vm collections
    private static void AddToVm(MainWindowViewModel vm, FileEntry file, DuplicateGroup group)
    {
        vm.AddFileResult(file);
        if (!vm.DuplicateGroups.Contains(group))
        {
            vm.DuplicateGroups.Add(group);
        }
    }

    // ── Command presence ─────────────────────────────────────────────────────

    [Fact]
    public void UndoDeleteCommand_IsNotNull()
    {
        MainWindowViewModel vm = CreateVm();
        Assert.NotNull(vm.UndoDeleteCommand);
    }

    [Fact]
    public void RedoDeleteCommand_IsNotNull()
    {
        MainWindowViewModel vm = CreateVm();
        Assert.NotNull(vm.RedoDeleteCommand);
    }

    // ── Initial state ─────────────────────────────────────────────────────────

    [Fact]
    public void CanUndo_IsFalse_OnStartup()
    {
        MainWindowViewModel vm = CreateVm();
        Assert.False(vm.CanUndo);
    }

    [Fact]
    public void CanRedo_IsFalse_OnStartup()
    {
        MainWindowViewModel vm = CreateVm();
        Assert.False(vm.CanRedo);
    }

    [Fact]
    public void UndoDeleteCommand_CannotExecute_OnStartup()
    {
        MainWindowViewModel vm = CreateVm();
        Assert.False(vm.UndoDeleteCommand.CanExecute(null));
    }

    [Fact]
    public void RedoDeleteCommand_CannotExecute_OnStartup()
    {
        MainWindowViewModel vm = CreateVm();
        Assert.False(vm.RedoDeleteCommand.CanExecute(null));
    }

    // ── DeleteFile (non-existent path) ────────────────────────────────────────
    // We don't create real files — DeleteFile checks File.Exists before deleting,
    // so passing a non-existent path skips the OS delete and still mutates collections.

    [Fact]
    public void DeleteFile_NonExistent_RemovesEntryFromFileResults()
    {
        MainWindowViewModel vm = CreateVm();
        FileEntry file = MakeFile("dup.txt");
        DuplicateGroup grp = MakeGroup(MakeFile("orig.txt"), file);
        AddToVm(vm, file, grp);

        vm.DeleteFile(file.FullPath);

        Assert.DoesNotContain(vm.FileResults, f => f.FullPath == file.FullPath);
    }

    [Fact]
    public void DeleteFile_SetsCanUndo_True()
    {
        MainWindowViewModel vm = CreateVm();
        FileEntry file = MakeFile("dup.txt");
        vm.AddFileResult(file);

        vm.DeleteFile(file.FullPath);

        Assert.True(vm.CanUndo);
    }

    [Fact]
    public void DeleteFile_SetsCanRedo_False()
    {
        MainWindowViewModel vm = CreateVm();
        FileEntry file = MakeFile("dup.txt");
        vm.AddFileResult(file);

        vm.DeleteFile(file.FullPath);

        Assert.False(vm.CanRedo);
    }

    [Fact]
    public void DeleteFile_StatusMessage_ContainsUndo()
    {
        MainWindowViewModel vm = CreateVm();
        FileEntry file = MakeFile("target.txt");
        vm.AddFileResult(file);

        vm.DeleteFile(file.FullPath);

        Assert.Contains("target.txt", vm.StatusMessage);
    }

    [Fact]
    public void DeleteFile_GroupDropsBelowTwo_RemovesGroup()
    {
        MainWindowViewModel vm = CreateVm();
        FileEntry orig = MakeFile("orig.txt");
        FileEntry dup = MakeFile("dup.txt");
        DuplicateGroup group = MakeGroup(orig, dup);
        vm.AddFileResult(orig);
        vm.AddFileResult(dup);
        vm.DuplicateGroups.Add(group);

        vm.DeleteFile(dup.FullPath);

        Assert.Empty(vm.DuplicateGroups);
    }

    // ── UndoDelete ────────────────────────────────────────────────────────────

    [Fact]
    public void UndoDelete_RestoresEntryToFileResults()
    {
        MainWindowViewModel vm = CreateVm();
        FileEntry file = MakeFile("dup.txt");
        vm.AddFileResult(file);
        vm.DeleteFile(file.FullPath);

        vm.UndoDelete();

        Assert.Contains(vm.FileResults, f => f.FullPath == file.FullPath);
    }

    [Fact]
    public void UndoDelete_RestoresRemovedDuplicateGroup()
    {
        MainWindowViewModel vm = CreateVm();
        FileEntry orig = MakeFile("orig.txt");
        FileEntry dup = MakeFile("dup.txt");
        DuplicateGroup grp = MakeGroup(orig, dup);
        vm.AddFileResult(orig);
        vm.AddFileResult(dup);
        vm.DuplicateGroups.Add(grp);

        vm.DeleteFile(dup.FullPath);
        Assert.Empty(vm.DuplicateGroups);

        vm.UndoDelete();

        _ = Assert.Single(vm.DuplicateGroups);
        Assert.Contains(grp.Files, f => f.FullPath == dup.FullPath);
    }

    [Fact]
    public void UndoDelete_SetsCanRedo_True()
    {
        MainWindowViewModel vm = CreateVm();
        FileEntry file = MakeFile("dup.txt");
        vm.AddFileResult(file);
        vm.DeleteFile(file.FullPath);

        vm.UndoDelete();

        Assert.True(vm.CanRedo);
    }

    [Fact]
    public void UndoDelete_SetsCanUndo_FalseWhenStackEmpty()
    {
        MainWindowViewModel vm = CreateVm();
        FileEntry file = MakeFile("dup.txt");
        vm.AddFileResult(file);
        vm.DeleteFile(file.FullPath);

        vm.UndoDelete();

        Assert.False(vm.CanUndo);
    }

    [Fact]
    public void UndoDelete_StatusMessage_ContainsRestoredFilename()
    {
        MainWindowViewModel vm = CreateVm();
        FileEntry file = MakeFile("target.txt");
        vm.AddFileResult(file);
        vm.DeleteFile(file.FullPath);

        vm.UndoDelete();

        Assert.Contains("target.txt", vm.StatusMessage);
    }

    [Fact]
    public void UndoDelete_RestoresEntryAtOriginalIndex()
    {
        MainWindowViewModel vm = CreateVm();
        FileEntry f0 = MakeFile("file0.txt");
        FileEntry f1 = MakeFile("file1.txt");
        FileEntry f2 = MakeFile("file2.txt");
        vm.AddFileResult(f0);
        vm.AddFileResult(f1);
        vm.AddFileResult(f2);

        // Delete the middle entry
        vm.DeleteFile(f1.FullPath);
        vm.UndoDelete();

        Assert.Equal(1, vm.FileResults.IndexOf(vm.FileResults.First(f => f.FullPath == f1.FullPath)));
    }

    [Fact]
    public void UndoDelete_UpdatesTotals()
    {
        MainWindowViewModel vm = CreateVm();
        FileEntry orig = MakeFile("orig.txt");
        FileEntry dup = MakeFile("dup.txt");
        DuplicateGroup grp = MakeGroup(orig, dup);
        vm.AddFileResult(orig);
        vm.AddFileResult(dup);
        vm.DuplicateGroups.Add(grp);

        vm.DeleteFile(dup.FullPath);
        vm.UndoDelete();

        Assert.Equal(1, vm.TotalDuplicateGroups);
    }

    // ── RedoDelete ────────────────────────────────────────────────────────────

    [Fact]
    public void RedoDelete_RemovesEntryAgain()
    {
        MainWindowViewModel vm = CreateVm();
        FileEntry file = MakeFile("dup.txt");
        vm.AddFileResult(file);
        vm.DeleteFile(file.FullPath);
        vm.UndoDelete();

        vm.RedoDelete();

        Assert.DoesNotContain(vm.FileResults, f => f.FullPath == file.FullPath);
    }

    [Fact]
    public void RedoDelete_SetsCanUndo_True()
    {
        MainWindowViewModel vm = CreateVm();
        FileEntry file = MakeFile("dup.txt");
        vm.AddFileResult(file);
        vm.DeleteFile(file.FullPath);
        vm.UndoDelete();

        vm.RedoDelete();

        Assert.True(vm.CanUndo);
    }

    [Fact]
    public void RedoDelete_SetsCanRedo_FalseWhenStackEmpty()
    {
        MainWindowViewModel vm = CreateVm();
        FileEntry file = MakeFile("dup.txt");
        vm.AddFileResult(file);
        vm.DeleteFile(file.FullPath);
        vm.UndoDelete();

        vm.RedoDelete();

        Assert.False(vm.CanRedo);
    }

    [Fact]
    public void RedoDelete_StatusMessage_ContainsFilename()
    {
        MainWindowViewModel vm = CreateVm();
        FileEntry file = MakeFile("target.txt");
        vm.AddFileResult(file);
        vm.DeleteFile(file.FullPath);
        vm.UndoDelete();

        vm.RedoDelete();

        Assert.Contains("target.txt", vm.StatusMessage);
    }

    // ── Multi-delete undo/redo ────────────────────────────────────────────────

    [Fact]
    public void MultipleDeletes_CanUndoAll()
    {
        MainWindowViewModel vm = CreateVm();
        FileEntry f1 = MakeFile("a.txt");
        FileEntry f2 = MakeFile("b.txt");
        vm.AddFileResult(f1);
        vm.AddFileResult(f2);

        vm.DeleteFile(f1.FullPath);
        vm.DeleteFile(f2.FullPath);

        vm.UndoDelete(); // restores f2
        vm.UndoDelete(); // restores f1

        Assert.Contains(vm.FileResults, f => f.FullPath == f1.FullPath);
        Assert.Contains(vm.FileResults, f => f.FullPath == f2.FullPath);
    }

    [Fact]
    public void NewDelete_ClearsRedoStack()
    {
        MainWindowViewModel vm = CreateVm();
        FileEntry f1 = MakeFile("a.txt");
        FileEntry f2 = MakeFile("b.txt");
        vm.AddFileResult(f1);
        vm.AddFileResult(f2);

        vm.DeleteFile(f1.FullPath);
        vm.UndoDelete();             // redo stack now has f1
        vm.DeleteFile(f2.FullPath);  // new delete should clear redo

        Assert.False(vm.CanRedo);
    }

    [Fact]
    public void UndoDelete_WhenStackEmpty_DoesNothing()
    {
        MainWindowViewModel vm = CreateVm();
        int before = vm.FileResults.Count;

        vm.UndoDelete(); // should be a no-op

        Assert.Equal(before, vm.FileResults.Count);
    }

    [Fact]
    public void RedoDelete_WhenStackEmpty_DoesNothing()
    {
        MainWindowViewModel vm = CreateVm();
        FileEntry file = MakeFile("a.txt");
        vm.AddFileResult(file);

        vm.RedoDelete(); // should be a no-op

        _ = Assert.Single(vm.FileResults);
    }
}

