# Duplicate Detection UI Enhancement - Design Document

## Problem Statement

When duplicates are detected, users need to clearly identify:
1. **Which file is the original** (to keep/protect)
2. **Which files are duplicates** (to potentially delete)
3. **Which duplicate is the primary one** in each group

Currently, the `DuplicateGroup` class shows all files as equals, without indicating the original file.

## Solution Design

### 1. Enhanced DuplicateGroup Model

Modify `IDuplicateDetectionService.cs` to add original file identification:

```csharp
public class DuplicateGroup
{
    // Existing properties
    public string FileHash { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public List<FileEntry> Files { get; set; } = new();

    // NEW: Identify the original file
    public FileEntry? OriginalFile { get; set; }

    // NEW: Indicates if original detection was successful
    public bool HasIdentifiedOriginal => OriginalFile != null;

    // Existing computed properties
    public long WastedSpaceBytes => FileSizeBytes * (Files.Count - 1);
    public int DuplicateCount => Files.Count - 1;

    // NEW: Get only the duplicate files (excluding original)
    public List<FileEntry> DuplicateFiles
    {
        get
        {
            if (OriginalFile == null)
                return Files;

            return Files.Where(f => f.Id != OriginalFile.Id).ToList();
        }
    }
}
```

### 2. Original File Detection Strategy

The original file is determined by these rules (in priority order):

1. **Earliest Created**: File with the oldest `LastModified` date
   - Rationale: First copy typically predates others
   - Reliability: High

2. **First Location**: File that appears first alphabetically
   - Rationale: Initial location often chosen deliberately
   - Reliability: Medium (used as tiebreaker)

3. **Largest**: File with most complete metadata
   - Rationale: Better chance of being complete/original
   - Reliability: Low (last resort)

### 3. DuplicateDetectionService Enhancement

Update `DuplicateDetectionService.cs` to identify originals:

```csharp
private FileEntry DetermineOriginalFile(List<FileEntry> duplicateGroup)
{
    // 1. Sort by creation date (earliest first)
    var byDate = duplicateGroup
        .OrderBy(f => f.LastModified)
        .FirstOrDefault();

    if (byDate != null)
        return byDate;

    // 2. Fallback: Sort by path alphabetically
    var byPath = duplicateGroup
        .OrderBy(f => f.FullPath)
        .FirstOrDefault();

    if (byPath != null)
        return byPath;

    // 3. Fallback: Return first in list
    return duplicateGroup.First();
}
```

### 4. ViewModel Enhancement

Update `MainWindowViewModel.cs` to expose original files:

```csharp
// Add new property to expose original files
private ObservableCollection<FileEntry> _originalFiles = new();

public ObservableCollection<FileEntry> OriginalFiles
{
    get => _originalFiles;
    private set
    {
        if (_originalFiles != value)
        {
            _originalFiles = value;
            OnPropertyChanged(nameof(OriginalFiles));
        }
    }
}

// Update DetectDuplicatesAsync to populate original files list
foreach (var group in duplicates)
{
    DuplicateGroups.Add(group);

    // Track the original file separately
    if (group.HasIdentifiedOriginal && group.OriginalFile != null)
    {
        if (!OriginalFiles.Any(f => f.Id == group.OriginalFile.Id))
        {
            OriginalFiles.Add(group.OriginalFile);
        }
    }
}
```

### 5. UI Component: DuplicateGroupDetailControl

New WPF user control to display duplicate groups with clear original identification:

```xml
<UserControl x:Class="FileVault.Desktop.Views.DuplicateGroupDetailControl"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">

    <Grid>
        <!-- Original File Section -->
        <StackPanel Margin="0,0,0,10">
            <TextBlock FontWeight="Bold" Foreground="Green" Text="Original File"/>
            <Border BorderBrush="Green" BorderThickness="1" Padding="5">
                <TextBlock x:Name="OriginalFileBlock" />
            </Border>
        </StackPanel>

        <!-- Duplicate Files Section -->
        <StackPanel Margin="0,10,0,0">
            <TextBlock FontWeight="Bold" Foreground="Red" Text="Duplicate Copies"/>
            <ItemsControl ItemsSource="{Binding DuplicateFiles}">
                <ItemsControl.ItemTemplate>
                    <DataTemplate>
                        <Border BorderBrush="Red" BorderThickness="1" Padding="5" Margin="0,2">
                            <TextBlock Text="{Binding FullPath}" />
                        </Border>
                    </DataTemplate>
                </ItemsControl.ItemTemplate>
            </ItemsControl>
        </StackPanel>
    </Grid>
</UserControl>
```

### 6. Reuse Existing Components

**Leverage existing FileEntry display logic:**
- Use existing `FileEntryControl` or list item template
- Add visual indicators (color coding, borders, labels)
- Reuse `FormatFileSize()` and other utility methods

**Reuse existing filtering:**
- Apply existing filter logic to original files list
- Show/hide original files based on search filters

**Reuse existing command structure:**
- Delete duplicate files (keep original)
- Move duplicates to Recycle Bin
- Generate duplicate report (with original file marked)

### 7. PowerShell Escaping Rule

**CRITICAL: Add to copilot-instructions.md**

When running `git commit` commands with multi-line messages in PowerShell:

```markdown
## Git Commit with Multi-Line Messages in PowerShell

**Problem:** PowerShell interprets dashes (-) as operators, causing parse errors.

**Solution:** Use the `-m` flag multiple times for separate paragraphs:

✅ **CORRECT:**
git commit -m "Subject line" -m "First paragraph" -m "Second paragraph"

❌ **WRONG:**
git commit -m "Subject line
- First point
- Second point"

**When dashes are unavoidable:**
- Escape as: `[char]45` (ASCII code for dash)
- Or use: Use multiple `-m` flags to separate content
- Or use: `@"..."@` for here-strings (cannot span terminal parameter)

**Best Practice:**
1. Use first `-m` for title (no special chars)
2. Use second `-m` for body (use text, numbers, no leading dashes)
3. Replace bullet points: "1. Point one" instead of "- Point one"
4. Replace dashes: "Results" instead of "- Results:"
```

## Implementation Priority

### Phase 1 (Immediate - Week 2)
- [ ] Add `OriginalFile` property to `DuplicateGroup`
- [ ] Implement `DetermineOriginalFile()` in service
- [ ] Add `DuplicateFiles` computed property
- [ ] Update duplicate detection to populate original
- [ ] Add copilot-instructions rule for PowerShell commits

### Phase 2 (Week 3)
- [ ] Create DuplicateGroupDetailControl UI component
- [ ] Add OriginalFiles collection to ViewModel
- [ ] Update duplicate detection view to show original
- [ ] Add color coding and visual indicators

### Phase 3 (Week 4)
- [ ] Create delete command for duplicate files only
- [ ] Add generate report with original files highlighted
- [ ] Add protection/lock feature for original files
- [ ] Performance optimization for large duplicate groups

## Testing Requirements

- [ ] Unit test: Earliest created date is selected as original
- [ ] Unit test: Alphabetical order used as tiebreaker
- [ ] Integration test: OriginalFiles list populated correctly
- [ ] Integration test: DuplicateFiles list excludes original
- [ ] UI test: Original file highlighted in green
- [ ] UI test: Duplicate files highlighted in red

## User Interface Mockup

```
╔════════════════════════════════════════════════════════════════╗
║  DUPLICATE GROUP #1: 50 MB (2 copies)                          ║
├────────────────────────────────────────────────────────────────┤
║  ✓ ORIGINAL FILE (Keep This):                                  ║
║  ┌────────────────────────────────────────────────────────────┐║
║  │ C:\Users\John\Documents\Project\report.pdf                 ││
║  │ Created: 2024-01-15  |  Size: 50 MB                        ││
║  │ [Keep]  [Protect]                                          ││
║  └────────────────────────────────────────────────────────────┘║
║                                                                  ║
║  ✗ DUPLICATE COPIES (Can Delete):                              ║
║  ┌────────────────────────────────────────────────────────────┐║
║  │ C:\Users\John\Downloads\report.pdf                         ││
║  │ Created: 2024-03-22  |  Size: 50 MB                        ││
║  │ [✓] Delete  [Restore if deleted]                          ││
║  └────────────────────────────────────────────────────────────┘║
║  ┌────────────────────────────────────────────────────────────┐║
║  │ D:\Backups\report.pdf                                      ││
║  │ Created: 2024-04-10  |  Size: 50 MB                        ││
║  │ [✓] Delete  [Restore if deleted]                          ││
║  └────────────────────────────────────────────────────────────┘║
╚════════════════════════════════════════════════════════════════╝
```

## Summary

This enhancement provides:
- **Clear identification** of original vs duplicate files
- **Intelligent selection** based on creation date and path
- **Reuse of existing** components and styling
- **Better user confidence** in duplicate deletion
- **Foundation** for future protection features

The implementation is non-breaking and enhances existing functionality without modifying the core scanning or detection logic.
