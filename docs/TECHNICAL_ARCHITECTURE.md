# FileAnalyser - Technical Architecture & Decisions

---

## 🏛️ Architectural Patterns

### 1. **Layered Architecture (N-Tier)**

```
┌────────────────────────────────────────────────────┐
│           PRESENTATION LAYER (WPF)                 │
│     Views, ViewModels, UI Logic, Converters        │
│        (FileVault.Desktop Project)                 │
└────────────────────┬─────────────────────────────┘
                     │
┌────────────────────┴─────────────────────────────┐
│        BUSINESS LOGIC LAYER (Services)            │
│  File Scanning, Analysis, Cloud Detection         │
│        (FileVault.Core Project)                   │
└────────────────────┬─────────────────────────────┘
                     │
┌────────────────────┴─────────────────────────────┐
│      DATA ACCESS LAYER (Repository Pattern)       │
│   DbContext, Repositories, Entity Models          │
│        (FileVault.Data Project)                   │
└────────────────────┬─────────────────────────────┘
                     │
┌────────────────────┴─────────────────────────────┐
│            DATABASE (SQLite)                      │
│              FileVault.db                         │
└─────────────────────────────────────────────────┘
```

**Benefits:**
- Clear separation of concerns
- Testability (each layer can be tested independently)
- Maintainability (changes in one layer don't affect others)
- Scalability (layers can be scaled independently)

---

### 2. **MVVM (Model-View-ViewModel)**

```
┌──────────────────────────────────────────────────┐
│                  VIEW (XAML)                      │
│           MainWindow, UI Controls                 │
└────────────────┬─────────────────────────────────┘
                 │ Data Binding
┌────────────────┴─────────────────────────────────┐
│              VIEW MODEL                           │
│   MainWindowViewModel, ScanWindowViewModel       │
│   - Properties for binding                        │
│   - Commands for user actions                     │
│   - Business logic orchestration                  │
└────────────────┬─────────────────────────────────┘
                 │ Uses
┌────────────────┴─────────────────────────────────┐
│                  MODEL                            │
│   FileEntry, ScanJob, Analysis Results           │
│   - Data structures                               │
│   - Business logic implementation                 │
└──────────────────────────────────────────────────┘
```

**Why MVVM?**
- Loose coupling between UI and logic
- Testable ViewModels
- Data binding simplifies UI updates
- Supports Dependency Injection

---

### 3. **Repository Pattern**

```
┌─────────────────────────────────────────────────┐
│            View Model / Service                   │
└────────────────┬────────────────────────────────┘
                 │ Depends on
┌────────────────┴────────────────────────────────┐
│         Repository Interface                      │
│  IFileEntryRepository                             │
│  - GetAsync(id)                                   │
│  - GetAllAsync()                                  │
│  - AddAsync(entity)                              │
│  - UpdateAsync(entity)                           │
│  - DeleteAsync(id)                               │
└────────────────┬────────────────────────────────┘
                 │ Implements
┌────────────────┴────────────────────────────────┐
│       Concrete Repository                         │
│  FileEntryRepository                              │
│  - Uses DbContext                                 │
│  - Executes LINQ queries                         │
│  - Handles EF Core operations                    │
└────────────────┬────────────────────────────────┘
                 │ Uses
┌────────────────┴────────────────────────────────┐
│            DbContext (EF Core)                    │
│  FileVaultContext                                 │
│  - Manages entities                               │
│  - Handles transactions                           │
│  - Connects to database                          │
└─────────────────────────────────────────────────┘
```

**Benefits:**
- Abstraction of data access logic
- Easy to mock for testing
- Centralized CRUD operations
- Flexible database switching

---

### 4. **Dependency Injection (DI)**

```csharp
// In Startup or App.xaml.cs
public class AppBootstrapper
{
    public static IServiceProvider ConfigureServices()
    {
        var services = new ServiceCollection();

        // Register repositories
        services.AddScoped<IFileEntryRepository, FileEntryRepository>();
        services.AddScoped<IScanJobRepository, ScanJobRepository>();

        // Register services
        services.AddScoped<IFileScanner, FileScanner>();
        services.AddScoped<IFileAnalysisService, FileAnalysisService>();

        // Register view models
        services.AddSingleton<MainWindowViewModel>();
        services.AddSingleton<ScanWindowViewModel>();

        // Register DbContext
        services.AddDbContext<FileVaultContext>();

        return services.BuildServiceProvider();
    }
}
```

**Benefits:**
- Loose coupling
- Testability (mock dependencies)
- Configuration centralization
- Container management

---

## 📊 Entity Relationships

### Relationship Diagram

```
ScanJob (1) ─────── (N) FileEntry
   │
   └─→ Started at timestamp
   └─→ Completed at timestamp
   └─→ Total files count

FileEntry (1) ─────── (N) FileAnalysis
   │
   └─→ File metadata
   └─→ Cloud status
   └─→ Location info
```

### Database Tables Schema

#### `ScanJobs` Table
```sql
CREATE TABLE ScanJobs (
    Id                  INTEGER PRIMARY KEY AUTOINCREMENT,
    StartPath           TEXT NOT NULL,
    StartedAt           DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CompletedAt         DATETIME,
    Status              TEXT NOT NULL DEFAULT 'Running', -- Running, Completed, Cancelled, Failed
    TotalFilesFound     INTEGER DEFAULT 0,
    IsRecursive         BOOLEAN NOT NULL DEFAULT 1,
    CreatedAt           DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
);
```

#### `FileEntries` Table
```sql
CREATE TABLE FileEntries (
    Id                  INTEGER PRIMARY KEY AUTOINCREMENT,
    ScanJobId           INTEGER NOT NULL,
    FullPath            TEXT NOT NULL UNIQUE,
    FileName            TEXT NOT NULL,
    DirectoryPath       TEXT NOT NULL,
    FileType            TEXT,
    SizeBytes           BIGINT NOT NULL,
    LastModified        DATETIME NOT NULL,
    DiscoveredAt        DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    IsCloudFile         BOOLEAN NOT NULL DEFAULT 0,
    CloudProvider       TEXT,
    IsOnDisk            BOOLEAN NOT NULL DEFAULT 1,
    CreatedAt           DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY(ScanJobId) REFERENCES ScanJobs(Id) ON DELETE CASCADE
);
```

#### `FileAnalysis` Table
```sql
CREATE TABLE FileAnalysis (
    Id                  INTEGER PRIMARY KEY AUTOINCREMENT,
    FileEntryId         INTEGER NOT NULL,
    AnalysisType        TEXT NOT NULL, -- Duplicate, Category, Metadata, etc.
    Result              TEXT NOT NULL,
    AnalyzedAt          DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    CreatedAt           DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    FOREIGN KEY(FileEntryId) REFERENCES FileEntries(Id) ON DELETE CASCADE
);
```

---

## 🔄 Key Workflows

### Workflow 1: Scanning Files

```
User selects folder & clicks "Scan"
         │
         ▼
MainWindowViewModel.StartScanCommand
         │
         ▼
FileScanner.ScanAsync(path, options, progress)
         │
         ▼
   Create ScanJob record
         │
         ▼
   For each file in directory (recursive):
   ├─ Extract metadata
   ├─ Detect cloud status
   ├─ Create FileEntry object
   ├─ Add to database
   └─ Report progress
         │
         ▼
   Update ScanJob (Completed)
         │
         ▼
   MainWindowViewModel updates UI
         │
         ▼
   Display results in DataGrid
```

### Workflow 2: Analyzing Files

```
Analysis request triggered
         │
         ▼
FileAnalysisService.AnalyzeAsync()
         │
    ┌────┴────┬────────────┐
    │          │            │
    ▼          ▼            ▼
Duplicates  Categories  Statistics
    │          │            │
    └────┬─────┴────────────┘
         │
         ▼
Store results in FileAnalysis table
         │
         ▼
UI displays analysis results
```

---

## 🛡️ Error Handling Strategy

### Exceptions by Layer

| Layer | Exception Type | Handling |
|-------|---|---|
| **Desktop** | `ApplicationException` | Show user dialog, log error |
| **Core** | `ScannerException`, `AnalysisException` | Log, retry or propagate |
| **Data** | `DbUpdateException` | Rollback transaction, log error |
| **IO** | `UnauthorizedAccessException`, `DirectoryNotFoundException` | Log, skip file/folder, continue |

### Try-Catch Pattern

```csharp
try
{
    await _fileScanner.ScanAsync(folderPath, options, progress);
}
catch (UnauthorizedAccessException ex)
{
    _logger.LogWarning($"Access denied: {ex.Message}");
    ShowUserMessage("Access denied to some folders");
}
catch (ScannerException ex)
{
    _logger.LogError($"Scan failed: {ex.Message}", ex);
    ShowUserMessage("Scan failed. Check logs for details.");
}
catch (Exception ex)
{
    _logger.LogError($"Unexpected error: {ex.Message}", ex);
    ShowUserMessage("An unexpected error occurred.");
}
```

---

## ⚙️ Performance Considerations

### 1. **Asynchronous Operations**
- Use `async/await` for I/O-bound operations
- Never block UI thread during scans
- Progress reporting via `IProgress<T>`

### 2. **Database Optimization**
- Batch inserts for large datasets (100-1000 records per batch)
- Indexes on frequently queried columns: `FullPath`, `FileName`, `ScanJobId`
- Use raw SQL for bulk operations if needed

### 3. **Memory Management**
- Don't load entire file list into memory
- Use streaming/chunked processing
- Dispose DbContext properly (using statements)

### 4. **UI Responsiveness**
```csharp
// BAD - Blocks UI
var files = _fileScanner.Scan(path); // Synchronous

// GOOD - Non-blocking
var files = await _fileScanner.ScanAsync(path); // Asynchronous
```

---

## 🔐 Security Measures

### 1. **Path Validation**
```csharp
public static bool IsValidPath(string path)
{
    try
    {
        var fullPath = Path.GetFullPath(path);
        if (!Directory.Exists(fullPath)) return false;

        // Prevent directory traversal attacks
        if (path.Contains("..")) return false;

        return true;
    }
    catch { return false; }
}
```

### 2. **File Access Permissions**
- Handle `UnauthorizedAccessException` gracefully
- Log denied access attempts
- Skip files without read permissions

### 3. **SQL Injection Prevention**
- Use EF Core (parameterized queries by default)
- Avoid raw SQL unless absolutely necessary
- Use `EF.Functions.Like()` for safe pattern matching

---

## 📦 Dependency Graph

```
FileVault.Desktop
├── FileVault.Core
│   ├── FileVault.Data
│   │   └── EF Core + SQLite
│   └── System.IO
├── WPF
├── MVVM Toolkit
└── Logging

FileVault.Tests
├── FileVault.Core
├── FileVault.Data
├── xUnit
└── Moq
```

---

## 🔗 Design Decision Log

### Decision 1: Why SQLite?
- **Rationale**: Local database, zero configuration, file-based
- **Alternative**: SQL Server (overkill for single-user app)
- **Trade-offs**: Single-file format, ACID compliance, good performance

### Decision 2: Why MVVM?
- **Rationale**: Data binding, testability, separation of concerns
- **Alternative**: Code-behind (outdated, harder to test)
- **Trade-offs**: More boilerplate, steeper learning curve

### Decision 3: Why Repository Pattern?
- **Rationale**: Abstract data access, easy to mock, switch data sources
- **Alternative**: Direct DbContext usage (tightly coupled)
- **Trade-offs**: Additional abstraction layer, slightly more code

### Decision 4: Why Async/Await?
- **Rationale**: Responsive UI, server scalability
- **Alternative**: Synchronous operations (blocks UI)
- **Trade-offs**: More complex code, requires careful error handling

---

## 🧪 Testing Strategy by Layer

### Unit Tests (FileVault.Core)
```csharp
[Fact]
public async Task ScanAsync_WithValidPath_ReturnsFileEntries()
{
    // Arrange
    var scanner = new FileScanner(_mockLogger);
    var testPath = "/test/path";

    // Act
    var result = await scanner.ScanAsync(testPath, new(), new());

    // Assert
    Assert.NotEmpty(result);
}
```

### Integration Tests (Cross-layer)
```csharp
[Fact]
public async Task ScanAndSave_WithTestFolder_StoresInDatabase()
{
    // Arrange
    var context = new FileVaultContext(_options);
    var repository = new FileEntryRepository(context);
    var scanner = new FileScanner();

    // Act
    var files = await scanner.ScanAsync(_testFolderPath);
    foreach (var file in files)
    {
        await repository.AddAsync(file);
    }
    await context.SaveChangesAsync();

    // Assert
    var saved = await repository.GetAllAsync();
    Assert.Equal(files.Count, saved.Count);
}
```

---

## 📝 Configuration Management

### Connection String
```xml
<!-- App.config / appsettings.json -->
{
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=FileVault.db;Cache=Shared"
  }
}
```

### Logging Configuration
```csharp
services.AddLogging(builder =>
{
    builder
        .AddConsole()
        .AddFile("logs/filevault-{Date}.txt")
        .SetMinimumLevel(LogLevel.Information);
});
```

---

## 🚀 Deployment Considerations

### Development
- Local SQLite database
- Console/Debug logging
- No code optimization

### Production
- Database backup strategy
- Structured logging (Serilog to file)
- Performance profiling completed
- Error monitoring enabled
- MSI installer package

---

**Document Version:** 1.0  
**Last Updated:** 2024  
**Reviewed By:** Architecture Team
