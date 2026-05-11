# Resume FileVault Chat Context

Paste this entire file into a new Copilot Chat window to resume the session.

---

## Project

**FileVault** — .NET 10 WPF file analyser and duplicate detector.
Workspace: `C:\Users\RobMann\source\repos\FileAnalyser\`
Branch: `develop`

Solution has 4 projects:
- `FileVault.Core` — scanner + services (FileScanner, DuplicateDetectionService, FilterService, ExportService, FileAnalysisService)
- `FileVault.Data` — EF Core/SQLite models + repositories (FileEntry, ScanJob, FileAnalysis)
- `FileVault.Desktop` — WPF MVVM app (MainWindow.xaml, MainWindowViewModel, FileEntryViewModel)
- `FileVault.Tests` — xUnit + Moq, 21 test files across Unit/Integration/UI/Services layers

---

## What Has Already Been Done (Do NOT redo these)

1. ✅ `FileScanner.cs` — resilient try/catch around `GetFiles`, `GetDirectories`, recursive calls; batch progress every 100 files; `depth==0` fires `IsComplete`
2. ✅ `ScanProgress.cs` — added `List<FileEntry> NewFiles`, `List<string> Errors`, `Clone()`
3. ✅ `MainWindowViewModel.cs` — `Task.Run` wrapping scan, `AddRange` batching, `ScanErrorText`/`HasScanError` + `BuildScanErrorReport()`, live ticker
4. ✅ `MainWindow.xaml` — stray raw string removed, live scan ticker added, copyable error panel added
5. ✅ `.github/copilot-instructions.md` — updated with rule: *always split jobs into numbered parts, execute one at a time, test + update docs after each part*

---

## Current Job — IN PROGRESS

**Three deliverables, worked through as a numbered plan:**

| # | Part | Status |
|---|------|--------|
| 1 | Read all ViewModel/XAML/test files for full context | ✅ Done |
| **2** | **Redesign `MainWindow.xaml` — natural step-by-step workflow UI** | ⏳ **Next** |
| 3 | Build + run all tests after XAML change | ⬜ Pending |
| 4 | Create `docs/SPEC.md` — full functional specification | ⬜ Pending |
| 5 | Create `docs/TESTPLAN.md` — gap analysis + test plan | ⬜ Pending |
| 6 | Implement highest-priority missing unit tests | ⬜ Pending |
| 7 | Final build + full test run | ⬜ Pending |

---

## Part 2 Detail — XAML Redesign

### UX Problems in Current Layout

1. Folder selection and Scan button are in **separate cards** — no clear flow
2. Statistics card appears **before** file results — shows empty stats
3. "Detect Duplicates" is buried below file results with **no step guidance**
4. Three duplicate detection buttons (Quick Identify / Confirm / Full Detect) with **no explanation of order**
5. Export buttons scattered — no grouping by workflow step
6. Operation monitor always visible even when idle
7. Filter panel visible even when no files scanned
8. No visual **step numbering** — user has no sense of where they are

### Redesigned Step Flow

```
┌─────────────────────────────────────────────┐
│  HEADER — title + DB status                  │
├─────────────────────────────────────────────┤
│  STEP 1 — Choose Folder                      │
│  [Browse] textbox showing path               │
├─────────────────────────────────────────────┤
│  STEP 2 — Scan                               │
│  [Start Scan]  [Cancel] (only while scanning)│
│  Status banner, progress bar, live ticker    │
│  Error panel (only when HasScanError)        │
│  Operation monitor (only when not Idle)      │
├─────────────────────────────────────────────┤
│  STEP 3 — Review Files  (hidden until files) │
│  Mini stats bar (Files / Size / DB)          │
│  Filter panel (collapsible)                  │
│  DataGrid                                    │
│  [Export CSV]  [Export JSON]                 │
├─────────────────────────────────────────────┤
│  STEP 4 — Find Duplicates (hidden until files│
│  ① Quick Identify  ② Full Confirm  Auto Full │
│  Detection criteria info tiles               │
│  Stage summary text                          │
├─────────────────────────────────────────────┤
│  STEP 5 — Take Action (hidden until dupes)   │
│  [Keep All Originals] [Delete Duplicates]    │
│  [↩ Undo] [↪ Redo]                          │
│  Duplicate Groups list (DuplicateGroupDetail)│
│  [Export Originals] [Unique Files] [Dedup Lib│
└─────────────────────────────────────────────┘
```

### Key Binding/Command Reference

All bindings are on `MainWindowViewModel`. Key properties/commands:
- `FolderPath`, `SelectFolderCommand`
- `StartScanCommand`, `CancelScanCommand`, `IsScanning`, `ScanProgress`, `StatusMessage`
- `TotalFilesFound`, `TotalBytesScanned`, `HasScanError`, `ScanErrorText`
- `CurrentOperationName`, `OperationFilesProcessed`, `OperationFilesRemaining`, `OperationElapsed`, `OperationEstimatedTimeRemaining`
- `FileResults` (RangeObservableCollection<FileEntryViewModel>), `FilterSummary`
- `NameFilter`, `ExtensionFilter`, `MinSizeFilter`, `MaxSizeFilter`, `FromDate`, `ToDate`, `CloudFilesOnly`, `LocalFilesOnly`
- `ApplyFiltersCommand`, `ClearFiltersCommand`, `ClearResultsCommand`
- `ExportCsvCommand`, `ExportJsonCommand`
- `QuickIdentifyDuplicatesCommand`, `ConfirmDuplicatesCommand`, `DetectDuplicatesCommand`
- `DuplicateDetectionOptions`, `DuplicateDetectionStageSummary`
- `TotalDuplicateGroups`, `TotalWastedSpaceBytes`, `FormattedWastedSpace`
- `DuplicateGroups`, `KeepAllOriginalsCommand`, `DeleteDuplicatesCommand`
- `CanUndo`, `CanRedo`, `UndoDeleteCommand`, `RedoDeleteCommand`
- `ExportDuplicatesJsonCommand`, `ExportOriginalsCommand`, `ExportUniqueFilesCommand`, `ExportDeduplicatedLibraryCommand`
- `DatabaseInfo`

Converters available: `BoolToVisibilityConverter`, `InverseBoolToVisibilityConverter`

Styles available: `CardStyle`, `ModernButtonStyle`, `SuccessButtonStyle`, `DangerButtonStyle`, `SecondaryButtonStyle`, `ModernTextBoxStyle`

---

## Instructions Rule (from .github/copilot-instructions.md)

> Always split any job into a numbered multi-part plan before starting.
> Execute exactly one part at a time.
> After each part: run the build, run affected tests, and update any relevant documentation before moving to the next part.

---

## Resume Prompt

> Carry on from Part 2. Redesign `FileVault.Desktop\MainWindow.xaml` using the step-by-step workflow layout described above. Write the full XAML replacement. Then run the build and tests before moving to Part 3.
