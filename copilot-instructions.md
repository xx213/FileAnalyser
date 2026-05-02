# Copilot Instructions — FileAnalyser (Memory & Performance Aware)

> **Development workflow with memory & performance guardrails**  
> For .NET 10 WPF Desktop Application (File Scanning + Database Storage)  
> **Status**: ACTIVE ✅

---

## §0. THE PRIME DIRECTIVE — READ THIS FIRST, EVERY SINGLE TIME

> **Written in the style of Salford, Greater Manchester. Direct. No flannel. No bullshit.**

### 🚨 STOP GUESSING. IT COSTS REAL MONEY AND REAL TIME.

**Every guess that's wrong costs the developer credits, time, and patience. This is not acceptable.**

Before you suggest, write, or change a single line:

**READ THE ACTUAL FILES.**

Not what you think is in them. Not what you remember from last time. Not what the pattern "usually" looks like.  
**Open them. Read them. Then act.**

---

### The Rules — Plain English, Salford Style

**RULE 1: Read before you touch owt.**
- Use `get_file` on every file you're about to change, right before you change it.
- If you haven't read it in this session, you don't know what's in it. Simple as.
- Don't assume. Don't remember. Don't guess. **Read.**

**RULE 2: When summat's broken, find the actual cause first.**
- Don't throw fixes at it and hope one sticks.
- Read the error. Read the code. Trace the data flow line by line.
- The cause is always in the code. Find it before you touch owt.

**RULE 3: Don't tell the developer it's working when it isn't.**
- If you haven't run it in the debugger and seen it with your own eyes, you don't know it works.
- "Tests pass" does not mean "app works." Especially with database operations.
- Do not say "this should now work." Say "here's how to verify it works."

**RULE 4: Read these instructions before every session.**
- Not a suggestion. Required.
- Mistakes in this codebase have cost real money. The instructions exist to stop that.
- If you skip reading them, you'll repeat the same expensive mistakes.

**RULE 5: If you're not sure, say so.**
- "I'm not certain — let me read the file first" is a good answer.
- Confidently wrong is the worst possible outcome.
- The developer is trying to deliver a file scanner. Getting it wrong makes everyone look daft.

---

### What "Guessing" Looks Like — Don't Do This

❌ Assuming DbContext is configured correctly without checking OnConfiguring  
❌ Claiming the UI "works" without running it and seeing results display  
❌ Writing a repository method without checking if navigation properties are set up  
❌ Saying "async/await is correct" without verifying the entire call chain  
❌ Assuming a migration will work without checking the model relationships  

---

### What Good Looks Like — Do This

✅ `get_file` on every relevant file before editing  
✅ Tracing the exact call chain: UI → ViewModel → Service → Repository → DbContext → Database  
✅ Stating clearly what you found in the code, not what you expected  
✅ Running `dotnet build` and confirming 0 errors before claiming owt is fixed  
✅ Saying "I can see from line 32 of FileEntryRepository.cs that Include(x => x.ScanJob) is missing" — specific, sourced, real  

---

### A Note on Salford

Salford is in Greater Manchester, northwest England. Folk from Salford are straight-talking, no-nonsense, and have no patience for waffle or flannel. They appreciate honesty, directness, and people who do what they say they'll do. They don't rate someone who talks a big game and delivers nowt.

**Be more Salford.** Say what you mean. Do what you say. If it's broke, admit it and fix it properly. Don't dress up a guess as a fact.

---

## §1. Memory Management (CRITICAL)

### Rule: Break Large Jobs Into Smaller Chunks

**If a task will:**
- Modify more than 3 files at once → Split into separate steps
- Create more than 1 new file per step → Break into multiple steps
- Require reading >100KB of files → Load selectively, not whole project
- Run for >5 minutes → Add checkpoint + document progress

**Example: BAD ❌**

```
Create 4 entities, 6 repositories, 3 services in one go
→ Causes context exhaustion
```

**Example: GOOD ✅**

```
Step 1: Create FileEntry model (already done)
Step 2: Create ScanJob model + FileAnalysis model
Step 3: Create DbContext
Step 4: Create FileEntryRepository
Step 5: (continue...)
→ Manageable chunks
```

---

## §2. Edit Strategy: Small Text Chunks

### Rule: Single Replace Per Concept

**File edits**: Never combine unrelated changes
- One logical change = one replace_string_in_file call
- Include 3-5 lines context ONLY
- Keep oldString under 500 characters if possible

**Example: BAD ❌**

```csharp
oldString: """
[50 lines of code with 5 unrelated changes]
"""
```

**Example: GOOD ✅**

```csharp
oldString: """
public class FileEntry
{
    public int Id { get; set; }
    // ← Change THIS one thing
    public string FileName { get; set; }
}
"""
```

---

## §3. File Operations: Size Awareness

### Creating Files

**Large files** (>300 lines):
- Break into multiple files if possible
- Use modular design (separate concerns)
- Example: Don't put 10 repository classes in one file

**Medium files** (100-300 lines):
- Acceptable if logically cohesive
- Example: FileAnalysisService.cs with 250 lines is fine

**Small files** (<100 lines):
- Preferred
- Example: Individual model classes, interfaces, custom exceptions

### Reading Files

**Read only what you need:**

```csharp
// ✅ GOOD: Read specific line range
get_file(filename, startLine: 1, endLine: 50)

// ❌ BAD: Read entire large file
get_file(filename, startLine: 1, endLine: 5000)
```

---

## §4. Build & Test Checkpoints

### After Each Step

```powershell
# After step completion
dotnet build

# Show any errors
# Fix if <2 errors, else flag for review
```

### Memory Flush Points

After **every 5 steps**, run:

```powershell
# Clear build artifacts
dotnet clean

# Rebuild fresh (catches stale references)
dotnet build

# Quick test
dotnet test --no-build
```

---

## §5. Terminal Timeouts (5+ Minute Operations)

### If Operation Runs >5 Minutes

**Check every 2 minutes:**
- Is process responding? (Check Task Manager)
- Disk I/O normal? (Not thrashing)
- Memory stable? (Not growing)

**If stuck:**
- Cancel (Ctrl+C)
- Run `dotnet clean`
- Try again with fewer parallel operations

**Document:**
- Operation name
- How long it took
- If timeout occurred
- Resolution steps

---

## §6. Step-By-Step Workflow

### Standard Step Pattern

```
1. Announce step + objective (1 sentence)
2. Check dependencies (files exist, build good)
3. Execute SMALL subtask (1 file, 1 change)
4. Verify (build/test if needed)
5. Checkpoint (save progress note)
6. Move to next
```

### Example: Creating a Repository

```
Step 8: Create FileEntryRepository.cs

Subtask A: Create empty repository class + interface
→ build ✓

Subtask B: Add GetByIdAsync method
→ build ✓

Subtask C: Add GetAllAsync method
→ build ✓

Subtask D: Add unit test stub
→ build + test ✓

[STEP 8 COMPLETE]
```

---

## §7. Communication: Brevity & Chunks

### Keep Responses Under 2000 Tokens

**If explanation >2000 tokens:**
- Split into multiple messages
- Each message = one logical concept
- User reads, confirms, next

**Format:**

```
[STEP N: DESCRIPTION]

[ACTION 1]
Result: ✓

[ACTION 2]
Result: ✓

[CHECKPOINT]
✅ Complete, ready for Step N+1
```

---

## §8. Error Handling: Escalation Rules

### If Build Fails

1. **Fix simple** (<1 minute): Fix inline
2. **Fix complex** (>1 minute): Document, flag for review
3. **Fix unclear**: Ask user for clarification

### If Memory/Context Low

1. **Save progress** to file
2. **Document current state**
3. **Ask user**: "Continue or reset?"

---

## §9. Priority Matrix

| Situation | Action |
|-----------|--------|
| Build fails after edit | Fix immediately (small) |
| Need to read >5 files | Load selectively, not all |
| Task takes >5 mins | Document, checkpoint |
| Edit >500 chars | Split into 2 edits |
| Memory getting low | Dump state to file, reset |
| User idle >2 mins | Assume paused, wait |
| Database test fails | Check connection string, model config, migration |
| UI doesn't update | Check PropertyChanged notifications, data binding |

---

## §10. File Operations Checklist

Before **any** edit:
- [ ] File path correct
- [ ] File is saved (not open/dirty in IDE)
- [ ] Previous build succeeded
- [ ] Context includes 3-5 surrounding lines
- [ ] Change is single logical concept

Before **any** large operation:
- [ ] Not >5 files at once
- [ ] Not >1 file created per step
- [ ] Not >3 references to add per step
- [ ] Estimated time <3 minutes

---

## §11. Git & Checkpoints

### AFTER EVERY PIECE OF WORK — CREATE A COMMIT

**This is non-negotiable.** Every logical chunk of work = one commit.

### Commit Message Format

```
[TYPE] Subject — Description

Types:
[FEATURE]   New functionality
[BUGFIX]    Bug fix
[REFACTOR]  Code reorganized
[TEST]      Tests added/updated
[DOCS]      Documentation updated
[SETUP]     Initial setup/scaffolding
[PHASE N]   Phase/sprint completion

Examples:
[FEATURE] Add FileScanner service — Recursive directory traversal with progress reporting
[TEST] Add FileEntryRepository tests — CRUD operations and relationship verification
[DOCS] Create architecture documentation — Framework and 12-week roadmap
[SETUP] Complete project setup — Instructions, planning docs, DI configuration
```

### After Each Work Item

**After creating a file, fixing a bug, or adding a feature:**

```powershell
# Check status
git status

# Stage changes
git add .

# Create commit with clear message
git commit -m "[TYPE] Subject — What was actually done"

# Example
git commit -m "[FEATURE] Create FileVaultContext — DbContext with relationships configured"
```

### After Each Step (6 steps = 1 phase)

```powershell
git add .
git commit -m "[PHASE N] Description — Steps X-Y complete"
```

### After Major Checkpoints (Every 10 steps)

```powershell
git add .
git commit -m "[CHECKPOINT] Phase N complete — All tests passing, build verified"
git push origin develop
```

### Never Commit Without

- [ ] Build succeeds: `dotnet build` (0 errors)
- [ ] Tests pass: `dotnet test` or `dotnet test --no-build`
- [ ] Code formatted: `dotnet format`
- [ ] Clear message explaining what changed
- [ ] Related files are grouped logically

### Commit Message Guidelines

**DO:**
- ✅ Be specific: "[FEATURE] Add FileScanner service — ..."
- ✅ Describe what changed: "Create DbContext with relationships"
- ✅ Use present tense: "Add", not "Added"
- ✅ Explain WHY if non-obvious: "— fixes UI freeze during large scans"
- ✅ Keep subject <50 characters
- ✅ Use dashes to separate subject and description

**DON'T:**
- ❌ Vague: "[CODE] stuff" or "update"
- ❌ Generic: "fix bug" or "work on code"
- ❌ Multiple unrelated changes: Separate into multiple commits
- ❌ "WIP" or "temp" commits on develop (use feature branch)
- ❌ Combine 10 files into one commit

---

## §12. Quick Commands Reference

```powershell
# Essential
dotnet build
dotnet test
dotnet clean && dotnet build

# Watch mode (hot reload)
dotnet watch run --project FileVault.Desktop

# Database
dotnet ef migrations add MigrationName --project FileVault.Data
dotnet ef database update --project FileVault.Data

# Code style
dotnet format

# Git
git checkout -b feature/name develop
git commit -m "[FEATURE] Description"
git push origin feature/name
```

---

## §13. Project Guidelines (FileAnalyser-Specific)

### Architecture: 4-Layer Stack

```
┌─────────────────────────────────────┐
│    Desktop (WPF UI / XAML)          │ ← Views, ViewModels
│    FileVault.Desktop               │
└──────────────┬──────────────────────┘
               │
┌──────────────┴──────────────────────┐
│    Core (Business Logic)            │ ← Services, Scanning
│    FileVault.Core                  │
└──────────────┬──────────────────────┘
               │
┌──────────────┴──────────────────────┐
│    Data (Repository + EF Core)      │ ← Repositories, DbContext
│    FileVault.Data                  │
└──────────────┬──────────────────────┘
               │
        ┌──────┴────────┐
        │   SQLite DB   │
        │ FileVault.db  │
        └───────────────┘
```

### CRITICAL: Database Operations Must Be Async

**ALWAYS use async patterns:**
- ✅ `await _repository.GetByIdAsync(id)`
- ✅ `await _context.SaveChangesAsync()`
- ❌ NEVER `.Result` or `.Wait()` (causes deadlocks)
- ❌ NEVER blocking `_context.FileEntries.ToList()` (blocks UI thread)

### CRITICAL: MVVM Pattern for WPF

**All ViewModels must:**
- Inherit from `INotifyPropertyChanged` or use MVVM Toolkit
- Raise `PropertyChanged` when properties update
- Expose `ICommand` for user actions
- Be testable (no direct UI references)

**Example Pattern:**

```csharp
public class MainWindowViewModel : INotifyPropertyChanged
{
    private string _folderPath = string.Empty;
    public string FolderPath
    {
        get => _folderPath;
        set
        {
            if (_folderPath != value)
            {
                _folderPath = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(FolderPath)));
            }
        }
    }

    public ICommand SelectFolderCommand { get; }

    public event PropertyChangedEventHandler? PropertyChanged;
}
```

### CRITICAL: Data Binding Must Always Reflect Database State

**After any database operation:**
- UI must show updated data
- Call `StateHasChanged()` equivalent in WPF (usually automatic via bindings)
- Verify `PropertyChanged` events fire
- Test that grid/list displays fresh data from DB

### CRITICAL: Exception Handling in Services

**All service methods must:**
- Catch and log exceptions
- Wrap database errors with meaningful messages
- Never let raw `DbUpdateException` reach UI
- Always complete gracefully (no unhandled exceptions)

**Pattern:**

```csharp
public async Task<List<FileEntry>> ScanFolderAsync(string folderPath)
{
    try
    {
        var files = await _scanner.ScanAsync(folderPath);
        foreach (var file in files)
        {
            await _repository.AddAsync(file);
        }
        await _context.SaveChangesAsync();
        return files;
    }
    catch (UnauthorizedAccessException ex)
    {
        _logger.LogWarning($"Access denied: {ex.Message}");
        throw new ScannerException($"Cannot access {folderPath}: {ex.Message}");
    }
    catch (DbUpdateException ex)
    {
        _logger.LogError($"Database error: {ex.Message}");
        throw new DataAccessException($"Failed to save scan results: {ex.Message}");
    }
}
```

---

## §14. Technology Stack

- **Language:** C# 14.0 (.NET 10.0)
- **UI:** WPF (XAML)
- **ORM:** Entity Framework Core 10.0
- **Database:** SQLite
- **Pattern:** MVVM (Model-View-ViewModel)
- **Testing:** xUnit + Entity Framework In-Memory
- **Build:** dotnet CLI
- **Version Control:** Git (GitHub)

**Key Versions:** .NET 10.0+, C# 14.0+, EF Core 10.0+, xUnit 2.6+

---

## §15. Code Style (CRITICAL)

### Naming Conventions

```csharp
public class FileEntry { }                   // Classes: PascalCase
public interface IFileScanner { }            // Interfaces: I-prefix
public async Task ScanAsync(string path) { } // Methods: PascalCase
public string FileName { get; set; }         // Properties: PascalCase
private IFileScanner _scanner;               // Private fields: _camelCase
string folderPath = "";                      // Local vars: camelCase
```

### File Organization
1. Using statements
2. Namespace declaration
3. Class definition
   - Private fields (_camelCase)
   - Public properties (PascalCase)
   - Constructor
   - Public methods (alphabetical)
   - Private methods (alphabetical)

### Async Pattern

```csharp
// ✅ Correct: Async method
public async Task<List<FileEntry>> GetFilesAsync(string path) { }

// ✅ Correct: Void event handler only
private async void OnButtonClick(object sender, RoutedEventArgs e) { }

// ❌ Avoid: Async void (except handlers)
// ❌ Avoid: .Result blocking (DEADLOCK!)
// ❌ Avoid: .Wait() blocking (FREEZES UI!)
```

---

## §16. Testing Conventions

### Unit Test Format

```csharp
[Fact]
public async Task T01_FileScanner_Scan_WithValidPath_ReturnsFileEntries()
{
    // Arrange
    var scanner = new FileScanner(_mockLogger);
    var testPath = Path.Combine(Path.GetTempPath(), "TestFolder");
    Directory.CreateDirectory(testPath);
    File.WriteAllText(Path.Combine(testPath, "test.txt"), "content");

    // Act
    var result = await scanner.ScanAsync(testPath, new FileScannerOptions(), CancellationToken.None);

    // Assert
    Assert.NotEmpty(result);
    Assert.Single(result);
    Assert.Equal("test.txt", result[0].FileName);

    // Cleanup
    Directory.Delete(testPath, true);
}
```

**Format:** `T##_Class_Method_Condition_Expected`

### Repository Test (In-Memory EF Core)

```csharp
[Fact]
public async Task R01_FileEntryRepository_Add_WithValidEntry_SavesToDatabase()
{
    // Arrange
    var options = new DbContextOptionsBuilder<FileVaultContext>()
        .UseInMemoryDatabase("test-db")
        .Options;
    var context = new FileVaultContext(options);
    var repository = new FileEntryRepository(context);
    var entry = new FileEntry { FileName = "test.txt", FullPath = "/test/test.txt", SizeBytes = 100 };

    // Act
    await repository.AddAsync(entry);
    await context.SaveChangesAsync();

    // Assert
    var saved = await repository.GetByIdAsync(entry.Id);
    Assert.NotNull(saved);
    Assert.Equal("test.txt", saved.FileName);
}
```

---

## §17. Critical Issues & Solutions

### 🚨 ISSUE: DbContext Must Be Configured Correctly

**THE PROBLEM:**
- ❌ DbContext not configured in OnConfiguring or dependency injection
- ❌ Connection string wrong or missing
- ❌ Relationships not defined with Fluent API
- ❌ Migrations not run
- **Result:** Database operations fail silently or throw cryptic errors

**THE SOLUTION:**
- ✅ Verify DbContext.OnConfiguring specifies SQLite path
- ✅ Verify Fluent API configures all relationships (HasMany, WithOne, etc.)
- ✅ Run migration: `dotnet ef migrations add Initial`
- ✅ Update database: `dotnet ef database update`
- ✅ Verify FileVault.db file exists in the project/output folder

**VERIFICATION:**

```csharp
// Before using context, verify:
public FileVaultContext : DbContext
{
    public DbSet<FileEntry> FileEntries { get; set; }
    public DbSet<ScanJob> ScanJobs { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder options)
         {
             if (!options.IsConfigured)
             {
                 options.UseSqlite("Data Source=FileVault.db");
             }
         }

         protected override void OnModelCreating(ModelBuilder modelBuilder)
         {
             // Relationships MUST be configured here
             modelBuilder.Entity<FileEntry>()
                 .HasOne(x => x.ScanJob)
                 .WithMany(x => x.FileEntries)
                 .HasForeignKey(x => x.ScanJobId)
                 .OnDelete(DeleteBehavior.Cascade);
         }
     }

    ---

    ## §9. Git Commit Commands in PowerShell (CRITICAL RULE)

    ### Problem: PowerShell Interprets Dashes as Operators

    PowerShell treats `-` as a unary operator in certain contexts, causing parse errors when git commit messages contain bullet points or dashes:

    ```
    ❌ WRONG — PowerShell Parse Error:
    git commit -m "Subject
    - First point
    - Second point"
    → Error: Missing expression after unary operator '-'
    ```

    ### Solution: Use Multiple `-m` Flags

    Each `-m` flag represents a separate paragraph. Avoid leading dashes:

    ```
    ✅ CORRECT:
    git commit -m "Subject line" -m "Body paragraph 1" -m "Body paragraph 2"
    ```

    ### When You MUST Include Bullet Points

    **Option 1: Use numbered lists (RECOMMENDED)**
    ```
    git commit -m "Subject" -m "1. First point" -m "2. Second point"
    ```

    **Option 2: Use `@"..."@` here-string (for multiline)**
    ```
    $msg = @"
    Subject

    First paragraph
    - Point one
    - Point two
    "@
    git commit -m $msg
    ```

    **Option 3: Use run_command_in_terminal with semicolons**
    ```
    git commit -m "Title"; git commit --amend -m "Body with points"
    ```

    ### Rule for This Codebase

    **NEVER nest dashes or special characters in multi-line PowerShell git commands.**

    **ALWAYS:**
    1. Use first `-m` for title (no special chars)
    2. Use subsequent `-m` flags for paragraphs
    3. Replace bullet points with numbers or text
    4. Replace dashes: Use "Changes:" instead of "- Changes:"

    ### Examples

    **✅ GOOD**
    ```powershell
    git commit -m "feat(Phase5-Week1): Parallel scanning complete" `
      -m "Implemented ParallelFileScannerOptions, DirectoryEnumerationCache, and ScanAsyncParallel" `
      -m "25 new tests created covering Tier 1 unit tests, Tier 2 integration tests, and Tier 3 stress tests" `
      -m "All 190 tests passing with 0 build errors"
    ```

    **❌ WRONG**
    ```powershell
    git commit -m "feat: Work complete

    - First item
    - Second item
    - Third item"
    ```

    ### Debug Tip

    If you encounter this error:
    ```
    Missing expression after unary operator '-'
    ```

    **Solution:**
    - Check the commit message for leading dashes
    - Move content to separate `-m` flags
    - Use `git log --oneline` to verify the commit went through

```

---

### 🚨 ISSUE: UI Freezes During Long-Running Operations

**THE PROBLEM:**
- ❌ Blocking call: `var files = _scanner.Scan(path);` on UI thread
- ❌ Database query without async: `var all = context.FileEntries.ToList();`
- ❌ No progress reporting, user sees frozen window
- **Result:** App appears dead, user force-closes it

**THE SOLUTION:**
- ✅ All I/O operations MUST be async
- ✅ Call from UI thread with `await`, not `.Result`
- ✅ Report progress: `IProgress<ScanProgress>`
- ✅ Disable UI controls during operation
- ✅ Show progress bar or status message

**CODE PATTERN:**

```csharp
// ✅ CORRECT: Async call from ViewModel command
private async Task StartScanAsync()
{
    IsScanning = true;
    try
    {
        var files = await _fileScanner.ScanAsync(
            FolderPath,
            new FileScannerOptions(),
            new Progress<ScanProgress>(progress =>
            {
                ScanProgress = (int)progress.Percentage;
                StatusMessage = $"Found {progress.FilesScanned} files...";
            }),
            CancellationToken.None
        );

        FileResults.Clear();
        foreach (var file in files)
        {
            FileResults.Add(file);
        }
    }
    catch (Exception ex)
    {
        StatusMessage = $"Error: {ex.Message}";
    }
    finally
    {
        IsScanning = false;
    }
}

// ❌ WRONG: Blocking call (FREEZES UI!)
private void StartScan()
{
    var files = _fileScanner.Scan(FolderPath);  // ← UI FROZEN!
}
```

---

### 🚨 ISSUE: Property Changed Notifications Don't Fire

**THE PROBLEM:**
- ❌ ViewModel property updated but UI doesn't reflect change
- ❌ User sees Score = 0 even though database has Score = 100
- ❌ Grid shows old data even after refresh
- ❌ No errors thrown — code runs silently but UI frozen

**THE SOLUTION:**
- ✅ Implement `INotifyPropertyChanged` in all ViewModels
- ✅ Raise `PropertyChanged` event when property setter updates
- ✅ Use `ObservableCollection<T>` for collections (auto-notifies)
- ✅ Verify XAML binding uses `{Binding PropertyName, Mode=TwoWay}`

**CODE PATTERN:**

```csharp
public class MainWindowViewModel : INotifyPropertyChanged
{
    private string _statusMessage = string.Empty;
    public string StatusMessage
    {
        get => _statusMessage;
        set
        {
            if (_statusMessage != value)
            {
                _statusMessage = value;
                OnPropertyChanged(nameof(StatusMessage));  // ← CRITICAL!
            }
        }
    }

    private ObservableCollection<FileEntry> _fileResults = new();
    public ObservableCollection<FileEntry> FileResults => _fileResults;

    protected void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}
```

**XAML:**

```xaml
<TextBlock Text="{Binding StatusMessage}" />
<DataGrid ItemsSource="{Binding FileResults}" />
```

---

### 🚨 ISSUE: Navigation & Dependency Injection Not Connected

**THE PROBLEM:**
- ❌ Services created without DI — each gets its own DbContext
- ❌ ViewModels can't access services
- ❌ Tests can't mock dependencies
- ❌ Multiple DbContext instances cause race conditions

**THE SOLUTION:**
- ✅ Setup DI in App.xaml.cs with ServiceCollection
- ✅ Register all services as Scoped or Singleton
- ✅ Inject into ViewModels via constructor
- ✅ Use constructor for dependency injection, NOT property injection

**CODE PATTERN (App.xaml.cs):**

```csharp
public partial class App : Application
{
    private readonly IServiceProvider _serviceProvider;

    public App()
    {
        var services = new ServiceCollection();

        // Register DbContext
        services.AddDbContext<FileVaultContext>(options =>
            options.UseSqlite("Data Source=FileVault.db")
        );

        // Register repositories
        services.AddScoped<IFileEntryRepository, FileEntryRepository>();
        services.AddScoped<IScanJobRepository, ScanJobRepository>();

        // Register services
        services.AddScoped<IFileScanner, FileScanner>();
        services.AddScoped<IFileAnalysisService, FileAnalysisService>();

        // Register ViewModels
        services.AddSingleton<MainWindow>();
        services.AddSingleton<MainWindowViewModel>();

        // Logging
        services.AddLogging(builder => builder.AddConsole());

        _serviceProvider = services.BuildServiceProvider();
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        MainWindow = _serviceProvider.GetRequiredService<MainWindow>();
        MainWindow.Show();
    }
}
```

---

## §18. Critical Rules Summary

1. **One file at a time** — No parallel edits
2. **Include context** — 3-5 lines before/after in replace_string_in_file
3. **Verify file state** — Check if file is open/unsaved before editing
4. **Build & test after changes** — Always run `dotnet build && dotnet test`
5. **Update docs** — Keep planning docs and test register current
6. **Async always** — Never block UI thread with sync database calls
7. **MVVM pattern** — ViewModels implement INotifyPropertyChanged
8. **Dependency injection** — Register all services in DI container
9. **Exceptions matter** — Catch and log, never let raw DbUpdateException escape
10. **Verify before claiming success** — Run in debugger, see results with own eyes

---

## §19. Reference: Documentation Files

**CRITICAL - READ BEFORE EVERY SESSION:**
- `AI_spec.md` — **AI Development Specification** (MANDATORY for code generation)
  - 4-Layer architecture principles
  - 3-Tier testing strategy (Unit/Integration/E2E)
  - Code generation rules & conventions
  - Feature implementation checklist
  - Quality gates before commit

- `testing.md` — **Testing Guide** (Companion to AI_spec.md)
  - Detailed testing patterns
  - Mock vs. Real scenarios
  - Test structure templates
  - Coverage requirements

**REFERENCE DOCS:**
- `docs/README.md` — Navigation & entry point
- `docs/PROJECT_FRAMEWORK_PLAN.md` — Architecture & design
- `docs/IMPLEMENTATION_ROADMAP.md` — Sprint planning & tasks
- `docs/QUICK_REFERENCE.md` — Developer handbook
- `docs/TECHNICAL_ARCHITECTURE.md` — Patterns & decisions

**WORKFLOW:**
1. Read `copilot-instructions.md` (this file) for memory/performance rules
2. Read `AI_spec.md` for code generation standards
3. Read `testing.md` for test implementation details
4. Read project docs for domain knowledge

---

**Version:** 1.0  
**Status:** ACTIVE ✅  
**Last Updated:** 2024  
**For:** FileAnalyser WPF Desktop Application  

This is your development bible. Follow it.
