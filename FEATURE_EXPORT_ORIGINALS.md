# Feature: Export All Original Files to New Folder

## User Story
As a user, I want to select all the original files (as determined by the duplicate detection logic) and copy them, preserving their folder structure, to a new folder of my choice. This should be accessible via a button in the UI, and use the existing folder selection component.

## Functional Requirements
- Add a button labeled **"Export All Originals"** to the UI.
- When clicked, prompt the user to select a destination folder (reuse the current folder selection component).
- For each duplicate group, select the file identified as the original (using the shortest base name logic).
- Copy each original file to the selected destination, preserving the original folder structure relative to the root scan folder.
- Show progress and completion status to the user.
- Handle errors gracefully (e.g., file access denied, file not found).
- Do not overwrite files in the destination if they already exist; prompt the user or skip with a warning.
- Add a button labeled **"Keep All Suggested Originals"** in the duplicate groups area.
- When clicked, mark every currently suggested original file as a file to keep in a single action.
- Reuse the existing single-file keep workflow so bulk keep and per-file keep behave consistently.

## Feature: Export Deduplicated Library to New Folder

### User Story
As a user, after duplicate analysis has identified original files, I want to choose a new destination folder and export only the identified original files together with files already determined to be unique, while preserving the original folder structure from the scanned root.

### Functional Requirements
- Add a new button labeled **"Export Deduplicated Library"** to the UI.
- When clicked, prompt the user to select a destination folder.
- Export only:
  - files identified as originals from duplicate groups,
  - files already determined to be unique.
- Exclude non-original duplicate copies.
- Preserve the relative folder structure from the scanned root.
- Recreate empty folders from the scanned root in the destination.
- If a destination file already exists with the same name, rename the new copied file by appending a timestamp suffix in the format `yyyyMMdd-HHmmss` before the file extension.
- For cloud files, obtain the file content and copy a real file into the destination.
- Show progress and completion status to the user.
- Handle file access and copy errors gracefully.

## Feature: Export Unique Files to New Folder

### User Story
As a user, I want to copy all uniquely identified files to a new destination folder so that I can save only files that are not part of any duplicate group, while preserving the original folder structure.

### Functional Requirements
- Add a new button labeled **"Export Unique Files"** to the UI.
- When clicked, prompt the user to select a destination folder.
- Export only files that are not part of any duplicate group.
- Preserve the relative folder structure from the scanned root.
- Copy the files as real file copies into the destination folder.

## Non-Functional Requirements
- The operation should be performant and not block the UI (run as an async/background task).
- The UI should remain responsive and provide feedback (progress bar, status messages).
- Large file sets should be supported efficiently.

## Security Considerations
- Validate the destination path to prevent directory traversal or writing outside the selected folder.
- Ensure the application does not copy files to system or protected directories without explicit user consent.
- Handle file access permissions securely; do not expose sensitive file paths in error messages.
- Do not retain or log file contents.

## Technical Considerations
- Reuse the existing folder selection dialog/component.
- Use the duplicate detection service to get the list of original files.
- Use .NET’s file I/O APIs for copying, ensuring async operations.
- Maintain the folder structure by calculating the relative path from the scan root to each original file.
- Consider using a service class for the export logic to keep UI code clean.

## Test Cases

### Unit Tests
- Given a set of duplicate groups, the export service returns only the original files for copying.
- The export service correctly calculates the relative path for each file.
- The export service skips files that already exist in the destination and logs a warning.
- The MainWindowViewModel ExportOriginalsCommand is present, can execute, and calls the export service as expected.
- The MainWindowViewModel KeepAllOriginalsCommand is present and can execute when suggested originals exist.
- The bulk keep action updates the status message to reflect how many suggested originals were marked to keep.
- The deduplicated export service selects only unique files and identified originals.
- The deduplicated export service preserves relative folder paths.
- The deduplicated export service renames colliding destination files using the `yyyyMMdd-HHmmss` pattern.
- The deduplicated export service recreates empty folders in the destination.
- The deduplicated export service exports cloud files as real copied files.
- The MainWindowViewModel deduplicated export command is present, can execute, and starts the export workflow.
- The unique-files export service selects only files not present in any duplicate group.
- The MainWindowViewModel unique-files export command is present, can execute, and starts the export workflow.

### Integration/UI Tests
- Clicking "Export All Originals" opens the folder selection dialog.
- After selecting a folder, all original files are copied to the destination, preserving folder structure.
- Progress is displayed during the operation.
- Errors (e.g., file in use, access denied) are reported to the user without crashing the app.
- The operation can be cancelled by the user.
- Clicking "Export Deduplicated Library" opens the destination folder dialog.
- After selecting a folder, unique files and identified originals are copied to the destination.
- Empty folders from the scanned root are recreated in the destination.
- When a destination name collision occurs, the copied file is renamed with a timestamp suffix.
- Cloud files are materialized and copied into the destination.
- Clicking "Export Unique Files" opens the destination folder dialog.
- After selecting a folder, only uniquely identified files are copied to the destination with folder structure preserved.

### Security Tests
- Attempting to select a system directory as the destination is blocked or prompts a warning.
- Directory traversal attempts in file paths are detected and prevented.
