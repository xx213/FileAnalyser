# testing.md - FileAnalyser Master Test Register

**Version:** 2.0
**Last Updated:** June 2025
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
| DuplicateGroupsDisplayIntegrationTests | Integration/ | 12 | PASS |
| RealTimeFileScanIntegrationTests | Integration/ | ~5 | PASS |
| MainWindowViewModelIntegrationTests | Integration/ | ~5 | PASS |

By Layer:

- FileVault.Core (Services):      ~70 tests
- FileVault.Desktop (ViewModel): ~108 tests
- FileVault.Data (Repositories):   22 tests
- FileVault.Desktop (Converters):  13 tests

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
