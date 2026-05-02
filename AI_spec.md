# AI_spec.md - FileAnalyser AI Development Specification

**Version:** 1.0  
**Last Updated:** May 2025  
**Status:** Active Development Phase 4

---

## 🎯 Purpose

This document defines how Copilot AI should approach code generation, modification, and testing for the FileAnalyser project. It ensures consistency, quality, and adherence to architectural principles across all AI-assisted development.

---

## 📐 Architecture Principles

### 4-Layer Architecture (MANDATORY)
```
┌─────────────────────────────────────────────────┐
│ FileVault.Desktop (WPF UI Layer)                │
│ - MVVM pattern with INotifyPropertyChanged      │
│ - RelayCommand for all user interactions        │
│ - Dependency injection for all services         │
└──────────────┬──────────────────────────────────┘
               │ depends on
┌──────────────▼──────────────────────────────────┐
│ FileVault.Core (Business Logic Layer)           │
│ - Services (FileScanner, DuplicateDetection)    │
│ - Models (FileScannerOptions, etc.)             │
│ - No UI references (platform-agnostic)          │
└──────────────┬──────────────────────────────────┘
               │ depends on
┌──────────────▼──────────────────────────────────┐
│ FileVault.Data (Data Access Layer)              │
│ - EF Core DbContext                             │
│ - Repositories (IRepository pattern)             │
│ - Models (FileEntry, ScanJob, FileAnalysis)     │
└──────────────┬──────────────────────────────────┘
               │ depends on
┌──────────────▼──────────────────────────────────┐
│ SQLite Database                                  │
│ - Local file-based persistence                  │
└─────────────────────────────────────────────────┘
```

**Rule:** No layer can reference layers above it (no upward dependencies).

---

## 🧪 Testing Strategy (3-Tier Approach)

### Tier 1: Unit Tests (Fast, Mocked Dependencies)
- **Location:** `FileVault.Tests/[LayerName]/[FeatureName]Tests.cs`
- **Pattern:** Test single methods in isolation
- **Mocking:** Mock all external dependencies
- **Naming:** `MethodName_Condition_ExpectedResult`
- **Speed:** <100ms per test
- **Example:**
  ```csharp
  [Fact]
  public void CalculateFileHashAsync_SameFile_ProducesSameHash()
  ```

### Tier 2: Integration Tests (Medium Speed, Real Services)
- **Location:** `FileVault.Tests/[LayerName]/[FeatureName]IntegrationTests.cs`
- **Pattern:** Test service interactions with real repository + in-memory DB
- **Setup:** Use `UseInMemoryDatabase()` for data access tests
- **Speed:** 100ms - 1s per test
- **Example:**
  ```csharp
  [Fact]
  public async Task StartScanAsync_WithValidFiles_SavesFilesToDatabase()
  ```

### Tier 3: End-to-End Tests (Slower, Real Components)
- **Location:** `FileVault.Tests/[LayerName]/[FeatureName]E2ETests.cs`
- **Pattern:** Test complete workflows from UI to database
- **Setup:** Create real FileScanner, real repositories, in-memory DB
- **Speed:** 500ms - 5s per test
- **Example:**
  ```csharp
  [Fact]
  public async Task EndToEnd_ScanDirectory_PersistsToDatabase()
  ```

### Test Requirements Per Feature
- **New Service**: 15-20 tests minimum (5-7 per tier)
- **New ViewModel**: 20-30 tests minimum (7-10 per tier)
- **New Repository**: 10-15 tests minimum (3-5 per tier)
- **Target Coverage**: 85%+ line coverage

---

## 🏗️ Code Generation Rules

### Naming Conventions
| Element | Convention | Example |
|---------|-----------|---------|
| Classes | PascalCase | `DuplicateDetectionService` |
| Methods | PascalCase | `DetectDuplicatesAsync()` |
| Private Fields | _camelCase | `_fileScanner` |
| Properties | PascalCase | `FolderPath` |
| Interfaces | IPascalCase | `IFileScanner` |
| Tests | [Subject]_[Condition]_[Result] | `DetectDuplicatesAsync_EmptyCollection_ReturnsEmpty` |

### Comment Requirements
- **Public Classes**: XML doc comments (required)
- **Public Methods**: XML doc comments with param/return (required)
- **Complex Logic**: Inline comments explaining WHY (required)
- **Simple Code**: No comments needed (encouraged)
- **Test Classes**: Summary + per-test (one-line) comments

### Async/Await Rules
- **File I/O**: ALWAYS async
- **Database Calls**: ALWAYS async
- **Service Methods**: async by default
- **UI Methods**: async for long-running operations
- **Never** block with `.Result` or `.Wait()`

### Dependency Injection
- **ALL services** must be constructor-injected
- **NO service locator pattern** (no static instances)
- **Interfaces required** for all injectable services
- **Scope:** Scoped for repositories, Scoped for services

---

## 📝 Features & Implementation Checklist

### When Adding a New Feature:

1. **Create Interface First**
   ```csharp
   public interface IMyService
   {
       Task<ResultType> MethodAsync(param);
   }
   ```

2. **Create Implementation**
   ```csharp
   public class MyService : IMyService
   {
       private readonly IDependency _dependency;

       public MyService(IDependency dependency)
       {
           _dependency = dependency ?? throw new ArgumentNullException(nameof(dependency));
       }
   }
   ```

3. **Create Tests (Immediately)**
   - Tier 1: Unit tests with mocks
   - Tier 2: Integration tests with in-memory DB (if applicable)
   - Tier 3: E2E tests (if applicable)

4. **Register in DI Container**
   ```csharp
   services.AddScoped<IMyService, MyService>();
   ```

5. **Update ViewModel** (if UI-facing)
   - Add property for result
   - Add command if user-triggered
   - Add error handling

6. **Create Tests for ViewModel Integration**
   - Test command execution
   - Test property binding
   - Test error scenarios

7. **Build & Test**
   ```
   run_build → 0 errors, 0 warnings
   run_tests → 100% passing
   ```

---

## 🚀 AI Task Execution Pattern

When working on a feature (A→B→C pattern):

### Step 1: Analyze
- Read existing code
- Understand requirements
- Identify dependencies

### Step 2: Create Core Logic
- Write interfaces
- Implement services
- Add unit tests (Tier 1)

### Step 3: Integrate
- Add to DI container
- Create integration tests (Tier 2)
- Verify with build

### Step 4: Wire UI (if applicable)
- Add ViewModel properties
- Add commands
- Create UI tests (Tier 2/3)
- Verify with build

### Step 5: Document & Test
- Add XML comments
- Create E2E tests (Tier 3)
- Run full test suite
- Display commit message

### Step 6: Report Status
- Tests: [X/X] passing
- Build: ✅ SUCCESS
- Ready for: Next feature

---

## 🎨 Code Style Requirements

### Spacing & Formatting
```csharp
// ✅ Good: Proper spacing
public class MyClass
{
    private readonly IService _service;

    public string PropertyName { get; set; } = string.Empty;

    public async Task MethodAsync()
    {
        var result = await _service.GetAsync();
        return result;
    }
}

// ❌ Bad: Cramped
public class MyClass{
private IService _service;
public string PropertyName{get;set;}=string.Empty;
public async Task MethodAsync(){var result=await _service.GetAsync();return result;}}
```

### Method Organization
```csharp
public class MyClass
{
    // 1. Fields (private)
    private readonly IService _service;

    // 2. Properties (public)
    public string Name { get; set; }

    // 3. Constructor
    public MyClass(IService service)
    {
        _service = service ?? throw new ArgumentNullException(nameof(service));
    }

    // 4. Public Methods
    public async Task DoWorkAsync()
    {
    }

    // 5. Private Methods
    private void Helper()
    {
    }
}
```

### Exception Handling
```csharp
// ✅ Good: Specific exceptions with context
if (!File.Exists(filePath))
    throw new FileNotFoundException($"File not found: {filePath}");

// ❌ Bad: Generic exceptions
if (!File.Exists(filePath))
    throw new Exception("File not found");
```

---

## 🔄 Workflow for AI Development

### Single Feature Implementation
```
1. Read existing code structure
2. Create interfaces + models
3. Implement service logic
4. Create unit tests (Tier 1) → Build & Test
5. Create integration tests (Tier 2) → Build & Test
6. Create E2E tests (Tier 3) → Build & Test
7. Wire to ViewModel (if UI-facing)
8. Create ViewModel tests → Build & Test
9. Display commit message
10. Report: [X/X] tests passing, Build ✅
```

### Sequential Feature Implementation (A→B→C)
```
FEATURE A:
[Implement → Test → Build → Verify]

FEATURE B:
[Implement → Test → Build → Verify]

FEATURE C:
[Implement → Test → Build → Verify]

Final: All 3 features complete with full test coverage
```

---

## 📊 Quality Gates (Before Commit)

| Gate | Requirement | Check |
|------|-------------|-------|
| Build | 0 errors, 0 warnings | `run_build` |
| Tests | 100% passing (all tiers) | `run_tests` |
| Coverage | 85%+ line coverage | IDE analysis |
| Comments | All public APIs documented | Code review |
| Naming | Follows conventions | Code review |
| Architecture | No circular dependencies | Code review |

---

## 🛠️ Special Cases

### When to Mock vs. Real
| Scenario | Use Mock | Use Real |
|----------|----------|----------|
| External API | Mock | - |
| File system | Mock (unit), Real (integration) | Real (E2E) |
| Database | - | In-Memory (integration) |
| Current Service | - | Real (with mocks for dependencies) |
| DateTime | Mock (unit) | Real (integration) |

### Async Patterns
```csharp
// ✅ Good: Proper async
public async Task<ResultType> DoWorkAsync()
{
    var result = await _service.GetAsync();
    return result;
}

// ❌ Bad: Sync-over-async
public async Task<ResultType> DoWorkAsync()
{
    return _service.GetAsync().Result; // DEADLOCK RISK!
}

// ❌ Bad: Unnecessary async
public async Task<int> GetCount()
{
    return 5; // Not async!
}
```

---

## 📚 References

- See: `DEVELOPMENT_GUIDELINES.md` - Development standards
- See: `IMPLEMENTATION_ROADMAP.md` - Feature roadmap
- See: `TECHNICAL_ARCHITECTURE.md` - Architecture details
- See: `testing.md` - Detailed testing guide (companion)

---

## 🎓 Examples by Feature Type

### Service Implementation Example
See: `FileVault.Core/Services/DuplicateDetectionService.cs` (19 tests)

### ViewModel Implementation Example
See: `FileVault.Desktop/ViewModels/MainWindowViewModel.cs` (30 tests)

### Repository Implementation Example
See: `FileVault.Data/Repositories/FileEntryRepository.cs` (10 tests)

---

**Last Updated:** May 2025  
**Maintained By:** AI Assistant + Development Team  
**Status:** Active & Current
