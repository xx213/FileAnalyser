# FileVault — Functional Specification

**Version:** 1.2  
**Branch:** develop  
**Last updated:** 2026  
**Stack:** .NET 10 · WPF · EF Core · SQLite

> **See also:** [`docs/TEST_INDEX.md`](TEST_INDEX.md) — every spec section cross-referenced to its test coverage.

---

## Table of Contents

1. [Purpose](#1-purpose)
2. [Solution Structure](#2-solution-structure)
3. [Data Model](#3-data-model)
4. [Core Services](#4-core-services)
5. [UI Workflow — Five-Step Model](#5-ui-workflow--five-step-model)
6. [Scanning](#6-scanning)
7. [Filtering](#7-filtering)
8. [Duplicate Detection](#8-duplicate-detection)
9. [Export](#9-export)
10. [File Actions](#10-file-actions)
11. [Operation Monitor](#11-operation-monitor)
12. [Error Handling](#12-error-handling)
13. [Configuration Defaults](#13-configuration-defaults)
14. [Storage Drive Viewer](#14-storage-drive-viewer)
15. [Non-Functional Requirements](#15-non-functional-requirements)
16. [Out of Scope](#16-out-of-scope)

---

## 1. Purpose

FileVault is a desktop application that lets a user:

1. **Scan** a local folder tree and catalogue every file in a SQLite database.
2. **Review** the discovered files with live filtering.
3. **Detect duplicates** via a two-stage algorithm (fast metadata prefilter → full MD5 hash confirmation).
4. **Act** on duplicates — delete, keep originals, undo/redo — and export results in multiple formats.

The primary audience is a single user managing a large personal or professional file library on Windows.

---

## 2. Solution Structure

| Project | Role |
|---|---|
| `FileVault.Core` | Domain services and scanning engine (no UI dependencies) |
| `FileVault.Data` | EF Core models, DbContext, repositories (SQLite) |
| `FileVault.Desktop` | WPF MVVM application — single window, five-step layout |
| `FileVault.Tests` | xUnit + Moq unit, integration, UI, and service tests |

### Key Dependencies

| Package | Purpose |
|---|---|
| `Microsoft.EntityFrameworkCore.Sqlite` | Persistence |
| `CommunityToolkit.Mvvm` (or hand-rolled `RelayCommand`) | MVVM commands |
| `System.Security.Cryptography` (built-in) | MD5 file hashing |

---

## 3. Data Model

### `ScanJob`

| Field | Type | Notes |
|---|---|---|
| `Id` | `int` | PK |
| `StartPath` | `string` | Root folder scanned |
| `StartedAt` | `DateTime` | UTC |
| `CompletedAt` | `DateTime?` | Null while running |
| `Status` | `string` | `Running` / `Completed` / `Cancelled` / `Failed` |
| `TotalFilesFound` | `int` | Count at completion |
| `IsRecursive` | `bool` | Default `true` |
| `FileEntries` | nav collection | → `FileEntry` |

### `FileEntry`

| Field | Type | Notes |
|---|---|---|
| `Id` | `int` | PK |
| `FullPath` | `string` | Absolute path |
| `FileName` | `string` | Name + extension only |
| `FileType` | `string` | Extension (e.g. `.pdf`) |
| `SizeBytes` | `long` | File size |
| `DiscoveredAt` | `DateTime` | UTC — when catalogued |
| `LastModified` | `DateTime` | From filesystem |
| `IsCloudFile` | `bool` | OneDrive / other cloud stub |
| `CloudProvider` | `string?` | Provider name or null |
| `IsOnDisk` | `bool` | Physically present |
| `DirectoryPath` | `string` | Parent directory |
| `ScanJobId` | `int` | FK → `ScanJob` |
| `Analyses` | nav collection | → `FileAnalysis` |

### `FileAnalysis`

| Field | Type | Notes |
|---|---|---|
| `Id` | `int` | PK |
| `FileEntryId` | `int` | FK → `FileEntry` |
| `AnalysisType` | `string` | `Duplicate`, `Category`, `Metadata` … |
| `Result` | `string` | JSON payload or label |
| `AnalyzedAt` | `DateTime` | UTC |

---

## 4. Core Services

### 4.1 `FileScanner` / `IFileScanner`

Recursively enumerates a directory tree and writes `FileEntry` rows to the database.

- Reports progress via `IProgress<ScanProgress>` (batched every 100 files).
- `ScanProgress` carries: `FilesScanned`, `FoldersScanned`, `TotalBytes`, `Percentage`, `Elapsed`, `EstimatedRemaining`, `NewFiles` (batch delta), `Errors` (skipped directories), `IsComplete`.
- `Clone()` on `ScanProgress` produces a snapshot safe for cross-thread reporting.
- Swallows `UnauthorizedAccessException` and `IOException` per directory; records the path in `Errors`.
- Sets `IsComplete = true` at depth 0 return.
- Configurable via `FileScannerOptions`: `IsRecursive`, `MaxDepth` (0 = unlimited), `IncludeExtensions`, `ExcludeExtensions`, `ExcludeFolders` (default excludes: `System Volume Information`, `$RECYCLE.BIN`, `.git`, `node_modules`, `__pycache__`, `.vs`, `bin`, `obj`).

### 4.2 `DuplicateDetectionService` / `IDuplicateDetectionService`

Two-stage duplicate finder:

| Stage | Trigger | Algorithm |
|---|---|---|
| **Stage 1 — Quick Identify** | `QuickIdentifyDuplicatesCommand` or auto | Groups files by `SizeBytes` only (no I/O). Returns candidate `DuplicateGroup` list. |
| **Stage 2 — Full Confirm** | `ConfirmDuplicatesCommand` or auto | Reads each candidate file; computes MD5 hash; confirms exact duplicates by hash equality. |
| **Auto Full Detect** | `DetectDuplicatesCommand` | Runs Stage 1 then Stage 2 in sequence. |

Progress is reported via `IProgress<DuplicateDetectionProgressInfo>` containing:
`TotalCandidateFiles`, `ProcessedFiles`, `TotalGroups`, `ProcessedGroups`, `CurrentGroupSizeBytes`, `CurrentGroupFileCount`, `CurrentGroupProcessedFiles`, `Phase` (label), `Percentage`.

After detection, each `DuplicateGroup` has an **original file** identified by heuristic (e.g. oldest by `LastModified`, shallowest path).

#### Disk Type & I/O Strategy

`DuplicateDetectionService` adapts its I/O parallelism based on the detected `DriveStorageType`:

| Drive Type | `MaxDegreeOfParallelism` | `SortGroupFilesByPath` | Rationale |
|---|---|---|---|
| **HDD** (spinning disk) | 1 | ✅ true | Sequential reads minimize seek time; path-sorted order reduces head movement |
| **SSD** (SATA) | 4 | ❌ false | Random I/O is efficient; parallel hashing overlaps latency |
| **NVMe** (PCIe) | 8 | ❌ false | Extreme parallelism tolerance; no seek penalty |
| **Network** | 2 | ❌ false | Moderate parallelism to avoid network congestion |
| **Unknown** (undetected) | 1 | ✅ true | **Defaults to HDD-safe strategy** to avoid hammering an unknown drive with parallel I/O |

When disk type cannot be determined (e.g. Windows registry read fails, or the drive is exotic), the system falls back to HDD-safe settings. This is conservative: if the drive *is* an SSD/NVMe, the user sees slightly slower scan, not a potentially damaged filesystem.

`DuplicateDetectionOptions` defaults:

| Option | Default |
|---|---|
| `EnableQuickPrefilter` | `true` |
| `DetectionMethod` | `ExactMatch` |
| `CompareSizeFirst` | `true` |
| `SimilarityThreshold` | `95` (only for `Similarity` method) |
| `IgnoreCloudFiles` | `false` |
| `FollowSymlinks` | `false` |
| `MaxFileSizeToHash` | `0` (no limit) |
| `UseFastHashing` | `false` (MD5) |
| `MinFileSizeBytes` | `0` |

### 4.3 `FilterService` / `IFilterService`

Applies a `FilterCriteria` object to a `IEnumerable<FileEntry>` asynchronously with per-file `Task.Yield()` for UI responsiveness.

Filter dimensions:

| Dimension | Type |
|---|---|
| Name contains | `string?` |
| Extension equals | `string?` |
| Min size (bytes) | `long?` |
| Max size (bytes) | `long?` |
| Modified from date | `DateTime?` |
| Modified to date | `DateTime?` |
| Cloud files only | `bool` |
| Local files only | `bool` |

`FilterCriteria.HasActiveFilters` returns `false` if all dimensions are at default — in which case the full list is returned without iterating.

### 4.4 `ExportService` / `IExportService`

| Export operation | Output |
|---|---|
| `ExportToCsvAsync` | CSV with header row: `Id`, `FileName`, `FileType`, `SizeBytes`, `FullPath`, `LastModified`, `IsCloudFile`, `CloudProvider` |
| `ExportToJsonAsync` | JSON array of file entries |
| `ExportDuplicatesToJsonAsync` | JSON array of `DuplicateGroup` objects |
| `CopyAllFilesToFolderAsync` | Copies **all** scanned files to a destination folder, preserving relative folder structure — available immediately after a scan, no duplicate detection required |
| `ExportOriginalsAsync` | Copies original files from duplicate groups to a destination folder, preserving relative folder structure |
| `ExportUniqueFilesAsync` | Copies all non-duplicate files to a destination folder |
| `ExportDeduplicatedLibraryAsync` | Copies one file per duplicate group (the original) + all unique files — effectively a clean deduplicated copy of the scanned tree |

Cloud file downloads (for hash/export) use a retry policy:
- `_cloudDownloadMaxRetries` (default 3)
- Per-attempt timeout: 2 min standard; 10 min for files ≥ `_cloudDownloadSizeTimeoutThreshold` (default 50 MB)
- Exponential back-off delay: `2 × attempt` seconds between retries

### 4.5 `FileAnalysisService` / `IFileAnalysisService`

Stores and retrieves `FileAnalysis` records for a given `FileEntry`. Used for persisting structured analysis results (duplicate match IDs, categorisation labels, etc.) to the database.

### 4.6 `LocalCloudFileService` / `ICloudFileService`

Detects whether a file path resides under a known cloud-sync folder (OneDrive, Google Drive, Dropbox) by inspecting shell folder registry keys and environment variables. Sets `IsCloudFile` and `CloudProvider` on discovered `FileEntry` objects.

### 4.7 `FileOpenService` / `IFileOpenService`

Platform service for opening files and folders with the Windows shell.

| Method | Behaviour |
|---|---|
| `OpenFile(string filePath)` | Opens the file with its default associated application via `Process.Start` |
| `OpenContainingFolder(string filePath)` | Opens Explorer with the file selected (`/select,`) |
| `OpenFolder(string folderPath)` | Opens Explorer showing the given folder |
| `CanOpenFile(string filePath)` | Returns `true` if the file exists and is accessible |

---

## 5. UI Workflow — Five-Step Model

The single `MainWindow` presents a vertically scrolling step-by-step layout. Steps 3–5 are conditionally visible.

```
HEADER  ─────────────────────────────────────────────────────
  Title: "FileVault"  |  DB status (right-aligned)

STEP 1 — Choose Folder  (always visible)
  [📂 Browse]  read-only path textbox

STEP 2 — Scan  (always visible)
  [▶ Start Scan]  [✖ Cancel]*  [Clear Results]
  Status banner (blue)
  Progress bar (thin, 10 px)
  Live ticker*  (green, "Scanning… N files added so far")
  Error panel*  (amber, copyable Consolas textbox)
  Operation monitor†

STEP 3 — Review Files  (hidden when TotalFilesFound == 0)
  Mini stats bar: Files Found | Total Size | DB info
  Collapsible filter panel (Expander, closed by default)
  DataGrid (350 px, sortable columns, row colour by status)
  [Export CSV]  [Export JSON]  [📁 Copy All Files to Folder]

STEP 4 — Find Duplicates  (hidden when TotalFilesFound == 0)
  [① Quick Identify]  [② Full Confirm]  [⚡ Auto Full Detect]
  Detection criteria info tiles (4 tiles)
  Stage summary text

STEP 5 — Take Action  (hidden when TotalDuplicateGroups == 0)
  Duplicate count + wasted space summary
  [✔ Keep All Originals]  [🗑 Delete Duplicates]  [↩ Undo]*  [↪ Redo]*
  DuplicateGroupDetailControl list (one per group)
  [Export Originals]  [Export Unique Files]
  [Export Deduplicated Library]  [Export Duplicates JSON]
```

`*` = visible only when condition is true  
`†` = visible only when `CurrentOperationName` is non-empty

---

## 6. Scanning

### Trigger

User selects a folder via `SelectFolderCommand` (folder browser dialog), then presses **Start Scan**.

### Execution

- Scan runs on a background thread via `Task.Run`.
- `CancellationTokenSource` created; `CancelScanCommand` calls `Cancel()`.
- Each `ScanProgress` batch appended to `FileResults` (`RangeObservableCollection<FileEntryViewModel>`) via `AddRange` to minimise UI churn.
- `TotalFilesFound`, `TotalBytesScanned`, `FoldersScannedCount`, and `ElapsedTimeFormatted` updated on each progress callback.
- On completion: `StatusMessage` = `"Scan complete — N files found"`.
- On cancellation: `StatusMessage` = `"Scan cancelled"`.

### Statistics

Users are shown real-time and final statistics during/after a scan:

| Statistic | Property | Notes |
|---|---|---|
| Files Found | `TotalFilesFound` | Total count of files discovered |
| Folders Scanned | `FoldersScannedCount` | Count of unique folders traversed (excludes filtered system folders) |
| Scan Time | `ElapsedTimeFormatted` | Formatted elapsed duration (HH:MM:SS) from scan start to completion or cancellation |

### Results view

After a scan completes, the **View Results** section displays results in a tabbed interface:

- **Duplicates Only** tab: Shows summary of duplicate groups detected (requires separate duplicate detection run via `DetectDuplicatesCommand`; groups appear under this tab once duplicates are confirmed).
- **All Files** tab: Virtualized scrollable list of all scanned files with names, sizes, and modification dates (suitable for folders with hundreds or thousands of files without performance impact).

### Error reporting

Errors accumulated in `ScanProgress.Errors`. After scan ends, `BuildScanErrorReport()` on the ViewModel formats them into `ScanErrorText` (plain text, Consolas). `HasScanError` drives the amber error panel visibility.

### DataGrid columns

| Column | Source | Width |
|---|---|---|
| Loc | `LocationIcon` (emoji) + `LocationToolTip` | 50 |
| St | `StatusIcon` (emoji) + `StatusToolTip` | 50 |
| File Name | `FileName` | `*` |
| Type | `FileType` | 80 |
| Size (Bytes) | `SizeBytes` (N0 format) | 130 |
| Full Path | `FullPath` | `2*` |
| Modified | `LastModified` (short date/time) | 160 |
| 📁 | `OpenFolderCommand` | 40 |
| 📄 | `OpenFileCommand` | 40 |

Row background and foreground are bound to `StatusColor` / `StatusForeground` on `FileEntryViewModel`.

---

## 7. Filtering

The filter panel (Step 3, inside a collapsed `Expander`) exposes:

- **Name** — substring match on `FileName`
- **Extension** — exact match on `FileType`
- **Min/Max Size** — numeric byte range
- **From/To date** — `DatePicker` range on `LastModified`
- **Cloud Files Only** / **Local Files Only** — mutually contextual checkboxes
- **Filter summary** — right-aligned text showing active filter description

**Apply** fires `ApplyFiltersCommand` → `FilterService.ApplyFiltersAsync`.  
**Clear** fires `ClearFiltersCommand` → resets all fields + restores full `FileResults`.

---

## 8. Duplicate Detection

### Stage 1 — Quick Identify

- Groups all `FileEntry` objects by `SizeBytes`.
- Any size group with only one member is discarded.
- Returns `List<DuplicateGroup>` (candidate groups, not hash-confirmed).
- No file I/O; cloud-stub files included unless `IgnoreCloudFiles = true`.
- Fires `QuickIdentifyDuplicatesCommand`.

### Stage 2 — Full Confirm

- For each candidate group from Stage 1, reads each file and computes MD5.
- Files with identical hash are confirmed duplicates.
- Updates `DuplicateGroups` observable collection.
- Fires `ConfirmDuplicatesCommand`.

### Auto Full Detect

- Executes Stage 1 then Stage 2 in sequence.
- Fires `DetectDuplicatesCommand`.

### DuplicateGroup

Each group contains:
- `List<FileEntry> Files` — all files with the same hash
- `FileEntry OriginalFile` — the heuristically determined file to keep (see heuristic below)
- `List<FileEntry> DuplicateFiles` — `Files` minus `OriginalFile`
- `bool HasIdentifiedOriginal` — `true` when `OriginalFile` is non-null
- `long WastedBytes` — sum of all non-original file sizes

### Original File Heuristic

The original is selected by applying the following rules in order (first match wins):

1. **Shortest base name** — the file whose `Path.GetFileNameWithoutExtension` is shortest wins.
   Files with copy suffixes (e.g. `report (1).pdf`, `report_copy.pdf`) are therefore naturally ranked below the original.
2. **Tie-break: earliest `LastModified`** — if two or more files share the shortest base name length, the one with the oldest `LastModified` timestamp is chosen as the original.
3. **Tie-break: alphabetical** — if `LastModified` is also identical, the lexicographically first full path wins.

This heuristic is implemented in `DuplicateDetectionService` and is covered by tests in `DuplicateDetectionOptionsTests` and `DuplicateDetectionServiceTests`.

### Statistics

| Property | Calculation |
|---|---|
| `TotalDuplicateGroups` | Count of `DuplicateGroups` |
| `TotalWastedSpaceBytes` | Sum of `WastedBytes` per group |
| `FormattedWastedSpace` | Human-readable (KB / MB / GB) |

---

## 9. Export

All export commands open a `SaveFileDialog` or `FolderBrowserDialog` to obtain the destination path, then call the appropriate `ExportService` method on a background thread. Progress is reported through `CurrentOperationName` / `OperationFilesProcessed` / `OperationFilesRemaining`.

**Default filename slug:** For CSV and JSON exports the default filename is derived from the scanned folder path by joining drive letter and path segments with `-` and lowercasing, e.g. `C:\folder1\sub` → `c-folder1-sub.csv`. Falls back to `FileVault-Export.<ext>` when `FolderPath` is empty.

**Post-export open:** After a successful CSV or JSON save the file is opened automatically with its default shell handler. After a successful Copy All Files to Folder operation the destination folder is opened in Windows Explorer.

| Command | Dialog | Output | Post-action |
|---|---|---|---|
| `ExportCsvCommand` | SaveFile (`.csv`) | All current `FileResults` | Opens saved file |
| `ExportJsonCommand` | SaveFile (`.json`) | All current `FileResults` | Opens saved file |
| `ExportDuplicatesJsonCommand` | SaveFile (`.json`) | `DuplicateGroups` | — |
| `CopyAllFilesToFolderCommand` | FolderBrowser | Copies **all** scanned files preserving relative paths — enabled as soon as `FileResults.Count > 0`, no duplicate detection required | Opens destination folder |
| `BatchCopyCommand` | Textbox + Browse | Copies scanned files in bounded batches with cloud-file support and cancellation | Opens destination folder |
| `ExportOriginalsCommand` | FolderBrowser | Copies original files preserving relative paths | — |
| `ExportUniqueFilesCommand` | FolderBrowser | Copies non-duplicate files | — |
| `ExportDeduplicatedLibraryCommand` | FolderBrowser | One file per group + unique files | — |

---

## 10. File Actions

### Batch Copy

**Purpose:** Systematically copy scanned files to a destination in bounded batches with intelligent cloud-file handling and cancellation support.

**Availability:** Enabled after scan completion when:
- `FileResults.Count > 0` (at least one file scanned)
- `!IsScanning` (not currently scanning)
- `!IsBatchCopying` (not currently copying)
- `BatchCopyDestinationFolder` is non-empty (valid destination selected)

**Workflow:**
1. User selects destination via browse button (opens `OpenFolderDialog`)
2. User clicks "Start Batch Copy" button
3. `BatchCopyCommand` executes `StartBatchCopyAsync()`:
   - Gathers file paths from `FileResults`
   - Calls `BatchCopyService.CopyFilesInBatchAsync()` with progress callback
   - Updates UI properties in real-time: `BatchCopyProgress`, `BatchCopyStatusMessage`, `BatchCopyCompletedFiles`, `BatchCopyFailedFiles`
   - On completion: opens destination folder in Windows Explorer (via `IFileOpenService`)

4. User can click "Cancel" button to stop the operation

**Cloud file handling:** 
- `BatchCopyService.IsCloudFile()` detects OneDrive, Dropbox, Google Drive paths
- Service does NOT delete source files (preserves OneDrive versioning)
- Operates on paths as-is; OS handles cloud hydration transparently

**Concurrency:** Up to 5 file operations in parallel (configurable via `MaxConcurrentOperations`). Reduces I/O wait without overwhelming system resources.

**Retry logic:** Each file copy retried up to 3 times on transient failure (e.g., network timeout).

**Filename conflicts:** Automatic rename with numeric suffix (e.g. `file.txt` → `file (1).txt`).

**Progress reporting:** Real-time updates via `BatchCopyProgress` callback (percentage 0–100, file counts, bytes copied, estimated time remaining).

**Cancellation:** `CancelBatchCopyCommand` sets cancellation token; in-flight operations complete or abort gracefully; partial files cleaned up.

### Delete Duplicates

`DeleteDuplicatesCommand` moves all non-original files in all `DuplicateGroups` to the Recycle Bin (soft delete). Each deleted file is recorded in an undo stack.

### Undo / Redo

- `UndoDeleteCommand` — restores the last deleted file from the Recycle Bin. Visible only when `CanUndo = true`.
- `RedoDeleteCommand` — re-deletes a file that was undone. Visible only when `CanRedo = true`.

### Keep All Originals

`KeepAllOriginalsCommand` marks every suggested original file as the definitive keeper in its group (no file I/O; updates in-memory state and group UI).

### Open Folder / Open File

Available per-row in the DataGrid:
- `OpenFolderCommand` (`CommandParameter = FullPath`) — opens Windows Explorer focused on the containing directory.
- `OpenFileCommand` (`CommandParameter = FullPath`) — opens the file with its default shell handler.

---

## 11. Operation Monitor

A contextual amber panel inside Step 2. Visible only when `CurrentOperationName` is non-empty.

Displays:

| Label | Binding |
|---|---|
| Operation name | `CurrentOperationName` |
| Group progress text | `DuplicateGroupProgressText` |
| Exporting file | `CurrentExportingFileName` |
| Files Completed | `OperationFilesProcessed` |
| Remaining | `OperationFilesRemaining` |
| Elapsed | `OperationElapsed` (`hh:mm:ss`) |
| ETA | `OperationEstimatedTimeRemaining` (`hh:mm:ss`, default `--:--:--`) |
| Progress text | `OperationProgressText` |

---

## 12. Error Handling

| Scenario | Behaviour |
|---|---|
| Directory access denied during scan | Path added to `ScanProgress.Errors`; scan continues |
| File read error during hash | File skipped; error logged |
| Export path not writable | User shown error message dialog |
| Scan cancelled mid-run | `StatusMessage = "Scan cancelled"`; partial results kept in grid |
| Cloud download failure (export/hash) | Retried up to 3 times with exponential back-off; skipped on persistent failure |
| Invalid filter criteria | `ArgumentException` thrown by `FilterService`; surfaced as status message |
| Invalid detection options | `ArgumentException` thrown by `DuplicateDetectionService` |

---

## 13. Configuration Defaults

| Setting | Value |
|---|---|
| Scan: recursive | `true` |
| Scan: max depth | `0` (unlimited) |
| Scan: excluded folders | `System Volume Information`, `$RECYCLE.BIN`, `.git`, `node_modules`, `__pycache__`, `.vs`, `bin`, `obj` |
| Scan: progress batch size | 100 files |
| Detection: method | `ExactMatch` |
| Detection: compare size first | `true` |
| Detection: quick prefilter | `true` |
| Detection: ignore cloud files | `false` |
| Detection: max hash size | `0` (no limit) |
| Detection: similarity threshold | `95%` |
| Export: cloud retry count | `3` |
| Export: cloud attempt timeout | `2 min` (standard), `10 min` (≥ 50 MB) |
| Export: retry back-off | `2 × attempt` seconds |

---

## 14. Non-Functional Requirements

| Category | Requirement |
|---|---|
| **Responsiveness** | UI must not freeze during scan or duplicate detection. All long-running work runs on `Task.Run` background threads; progress callbacks marshal to the UI dispatcher. |
| **Batching** | `FileResults` updated in batches of 100 via `RangeObservableCollection.AddRange` to avoid O(n) UI refresh per file. |
| **Thread safety** | `ScanProgress.Clone()` used before handing batches to `IProgress<T>` to prevent mutation races. |
| **Persistence** | All scanned files persisted to a SQLite database via EF Core. Application survives restart; prior scan data retained. |
| **Undo safety** | Deleted files sent to Recycle Bin, not permanently removed, unless user explicitly re-deletes after undo. |
| **Cancellation** | All async operations accept `CancellationToken`; cancellation is co-operative and prompt. |
| **Platform** | Windows 10+ (WPF). No cross-platform requirement. |
| **Target framework** | .NET 10 |

---

## 14. Storage Drive Viewer

### Purpose
Display all attached storage devices (internal HDDs, external USB drives, SD cards, cloud-synced folders, network shares) in a real-time updating standalone page. Users can browse available drives, view capacity/usage, and quickly set a drive as the scan target (manual, no auto-start).

### Components

**Model: `DriveInfo`** (FileVault.Core.Models)
- Properties: Id, DriveLetter, VolumeName, TotalBytes, UsedBytes, FreeBytes, FolderCount, FileCount, DriveType, SerialNumber, NetworkPath, CloudProvider, LastUpdated
- Enum `DriveType`: Internal, USB, ExternalHDD, ExternalSSD, SDCard, CloudSync, Network, Unknown
- Computed: PercentageUsed, IsRemovable, IsNetwork, IsCloud, DriveTypeLabel, DriveTypeIcon, ShowFileCounts

**Service: `IUSBDriveDetector`** (FileVault.Core.Services)
- `GetAllDrivesAsync()`: Enumerate and return all detected drives (async, cached)
- `GetDriveInfoAsync(driveLetter)`: Fetch metadata for single drive
- `CountDriveContentsAsync(driveLetter)`: Count files/folders recursively (slow; runs off-UI-thread)
- `StartMonitoring()` / `StopMonitoring()`: Begin/end periodic polling for attach/remove events
- Events: `DriveDetected`, `DriveRemoved`

**Implementation: `DriveDetectorService`** 
- Cross-platform polling (no WMI/Windows-only APIs)
- 2-second poll interval
- Thread-safe, CancellationToken-aware, IDisposable

**ViewModel: `USBViewerViewModel`** (FileVault.Desktop.ViewModels)
- Properties: `Drives` (ObservableCollection<DriveInfo>), StatusMessage, IsLoading, ShowNoDrivesMessage
- Commands: `RefreshDrivesCommand` (async), `OpenDriveFolderCommand`, `ScanDriveCommand` (optional callback to populate MainWindow.FolderPath)
- Methods: `InitializeAsync()`, `Dispose()`
- Wires detector events to update collection
- No auto-selection when drive is detected; manual user action required

**UI: `USBDriveCard`** (reusable component)
- Displays single drive: icon, letter, volume name, type label
- Progress bar for capacity (0–100%)
- Storage breakdown: Total, Used, Free (formatted via converter)
- File/folder counts (conditional visibility)
- Serial number (conditional visibility)
- Action buttons: "Open Folder" (Windows Explorer), "Scan This Drive" (populate path only)

**UI: `USBViewerPage`** (standalone page)
- Header with title and refresh button
- Loading indicator (while fetching drives)
- "No drives detected" message (when empty)
- 2-column responsive grid of drive cards
- Footer with total drive count

**Converters**
- `BytesFormatterConverter`: bytes → human-readable (B, KB, MB, GB, TB)
- `StringToVisibilityConverter`: non-empty string → Visible (for serial number, network path, etc.)

### Behaviour
1. **Initialization**: On page load, ViewModel calls DetectorService.GetAllDrivesAsync(), populates collection, starts monitoring
2. **Real-Time Updates**: Every 2 seconds, polling compares current drive set with previous; fires DriveDetected/DriveRemoved events for changes
3. **UI Thread Safety**: ObservableCollection handles UI binding; all events fire on UI thread
4. **Manual Path Selection**: "Scan This Drive" button invokes callback (e.g., `mainViewModel.FolderPath = drivePath`) but does NOT start scan
5. **Error Tolerance**: Inaccessible drives (permission denied, removed mid-enumeration) are silently skipped; operation continues

### Integration
- Register `IUSBDriveDetector → DriveDetectorService` in DI container
- Host `USBViewerPage` in navigation (sidebar, tab, menu command, etc.)
- Pass MainWindow scan-path callback to ViewModel constructor: `(drivePath) => mainViewModel.FolderPath = drivePath`
- Call `viewModel.InitializeAsync()` after DataContext binding
- Dispose ViewModel on page close

### Not Included (v1)
- Toast notifications (events are ready; UI hook pending)
- WMI integration (polling is cross-platform ready)
- Full cloud provider API (detection via path name only)
- File/folder counting on first load (background async task, results on demand)

---

## 15. Non-Functional Requirements

- Multi-window or tabbed interface
- Network / UNC share scanning (local drives only in v1)
- File content preview or thumbnails
- Scheduled / background scans
- Cloud provider authentication or upload
- Plugin / extension model
- Localisation / internationalisation
- Dark mode / theme switching
