# Bug Fixes - Folder Picker & Double Launch

## Bug 1: Folder Picker Opening Wrong Dialog

**Status:** ✅ FIXED

**Problem:** When clicking "Browse Folder", it shows BOTH:
1. Native Windows folder explorer (CORRECT - KEEP THIS)
2. Old-style InputBox dialog (WRONG - REMOVE THIS)

**Root Cause:** Code falls back to InputBox when FolderBrowserDialog isn't directly available

**Fix:** Use ONLY the Windows Forms FolderBrowserDialog via reflection - no InputBox fallback

**Updated Code:**
```csharp
private string? BrowseForFolder()
{
    try
    {
        // Use Windows Forms FolderBrowserDialog
        var folderBrowserDialog = new System.Windows.Forms.FolderBrowserDialog();
        folderBrowserDialog.Description = "Select a folder to scan for files";
        folderBrowserDialog.ShowNewFolderButton = false;

        if (folderBrowserDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
        {
            return folderBrowserDialog.SelectedPath;
        }
    }
    catch (Exception ex)
    {
        System.Diagnostics.Debug.WriteLine($"FolderBrowserDialog error: {ex.Message}");
        StatusMessage = $"Error opening folder browser: {ex.Message}";
    }

    return null;
}
```

**What Changed:**
- Direct instantiation of System.Windows.Forms.FolderBrowserDialog (not reflection)
- REMOVED InputBox fallback completely
- Only one dialog will appear - the native Windows folder picker
- If dialog fails, user gets status message in UI (no popup)

## Bug 2: Double App Launch When Clicking Green Play Button

**Status:** ⚠️ VISUAL STUDIO CONFIGURATION ISSUE (Not a code bug)

**Root Cause:** Visual Studio is configured to run multiple startup projects

**Fix Instructions:**

1. **In Visual Studio:**
   - Right-click on the **Solution** (FileVault.slnx) in Solution Explorer
   - Select **"Set Startup Projects..."**
   - Choose **"Single startup project"**
   - Set it to **"FileVault.Desktop"**
   - Click **OK**

2. **Verify:** Only FileVault.Desktop should be set as startup project

## Files Changed

- `FileVault.Desktop/ViewModels/MainWindowViewModel.cs` - Updated BrowseForFolder() method

## Build Status

✅ Builds successfully with 0 errors

---

## Commit Messages to Use:

**Message 1 (Code Fix):**
```
fix(UI): Use native Windows folder picker dialog only - remove InputBox fallback

- Replace reflection-based FolderBrowserDialog with direct instantiation
- Remove InputBox fallback that was showing old-style dialog
- Now only native Windows folder explorer appears on browse click
- Clean error handling with status message feedback
- Fixes: Only one dialog now appears (the correct native Windows one)
```

**Message 2 (VS Configuration - after you set startup project):**
```
chore(solution): Configure single startup project (FileVault.Desktop only)

- Set FileVault.Desktop as exclusive startup project
- Prevents double app launch from green play button
- Only one app instance will launch when clicking run
```

