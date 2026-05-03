# testing.md - FileAnalyser Master Test Register

**Version:** 2.0
**Last Updated:** Phase 5 Week 4 (Undo/Redo)
**Status:** Active
**Target Coverage:** 85%+
**Current Status:** All Tests Passing (100%)

---

## Testing Philosophy

FileAnalyser uses a 3-tier testing strategy:

- **Tier 1 (Unit):** Fast, mocked dependencies, single method focus
- **Tier 2 (Integration):** Medium speed, real services, in-memory database
- **Tier 3 (E2E):** Slower, real components, complete workflows

Rule: Each feature gets tested at all 3 tiers before commit.

---

## Coverage Dashboard

| Test Class | File | Count | Status |
|---|---|---|---|
| MainWindowViewModelTier1Tests | UI/MainWindowViewModelTests.cs | ~20 | PASS |
| MainWindowViewModelTier2Tests | UI/MainWindowViewModelTests.cs | ~5 | PASS |
| MainWindowViewModelTier3Tests | UI/MainWindowViewModelTests.cs | ~4 | PASS |
| MainWindowViewModelCancelClearTests | UI/MainWindowViewModelTests.cs | 13 | PASS |
| MainWindowViewModelDuplicateDisplayTests | UI/MainWindowViewModelTests.cs | 18 | PASS |
| DetectDuplicatesCommandEnableTests | UI/MainWindowViewModelTests.cs | 11 | PASS |
| OpenFileOpenFolderCommandTests | UI/MainWindowViewModelTests.cs | 17 | PASS |
| MainWindowViewModelStatisticsTests | UI/MainWindowViewModelStatisticsTests.cs | 15 | PASS |
| MainWindowViewModelFilterTests | UI/MainWindowViewModelFilterTests.cs | 20 | PASS |
| MainWindowViewModelDuplicateTests | UI/MainWindowViewModelDuplicateTests.cs | 8 | PASS |
| DuplicateDetectionServiceTests | Services/DuplicateDetectionServiceTests.cs | 19 | PASS |
| FileAnalysisServiceTests | Services/FileAnalysisServiceTests.cs | 25 | PASS |
| FilterServiceTests | Services/FilterServiceTests.cs | 25 | PASS |
| FileScanner_ParallelScanTests | Services/FileScanner_ParallelScanTests.cs | 25 | PASS |
| FileEntryRepositoryTests | Unit/FileEntryRepositoryTests.cs | 10 | PASS |
| ScanJobRepositoryTests | Unit/ScanJobRepositoryTests.cs | 12 | PASS |
| BoolToVisibilityConverterTests | Unit/ConverterTests.cs | 7 | PASS |
| InverseBoolToVisibilityConverterTests | Unit/ConverterTests.cs | 6 | PASS |
| ExportServiceTests | Unit/ExportServiceTests.cs | 19 | PASS |
| MainWindowViewModelExportCommandTests | Unit/MainWindowViewModelExportCommandTests.cs | 14 | PASS |
| MainWindowViewModelUndoRedoTests | Unit/MainWindowViewModelUndoRedoTests.cs | 26 | PASS |
| DuplicateGroupsDisplayIntegrationTests | Integration/ | 12 | PASS |
| RealTimeFileScanIntegrationTests | Integration/ | ~5 | PASS |
| MainWindowViewModelIntegrationTests | Integration/ | ~5 | PASS |

By Layer:

- FileVault.Core (Services):      ~70 tests
- FileVault.Desktop (ViewModel): ~122 tests
- FileVault.Data (Repositories):   22 tests
- FileVault.Desktop (Converters):  13 tests
- FileVault.Core (Export):         19 tests
- FileVault.Desktop (Undo/Redo):   26 tests

---

## Recent Test Additions (This Session)

### OpenFileOpenFolderCommandTests (17 tests)

File: FileVault.Tests/UI/MainWindowViewModelTests.cs

Tests the OpenFileCommand and OpenFolderCommand ICommand properties that back
the folder/file icon buttons on each File Results DataGrid row.

| Test | Purpose |
|---|---|
| OpenFileCommand_IsNotNull | Command property exposed on ViewModel |
| OpenFolderCommand_IsNotNull | Command property exposed on ViewModel |
| OpenFileCommand_IsAlwaysExecutable | CanExecute always returns true |
| OpenFolderCommand_IsAlwaysExecutable | CanExecute always returns true |
| OpenFileCommand_Execute_CallsOpenFile_WithCorrectPath | Delegates to IFileOpenService.OpenFile |
| OpenFileCommand_Execute_WithNullParam_DoesNotCallService | Null-safe guard |
| OpenFileCommand_Execute_WhenServiceThrows_SetsStatusMessage | Error shown in StatusMessage |
| OpenFolderCommand_Execute_CallsOpenContainingFolder_WithCorrectPath | Delegates to IFileOpenService.OpenContainingFolder |
| OpenFolderCommand_Execute_WithNullParam_DoesNotCallService | Null-safe guard |
| OpenFolderCommand_Execute_WhenServiceThrows_SetsStatusMessage | Error shown in StatusMessage |
| OpenFileCommand_Execute_WorksForAnyFileType (x4) | Theory: .pdf .jpg .mp3 .zip |
| OpenFolderCommand_Execute_WorksForAnyPath (x3) | Theory: flat and nested paths |

### BoolToVisibilityConverterTests (7 tests)

File: FileVault.Tests/Unit/ConverterTests.cs

Covers BoolToVisibilityConverter (true=Visible, false/null/non-bool=Collapsed).

### InverseBoolToVisibilityConverterTests (6 tests)

File: FileVault.Tests/Unit/ConverterTests.cs

Covers InverseBoolToVisibilityConverter (true=Collapsed, false/null/non-bool=Visible).
Used for the error row in DuplicateGroupDetailControl.

---

## Bug Fixed This Session

### XamlParseException: Cannot find resource named BoolToVisibilityConverter

Symptom: Clicking Detect Duplicates crashed with XamlParseException at DuplicateGroupDetailControl.InitializeComponent().

Root cause: DuplicateGroupDetailControl.xaml used StaticResource BoolToVisibilityConverter but the converter was only declared in Window.Resources in MainWindow.xaml. A UserControl cannot resolve Window.Resources when it initialises independently.

Fix: Added UserControl.Resources to DuplicateGroupDetailControl.xaml declaring both converters directly.

File changed: FileVault.Desktop/Views/DuplicateGroupDetailControl.xaml

---

## UI Features Added This Session

### File Results DataGrid - Open Folder / Open File icon buttons

Each row has two new icon columns added after the Modified column.

| Header | Tooltip | Command | CommandParameter |
|---|---|---|---|
| Folder icon | Open containing folder | OpenFolderCommand | FullPath |
| File icon | Open file | OpenFileCommand | FullPath |

Uses RelativeSource AncestorType=DataGrid binding pattern to escape row DataContext and reach the ViewModel.

---

## Test File Reference

| File | Layer | Description |
|---|---|---|
| FileVault.Tests/UI/MainWindowViewModelTests.cs | ViewModel | Commands, scan, cancel, clear, duplicates, open file/folder |
| FileVault.Tests/UI/MainWindowViewModelStatisticsTests.cs | ViewModel | Statistics |
| FileVault.Tests/UI/MainWindowViewModelFilterTests.cs | ViewModel | Filter commands |
| FileVault.Tests/UI/MainWindowViewModelDuplicateTests.cs | ViewModel | Duplicate detection |
| FileVault.Tests/Services/DuplicateDetectionServiceTests.cs | Service | MD5, groups, stats |
| FileVault.Tests/Services/FileAnalysisServiceTests.cs | Service | File statistics |
| FileVault.Tests/Services/FilterServiceTests.cs | Service | Filter criteria |
| FileVault.Tests/Services/FileScanner_ParallelScanTests.cs | Service | Parallel scan |
| FileVault.Tests/Unit/FileEntryRepositoryTests.cs | Repository | CRUD FileEntry |
| FileVault.Tests/Unit/ScanJobRepositoryTests.cs | Repository | CRUD ScanJob |
| FileVault.Tests/Unit/ConverterTests.cs | Converter | BoolToVisibility converters |
| FileVault.Tests/Unit/ExportServiceTests.cs | Service | Export CSV/JSON |
| FileVault.Tests/Unit/MainWindowViewModelExportCommandTests.cs | ViewModel | Export commands |
| FileVault.Tests/Unit/MainWindowViewModelUndoRedoTests.cs | ViewModel | Undo/Redo delete |
| FileVault.Tests/Integration/DuplicateGroupsDisplayIntegrationTests.cs | Integration | Duplicate display |
| FileVault.Tests/Integration/RealTimeFileScanIntegrationTests.cs | Integration | Scan streaming |
| FileVault.Tests/Integration/MainWindowViewModelIntegrationTests.cs | Integration | ViewModel + real services |

---

## Running Tests

    dotnet test FileVault.Tests
    dotnet test FileVault.Tests --filter "FullyQualifiedName~OpenFileOpenFolderCommandTests"
    dotnet test FileVault.Tests --filter "FullyQualifiedName~BoolToVisibilityConverterTests"
    dotnet test FileVault.Tests --filter "FullyQualifiedName~FileVault.Tests.Unit"
    dotnet test FileVault.Tests --filter "FullyQualifiedName~FileVault.Tests.UI"
    dotnet test FileVault.Tests --filter "FullyQualifiedName~FileVault.Tests.Services"
    dotnet test FileVault.Tests --filter "FullyQualifiedName~FileVault.Tests.Integration"
### DuplicateGroupActionCommandTests (14 tests)

File: FileVault.Tests/UI/MainWindowViewModelTests.cs

Tests KeepFileCommand, ProtectFileCommand, and DeleteFileCommand - the action buttons wired to Keep/Protect/Delete in DuplicateGroupDetailControl.

14/14 PASS

---

### ExportServiceTests (19 tests)

File: FileVault.Tests/Unit/ExportServiceTests.cs

Tests ExportService CSV/JSON output correctness with real temp files.

| Test | Purpose |
|---|---|
| ExportToCsvAsync_WritesHeaderRow | Header row matches spec columns |
| ExportToCsvAsync_EmptyCollection_OnlyHeader | No data rows when collection empty |
| ExportToCsvAsync_SingleFile_WritesDataRow | Header + 1 data row |
| ExportToCsvAsync_FileNameWithComma_IsQuoted | CSV quoting for comma in field |
| ExportToCsvAsync_FileNameWithQuote_IsEscaped | CSV double-quote escaping |
| ExportToCsvAsync_MultipleFiles_CorrectRowCount | Header + N rows |
| ExportToCsvAsync_NullOrEmptyPath_Throws | ArgumentException on empty path |
| ExportToCsvAsync_CancellationRequested_Throws | OperationCanceledException propagates |
| ExportToJsonAsync_EmptyCollection_WritesEmptyArray | Root element is empty JSON array |
| ExportToJsonAsync_SingleFile_CorrectProperties | FileName, SizeBytes, FileType, DirectoryPath present |
| ExportToJsonAsync_MultipleFiles_CorrectCount | Array length matches input count |
| ExportToJsonAsync_NullOrEmptyPath_Throws | ArgumentException on empty path |
| ExportDuplicatesToJsonAsync_EmptyCollection_WritesEmptyArray | Empty array for no groups |
| ExportDuplicatesToJsonAsync_SingleGroup_CorrectProperties | FileHash, FileSizeBytes, FileCount, DuplicateFilePaths |
| ExportDuplicatesToJsonAsync_WastedSpace_IsCorrect | WastedSpaceBytes is non-negative |
| ExportDuplicatesToJsonAsync_NullOrEmptyPath_Throws | ArgumentException on empty path |

19/19 PASS

---

### MainWindowViewModelExportCommandTests (14 tests)

File: FileVault.Tests/Unit/MainWindowViewModelExportCommandTests.cs

Tests ExportCsvCommand, ExportJsonCommand, ExportDuplicatesJsonCommand on ViewModel.
Uses TestableViewModel subclass that overrides PromptSaveFilePath to avoid showing a dialog.

| Test | Purpose |
|---|---|
| ExportCsvCommand_IsNotNull | Property exposed on ViewModel |
| ExportCsvCommand_CannotExecute_WhenNoFiles | Disabled with empty FileResults |
| ExportCsvCommand_CanExecute_WhenFilesExist | Enabled when FileResults has entries |
| ExportCsvCommand_CallsExportService_WhenFilesExistAndPathSelected | Delegates to IExportService.ExportToCsvAsync |
| ExportCsvAsync_WhenDialogCancelled_DoesNotCallService | Null path → no service call |
| ExportCsvAsync_SetsStatusMessage_OnSuccess | StatusMessage contains filename |
| ExportCsvAsync_SetsStatusMessage_OnServiceException | StatusMessage contains "Export failed" and error message |
| ExportJsonCommand_IsNotNull | Property exposed on ViewModel |
| ExportJsonCommand_CannotExecute_WhenNoFiles | Disabled with empty FileResults |
| ExportJsonAsync_CallsExportService_WhenFilesExistAndPathSelected | Delegates to IExportService.ExportToJsonAsync |
| ExportJsonAsync_WhenDialogCancelled_DoesNotCallService | Null path → no service call |
| ExportDuplicatesJsonCommand_IsNotNull | Property exposed on ViewModel |
| ExportDuplicatesJsonCommand_CannotExecute_WhenNoDuplicates | Disabled with empty DuplicateGroups |
| ExportDuplicatesJsonCommand_CanExecute_WhenDuplicatesExist | Enabled when DuplicateGroups has entries |
| ExportDuplicatesJsonAsync_CallsExportService | Delegates to IExportService.ExportDuplicatesToJsonAsync |
| ExportDuplicatesJsonAsync_WhenDialogCancelled_DoesNotCallService | Null path → no service call |
| ExportDuplicatesJsonAsync_SetsStatusMessage_OnSuccess | StatusMessage contains filename |

14/14 PASS

---

### MainWindowViewModelUndoRedoTests (26 tests)

File: FileVault.Tests/Unit/MainWindowViewModelUndoRedoTests.cs

Tests Undo/Redo for delete operations: UndoDeleteCommand, RedoDeleteCommand, CanUndo, CanRedo,
collection restoration, index preservation, multi-delete, redo stack clearing.
Uses non-existent file paths so no disk I/O is needed (File.Exists returns false → OS delete skipped).

| Test | Purpose |
|---|---|
| UndoDeleteCommand_IsNotNull | Property exposed on ViewModel |
| RedoDeleteCommand_IsNotNull | Property exposed on ViewModel |
| CanUndo_IsFalse_OnStartup | No undo available at launch |
| CanRedo_IsFalse_OnStartup | No redo available at launch |
| UndoDeleteCommand_CannotExecute_OnStartup | CanExecute=false before any delete |
| RedoDeleteCommand_CannotExecute_OnStartup | CanExecute=false before any delete |
| DeleteFile_NonExistent_RemovesEntryFromFileResults | Collection mutation works without real file |
| DeleteFile_SetsCanUndo_True | CanUndo becomes true after delete |
| DeleteFile_SetsCanRedo_False | CanRedo stays false after new delete |
| DeleteFile_StatusMessage_ContainsUndo | Status hints at Ctrl+Z |
| DeleteFile_GroupDropsBelowTwo_RemovesGroup | Group removed when only 1 file remains |
| UndoDelete_RestoresEntryToFileResults | File reappears in FileResults |
| UndoDelete_RestoresRemovedDuplicateGroup | Group reappears with full file list |
| UndoDelete_SetsCanRedo_True | CanRedo becomes true after undo |
| UndoDelete_SetsCanUndo_FalseWhenStackEmpty | CanUndo=false after last undo |
| UndoDelete_StatusMessage_ContainsRestoredFilename | Status confirms restoration |
| UndoDelete_RestoresEntryAtOriginalIndex | Middle-file restored to correct index |
| UndoDelete_UpdatesTotals | TotalDuplicateGroups recalculated |
| RedoDelete_RemovesEntryAgain | File disappears again after redo |
| RedoDelete_SetsCanUndo_True | CanUndo=true after redo |
| RedoDelete_SetsCanRedo_FalseWhenStackEmpty | CanRedo=false after last redo |
| RedoDelete_StatusMessage_ContainsFilename | Status confirms redo |
| MultipleDeletes_CanUndoAll | Full undo of two consecutive deletes |
| NewDelete_ClearsRedoStack | New delete wipes redo history |
| UndoDelete_WhenStackEmpty_DoesNothing | No-op guard |
| RedoDelete_WhenStackEmpty_DoesNothing | No-op guard |

26/26 PASS
