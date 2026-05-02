# FileAnalyser Development Guidelines - Quick Card

**Keep this handy while coding** ⚡  
**.NET 10 | WPF | EF Core 10 | SQLite**

---

## 🚨 The Prime Directive

Before editing ANY file:
1. ✅ Use `get_file` to read it first
2. ✅ Include 3-5 lines of context in your edit
3. ✅ Make ONE logical change per edit
4. ✅ Run `dotnet build` after
5. ✅ If unsure, SAY SO — don't guess

---

## 🏗️ Architecture (4 Layers)

```
Desktop (WPF/XAML)
    ↓ (uses)
Core (Services, Scanning Logic)
    ↓ (uses)
Data (Repositories, DbContext)
    ↓ (uses)
SQLite Database (FileVault.db)
```

**Rule:** Each layer depends ONLY on the layer below it. Never cross this boundary.

---

## 🔄 Data Flow Pattern

```
UI Click
  ↓
ViewModel Command Handler (Async)
  ↓
Service Method (Await the async call)
  ↓
Repository Method (DbContext operation)
  ↓
SQLite Database
  ↓
Results back through the chain
  ↓
Update UI via PropertyChanged notification
```

---

## ⚡ Critical DO's

✅ **ALWAYS** use async for database/file I/O
```csharp
await _repository.GetAllAsync()  // ✓
```

✅ **ALWAYS** raise PropertyChanged when properties update
```csharp
OnPropertyChanged(nameof(MyProperty));  // ✓
```

✅ **ALWAYS** configure DbContext relationships (Fluent API)
```csharp
modelBuilder.Entity<FileEntry>()
    .HasOne(x => x.ScanJob)
    .WithMany(x => x.FileEntries);  // ✓
```

✅ **ALWAYS** catch and log exceptions
```csharp
catch (DbUpdateException ex)
{
    _logger.LogError($"Database error: {ex.Message}");
}  // ✓
```

---

## ❌ Critical DON'Ts

❌ NEVER block the UI thread
```csharp
var result = _scanner.Scan(path);  // ✗ BLOCKS UI!
```

❌ NEVER use `.Result` or `.Wait()`
```csharp
var result = _scanner.ScanAsync(path).Result;  // ✗ DEADLOCK!
```

❌ NEVER forget migrations
```csharp
// If you change a model, you MUST:
// dotnet ef migrations add ModelChanges
// dotnet ef database update
```

❌ NEVER create DbContext without DI
```csharp
var db = new FileVaultContext();  // ✗ Wrong, use DI!
```

❌ NEVER assume the UI updated
```csharp
// After database operation, VERIFY the UI shows new data
```

---

## 🧪 Test Pattern (Copy-Paste Template)

```csharp
[Fact]
public async Task T01_RepositoryName_Method_Condition_Expected()
{
    // Arrange
    var options = new DbContextOptionsBuilder<FileVaultContext>()
        .UseInMemoryDatabase("test-db")
        .Options;
    var context = new FileVaultContext(options);
    var repository = new FileEntryRepository(context);

    // Act
    var result = await repository.GetAllAsync();

    // Assert
    Assert.NotNull(result);
}
```

---

## 📋 Checklist: After Each Change

- [ ] Read file with `get_file` first
- [ ] Made ONE logical change
- [ ] Included 3-5 lines context
- [ ] Ran `dotnet build` — 0 errors
- [ ] Ran `dotnet test` — tests pass
- [ ] Git added/committed with clear message
- [ ] No async/await violations
- [ ] No .Result or .Wait() calls
- [ ] PropertyChanged raised if needed
- [ ] Exception handling added

---

## 🔧 Essential Commands

```powershell
# Build & Test
dotnet build
dotnet test

# Watch mode
dotnet watch run --project FileVault.Desktop

# Database
dotnet ef migrations add MigrationName --project FileVault.Data
dotnet ef database update --project FileVault.Data

# Format code
dotnet format

# Git
git add .
git commit -m "[TYPE] Description — What was done"
git push origin develop
```

---

## 🐛 Debugging Checklist

**If database operations fail:**
1. [ ] Is FileVault.db file created?
2. [ ] Is DbContext OnConfiguring correct?
3. [ ] Are relationships configured in OnModelCreating?
4. [ ] Did migration run: `dotnet ef database update`?
5. [ ] Is connection string right?

**If UI doesn't update:**
1. [ ] Does ViewModel implement INotifyPropertyChanged?
2. [ ] Does setter call OnPropertyChanged()?
3. [ ] Is XAML binding correct: `{Binding PropertyName}`?
4. [ ] Is collection ObservableCollection<T>?
5. [ ] Did you call StateHasChanged() or equivalent?

**If app freezes:**
1. [ ] Is database call async?
2. [ ] Did you await the async call?
3. [ ] Are you calling from UI thread?
4. [ ] Is there a progress indicator?
5. [ ] Can user cancel the operation?

---

## 📁 File Structure Quick Reference

```
FileVault.Data/
├── Context/FileVaultContext.cs
├── Models/
│   ├── FileEntry.cs
│   ├── ScanJob.cs
│   └── FileAnalysis.cs
└── Repositories/
    ├── IFileEntryRepository.cs
    ├── FileEntryRepository.cs
    ├── IScanJobRepository.cs
    └── ScanJobRepository.cs

FileVault.Core/
├── Scanning/
│   ├── IFileScanner.cs
│   ├── FileScanner.cs
│   └── FileScannerOptions.cs
└── Services/
    ├── IFileAnalysisService.cs
    └── FileAnalysisService.cs

FileVault.Desktop/
├── Views/
│   └── MainWindow.xaml
├── ViewModels/
│   └── MainWindowViewModel.cs
└── App.xaml.cs

FileVault.Tests/
├── Unit/
│   ├── FileScannerTests.cs
│   ├── FileEntryRepositoryTests.cs
│   └── FileAnalysisServiceTests.cs
└── Integration/
```

---

## 🎯 Step Pattern (Always Follow This)

```
[STEP N: OBJECTIVE]

Pre-check:
✓ Files needed exist
✓ Previous build passed

Action 1: Create/edit file X
→ dotnet build
→ 0 errors ✓

Action 2: Add method Y
→ dotnet build
→ 0 errors ✓

Action 3: Add unit test
→ dotnet test
→ Tests pass ✓

[CHECKPOINT]
✅ Step N complete. Ready for Step N+1.
```

---

## 💾 Git Commit Messages

```powershell
# Format
git commit -m "[TYPE] Description — What was done"

# Types
[FEATURE]   = New functionality
[BUGFIX]    = Bug fix
[TEST]      = Tests added/updated
[REFACTOR]  = Code reorganized
[DOCS]      = Documentation updated

# Examples
git commit -m "[FEATURE] Add FileScanner service — Recursive directory traversal"
git commit -m "[TEST] Add FileEntryRepository unit tests — CRUD operations"
git commit -m "[BUGFIX] Fix DbContext connection string — Use correct path"
```

---

## 📊 Memory Management

**DO THESE:**
- ✅ One file per step
- ✅ One logical change per edit
- ✅ Small oldString (<500 chars)
- ✅ Run `dotnet build` after each step
- ✅ After 5 steps: `dotnet clean && dotnet build`

**DON'T DO THESE:**
- ❌ Edit 5 files in parallel
- ❌ Combine 10 changes in one edit
- ❌ Create 5 new files at once
- ❌ Skip building
- ❌ Let changes accumulate without testing

---

## 🆘 When to Ask for Help

Instead of guessing:
- "I'm not sure what the DbContext OnConfiguring should look like — let me read it first"
- "I haven't verified the UI updates after save — let me check with the debugger"
- "This error isn't clear — let me read the full stack trace and source"
- "I can't find where this is called from — let me use find_symbol"

---

## ✅ Success Criteria

**After a coding session, verify:**

```
✓ dotnet build succeeds (0 errors)
✓ dotnet test passes (all tests)
✓ No compiler warnings
✓ Code follows naming conventions (§15)
✓ All async operations use await
✓ No .Result or .Wait() calls
✓ DbContext configured correctly
✓ Migrations applied to database
✓ ViewModels use INotifyPropertyChanged
✓ Comments clear and helpful
✓ Git commits with clear messages
```

---

## 📖 Read These Files First

1. `copilot-instructions.md` — This file (dev bible)
2. `docs/README.md` — Documentation entry point
3. `docs/PROJECT_FRAMEWORK_PLAN.md` — Architecture
4. `docs/QUICK_REFERENCE.md` — Developer handbook

---

**Version:** 1.0  
**Status:** ACTIVE ✅  
**Last Updated:** 2024

Keep this card near your keyboard. When in doubt, check it before coding.

**Remember: Salford style — No guesses, no bullshit. Read it, trace it, fix it properly.**
