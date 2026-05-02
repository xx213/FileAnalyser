# FileAnalyser - Implementation Roadmap

**Quick Reference for Development Tasks**

---

## 🎯 Sprints & Milestones

### Sprint 1: Data Foundation (Week 1-2)
**Goal:** Establish robust data layer

- [ ] Create `FileVaultContext.cs` in FileVault.Data
- [ ] Add `ScanJob.cs` model to Models folder
- [ ] Add `FileAnalysis.cs` model to Models folder
- [ ] Create `Repositories/IFileEntryRepository.cs` interface
- [ ] Create `Repositories/FileEntryRepository.cs` implementation
- [ ] Create `Repositories/IScanJobRepository.cs` interface
- [ ] Create `Repositories/ScanJobRepository.cs` implementation
- [ ] Configure EF Core entity relationships (Fluent API)
- [ ] Generate initial migration: `Add-Migration Initial`
- [ ] Create `DataSeeder.cs` for test data
- [ ] Write unit tests for repositories

**Deliverable:** Fully functional data layer with working database

---

### Sprint 2: Core Business Logic (Week 3-4)
**Goal:** Implement file scanning & analysis engine

- [ ] Create `FileVault.Core/Scanning/IFileScanner.cs` interface
- [ ] Create `FileVault.Core/Scanning/FileScanner.cs` with:
  - Recursive directory traversal
  - File filtering options
  - Metadata extraction (size, dates, etc.)
- [ ] Create `FileVault.Core/Scanning/FileScannerOptions.cs` config class
- [ ] Implement `IFileScanner.Scan()` method
- [ ] Add progress reporting: `IProgress<ScanProgress>`
- [ ] Create `FileVault.Core/Services/IFileAnalysisService.cs`
- [ ] Create `FileVault.Core/Services/FileAnalysisService.cs` with:
  - Duplicate detection algorithm
  - File categorization by type
  - Statistical analysis
- [ ] Add cloud file detection logic
- [ ] Create comprehensive unit tests

**Deliverable:** Working file scanner that detects and logs files to database

---

### Sprint 3: UI Foundation (Week 5-6)
**Goal:** Build modern WPF interface

- [ ] Update `MainWindow.xaml`:
  - Add folder selection button
  - Add scan button (initially disabled)
  - Add results DataGrid with columns: FileName, Path, Size, Modified, Type
  - Add progress bar and status text
  - Add analysis tabs (Duplicates, Stats, etc.)
- [ ] Create `ViewModels/MainWindowViewModel.cs`:
  - Properties for folder path, selected items, results collection
  - Command: `SelectFolderCommand`
  - Command: `StartScanCommand`
  - Observable collection for file results
- [ ] Add WPF converters:
  - `BytesToSizeConverter.cs` - Format bytes to KB/MB/GB
  - `DateTimeConverter.cs` - Format dates
  - `BoolToVisibilityConverter.cs` - Convert bool to visibility
- [ ] Create `Resources/Styles.xaml` for modern styling
- [ ] Create `Resources/Colors.xaml` for color scheme
- [ ] Implement data grid population

**Deliverable:** Functional UI that displays results (connected to mock data initially)

---

### Sprint 4: Integration (Week 7-8)
**Goal:** Connect all layers and enable core functionality

- [ ] Wire up `MainWindowViewModel` to `FileScanner`
- [ ] Implement async scanning: `StartScanCommand` triggers `FileScanner.Scan()`
- [ ] Add real-time UI updates as files are discovered
- [ ] Implement progress bar binding
- [ ] Add scan cancellation support
- [ ] Implement error handling & user notifications
- [ ] Add status/logging display in UI
- [ ] Create integration tests across layers

**Deliverable:** Complete working application - select folder, scan, see results

---

### Sprint 5: Advanced Features (Week 9-10)
**Goal:** Add analysis and UX enhancements

- [ ] Implement duplicate detection tab
- [ ] Add file statistics view
- [ ] Add search/filter functionality
- [ ] Implement file categorization display
- [ ] Add sort/reorder columns in grid
- [ ] Implement save/load scan sessions
- [ ] Add context menu (Open, Properties, Delete)
- [ ] Performance optimization

**Deliverable:** Feature-rich application with analysis capabilities

---

### Sprint 6: Polish & Deployment (Week 11-12)
**Goal:** Final refinements and release readiness

- [ ] Code review & cleanup
- [ ] Add comprehensive logging
- [ ] Dark theme support
- [ ] Installer creation
- [ ] Documentation & help
- [ ] Performance benchmarking
- [ ] Final testing & bug fixes

**Deliverable:** Production-ready release

---

## 📋 Specific Code Tasks

### Data Layer Tasks
```csharp
// FileVaultContext.cs - Minimal Example
public class FileVaultContext : DbContext
{
    public DbSet<FileEntry> FileEntries { get; set; }
    public DbSet<ScanJob> ScanJobs { get; set; }
    public DbSet<FileAnalysis> FileAnalyses { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        options.UseSqlite("Data Source=FileVault.db");
    }
}
```

### Core Layer Tasks
```csharp
// FileScanner.cs - Key Methods Needed
public class FileScanner : IFileScanner
{
    public async Task<List<FileEntry>> ScanAsync(
        string rootPath, 
        FileScannerOptions options,
        IProgress<ScanProgress> progress)
    {
        // Recursive scan implementation
    }
}
```

### Desktop Layer Tasks
```xaml
<!-- MainWindow.xaml - Basic Structure -->
<Window>
    <Grid>
        <StackPanel>
            <TextBox x:Name="FolderPathText" />
            <Button Command="{Binding SelectFolderCommand}" Content="Browse" />
            <Button Command="{Binding StartScanCommand}" Content="Scan" />
            <ProgressBar Value="{Binding ScanProgress}" />
        </StackPanel>
        <DataGrid ItemsSource="{Binding FileResults}" />
    </Grid>
</Window>
```

---

## ⚠️ Common Pitfalls to Avoid

1. **UI Freezing**: Always use async/await for long operations
2. **Memory Leaks**: Dispose of database connections properly
3. **Path Issues**: Use `Path.Combine()` instead of string concatenation
4. **Database Locks**: Handle concurrent access appropriately
5. **Performance**: Don't load all files into memory at once
6. **Threading**: Use Dispatcher for UI updates from background threads

---

## 🧪 Testing Strategy

### Unit Tests to Write
- FileScanner filtering logic
- Size calculation
- Path normalization
- Cloud file detection
- Analysis algorithms

### Integration Tests to Write
- End-to-end scan from UI to database
- Repository CRUD operations
- Database transaction rollback

### Manual Testing Checklist
- [ ] Scan empty folder
- [ ] Scan large folder (1000+ files)
- [ ] Scan with special characters in names
- [ ] Scan cloud storage folders
- [ ] Cancel mid-scan
- [ ] Error handling (permission denied, etc.)

---

## 📚 Reference Files to Check

- `FileVault.Data/Models/FileEntry.cs` - Review existing model
- `.csproj` files - Confirm all dependencies
- `MainWindow.xaml` - Review existing UI

---

## 🔗 Related Documents

- `PROJECT_FRAMEWORK_PLAN.md` - Detailed architecture
- `(To be created)` - Database migration guide
- `(To be created)` - API documentation
- `(To be created)` - UI/UX guidelines

---

**Status:** Ready for Sprint 1 kickoff  
**Priority:** Start with Data Layer  
**Effort Estimate:** 12 weeks at full-time effort
