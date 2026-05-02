# FileAnalyser - Quick Reference Guide

**For quick lookup during development**

---

## 📚 Document Map

| Document | Purpose | When to Read |
|----------|---------|--------------|
| **PROJECT_FRAMEWORK_PLAN.md** | Complete architecture overview | Start here first |
| **IMPLEMENTATION_ROADMAP.md** | Sprint planning & task breakdown | Planning sprints |
| **TECHNICAL_ARCHITECTURE.md** | Design patterns & detailed decisions | During implementation |
| **QUICK_REFERENCE.md** | This file - quick lookups | During coding |

---

## 🚀 Getting Started (30-Minute Checklist)

### Read These First
- [ ] PROJECT_FRAMEWORK_PLAN.md (sections: Overview, Architecture, Components)
- [ ] IMPLEMENTATION_ROADMAP.md (section: Sprints & Milestones)

### Understand the Stack
- [ ] .NET 8, WPF, Entity Framework Core 8.0, SQLite
- [ ] MVVM pattern for UI
- [ ] Repository pattern for data access
- [ ] 4-layer architecture

### Check Current State
- [ ] FileEntry.cs model exists ✓
- [ ] Dependencies in csproj ✓
- [ ] Project structure ready ✓

### Next Steps
1. Start Sprint 1: Data Layer Foundation
2. Create FileVaultContext
3. Create models (ScanJob, FileAnalysis)
4. Implement repositories

---

## 🏗️ Project Structure Quick Reference

```
FileAnalyser/
│
├─ docs/
│  ├─ PROJECT_FRAMEWORK_PLAN.md          (← you are here now)
│  ├─ IMPLEMENTATION_ROADMAP.md
│  ├─ TECHNICAL_ARCHITECTURE.md
│  └─ QUICK_REFERENCE.md
│
├─ FileVault.Data/
│  ├─ Context/
│  │  └─ FileVaultContext.cs             (To create)
│  ├─ Models/
│  │  ├─ FileEntry.cs                    (✓ Exists)
│  │  ├─ ScanJob.cs                      (To create)
│  │  └─ FileAnalysis.cs                 (To create)
│  ├─ Repositories/
│  │  ├─ IFileEntryRepository.cs          (To create)
│  │  ├─ FileEntryRepository.cs           (To create)
│  │  ├─ IScanJobRepository.cs            (To create)
│  │  └─ ScanJobRepository.cs             (To create)
│  └─ Configuration/
│     └─ EntityConfiguration.cs           (To create)
│
├─ FileVault.Core/
│  ├─ Scanning/
│  │  ├─ IFileScanner.cs                  (To create)
│  │  ├─ FileScanner.cs                   (To create)
│  │  └─ FileScannerOptions.cs            (To create)
│  ├─ Services/
│  │  ├─ IFileAnalysisService.cs          (To create)
│  │  ├─ FileAnalysisService.cs           (To create)
│  │  ├─ ICloudFileDetector.cs            (To create)
│  │  └─ CloudFileDetector.cs             (To create)
│  ├─ Models/
│  │  └─ ScanProgress.cs                  (To create)
│  ├─ Events/
│  │  └─ FileScannedEventArgs.cs          (To create)
│  └─ Exceptions/
│     ├─ ScannerException.cs              (To create)
│     └─ AnalysisException.cs             (To create)
│
├─ FileVault.Desktop/
│  ├─ Views/
│  │  ├─ MainWindow.xaml                  (Modify)
│  │  ├─ MainWindow.xaml.cs               (Modify)
│  │  ├─ ScanWindow.xaml                  (To create)
│  │  ├─ ResultsWindow.xaml               (To create)
│  │  └─ AnalysisWindow.xaml              (To create)
│  ├─ ViewModels/
│  │  ├─ MainWindowViewModel.cs           (To create)
│  │  ├─ ScanWindowViewModel.cs           (To create)
│  │  ├─ ResultsViewModel.cs              (To create)
│  │  └─ FileGridViewModel.cs             (To create)
│  ├─ Converters/
│  │  ├─ BytesToSizeConverter.cs          (To create)
│  │  ├─ DateTimeConverter.cs             (To create)
│  │  └─ BoolToVisibilityConverter.cs     (To create)
│  ├─ Resources/
│  │  ├─ Styles.xaml                      (To create)
│  │  ├─ Colors.xaml                      (To create)
│  │  └─ Icons/                           (To create)
│  ├─ Services/
│  │  ├─ INavigationService.cs            (To create)
│  │  └─ DialogService.cs                 (To create)
│  ├─ App.xaml                            (Modify)
│  ├─ App.xaml.cs                         (Modify)
│  └─ AssemblyInfo.cs
│
└─ FileVault.Tests/
   ├─ Unit/
   │  ├─ FileScannerTests.cs              (To create)
   │  ├─ FileAnalysisServiceTests.cs      (To create)
   │  └─ CloudFileDetectorTests.cs        (To create)
   ├─ Integration/
   │  ├─ FileEntryRepositoryTests.cs      (To create)
   │  └─ ScanJobRepositoryTests.cs        (To create)
   └─ Mock/
      └─ MockFileSystem.cs                (To create)
```

---

## 💾 Database Schema Summary

### Three Main Tables

```sql
-- Track scan sessions
ScanJobs (Id, StartPath, StartedAt, CompletedAt, Status, TotalFilesFound)

-- Store discovered files
FileEntries (Id, ScanJobId, FullPath, FileName, DirectoryPath, FileType, 
             SizeBytes, LastModified, IsCloudFile, CloudProvider, IsOnDisk)

-- Store analysis results
FileAnalysis (Id, FileEntryId, AnalysisType, Result, AnalyzedAt)
```

**Relationships:**
- 1 ScanJob → Many FileEntries
- 1 FileEntry → Many FileAnalyses

---

## 📊 Key Classes to Create (Sprint 1)

### 1. FileVaultContext.cs
```csharp
public class FileVaultContext : DbContext
{
    public DbSet<FileEntry> FileEntries { get; set; }
    public DbSet<ScanJob> ScanJobs { get; set; }
    public DbSet<FileAnalysis> FileAnalyses { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        options.UseSqlite("Data Source=FileVault.db");
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Configure relationships, constraints, etc.
    }
}
```

### 2. ScanJob.cs Model
```csharp
public class ScanJob
{
    public int Id { get; set; }
    public string StartPath { get; set; } = string.Empty;
    public DateTime StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string Status { get; set; } = "Running";
    public int TotalFilesFound { get; set; }
    public bool IsRecursive { get; set; } = true;

    // Navigation
    public ICollection<FileEntry> FileEntries { get; set; } = new List<FileEntry>();
}
```

### 3. FileAnalysis.cs Model
```csharp
public class FileAnalysis
{
    public int Id { get; set; }
    public int FileEntryId { get; set; }
    public string AnalysisType { get; set; } = string.Empty;
    public string Result { get; set; } = string.Empty;
    public DateTime AnalyzedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public FileEntry FileEntry { get; set; } = null!;
}
```

### 4. IFileEntryRepository.cs Interface
```csharp
public interface IFileEntryRepository
{
    Task<FileEntry?> GetByIdAsync(int id);
    Task<List<FileEntry>> GetAllAsync();
    Task<List<FileEntry>> GetByScanJobAsync(int scanJobId);
    Task AddAsync(FileEntry entry);
    Task AddRangeAsync(IEnumerable<FileEntry> entries);
    Task UpdateAsync(FileEntry entry);
    Task DeleteAsync(int id);
    Task<bool> ExistsAsync(string fullPath);
}
```

---

## 🎯 Sprint 1 Checklist (Data Layer)

### Phase 1: Models
- [ ] Add `ScanJob.cs` to Models folder
- [ ] Add `FileAnalysis.cs` to Models folder
- [ ] Update `FileEntry.cs` to add navigation property: `public ScanJob ScanJob { get; set; }`

### Phase 2: Context & Configuration
- [ ] Create `Context/FileVaultContext.cs`
- [ ] Configure DbSet for all three entities
- [ ] Configure relationships (ScanJob → FileEntries, FileEntry → FileAnalyses)
- [ ] Add OnConfiguring for SQLite connection

### Phase 3: Repositories
- [ ] Create `Repositories/IFileEntryRepository.cs` interface
- [ ] Create `Repositories/FileEntryRepository.cs` implementation
- [ ] Create `Repositories/IScanJobRepository.cs` interface
- [ ] Create `Repositories/ScanJobRepository.cs` implementation

### Phase 4: Migration & Testing
- [ ] Run EF Core migration: `Add-Migration Initial`
- [ ] Run `Update-Database` to create database
- [ ] Create basic unit tests for repository methods
- [ ] Verify database file created: `FileVault.db`

---

## 🔧 Common Commands

### Entity Framework Core
```powershell
# Create a migration
Add-Migration MigrationName

# Apply migrations
Update-Database

# List migrations
Get-Migration

# Revert last migration
Update-Database -Migration PreviousMigration

# Generate migration from model
Script-Migration
```

### Git (If needed)
```bash
# Check status
git status

# Add changes
git add .

# Commit
git commit -m "Sprint 1: Data layer foundation"

# Push
git push origin develop
```

---

## 📖 Key Interface Signatures

### IFileScanner
```csharp
public interface IFileScanner
{
    Task<List<FileEntry>> ScanAsync(
        string rootPath, 
        FileScannerOptions options,
        IProgress<ScanProgress> progress,
        CancellationToken cancellationToken = default);
}
```

### IFileAnalysisService
```csharp
public interface IFileAnalysisService
{
    Task<List<FileEntry>> FindDuplicatesAsync(List<FileEntry> files);
    Task<Dictionary<string, int>> CategorizeFilesByTypeAsync(List<FileEntry> files);
    Task<FileStatistics> GenerateStatisticsAsync(List<FileEntry> files);
}
```

### MainWindowViewModel
```csharp
public class MainWindowViewModel : ObservableRecipient
{
    public ObservableCollection<FileEntry> FileResults { get; }
    public IAsyncRelayCommand SelectFolderCommand { get; }
    public IAsyncRelayCommand StartScanCommand { get; }
    public double ScanProgress { get; set; }
    public string StatusMessage { get; set; }
}
```

---

## ⚡ Performance Tips

| Task | Approach | Notes |
|------|----------|-------|
| Large file scans | Batch DB inserts | 500-1000 records per batch |
| Real-time UI updates | IProgress<T> | Report every 100 files |
| Memory usage | Streaming | Don't load all files at once |
| Database queries | Indexes | Add index on FullPath, ScanJobId |
| Long operations | Async/await | Never block UI thread |

---

## 🐛 Debugging Tips

### Enable EF Core Logging
```csharp
options.LogTo(Console.WriteLine);  // See SQL being generated
```

### Check Generated SQL
- Use SQL Profiler
- Enable DbContext logging
- Check EF Core migrations folder

### Common Issues
| Issue | Solution |
|-------|----------|
| Database locked | Close all connections, restart app |
| Migration failed | `Update-Database -Migration 0` then retry |
| UI freezing | Use async/await properly |
| Memory leak | Dispose DbContext in using statements |

---

## 📱 WPF Quick Reference

### Data Binding
```xaml
<TextBlock Text="{Binding PropertyName}" />
<Button Command="{Binding CommandName}" Content="Click me" />
<DataGrid ItemsSource="{Binding Items}" />
```

### Observable Collection
```csharp
public ObservableCollection<FileEntry> Files { get; } = new();
Files.Add(newItem);  // UI updates automatically
```

### Converters
```xaml
<TextBlock Text="{Binding SizeBytes, Converter={StaticResource BytesConverter}}" />
```

---

## 🔗 External Resources

- [Entity Framework Core Docs](https://docs.microsoft.com/ef/core/)
- [WPF MVVM Toolkit](https://github.com/Microsoft/MVVM-Toolkit)
- [SQLite Best Practices](https://www.sqlite.org/bestpractice.html)
- [.NET 8 Documentation](https://learn.microsoft.com/dotnet/)

---

## 📝 Useful Code Snippets

### Recursive Folder Scan
```csharp
public static IEnumerable<string> GetAllFiles(string path)
{
    foreach (var file in Directory.GetFiles(path))
        yield return file;

    foreach (var dir in Directory.GetDirectories(path))
        foreach (var file in GetAllFiles(dir))
            yield return file;
}
```

### Format Bytes to Human Readable
```csharp
public static string FormatBytes(long bytes)
{
    string[] sizes = { "B", "KB", "MB", "GB", "TB" };
    double len = bytes;
    int order = 0;
    while (len >= 1024 && order < sizes.Length - 1)
    {
        order++;
        len = len / 1024;
    }
    return $"{len:0.##} {sizes[order]}";
}
```

### Setup DI Container
```csharp
var services = new ServiceCollection();
services.AddScoped<IFileScanner, FileScanner>();
services.AddScoped<IFileEntryRepository, FileEntryRepository>();
services.AddDbContext<FileVaultContext>();
var provider = services.BuildServiceProvider();
```

---

## ✅ Before Each Commit

- [ ] Code builds without errors
- [ ] Unit tests pass
- [ ] No compiler warnings
- [ ] Code follows existing style
- [ ] Comments are clear and concise
- [ ] Database migration runs successfully
- [ ] Related document updated

---

## 📞 Questions Checklist

- **What layer does this code belong to?** (Data/Core/Desktop)
- **Is this async-safe?** (No blocking operations)
- **Are there any security implications?** (Path validation, SQL injection)
- **Is this testable?** (Can it be unit tested?)
- **Does it follow the existing patterns?** (MVVM, Repository, DI)
- **Could this cause memory leaks?** (Proper disposal)
- **Is performance acceptable?** (No N+1 queries)

---

**Last Updated:** 2024  
**Version:** 1.0  
**For:** FileAnalyser Development Team
