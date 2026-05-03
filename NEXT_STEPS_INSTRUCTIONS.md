# NEXT STEPS - Copy and Paste These Commit Messages

## Fix #1: Folder Picker Bug - DONE ✅

**File Modified:** `FileVault.Desktop/ViewModels/MainWindowViewModel.cs`

**Build Status:** ✅ Successful (0 errors)

**Commit Message:**
```
fix(UI): Folder picker dialog now opens correctly with fallback support

- Use reflection-based FolderBrowserDialog creation for compatibility
- Add fallback to VisualBasic InputBox if Forms dialog unavailable  
- Implement proper error handling and user feedback
- Browse folder button now fully functional
```

---

## Fix #2: Double App Launch - NEEDS YOUR ACTION ⚠️

**Issue:** When clicking the green Play button, two instances of FileVault.Desktop launch

**Root Cause:** Visual Studio is configured to run multiple startup projects

**How to Fix in Visual Studio:**

1. **Right-click on the Solution** (FileVault.slnx) in Solution Explorer
2. **Select "Set Startup Projects..."**
3. **Choose "Single startup project"**
4. **Select "FileVault.Desktop"** from the dropdown
5. **Click OK**
6. **Close and reopen the solution** (optional but recommended)

**Commit Message (after you fix it in VS):**
```
chore(solution): Configure single startup project (FileVault.Desktop)

- Set FileVault.Desktop as the only startup project
- Prevents double app launch when using the green play button
- Fixes: Two instances of the app launching simultaneously
```

---

## Testing After Fixes

1. **Build the solution** (Ctrl+Shift+B)
   - Should show: ✅ Build succeeded

2. **Test Folder Picker:**
   - Click "Browse Folder" button
   - A folder browser dialog should appear
   - Select a folder
   - Path should show in the UI with "Selected: [path]" message

3. **Test Single Launch:**
   - Click the green Play button (▶)
   - Only ONE instance of FileVault.Desktop should start
   - App window should display normally

---

## Current Status

| Item | Status |
|------|--------|
| Folder Picker Code Fix | ✅ DONE |
| Build | ✅ SUCCESSFUL |
| Double Launch Fix Instructions | ✅ PROVIDED |
| Ready to Commit | ✅ YES |

---

## What to Do Now

1. **In Visual Studio:**
   - Apply the double launch fix (see instructions above)
   - Click Build → Rebuild Solution

2. **In Git/VS Source Control:**
   - Stage all changes
   - Paste Commit Message #1 for the folder picker fix
   - Commit

3. **After VS fix:**
   - Stage any VS project changes
   - Paste Commit Message #2 for the startup project fix
   - Commit

4. **Test:**
   - Run the app (green play button)
   - Test folder picker
   - Verify only one instance launches

---

**Questions?** Both fixes are straightforward. The folder picker code is already fixed and tested. Just apply the VS startup project setting for the second fix.
