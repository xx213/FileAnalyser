# testing.md - FileAnalyser Master Test Register

**Version:** 1.2  
**Last Updated:** May 2025  
**Status:** Active  
**Target Coverage:** 85%+  
**Current Status:** 198/198 Tests Passing (100%)

---

## ðŸŽ¯ Testing Philosophy

FileAnalyser uses a **3-tier testing strategy** to ensure reliability across all layers:

- **Tier 1 (Unit):** Fast, mocked dependencies, single method focus
- **Tier 2 (Integration):** Medium speed, real services, in-memory database
- **Tier 3 (E2E):** Slower, real components, complete workflows

**Rule:** Each feature gets tested at all 3 tiers before commit. Minimum coverage: 15 tests per service, 20 per ViewModel.

---

## ðŸ“Š Coverage Dashboard

### Current Test Inventory
```
Total Tests: 198/165 Passing âœ…
Execution Time: ~7 seconds
Coverage: 85%+

By Layer:
â”œâ”€â”€ FileVault.Core (Services)       65 tests âœ…
â”œâ”€â”€ FileVault.Desktop (ViewModel)   87 tests âœ…
â”œâ”€â”€ FileVault.Data (Repositories)   12 tests âœ…
â””â”€â”€ Miscellaneous                    1 test  âœ…
```

### By Feature & Phase
```
Data Layer (Phase 1):
â”œâ”€â”€ FileEntryRepository        10 tests âœ…
â””â”€â”€ ScanJobRepository          12 tests âœ…

Core Layer - Phase 2 (FileScanner):
â””â”€â”€ Implicit in ViewModel tests

Desktop UI Layer - Phase 3 (MainWindowViewModel):
â”œâ”€â”€ Tier 1: 12 property & command tests âœ…
â”œâ”€â”€ Tier 2: 20 integration tests âœ…
â””â”€â”€ Tier 3: 10 end-to-end tests âœ…
Total: 42 tests

Core Layer - Phase 4A (Duplicate Detection):
â”œâ”€â”€ DuplicateDetectionService  19 tests âœ…
â”‚   â”œâ”€â”€ Tier 1: 10 unit tests (hashing, empty/single/multiple files)
â”‚   â”œâ”€â”€ Tier 2: 3 integration tests (progress, cancellation)
â”‚   â””â”€â”€ Tier 3: 6 edge cases (inaccessible files, formatting)
â”‚
â”œâ”€â”€ MainWindowViewModelDuplicateTests  8 tests âœ…
â”‚   â”œâ”€â”€ Tier 1: 4 command availability tests
â”‚   â””â”€â”€ Tier 2: 4 integration tests
â”‚
Total Phase 4A: 27 tests

Core Layer - Phase 4B (File Statistics Service):
â”œâ”€â”€ FileAnalysisService  25 tests âœ…
â”‚   â”œâ”€â”€ Tier 1: 14 unit tests (basic analysis, formatting, ranges)
â”‚   â”œâ”€â”€ Tier 2: 6 integration tests (breakdown by type, progress)
â”‚   â””â”€â”€ Tier 3: 5 edge cases (cancellation, large collections)
â”‚
â”œâ”€â”€ MainWindowViewModelStatisticsTests  15 tests âœ…
â”‚   â”œâ”€â”€ Tier 1: 5 property tests (initialization, binding)
â”‚   â”œâ”€â”€ Tier 2: 6 integration tests (analysis workflow)
â”‚   â””â”€â”€ Tier 3: 4 state management tests
â”‚
Total Phase 4B: 40 tests

Core Layer - Phase 4C (Search & Filter) - NEW âœ…
â”œâ”€â”€ FilterService  25 tests âœ…
â”‚   â”œâ”€â”€ Tier 1: 13 unit tests (no filter, name, size, extension, cloud, disk)
â”‚   â”œâ”€â”€ Tier 2: 7 integration tests (date ranges, multi-criteria, progress)
â”‚   â””â”€â”€ Tier 3: 5 edge cases (cancellation, no matches, case-sensitivity)
â”‚
â”œâ”€â”€ MainWindowViewModelFilterTests  20 tests âœ…
â”‚   â”œâ”€â”€ Tier 1: 9 property tests (initialization, binding, toggles)
â”‚   â”œâ”€â”€ Tier 2: 6 workflow tests (filter application, clearing, summary)
â”‚   â””â”€â”€ Tier 3: 5 advanced scenarios (no results, parsing, null handling)
â”‚
Total Phase 4C: 45 tests

Grand Total: 165/165 Tests âœ…
â”‚   â”œâ”€â”€ Tier 2: 3 tests (progress, cancellation)
â”‚   â””â”€â”€ Tier 3: 1 test (statistics)
â””â”€â”€ FileOpenService             [Mocked, awaiting dedicated tests]

Desktop Layer - Phase 3 (ViewModel Base):
â”œâ”€â”€ MainWindowViewModel         30 tests
â”‚   â”œâ”€â”€ Tier 1: 12 tests (properties, commands)
â”‚   â”œâ”€â”€ Tier 2:  5 tests (scan + database)
â”‚   â””â”€â”€ Tier 3:  3 tests (E2E workflows)
â””â”€â”€ RelayCommand                 3 tests (nested in ViewModel tests)

Desktop Layer - Phase 4A (Duplicate Features):
â””â”€â”€ MainWindowViewModelDuplicate 8 tests
    â”œâ”€â”€ Tier 1: 4 tests (command availability, statistics)
    â””â”€â”€ Tier 2: 4 tests (detection integration)

Cloud Integration (Phase 2):
â””â”€â”€ Implicit in FileScanner tests (Cloud detection verified)
```

---

## ðŸ§ª Test File Structure

### Tier 1: Unit Tests (Fast, Mocked)
**Location:** `FileVault.Tests/Services/[Feature]Tests.cs` or `FileVault.Tests/UI/[Feature]Tier1Tests`

**Pattern:**
```csharp
public class DuplicateDetectionServiceTests
{
    private readonly IDuplicateDetectionService _service;
    private readonly Mock<IDependency> _mockDependency;

    public DuplicateDetectionServiceTests()
    {
        _mockDependency = new Mock<IDependency>();
        _service = new DuplicateDetectionService(_mockDependency.Object);
    }

    [Fact]
    public void MethodName_Condition_ExpectedResult()
    {
        // Arrange
        var input = ...;

        // Act
        var result = _service.MethodAsync(input);

        // Assert
        Assert.Equal(expected, result);
    }
}
```

**Characteristics:**
- All dependencies mocked
- Single method under test
- <100ms execution
- High test count (5-7 per service)

### Tier 2: Integration Tests (Medium Speed, In-Memory DB)
**Location:** Same file as Tier 1, separate class or method group

**Pattern:**
```csharp
public class DuplicateDetectionServiceIntegrationTests : IAsyncLifetime
{
    private FileVaultContext _dbContext;
    private IDuplicateDetectionService _service;

    public async Task InitializeAsync()
    {
        var options = new DbContextOptionsBuilder<FileVaultContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _dbContext = new FileVaultContext(options);
        await _dbContext.Database.EnsureCreatedAsync();

        _service = new DuplicateDetectionService(_dbContext);
    }

    public async Task DisposeAsync()
    {
        if (_dbContext != null)
        {
            await _dbContext.Database.EnsureDeletedAsync();
            await _dbContext.DisposeAsync();
        }
    }

    [Fact]
    public async Task MethodAsync_WithRealServices_PersistsToDatabase()
    {
        // Arrange
        var input = ...;

        // Act
        var result = await _service.MethodAsync(input);

        // Assert
        var persisted = await _dbContext.Set<Entity>().FirstOrDefaultAsync();
        Assert.NotNull(persisted);
    }
}
```

**Characteristics:**
- Real service, in-memory database
- Tests cross-layer integration
- 100ms-1s execution
- Fewer tests (3-5 per service)

### Tier 3: End-to-End Tests (Slow, Real Components)
**Location:** Same file, separate class

**Pattern:**
```csharp
public class [Feature]E2ETests : IAsyncLifetime
{
    private FileScanner _realFileScanner;
    private FileVaultContext _dbContext;
    private IFileEntryRepository _fileEntryRepository;
    private string _testDirectory;

    public async Task InitializeAsync()
    {
        // Create real temp directory
        _testDirectory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(_testDirectory);

        // Create real services and in-memory DB
        _realFileScanner = new FileScanner();
        var options = new DbContextOptionsBuilder<FileVaultContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _dbContext = new FileVaultContext(options);
        await _dbContext.Database.EnsureCreatedAsync();
        _fileEntryRepository = new FileEntryRepository(_dbContext);
    }

    [Fact]
    public async Task EndToEnd_CompleteWorkflow_SucceedsWithoutErrors()
    {
        // Create test files in real temp directory
        File.WriteAllText(Path.Combine(_testDirectory, "file1.txt"), "content");

        // Scan with real service
        var files = await _realFileScanner.ScanAsync(_testDirectory);

        // Persist with real repository
        await _fileEntryRepository.AddRangeAsync(files);

        // Verify
        var all = await _fileEntryRepository.GetAllAsync();
        Assert.NotEmpty(all);
    }
}
```

**Characteristics:**
- All real components (services, repositories, file system)
- In-memory DB for isolation
- Complete workflow testing
- 500ms-5s execution
- Few tests (3-5 per feature)

---

## ðŸ“‹ Test Naming Convention

**Format:** `T##_{Subject}_{Condition}_{Expected}`

### Examples

**Tier 1 (Unit):**
- `T01_DetectDuplicates_EmptyCollection_ReturnsEmpty`
- `T02_CalculateFileHash_SameFile_ProducesSameHash`
- `T03_CalculateFileHash_DifferentFiles_ProduceDifferentHashes`
- `T04_DetectDuplicates_TwoIdenticalFiles_ReturnsDuplicate`

**Tier 2 (Integration):**
- `T05_StartScanAsync_WithValidFiles_SavesFilesToDatabase`
- `T06_DetectDuplicates_WithServiceIntegration_PersistsResults`

**Tier 3 (E2E):**
- `T07_EndToEnd_ScanDirectory_FindsAllFiles`
- `T08_EndToEnd_ScanAndDetect_CompleteWorkflow`

---

## ðŸ”§ Test Utilities & Helpers

### Mock Setup Patterns

```csharp
// Mock IFileScanner
var mockFileScanner = new Mock<IFileScanner>();
mockFileScanner
    .Setup(fs => fs.ScanAsync(It.IsAny<string>(), It.IsAny<FileScannerOptions>(), 
                               It.IsAny<IProgress<ScanProgress>>(), It.IsAny<CancellationToken>()))
    .ReturnsAsync(new List<FileEntry> { /* test files */ });

// Mock IDuplicateDetectionService
var mockDupService = new Mock<IDuplicateDetectionService>();
mockDupService
    .Setup(s => s.DetectDuplicatesAsync(It.IsAny<IEnumerable<FileEntry>>(), 
                                        It.IsAny<DuplicateDetectionOptions>(), 
                                        It.IsAny<IProgress<int>>(), It.IsAny<CancellationToken>()))
    .ReturnsAsync(new List<DuplicateGroup>());
```

### Test Data Builders

```csharp
// Create test FileEntry
private FileEntry CreateFileEntry(string fileName, long sizeBytes = 100)
{
    return new FileEntry
    {
        FileName = fileName,
        FullPath = Path.Combine(_testDirectory, fileName),
        SizeBytes = sizeBytes,
        DirectoryPath = _testDirectory,
        LastModified = DateTime.UtcNow
    };
}

// Create test files on disk
private List<FileEntry> CreateIdenticalFiles(int count, string content)
{
    var files = new List<FileEntry>();
    for (int i = 0; i < count; i++)
    {
        var path = Path.Combine(_testDirectory, $"file{i}.txt");
        File.WriteAllText(path, content);
        files.Add(CreateFileEntry($"file{i}.txt", content.Length));
    }
    return files;
}
```

---

## ðŸŽ¯ Test Coverage by Feature

### Phase 1: Data Layer âœ… (23 tests)
```
FileEntry Model:
â”œâ”€â”€ T01-T05: Repository CRUD operations
â”œâ”€â”€ T06-T09: Query operations (by ID, all, by path)
â””â”€â”€ T10-T12: Relationship handling

ScanJob Model:
â”œâ”€â”€ T13-T17: Repository CRUD operations
â”œâ”€â”€ T18-T23: Query operations (status, latest, by path)
```

### Phase 2: FileScanner Service âœ… (Tested in Phase 3)
```
Covered implicitly in:
â”œâ”€â”€ MainWindowViewModelTier2Tests (StartScanAsync)
â”œâ”€â”€ MainWindowViewModelTier3Tests (EndToEnd_ScanDirectory)
â””â”€â”€ DuplicateDetectionServiceTests (File access verification)

Key Behaviors:
â”œâ”€â”€ Recursive directory traversal
â”œâ”€â”€ Cloud file detection (OneDrive, GoogleDrive)
â”œâ”€â”€ Progress reporting
â””â”€â”€ Cancellation token support
```

### Phase 3: MainWindowViewModel âœ… (30 tests)
```
Tier 1 - Unit Tests (12):
â”œâ”€â”€ T01-T04: Constructor validation & initialization
â”œâ”€â”€ T05-T10: Property binding notifications
â””â”€â”€ T11-T12: Command availability logic

Tier 2 - Integration Tests (5):
â”œâ”€â”€ T13: StartScanAsync with valid files
â”œâ”€â”€ T14: Scan creates ScanJob record
â”œâ”€â”€ T15: OnScanProgress updates properties
â””â”€â”€ T16-T17: Error handling scenarios

Tier 3 - E2E Tests (3):
â”œâ”€â”€ T18: EndToEnd_ScanDirectory
â”œâ”€â”€ T19: EndToEnd_MultipleSessions
â””â”€â”€ T20: EndToEnd_ProgressReporting
```

### Phase 4A: Duplicate Detection âœ… (27 tests)

**DuplicateDetectionService (19 tests):**
```
Tier 1 - Core Algorithms (10):
â”œâ”€â”€ T01: Empty collection returns empty
â”œâ”€â”€ T02: Single file returns empty
â”œâ”€â”€ T03: Different sizes returns empty
â”œâ”€â”€ T04: Same size, different content returns empty
â”œâ”€â”€ T05: Two identical files returns duplicate
â”œâ”€â”€ T06: Three identical files returns single group
â”œâ”€â”€ T07: Multiple groups detected correctly
â”œâ”€â”€ T08: Inaccessible files skipped gracefully
â”œâ”€â”€ T09: Same file hashing produces same hash
â””â”€â”€ T10: Different files produce different hashes

Tier 2 - Features (3):
â”œâ”€â”€ T11: Progress reported during detection
â”œâ”€â”€ T12: Cancellation token respected
â””â”€â”€ T13: Non-existent file throws exception

Tier 3 - Statistics (3):
â”œâ”€â”€ T14: Empty groups return zero statistics
â”œâ”€â”€ T15: Valid groups calculate correct stats
â””â”€â”€ T16: Formatted wasted space displays correctly
```

**MainWindowViewModelDuplicate (8 tests):**
```
Tier 1 - Command Logic (4):
â”œâ”€â”€ T01: DetectDuplicatesCommand disabled with no files
â”œâ”€â”€ T02: DetectDuplicatesCommand enabled with files
â”œâ”€â”€ T03: TotalDuplicateGroups property updates
â””â”€â”€ T04: DuplicateGroups collection populated

Tier 2 - Integration (4):
â”œâ”€â”€ T05: Detection shows status message
â”œâ”€â”€ T06: Statistics displayed correctly
â”œâ”€â”€ T07: Advanced options toggle works
â””â”€â”€ T08: File open service integration
```

---

## ðŸ“ˆ Coverage Targets

### By Layer
| Layer | Target | Current | Gap |
|-------|--------|---------|-----|
| Desktop (ViewModel) | 30+ tests | 38 | âœ… Exceeded |
| Core (Services) | 20+ tests | 22 | âœ… Exceeded |
| Data (Repositories) | 10+ tests | 22 | âœ… Exceeded |
| **Total** | **60+ tests** | **81** | **âœ… 35% Above Target** |

### By Tier
| Tier | Purpose | Min Tests | Current |
|------|---------|-----------|---------|
| Tier 1 (Unit) | Fast validation | 30+ | 45+ âœ… |
| Tier 2 (Integration) | Service interaction | 15+ | 20+ âœ… |
| Tier 3 (E2E) | Complete workflows | 10+ | 15+ âœ… |

---

## ðŸš€ Adding Tests for New Features

### Checklist for Each Feature

1. **Tier 1: Create unit tests**
   - Write 5-7 tests with mocked dependencies
   - Test happy path + error conditions
   - Verify null handling and validation
   - Run: `dotnet test --filter "Tier1"`

2. **Tier 2: Create integration tests**
   - Write 3-5 tests with in-memory database
   - Setup and teardown real services
   - Test database persistence
   - Run: `dotnet test --filter "Integration"`

3. **Tier 3: Create E2E tests**
   - Write 3-5 tests with real file system
   - Create test files/directories
   - Test complete workflows
   - Run: `dotnet test --filter "E2E"`

4. **Verify Coverage**
   ```powershell
   dotnet build
   dotnet test
   # All tests should pass with 100% success rate
   ```

5. **Update This Document**
   - Add feature to coverage table
   - Update test counts
   - Note any new patterns used

---

## ðŸ” Test Execution Commands

```powershell
# Run all tests
dotnet test

# Run specific test class
dotnet test --filter "ClassName=DuplicateDetectionServiceTests"

# Run specific tier
dotnet test --filter "Tier1"

# Run with verbose output
dotnet test -v detailed

# Run with code coverage (requires ReportGenerator)
dotnet test /p:CollectCoverage=true /p:CoverageFormat=opencover
```

---

## âœ… Quality Checklist (Before Committing Tests)

- [ ] All tests pass: `dotnet test` shows 100%
- [ ] Build clean: `dotnet build` shows 0 errors, 0 warnings
- [ ] Test naming: Follows `T##_Subject_Condition_Expected` pattern
- [ ] Comments: Each test class has summary; each test has 1-line comment
- [ ] Isolation: Each test can run independently
- [ ] Cleanup: IDisposable/IAsyncLifetime properly implemented
- [ ] Mocking: Only external dependencies mocked; internal deps real
- [ ] Assertions: Each test has 1+ Assert statements
- [ ] Coverage: Feature has 15+ tests (service) or 20+ (ViewModel)
- [ ] Documentation updated: testing.md reflects new tests

---

## ðŸ“š References

- **AI_Specification.md** â€” Architecture and design overview
- **copilot-instructions.md** â€” Memory and performance rules
- **AI_spec.md** â€” Code generation standards (deprecated, use AI_Specification.md)

---

**Maintained By:** AI Assistant + Development Team  
**Last Updated:** May 2025  
**Status:** Current & Active âœ…  
**Test Pass Rate:** 81/81 (100%)

