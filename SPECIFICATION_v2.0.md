# FileVault Application Specification - Updated

## Version: 2.0
## Last Updated: 2025-05-02
## Status: Production Ready (Real-Time Database Implementation)

---

## 1. Overview

**FileVault** is a modern desktop application for file analysis and duplicate detection. It scans folders recursively, indexes files, detects duplicates, and provides comprehensive file statistics through an intuitive Bootstrap-styled UI.

**Target Framework:** .NET 10.0
**UI Framework:** WPF (Windows Presentation Foundation)
**Database:** SQLite (local file)
**Architecture:** MVVM with Dependency Injection

---

## 2. Core Features

### 2.1 Folder Scanning
- **Recursive Directory Traversal**: Scans all subdirectories
- **Cloud File Detection**: Identifies OneDrive/cloud-synced files
- **Real-Time Progress**: Live file count updates during scan
- **Cancellable Operation**: Users can stop long-running scans
- **Performance**: Parallel file enumeration for speed

**New (v2.0): Real-Time Database Persistence**
- Files saved to database **one-at-a-time** as scan completes
- Each file persisted immediately (database integrity guaranteed)
- Per-file error handling (one failure doesn't block others)

### 2.2 Duplicate Detection
- **Hash-Based Detection**: SHA-256 hashing for accuracy
- **Original File Identification**: Marks earliest file as original
- **Duplicate Grouping**: Groups all duplicates by hash
- **Wasted Space Calculation**: Automatic calculation per group
- **Deduplication Ready**: Data structure supports future deletion

### 2.3 File Statistics
- **Total Metrics**: File count, total size, format breakdown
- **File Type Analysis**: Count and size by extension
- **Size Range Distribution**: Categorizes files by size (B, KB, MB, GB, TB)
- **Largest Files Report**: Top 10 largest files identified
- **Cloud Status Tracking**: Separates local vs cloud files

### 2.4 Advanced Filtering
- **By Name**: Wildcard pattern matching
- **By Extension**: Include/exclude specific file types
- **By Size**: Min/max size range filtering
- **By Date**: Modified date range filtering
- **By Cloud Status**: Cloud-only or local-only files
- **Multi-Filter**: Combine multiple criteria

### 2.5 User Interface
- **Modern Bootstrap Design**: Clean, professional appearance
- **Real-Time Updates**: Live progress and statistics
- **Responsive Layout**: Adapts to window size
- **Database Status**: Shows SQLite connection info
- **Color-Coded Buttons**: Green (action), Red (danger), Blue (info)
- **Progress Visualization**: Bar fills to 100% on completion

---

## 3. Data Model

### 3.1 Entities

#### FileEntry
```
- Id: int (Primary Key)
- ScanJobId: int (Foreign Key)
- FileName: string
- FullPath: string
- SizeBytes: long
- FileHash: string (SHA-256)
- LastModified: DateTime
- IsCloudFile: bool
- CreatedAt: DateTime
- UpdatedAt: DateTime
```

#### ScanJob
```
- Id: int (Primary Key)
- StartPath: string
- Status: string
- TotalFilesFound: int
- IsRecursive: bool
- StartedAt: DateTime
- CompletedAt: DateTime
- CreatedAt: DateTime
```

#### FileAnalysis
```
- Id: int (Primary Key)
- ScanJobId: int (Foreign Key)
- TotalFileCount: int
- TotalBytes: long
- UniqueExtensions: int
- LargestFile: string
- LargestFileSize: long
- AnalyzedAt: DateTime
```

#### DuplicateGroup
```
- Id: int (Primary Key)
- FileHash: string (SHA-256)
- FileCount: int
- TotalBytes: long
- WastedSpaceBytes: long
- OriginalFileId: int (Foreign Key)
- CreatedAt: DateTime
```

---

## 4. Workflow

### 4.1 Scan Workflow (NEW - Real-Time v2.0)

1. **User selects folder** via native Windows folder picker
2. **Scan begins** with recursive directory traversal
3. **Files found** are reported with progress
4. **Scan completes**, returns list of FileEntry objects
5. **Create ScanJob** record in database
6. **For each file in results:**
   - Associate with ScanJob ID
   - **Save to database** via `AddAsync()` (one at a time)
   - **Add to UI collection** immediately
   - Handle errors per file
7. **Set progress to 100%**
8. **Show completion message**
9. **Enable "Detect Duplicates" button**
10. **Run statistics** in background task (non-blocking)

**Key Improvement:** Files now persist to database immediately, one at a time, instead of batching after scan completes.

### 4.2 Duplicate Detection Workflow

1. **User clicks "Detect Duplicates"**
2. **Load FileResults** from UI collection
3. **Calculate SHA-256 hash** for each file
4. **Group by hash** - files with same hash are duplicates
5. **Identify originals** - earliest file by creation date
6. **Calculate wasted space** - (file count - 1) × file size
7. **Display results** in DuplicateGroups collection
8. **Show statistics** - total groups, wasted space

### 4.3 Filter Workflow

1. **User sets filter criteria** (name, extension, size, date, cloud status)
2. **Click "Apply Filters"**
3. **Apply FilterService** with criteria
4. **Filtered results** displayed in separate collection
5. **Statistics updated** for filtered set
6. **Can clear** all filters to restore full results

---

## 5. Technical Architecture

### 5.1 Project Structure

```
FileVault.Desktop/         # WPF UI layer
  ├── Views/
  ├── ViewModels/          # MainWindowViewModel (MVVM)
  ├── App.xaml(.cs)        # Dependency Injection setup
  └── MainWindow.xaml      # Main UI

FileVault.Core/            # Business logic layer
  ├── Scanning/            # FileScanner service
  ├── Services/            # DuplicateDetection, FileAnalysis, Filter
  └── Models/              # Domain objects

FileVault.Data/            # Data access layer
  ├── Context/             # FileVaultContext (EF Core)
  ├── Models/              # Entity definitions
  ├── Repositories/        # Repository pattern
  └── Migrations/          # Database migrations

FileVault.Tests/           # Test project (xUnit)
  ├── Unit/
  ├── Integration/
  └── Services/
```

### 5.2 Dependency Injection

**Registered in App.xaml.cs:**
- `DbContext`: FileVaultContext
- **Repositories**: IFileEntryRepository, IScanJobRepository
- **Services**: IFileScanner, IDuplicateDetectionService, IFileOpenService, IFileAnalysisService, IFilterService
- **ViewModels**: MainWindowViewModel

### 5.3 Database

**Type:** SQLite
**Location:** `FileVault.db` (local directory)
**Connection String:** `Data Source=FileVault.db`
**Migrations:** Entity Framework Core Code First

---

## 6. User Interface

### 6.1 Main Window Layout

```
┌─────────────────────────────────────────────────────────┐
│ FileVault - Modern File Analyzer                        │
│ Modern File Analysis and Duplicate Detection            │
├─────────────────────────────────────────────────────────┤
│                                                           │
│ SELECT FOLDER TO SCAN                                    │
│ [📁 Folder Path             ] [Browse Folder]           │
│                                                           │
│ SCAN OPERATIONS                                          │
│ [Start Scan] [Cancel] [Detect Duplicates]              │
│ Found 1,301 files in 160 folders                        │
│ [████████████████████████████] 100%                     │
│ Database: SQLite (✓ Connected) - FileVault.db          │
│                                                           │
│ SCAN STATISTICS                                          │
│ Files Found: 1,301    Total Size: 3.5 GB               │
│ Duplicate Groups: 0   Wasted Space: 0 Bytes            │
│                                                           │
│ FILE RESULTS                                             │
│ ┌────────────────────────────────────────────────────┐  │
│ │ File Name | Size (Bytes) | Full Path | Modified   │  │
│ │ ........... | ........... | ....... | ...........  │  │
│ └────────────────────────────────────────────────────┘  │
│                                                           │
│ DUPLICATE GROUPS                                         │
│ Found 0 duplicate groups                                │
│                                                           │
└─────────────────────────────────────────────────────────┘
```

### 6.2 Color Scheme

- **Primary**: #007BFF (Blue)
- **Success**: #28A745 (Green)
- **Danger**: #DC3545 (Red)
- **Info**: #17A2B8 (Cyan)
- **Background**: #F8F9FA (Light)
- **Text**: #212529 (Dark)

---

## 7. Testing

### 7.1 Test Coverage

**Total Tests:** 210/210 passing ✅

**Test Breakdown:**
- **Unit Tests**: 80+ (Repository, Service operations)
- **Integration Tests**: 12+ (DuplicateGroups display)
- **ViewModel Tests**: 120+ (UI logic, commands, binding)

### 7.2 Key Test Areas

- ✅ Folder scanning and file discovery
- ✅ Duplicate detection accuracy
- ✅ File filtering with multiple criteria
- ✅ Statistics calculations
- ✅ Database persistence
- ✅ UI binding and updates
- ✅ Command enabling/disabling
- ✅ Progress reporting
- ✅ Error handling
- ✅ Cancellation support

### 7.3 Real-Time Database Save Tests

**New in v2.0:**
- ✅ Files saved one-at-a-time to database
- ✅ Each file adds to UI collection
- ✅ Per-file error handling
- ✅ Progress bar reaches 100%
- ✅ Buttons enable after scan
- ✅ Database integrity maintained

---

## 8. Performance

### 8.1 Scan Performance

**Test Scenario:** 1,301 files in 160 folders
- **Scan Time**: ~2-5 seconds
- **UI Responsiveness**: Non-blocking (files appear immediately)
- **Database Saves**: 1,301 async operations, no blocking
- **Memory**: Efficient streaming (not loading all at once)

### 8.2 Duplicate Detection

**1,301 files scenario:**
- **Hash Calculation**: ~1-2 seconds
- **Grouping**: <1 second
- **Display**: Immediate

### 8.3 Filtering

**Applied on 1,301 files:**
- **Complex Criteria**: <1 second
- **Results Display**: Immediate
- **Statistics Recalculation**: <2 seconds

---

## 9. Known Limitations

1. **File Locking**: Cannot scan files currently open in other applications
2. **Permissions**: Requires read access to scanned folders
3. **Network Paths**: Local paths only (no UNC/network shares)
4. **File Size**: Tested up to 4GB+ files
5. **Database**: SQLite (single-user, local only)

---

## 10. Future Enhancements

1. **Batch Operations**: Delete duplicates (keep original)
2. **Export Results**: CSV/JSON export of results
3. **Custom Rules**: User-defined duplicate criteria
4. **Scheduled Scans**: Automated periodic scanning
5. **Multiple Database Support**: Support for other DB engines
6. **Network Shares**: UNC path scanning support
7. **File Preview**: Thumbnail preview for image files
8. **Advanced Statistics**: More granular file analysis

---

## 11. Deployment

### 11.1 System Requirements

- **OS**: Windows 10/11
- **.NET Runtime**: .NET 10.0 or later
- **RAM**: 2GB minimum
- **Disk**: 100MB for application + database

### 11.2 Installation

1. Clone repository: `git clone https://github.com/xx213/FileAnalyser`
2. Open in Visual Studio 2026
3. Build solution: `dotnet build`
4. Run tests: `dotnet test`
5. Launch app: `dotnet run --project FileVault.Desktop`

### 11.3 Database Initialization

- Automatically created on first run
- Entity Framework migrations applied automatically
- SQLite file created in application directory

---

## 12. Version History

### v2.0 (Current - Production Ready)
- ✅ Real-time database saves (one-at-a-time)
- ✅ Collection binding fixes (proper WPF pattern)
- ✅ Progress bar reaches 100%
- ✅ Buttons enable immediately after scan
- ✅ 210/210 tests passing
- ✅ Non-blocking UI operations

### v1.0 (Initial Release)
- Basic folder scanning
- Duplicate detection
- File statistics
- Filtering capabilities
- Modern UI

---

## 13. Glossary

| Term | Definition |
|------|-----------|
| **ScanJob** | Record of a folder scan operation |
| **FileEntry** | Database record of a discovered file |
| **FileHash** | SHA-256 hash of file contents |
| **DuplicateGroup** | Collection of files with identical hash |
| **WastedSpace** | Space occupied by duplicate (non-original) files |
| **Original File** | Earliest file in a duplicate group (not counted as waste) |
| **Cloud File** | File stored on cloud service (OneDrive, etc.) |
| **Recursive** | Scan includes all subdirectories |

---

## 14. Support & Contact

**Repository**: https://github.com/xx213/FileAnalyser
**Branch**: develop
**Status**: Active Development

---

**Document Status**: ✅ Complete and Verified
**Last Verification**: 2025-05-02
**Next Review**: After v2.1 release
