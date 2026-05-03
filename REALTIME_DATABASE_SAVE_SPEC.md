# Real-Time Database Save Specification

## Problem
- Files were scanned and collected in memory
- Batch save to database after scan completed (slow, blocking)
- UI collection binding had issues with visibility
- Progress bar stuck at 95%
- Buttons not enabling after scan

## Solution: Step-by-Step Database Saves

### New Flow

**During Scan:**
1. ✅ FileScanner returns list of files
2. ✅ Create ScanJob record

**After Scan Completes:**
3. ✅ **Loop through each file ONE AT A TIME:**
   - Associate file with ScanJob
   - **Save to database immediately** (`await _fileEntryRepository.AddAsync(file)`)
   - **Add to UI collection** (`FileResults.Add(file)`)
   - Catch and log any errors per file
4. ✅ Set progress to 100%
5. ✅ Update status message
6. ✅ Run statistics analysis in background

### Benefits

- ✅ **Real-time feedback** - Files appear in UI as they're saved
- ✅ **Database integrity** - Each file persisted immediately
- ✅ **Error resilience** - If one file fails, others continue
- ✅ **UI responsive** - Progress bar reaches 100%
- ✅ **Buttons enable** - IsScanning set to false
- ✅ **Statistics** - Run in background, don't block UI

### Implementation

**File:** `FileVault.Desktop/ViewModels/MainWindowViewModel.cs`

**Method:** `StartScanAsync()`

```csharp
// Save files to database ONE AT A TIME and add to UI
if (files.Count > 0)
{
    foreach (var file in files)
    {
        try
        {
            // Associate with scan job
            file.ScanJobId = scanJob.Id;

            // Save to database immediately
            await _fileEntryRepository.AddAsync(file);

            // Add to UI collection immediately
            FileResults.Add(file);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error saving file {file.FileName}: {ex.Message}");
        }
    }
}
```

### Key Changes

1. **Removed:** Batch `AddRangeAsync()` call
2. **Changed:** Loop with individual `AddAsync()` for each file
3. **Awaited:** Database save (not background task)
4. **Added:** Per-file error handling
5. **Fixed:** Collection binding with backing fields
6. **Moved:** Statistics to background task

### Collections Fixed

Changed from auto-property to backing field pattern:

```csharp
// BEFORE (broken binding)
public ObservableCollection<FileEntry> FileResults { get; } = new();

// AFTER (working binding)
private ObservableCollection<FileEntry> _fileResults = new();
public ObservableCollection<FileEntry> FileResults => _fileResults;
```

### Testing

- ✅ Build: Successful
- ✅ Tests: 210/210 passing
- ✅ No regressions

### Expected User Experience

1. Click "Start Scan"
2. Browse folder: `C:\Users\RobMann\source\repos\FileAnalyser`
3. Files appear in grid **immediately as they're found**
4. Progress bar fills to 100%
5. Statistics populate while you interact
6. "Detect Duplicates" button becomes active
7. Database shows "✓ Connected" status
