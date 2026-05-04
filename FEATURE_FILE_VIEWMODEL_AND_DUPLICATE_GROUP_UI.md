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
  - Red row for duplicate files.
  - Dark blue row for identified original files within duplicate groups.
  - Light blue row for files marked as actual duplicates.

## Test Cases

### Unit Tests
- FileEntryViewModel correctly reflects IsCloudFile, IsOriginal, IsDuplicate, HasDuplicates, etc.
- StatusColor returns the correct color for each file state.
- LocationIcon and LocationToolTip reflect cloud vs local files.
- StatusIcon reflects original, duplicate, and non-duplicate states.

### Integration/UI Tests
- DataGrid displays correct icons for cloud/local and original/duplicate.
- Row background color matches file status.
- Duplicate detection updates file row state in the view model for original and duplicate files.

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
