# FileVault Quick Test Script

This script creates a test folder and guides you to test FileVault

## Step 1: Create Test Folder with Files

Run this PowerShell command:

```powershell
# Create test folder
$testFolder = "C:\Users\$env:USERNAME\Desktop\FileVault_QuickTest"
if (Test-Path $testFolder) { Remove-Item $testFolder -Recurse -Force }
New-Item -Path $testFolder -ItemType Directory -Force | Out-Null

# Create 25 test files
1..25 | ForEach-Object {
    $content = "This is test file number $_`nCreated at $(Get-Date)"
    "$content" | Out-File "$testFolder\TestFile_$_.txt" -Encoding UTF8
}

# Create subdirectory with 15 files
New-Item -Path "$testFolder\SubFolder" -ItemType Directory -Force | Out-Null
1..15 | ForEach-Object {
    $content = "Subfolder file number $_"
    "$content" | Out-File "$testFolder\SubFolder\Document_$_.txt" -Encoding UTF8
}

Write-Host "✓ Created test folder: $testFolder"
Write-Host "✓ Total files: 40 (25 in root + 15 in subfolder)"
```

## Step 2: Run FileVault

1. Open FileVault.Desktop solution in Visual Studio
2. Press **F5** to run
3. Click **"Select Folder"** button
4. Navigate to: `C:\Users\[YourUsername]\Desktop\FileVault_QuickTest`
5. Click **"Start Scan"** button

## Step 3: Observe

Watch the application and note:

### Progress Bar
- [ ] Progress bar appears and moves
- [ ] Progress bar reaches 100%
- [ ] Status message updates

### File Grid
- [ ] Files appear in the grid
- [ ] Count increments as files are added
- [ ] All 40 files eventually appear

### Status Messages
- [ ] "Scanning..." message appears
- [ ] "Scan complete..." message appears with file count
- [ ] Database info updates

### Debug Output (View → Output → Debug)
- [ ] Look for `[SCAN]` messages
- [ ] Should see: "Scanner returned X files"
- [ ] Should see: "Starting background file save loop"
- [ ] Should see: "Background save complete"

## Step 4: Report Results

### If Files Display ✅
- Everything is working!
- You can now use the app with real folders

### If Files DON'T Display ❌
- Check Debug Output for errors
- Report the error messages
- Include the status message shown in the app

## Quick Debug Checklist

If files don't appear:

1. **Check Debug Output (View → Output → Debug)**
   - Are `[SCAN]` messages appearing?
   - Are there any error messages?

2. **Check Status Message in App**
   - What does it say?
   - Is it an error message?

3. **Check Database File**
   - Look for: `C:\Users\[YourUsername]\AppData\Local\FileVault.db`
   - Does it exist?
   - Is it larger than 1 KB?

4. **Check File Count**
   - Does "Total Files Found" show a number?
   - If it's 0, the scanner didn't find files

5. **Check Progress Bar**
   - Does it reach 100%?
   - If it stays at 95%, the scan isn't completing

## If You Need Help

Share:
1. The Debug Output (all [SCAN] messages)
2. The Status Message shown in the app
3. The total files found count
4. Whether the progress bar reaches 100%
