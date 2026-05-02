# FileAnalyser - AI Development Specification (Solution-Wide)

**Version:** 1.0  
**Last Updated:** May 2025  
**Status:** Active Development - Phase 4  
**Project:** FileAnalyser (WPF Desktop Application)

---

## 🎯 Solution Overview

FileAnalyser is a **file discovery and analysis tool** for Windows, built with .NET 10 WPF. It scans directories recursively, detects duplicate files, generates statistics, and provides advanced filtering capabilities. The application uses a modern **4-layer architecture** with MVVM UI pattern, in-memory caching, and SQLite persistence.

### Architecture Layers
```
┌─────────────────────────────────┐
│ FileVault.Desktop (WPF MVVM UI) │ ← User-facing views & commands
├─────────────────────────────────┤
│ FileVault.Core (Business Logic) │ ← Services, algorithms, models
├─────────────────────────────────┤
│ FileVault.Data (Data Access)    │ ← Repositories, EF Core, migrations
├─────────────────────────────────┤
│ SQLite Database                 │ ← Local file-based persistence
└─────────────────────────────────┘
```

**Rule:** No upward dependencies. Desktop depends on Core, Core depends on Data, Data depends on nothing application-specific.

---

## 🧪 Testing Philosophy (3-Tier Strategy)

All features are tested across 3 tiers:

### **Tier 1: Unit Tests** (Fast, Mocked)
- Location: `FileVault.Tests/Services/`, `FileVault.Tests/UI/`
- Pattern: Single method, all dependencies mocked
- Speed: <100ms per test
- Example: `DuplicateDetectionServiceTests.cs`

### **Tier 2: Integration Tests** (Medium, Real Services)
- Location: Same test file, `*IntegrationTests` class
- Pattern: Real services + in-memory database
- Speed: 100ms-1s per test
- Example: `MainWindowViewModelTier2Tests`

### **Tier 3: End-to-End Tests** (Slow, Real Components)
- Location: Same test file, `*E2ETests` or `*Tier3Tests` class
- Pattern: Complete workflows from UI to database
- Speed: 500ms-5s per test
- Example: `MainWindowViewModelTier3Tests`

### Test Requirements Per Feature Type
| Type | Minimum Tests | Tier 1 | Tier 2 | Tier 3 |
|------|---------------|--------|--------|--------|
| Service | 15-20 | 7-10 | 4-5 | 3-5 |
| ViewModel | 20-30 | 10-12 | 7-10 | 3-8 |
| Repository | 10-15 | 5-7 | 3-5 | - |

**Target:** 85%+ line coverage, 100% test pass rate

---

## 🏗️ Core Architectural Concepts

### **4-Layer Design Pattern**
Each layer is independently testable and has a single responsibility:

1. **FileVault.Desktop** (UI Layer)
   - MVVM pattern with `INotifyPropertyChanged`
   - Commands via `RelayCommand` class
   - All services injected via constructor
   - No database access (goes through Core services)

2. **FileVault.Core** (Business Logic Layer)
   - Services: `IFileScanner`, `IDuplicateDetectionService`, `IFileOpenService`, `IFileAnalysisService`
   - Models: `FileScannerOptions`, `DuplicateDetectionOptions`, `DuplicateGroup`, `DuplicateStatistics`
   - Algorithms: MD5/SHA1 hashing, quick-hash, similarity matching, statistics calculation
   - No UI references (platform-agnostic code)
   - No direct database access (uses repositories)

3. **FileVault.Data** (Data Access Layer)
   - EF Core DbContext: `FileVaultContext`
   - Repositories: `IFileEntryRepository`, `IScanJobRepository`
   - Entities: `FileEntry`, `ScanJob`, `FileAnalysis`
   - Migrations and schema management
   - No business logic (just CRUD + queries)

4. **SQLite Database**
   - Local file-based persistence
   - Schema: FileEntries, ScanJobs, FileAnalyses
   - One-to-many relationships (ScanJob → FileEntries → Analyses)

### **Key Design Decisions**
- **Dependency Injection (DI):** All services registered in `App.xaml.cs` using `IServiceProvider`
- **Async-First:** All I/O operations (`FileScanner.ScanAsync`, `Repository.GetAsync`) are fully async
- **Null Safety:** C# nullable reference types enabled; `ArgumentNullException` for constructor validation
- **Error Handling:** Specific exceptions (`FileNotFoundException`, `UnauthorizedAccessException`); errors propagate to ViewModel status messages
- **Testing:** Moq for mocking, xUnit for assertions, in-memory DB for integration tests

---

## 📊 Current Project Status

### Completed Features
✅ **Phase 1:** Data Layer (12 tests)
- Models (FileEntry, ScanJob, FileAnalysis)
- Repositories (FileEntryRepository, ScanJobRepository)
- DbContext and migrations

✅ **Phase 2:** Business Logic (13 tests)
- FileScanner service with recursive directory traversal
- Cloud file detection (OneDrive, GoogleDrive, etc.)
- Progress reporting via `IProgress<ScanProgress>`

✅ **Phase 3:** Desktop UI (42 tests)
- MainWindowViewModel with MVVM pattern
- MainWindow.xaml with professional styling
- Dependency injection setup
- Commands: SelectFolder, StartScan, CancelScan
- ObservableCollections for UI binding

✅ **Phase 4A:** Duplicate Detection (27 tests)
- IDuplicateDetectionService with 3 detection methods
- DuplicateDetectionOptions for advanced filtering
- Quick-hash and similarity matching algorithms
- IFileOpenService for file operations
- Advanced options toggle command

✅ **Phase 4B:** File Statistics Service (40 tests) - NEW ✅
- IFileAnalysisService with 5 core methods
- FileStatistics model (total, average, median, cloud tracking)
- FileTypeStatistics breakdown by extension
- SizeRangeStatistics (categorization: <1MB, 1-10MB, etc.)
- Largest files list (top 10)
- MainWindowViewModel.AnalyzeStatisticsAsync() integration
- ShowAdvancedStatistics toggle command
- Progress reporting and cancellation support

### In Progress
⏳ **Phase 4C:** Search/Filter (NEXT)
- IFilterService with 7 filtering methods
- FilterCriteria model with validation and composition
- Search by filename with wildcard patterns (*.txt, file?)
- Filter by file size (min/max range)
- Filter by date modified (from/to range)
- Filter by file extension (include/exclude modes)
- Filter by cloud status (cloud-only or local-only)
- Filter by disk status (on-disk vs not-on-disk)
- MainWindowViewModel filter properties and commands
- ApplyFiltersAsync() with progress reporting
- ClearFilters() for resetting all active filters
- FilterSummary showing filter statistics
- AND-logic for multiple simultaneous filters

### In Progress
? **Phase 5:** Performance Optimization (NEXT)
- Multi-threading for large directory scans
- Caching strategies for repeated operations
- UI responsiveness improvements

### Future Phases
- Phase 6: Cloud integration details
- Phase 7: Advanced features (file preview, export)

### Future Phases
- Phase 5: Performance optimization (multi-threading, caching)
- Phase 6: Cloud integration details
- Phase 7: Advanced features (file preview, export)

---

## 🔑 Key Files & Responsibilities

### Desktop Layer
| File | Responsibility |
|------|-----------------|
| `MainWindowViewModel.cs` | Coordinates UI logic; exposes commands/properties for binding |
| `MainWindow.xaml` | Layout and styling for main application window |
| `RelayCommand.cs` (nested) | ICommand implementation for binding to buttons/menus |
| `BoolToColorConverter.cs` | Value converter for cloud/local status display |
| `App.xaml.cs` | DI container setup and application lifecycle |

### Core Layer
| File | Responsibility |
|------|-----------------|
| `IFileScanner.cs` | Contract for recursive directory scanning |
| `FileScanner.cs` | Implements file discovery with progress reporting |
| `IDuplicateDetectionService.cs` | Contract for duplicate detection algorithms |
| `DuplicateDetectionService.cs` | MD5/SHA1 hashing, quick-hash, similarity matching |
| `DuplicateDetectionOptions.cs` | Configuration for detection strategy |
| `IFileOpenService.cs` | Contract for file operations (open, explore folder) |
| `FileOpenService.cs` | Windows-specific file/folder operations |
| `IFileAnalysisService.cs` | Contract for file statistics and analysis |
| `FileAnalysisService.cs` | Statistics calculations, formatting, size ranges |
| `ScanProgress.cs` | Progress event data |
| `FileScannerOptions.cs` | Configuration for scan behavior |

### Data Layer
| File | Responsibility |
|------|-----------------|
| `FileVaultContext.cs` | EF Core DbContext; entity mapping and migrations |
| `FileEntryRepository.cs` | CRUD for FileEntry; queries by path, scan job, etc. |
| `ScanJobRepository.cs` | CRUD for ScanJob; queries for status, latest scans |
| `Models/*.cs` | Entity definitions (FileEntry, ScanJob, FileAnalysis) |

### Test Layer
| File | Responsibility |
|------|-----------------|
| `DuplicateDetectionServiceTests.cs` | 19 unit tests for duplicate detection algorithms |
| `FileAnalysisServiceTests.cs` | 25 unit tests for statistics and analysis |
| `MainWindowViewModelTests.cs` | 42 unit + integration + E2E tests for ViewModel |
| `MainWindowViewModelDuplicateTests.cs` | 8 tests for duplicate feature integration |
| `MainWindowViewModelStatisticsTests.cs` | 15 tests for statistics feature integration |
| `FileEntryRepositoryTests.cs` | 10 unit tests for data access |
| `ScanJobRepositoryTests.cs` | 12 unit tests for scan job queries |

---

## 🧬 Domain Model Overview

### FileEntry
```csharp
Represents a discovered file
- Id: Unique identifier
- FileName: Display name (e.g., "document.pdf")
- FullPath: Complete file path
- FileType: Extension (e.g., ".pdf")
- SizeBytes: File size in bytes
- IsCloudFile: Boolean (OneDrive, GoogleDrive, etc.)
- CloudProvider: String (e.g., "OneDrive", "GoogleDrive")
- IsOnDisk: Boolean (physically present on disk)
- ScanJobId: Foreign key to ScanJob
```

### ScanJob
```csharp
Represents a single scan operation
- Id: Unique identifier
- StartPath: Root directory scanned
- Status: "Running" | "Completed" | "Failed" | "Cancelled"
- TotalFilesFound: Count of discovered files
- IsRecursive: Boolean (scan subdirectories)
- CreatedAt: Scan start timestamp
- CompletedAt: Scan end timestamp (nullable)
- FileEntries: Navigation to discovered files
```

### DuplicateGroup
```csharp
Represents a set of identical files
- FileHash: MD5/SHA1 hash of content
- FileSizeBytes: Size of each file in group
- Files: List<FileEntry> that are duplicates
- DuplicateCount: Count minus 1 (excluding original)
- WastedSpaceBytes: Space used by duplicates only
```

---

## 🎯 Quality Gates (Before Each Commit)

| Gate | Requirement | Tool |
|------|-------------|------|
| **Build** | 0 errors, 0 warnings | `dotnet build` |
| **Tests** | 100% passing (all tiers) | `dotnet test` |
| **Coverage** | 85%+ lines covered | IDE analysis |
| **Comments** | All public APIs documented | Code review |
| **Naming** | Conventions followed | Code review |
| **Dependencies** | No circular refs | Architecture review |
| **Async** | No `.Result` or `.Wait()` | Code review |

---

## 📖 Naming Conventions

### C# Code
| Element | Convention | Example |
|---------|-----------|---------|
| Class | PascalCase | `DuplicateDetectionService` |
| Interface | IPascalCase | `IFileScanner` |
| Method | PascalCase | `DetectDuplicatesAsync()` |
| Property | PascalCase | `FolderPath` |
| Private Field | _camelCase | `_fileScanner` |
| Parameter | camelCase | `filePath` |
| Constant | UPPER_CASE | `MAX_FILE_SIZE` |

### Test Methods
**Pattern:** `T##_{Subject}_{Condition}_{ExpectedResult}`

Examples:
- `T01_DetectDuplicates_EmptyCollection_ReturnsEmpty`
- `T02_CalculateFileHash_SameFile_ProducesSameHash`
- `T03_OpenFile_ValidPath_LaunchesApplication`

---

## 🔄 Development Workflow

### For Every Feature Implementation
1. **Design** → Create specification in AiDocumentation-ProjectName/
2. **Implement** → Create interfaces, then implementations
3. **Test** → Tier 1 (unit) → Tier 2 (integration) → Tier 3 (E2E)
4. **Integrate** → Wire to ViewModel or consuming layer
5. **Verify** → `dotnet build` (0 errors) + `dotnet test` (100% pass)
6. **Document** → Update glossary, testing.md, AI_Specification.md
7. **Commit** → Display message, user commits

### Build & Test Checkpoints
- After each code file: `dotnet build`
- After test file: `dotnet test --filter "..."` for specific tests
- Before commit: `dotnet build && dotnet test` (all)

---

## 📚 Documentation Structure

### Solution-Wide (This Folder)
- **AI_Specification.md** (this file)
- **BA_Requirements.md** (functional/non-functional requirements)
- **Testing.md** (master test register with coverage dashboard)
- **AI_Glossary.md** (terminology: FileEntry, DuplicateGroup, etc.)
- **Versioning.md** (version schema and release cadence)
- **Installation_Guide.md** (build, run, test instructions)

### Per-Project Documentation
- **AiDocumentation-FileVault.Core/SD_Specification.md**
- **AiDocumentation-FileVault.Desktop/SD_Specification.md**
- **AiDocumentation-FileVault.Data/SD_Specification.md**
- Each project also has: Requirements.md, Initialisation.md, Testing.md

### Copilot Instructions
- **.github/copilot-instructions.md** (memory & performance guardrails)
- **AI_spec.md** (code generation standards) ← You are here
- **testing.md** (detailed testing guide)

---

## 🚀 Getting Started

**For Developers:**
1. Read `Installation_Guide.md` to set up locally
2. Read `BA_Requirements.md` for feature list
3. Read this file for architecture overview
4. Reference `AI_Glossary.md` for domain terms
5. Check `Testing.md` for test coverage status

**For AI Assistants:**
1. Read `.github/copilot-instructions.md` for memory rules
2. Read this file for architecture and domain
3. Read `AiDocumentation-[ProjectName]/` for specific project design
4. Reference `testing.md` for test patterns
5. Update this file as features are added

---

**Maintained By:** AI Assistant + Development Team  
**Last Review:** May 2025  
**Status:** Current & Active ✅


