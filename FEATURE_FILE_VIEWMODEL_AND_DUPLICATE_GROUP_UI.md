# FileEntryViewModel and FileResults UI Enhancements

## Features
- FileEntryViewModel wraps FileEntry and exposes UI-specific properties:
  - IsOriginal, IsDuplicate, HasDuplicates, IsOriginalDeleted, IsMarkedDuplicate, StatusColor.
- FileResults in MainWindowViewModel is now ObservableCollection<FileEntryViewModel>.
- DataGrid in MainWindow.xaml uses FileEntryViewModel for:
  - Cloud/local icon.
  - Original/duplicate icon.
  - Row coloring based on status.
  - Green row for files with no duplicates.
  - Golden row for Step 1 quick-prefilter candidate duplicates.
  - Red row for duplicate files.
  - Dark blue row for identified original files within duplicate groups.
  - Light blue row for files marked as actual duplicates.

# Two-Stage Duplicate Detection Workflow

## Features
- Duplicate detection is split into two explicit stages:
  - **Step 1: Quick Identify / Prefilter**
    - Uses non-downloaded metadata only, such as file size and local/cloud metadata.
    - Identifies candidate duplicate groups without requiring full file download.
    - Cloud files can participate in this stage.
    - Candidate groups should have a distinct visual state/color from fully confirmed duplicates.
  - **Step 2: Full Identification**
    - Uses downloaded file content and hashing to confirm actual duplicates.
    - Final original/duplicate decisions are based on this stage.
    - Cloud files may be skipped in this stage when full content is unavailable or when configured to ignore cloud files.
- The UI should expose separate actions/buttons for Step 1 and Step 2.
- The duplicate detection status/explanation area should clearly describe both stages.
- The duplicate groups header should summarize how many groups are still Step 1 candidates and how many are Step 2 confirmed.
- Step 1 and Step 2 actions should be available after the initial scan whenever at least one file exists in the file list.

## Test Cases

### Unit Tests
- Quick prefilter groups files by non-downloaded metadata only.
- Cloud files can participate in Step 1 prefilter without download.
- Full identification confirms duplicates using downloaded content/hash.
- When cloud files are ignored, they are excluded from Step 2 full confirmation but not Step 1 prefilter.

### Integration/UI Tests
- A Step 1 button is present and starts quick identify/prefilter only.
- A Step 2 button is present and starts full identification only.
- Step 1 and Step 2 buttons are available even when the current list only contains unique-sized files, as long as the initial scan returned at least one file.
- Candidate duplicate groups have a distinct visual indicator from confirmed duplicates.
- Duplicate detection status text explains the two-stage workflow.
- Candidate duplicate groups use a distinct group header style from fully confirmed duplicate groups.
- The duplicate groups header shows a live Step 1 candidate vs Step 2 confirmed summary.

## Test Cases

### Unit Tests
- FileEntryViewModel correctly reflects IsCloudFile, IsOriginal, IsDuplicate, HasDuplicates, etc.
- StatusColor returns the correct color for each file state.
- LocationIcon and LocationToolTip reflect cloud vs local files.
- StatusIcon reflects original, duplicate, and non-duplicate states.
- StatusIcon and StatusColor reflect the Step 1 candidate duplicate state.

### Integration/UI Tests
- DataGrid displays correct icons for cloud/local and original/duplicate.
- Row background color matches file status.
- Duplicate detection updates file row state in the view model for original and duplicate files.
- Duplicate group containers visually distinguish Step 1 candidates from Step 2 confirmed groups.
- The visible file count updates in batches during scanning to reduce UI churn while still reaching the final exact total.
- The scan results table updates in batches of 100 files during scanning, with any remainder flushed at completion.

# DuplicateGroupContainer UserControl

## Features
- Each duplicate group is displayed in a bolded, bordered container.
- The container is a reusable UserControl (DuplicateGroupContainer).
- Duplicate files within a group are shown in a collapsible section inside the container.
- The container and collapsible group are implemented as separate, reusable components.

## Test Cases

### Unit Tests
- DuplicateGroupContainer renders group info and files.
- Collapsible section toggles visibility of duplicate files.

### Integration/UI Tests
- Each duplicate group is displayed with a border and bold header.
- Collapsible group expands/collapses duplicate files.
- FileEntryViewModel icons and row coloring are preserved inside the group.
