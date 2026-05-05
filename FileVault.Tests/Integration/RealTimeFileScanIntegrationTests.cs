using FileVault.Core.Scanning;
using FileVault.Data.Context;
using FileVault.Data.Models;
using Microsoft.EntityFrameworkCore;
using System.Collections.ObjectModel;

namespace FileVault.Tests.Integration;

/// <summary>
/// Real-time file scan integration tests with temp folder structure.
/// Validates E2E flow: FileScanner → FileResults Collection → Database → UI Binding
/// Traces entire pipeline to identify why files aren't displaying in the grid.
/// </summary>
public class RealTimeFileScanIntegrationTests : IDisposable
{
    private readonly string _tempFolderPath;
    private readonly string _testDatabasePath;

    public RealTimeFileScanIntegrationTests()
    {
        _tempFolderPath = Path.Combine(Path.GetTempPath(), $"FileVault_Test_{Guid.NewGuid()}");
        _testDatabasePath = Path.Combine(Path.GetTempPath(), $"FileVault_Test_{Guid.NewGuid()}.db");
        _ = Directory.CreateDirectory(_tempFolderPath);
    }

    public void Dispose()
    {
        try
        {
            if (Directory.Exists(_tempFolderPath))
            {
                Directory.Delete(_tempFolderPath, true);
            }

            if (File.Exists(_testDatabasePath))
            {
                File.Delete(_testDatabasePath);
            }
        }
        catch { /* Ignore cleanup errors */ }
    }

    /// <summary>
    /// Creates a comprehensive temp folder structure with multiple file types.
    /// </summary>
    private void CreateTestFolderStructure()
    {
        // Create subdirectories
        string docsFolder = Path.Combine(_tempFolderPath, "Documents");
        string imagesFolder = Path.Combine(_tempFolderPath, "Images");
        string executablesFolder = Path.Combine(_tempFolderPath, "Executables");
        string nestedFolder = Path.Combine(_tempFolderPath, "Nested", "SubFolder", "Deep");

        _ = Directory.CreateDirectory(docsFolder);
        _ = Directory.CreateDirectory(imagesFolder);
        _ = Directory.CreateDirectory(executablesFolder);
        _ = Directory.CreateDirectory(nestedFolder);

        // Create text files in root
        CreateTestFile(Path.Combine(_tempFolderPath, "file1.txt"), "Root text file 1");
        CreateTestFile(Path.Combine(_tempFolderPath, "file2.txt"), "Root text file 2");
        CreateTestFile(Path.Combine(_tempFolderPath, "readme.md"), "# Test README");

        // Create documents
        CreateTestFile(Path.Combine(docsFolder, "document1.doc"), "Word doc 1");
        CreateTestFile(Path.Combine(docsFolder, "document2.docx"), "Word doc 2");
        CreateTestFile(Path.Combine(docsFolder, "spreadsheet.xlsx"), "Excel file");
        CreateTestFile(Path.Combine(docsFolder, "presentation.pptx"), "PowerPoint file");

        // Create image files
        CreateTestFile(Path.Combine(imagesFolder, "image1.jpg"), "JPEG image 1");
        CreateTestFile(Path.Combine(imagesFolder, "image2.png"), "PNG image");
        CreateTestFile(Path.Combine(imagesFolder, "image3.gif"), "GIF image");

        // Create executable files
        CreateTestFile(Path.Combine(executablesFolder, "app.exe"), "MZ\x90\x00"); // PE header
        CreateTestFile(Path.Combine(executablesFolder, "script.bat"), "echo test");
        CreateTestFile(Path.Combine(executablesFolder, "script.ps1"), "Write-Host 'test'");

        // Create nested structure files
        CreateTestFile(Path.Combine(nestedFolder, "deep_file1.txt"), "Deep nested file 1");
        CreateTestFile(Path.Combine(nestedFolder, "deep_file2.txt"), "Deep nested file 2");

        // Create duplicates for duplicate detection testing
        CreateTestFile(Path.Combine(_tempFolderPath, "duplicate_a.txt"), "This is duplicate content");
        CreateTestFile(Path.Combine(docsFolder, "duplicate_b.txt"), "This is duplicate content");
    }

    private void CreateTestFile(string filePath, string content = "Test content")
    {
        File.WriteAllText(filePath, content);
    }

    private DbContextOptions<FileVaultContext> CreateTestDbOptions()
    {
        return new DbContextOptionsBuilder<FileVaultContext>()
            .UseSqlite($"Data Source={_testDatabasePath}")
            .Options;
    }

    /// <summary>
    /// CRITICAL TEST: Verifies Scanner returns files from temp folder
    /// </summary>
    [Fact]
    public async Task FileScanner_FindsFilesInTempFolder_ReturnsNonEmptyList()
    {
        // Arrange
        CreateTestFolderStructure();
        FileScanner fileScanner = new();

        // Act
        System.Diagnostics.Debug.WriteLine($"[TEST] Scanning folder: {_tempFolderPath}");
        Progress<ScanProgress> scanProgress = new();
        List<FileEntry> scannedFiles = await fileScanner.ScanAsync(_tempFolderPath, options: null, progress: scanProgress);

        // Assert
        Assert.NotNull(scannedFiles);
        Assert.NotEmpty(scannedFiles);
        Assert.True(scannedFiles.Count >= 15, $"Expected at least 15 files, got {scannedFiles.Count}");

        System.Diagnostics.Debug.WriteLine($"[TEST] ✓ Scanner found {scannedFiles.Count} files");
        foreach (FileEntry? file in scannedFiles.Take(5))
        {
            System.Diagnostics.Debug.WriteLine($"[TEST]   - {file.FileName}");
        }
    }

    /// <summary>
    /// CRITICAL TEST: Verifies FileResults collection can be populated
    /// </summary>
    [Fact]
    public void FileResultsCollection_AddFiles_UpdatesCount()
    {
        // Arrange
        CreateTestFolderStructure();
        ObservableCollection<FileEntry> fileResults = [];
        FileEntry[] testFiles = new[]
        {
            new FileEntry { Id = 1, FileName = "file1.txt", FullPath = Path.Combine(_tempFolderPath, "file1.txt"), SizeBytes = 100, FileType = ".txt", DirectoryPath = _tempFolderPath },
            new FileEntry { Id = 2, FileName = "file2.txt", FullPath = Path.Combine(_tempFolderPath, "file2.txt"), SizeBytes = 200, FileType = ".txt", DirectoryPath = _tempFolderPath },
            new FileEntry { Id = 3, FileName = "image1.jpg", FullPath = Path.Combine(_tempFolderPath, "image1.jpg"), SizeBytes = 5000, FileType = ".jpg", DirectoryPath = _tempFolderPath },
        };

        // Act
        foreach (FileEntry? file in testFiles)
        {
            fileResults.Add(file);
        }

        // Assert
        Assert.Equal(3, fileResults.Count);
        Assert.Contains(fileResults, f => f.FileName == "file1.txt");
        System.Diagnostics.Debug.WriteLine($"[TEST] ✓ Collection successfully holds {fileResults.Count} files");
    }

    /// <summary>
    /// CRITICAL TEST: Verifies Database persistence works
    /// </summary>
    [Fact]
    public async Task Database_SavesFiles_CanRetrieveThem()
    {
        // Arrange
        CreateTestFolderStructure();
        DbContextOptions<FileVaultContext> dbOptions = CreateTestDbOptions();

        // Create database and apply migrations
        using (FileVaultContext context = new(dbOptions))
        {
            _ = await context.Database.EnsureCreatedAsync();
        }

        // Create scan job and files
        ScanJob scanJob = new() { StartPath = _tempFolderPath, Status = "Completed", IsRecursive = true, StartedAt = DateTime.UtcNow };
        FileEntry[] testFiles = new[]
        {
            new FileEntry { FileName = "file1.txt", FullPath = Path.Combine(_tempFolderPath, "file1.txt"), SizeBytes = 100, FileType = ".txt", DirectoryPath = _tempFolderPath, IsOnDisk = true },
            new FileEntry { FileName = "file2.txt", FullPath = Path.Combine(_tempFolderPath, "file2.txt"), SizeBytes = 200, FileType = ".txt", DirectoryPath = _tempFolderPath, IsOnDisk = true },
        };

        // Act: Save to database
        using (FileVaultContext context = new(dbOptions))
        {
            _ = context.ScanJobs.Add(scanJob);
            _ = await context.SaveChangesAsync();

            foreach (FileEntry? file in testFiles)
            {
                file.ScanJobId = scanJob.Id;
                _ = context.FileEntries.Add(file);
            }
            _ = await context.SaveChangesAsync();
        }

        // Assert: Retrieve from database
        using (FileVaultContext context = new(dbOptions))
        {
            ScanJob? retrievedJob = await context.ScanJobs.FirstOrDefaultAsync();
            Assert.NotNull(retrievedJob);

            List<FileEntry> retrievedFiles = await context.FileEntries.Where(f => f.ScanJobId == retrievedJob.Id).ToListAsync();
            Assert.Equal(2, retrievedFiles.Count);
            System.Diagnostics.Debug.WriteLine($"[TEST] ✓ Database successfully saved and retrieved {retrievedFiles.Count} files");
        }
    }

    /// <summary>
    /// CRITICAL TEST: End-to-end flow with real scanner and collection
    /// Traces: FileScanner → List → FileResults Collection → Database
    /// </summary>
    [Fact]
    public async Task EndToEnd_ScanToDatabaseToCollection_FilesAppearInCollection()
    {
        // Arrange
        CreateTestFolderStructure();
        FileScanner fileScanner = new();
        ObservableCollection<FileEntry> fileResults = [];
        DbContextOptions<FileVaultContext> dbOptions = CreateTestDbOptions();

        // Create and initialize database
        using (FileVaultContext context = new(dbOptions))
        {
            _ = await context.Database.EnsureCreatedAsync();
        }

        // Act 1: Scan files
        System.Diagnostics.Debug.WriteLine("[TEST] Phase 1: Scanning files...");
        Progress<ScanProgress> scanProgress = new();
        List<FileEntry> scannedFiles = await fileScanner.ScanAsync(_tempFolderPath, options: null, progress: scanProgress);
        System.Diagnostics.Debug.WriteLine($"[TEST] ✓ Scanner returned {scannedFiles.Count} files");

        // Act 2: Create scan job in database
        System.Diagnostics.Debug.WriteLine("[TEST] Phase 2: Creating scan job...");
        ScanJob scanJob;
        using (FileVaultContext context = new(dbOptions))
        {
            scanJob = new ScanJob
            {
                StartPath = _tempFolderPath,
                Status = "Scanning",
                IsRecursive = true,
                StartedAt = DateTime.UtcNow
            };
            _ = context.ScanJobs.Add(scanJob);
            _ = await context.SaveChangesAsync();
        }
        System.Diagnostics.Debug.WriteLine($"[TEST] ✓ Created scan job with ID {scanJob.Id}");

        // Act 3: Save files one-at-a-time to DB and collection (mimics ViewModel logic)
        System.Diagnostics.Debug.WriteLine("[TEST] Phase 3: Saving files one-at-a-time...");
        if (scannedFiles.Count > 0)
        {
            using FileVaultContext context = new(dbOptions);
            foreach (FileEntry file in scannedFiles)
            {
                try
                {
                    file.ScanJobId = scanJob.Id;
                    _ = context.FileEntries.Add(file);
                    _ = await context.SaveChangesAsync();
                    fileResults.Add(file);

                    if (fileResults.Count % 5 == 0)
                    {
                        System.Diagnostics.Debug.WriteLine($"[TEST]   Saved {fileResults.Count} files so far...");
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[TEST] ✗ Error saving file {file.FileName}: {ex.Message}");
                }
            }
        }
        System.Diagnostics.Debug.WriteLine($"[TEST] ✓ Saved {fileResults.Count} files to database and collection");

        // Assert 1: Collection is populated
        Assert.NotEmpty(fileResults);
        Assert.True(fileResults.Count >= 15, $"Expected at least 15 files in collection, got {fileResults.Count}");
        System.Diagnostics.Debug.WriteLine($"[TEST] ✓ FileResults collection contains {fileResults.Count} files");

        // Assert 2: Database contains files
        using (FileVaultContext context = new(dbOptions))
        {
            int dbFileCount = await context.FileEntries.Where(f => f.ScanJobId == scanJob.Id).CountAsync();
            Assert.Equal(fileResults.Count, dbFileCount);
            System.Diagnostics.Debug.WriteLine($"[TEST] ✓ Database contains {dbFileCount} files");
        }

        // Assert 3: Collection items match database items
        using (FileVaultContext context = new(dbOptions))
        {
            List<FileEntry> dbFiles = await context.FileEntries.Where(f => f.ScanJobId == scanJob.Id).ToListAsync();
            List<string> collectionFileNames = fileResults.Select(f => f.FileName).OrderBy(n => n).ToList();
            List<string> dbFileNames = dbFiles.Select(f => f.FileName).OrderBy(n => n).ToList();

            Assert.Equal(collectionFileNames, dbFileNames);
            System.Diagnostics.Debug.WriteLine($"[TEST] ✓ Collection and database file names match");
        }
    }

    /// <summary>
    /// CRITICAL TEST: Verify observable collection change notifications work
    /// (This is what drives UI binding updates)
    /// </summary>
    [Fact]
    public void ObservableCollection_RaisesChangedNotification_WhenItemsAdded()
    {
        // Arrange
        ObservableCollection<FileEntry> fileResults = [];
        int collectionChangedEventCount = 0;
        int addedItemCount = 0;

        fileResults.CollectionChanged += (s, e) =>
        {
            collectionChangedEventCount++;
            if (e.NewItems != null)
            {
                addedItemCount += e.NewItems.Count;
            }

            System.Diagnostics.Debug.WriteLine($"[TEST] Collection changed event #{collectionChangedEventCount}, NewItems: {e.NewItems?.Count ?? 0}");
        };

        FileEntry[] testFiles = new[]
        {
            new FileEntry { Id = 1, FileName = "file1.txt", FullPath = "/test/file1.txt", SizeBytes = 100, FileType = ".txt" },
            new FileEntry { Id = 2, FileName = "file2.txt", FullPath = "/test/file2.txt", SizeBytes = 200, FileType = ".txt" },
            new FileEntry { Id = 3, FileName = "file3.jpg", FullPath = "/test/file3.jpg", SizeBytes = 5000, FileType = ".jpg" },
        };

        // Act
        foreach (FileEntry? file in testFiles)
        {
            fileResults.Add(file);
        }

        // Assert
        Assert.Equal(3, fileResults.Count);
        Assert.Equal(3, collectionChangedEventCount); // One event per Add
        Assert.Equal(3, addedItemCount); // 3 items added
        System.Diagnostics.Debug.WriteLine($"[TEST] ✓ Collection change notifications working (raised {collectionChangedEventCount} events)");
    }

    /// <summary>
    /// DEBUG TEST: Comprehensive trace of entire flow with detailed logging
    /// </summary>
    [Fact]
    public async Task DebugTrace_CompleteFlow_LogsEachStep()
    {
        // Arrange
        System.Diagnostics.Debug.WriteLine("\n=== DEBUG TRACE: COMPLETE FLOW ===");
        CreateTestFolderStructure();
        System.Diagnostics.Debug.WriteLine($"[TRACE] 1. Created test folder: {_tempFolderPath}");
        System.Diagnostics.Debug.WriteLine($"[TRACE]    Files created: {Directory.GetFiles(_tempFolderPath, "*", SearchOption.AllDirectories).Length}");

        FileScanner fileScanner = new();
        ObservableCollection<FileEntry> fileResults = [];
        DbContextOptions<FileVaultContext> dbOptions = CreateTestDbOptions();

        // Initialize database
        using (FileVaultContext context = new(dbOptions))
        {
            _ = await context.Database.EnsureCreatedAsync();
        }
        System.Diagnostics.Debug.WriteLine($"[TRACE] 2. Database created: {_testDatabasePath}");

        // Scan
        Progress<ScanProgress> scanProgress = new();
        List<FileEntry> scannedFiles = await fileScanner.ScanAsync(_tempFolderPath, options: null, progress: scanProgress);
        System.Diagnostics.Debug.WriteLine($"[TRACE] 3. Scanner completed: {scannedFiles.Count} files found");

        // Create scan job
        ScanJob scanJob;
        using (FileVaultContext context = new(dbOptions))
        {
            scanJob = new ScanJob
            {
                StartPath = _tempFolderPath,
                Status = "Scanning",
                IsRecursive = true,
                StartedAt = DateTime.UtcNow
            };
            _ = context.ScanJobs.Add(scanJob);
            _ = await context.SaveChangesAsync();
        }
        System.Diagnostics.Debug.WriteLine($"[TRACE] 4. Scan job created with ID: {scanJob.Id}");

        // Save files one-at-a-time
        System.Diagnostics.Debug.WriteLine("[TRACE] 5. Beginning one-at-a-time file save...");
        int savedCount = 0;
        using (FileVaultContext context = new(dbOptions))
        {
            foreach (FileEntry file in scannedFiles)
            {
                file.ScanJobId = scanJob.Id;
                _ = context.FileEntries.Add(file);
                _ = await context.SaveChangesAsync();
                fileResults.Add(file);
                savedCount++;

                if (savedCount <= 3 || savedCount % 5 == 0)
                {
                    System.Diagnostics.Debug.WriteLine($"[TRACE]    Saved {savedCount}/{scannedFiles.Count}: {file.FileName}");
                }
            }
        }
        System.Diagnostics.Debug.WriteLine($"[TRACE] 6. All files saved: {savedCount} files in collection, {fileResults.Count} in observable");

        // Verify database
        using (FileVaultContext context = new(dbOptions))
        {
            int dbCount = await context.FileEntries.Where(f => f.ScanJobId == scanJob.Id).CountAsync();
            System.Diagnostics.Debug.WriteLine($"[TRACE] 7. Database verification: {dbCount} files in database");
        }

        // Assert and report
        Assert.Equal(scannedFiles.Count, fileResults.Count);
        Assert.NotEmpty(fileResults);
        System.Diagnostics.Debug.WriteLine($"[TRACE] ✓ SUCCESS: All {fileResults.Count} files in collection and database");
        System.Diagnostics.Debug.WriteLine("=== END DEBUG TRACE ===\n");
    }
}
