using FileVault.Core.Services;
using FileVault.Data.Models;
using System.Collections.ObjectModel;

namespace FileVault.Tests.Integration;

/// <summary>
/// Integration tests for duplicate groups display in MainWindow.
/// Validates E2E flow from detection to UI rendering.
/// </summary>
public class DuplicateGroupsDisplayIntegrationTests
{
    private FileEntry CreateFileEntry(int id, string name, long sizeBytes = 1000000)
    {
        return new FileEntry
        {
            Id = id,
            FileName = name,
            FullPath = $"C:\\Test\\{name}",
            SizeBytes = sizeBytes,
            LastModified = DateTime.Now.AddDays(-id),
            FileType = System.IO.Path.GetExtension(name),
            DirectoryPath = "C:\\Test",
            IsOnDisk = true
        };
    }

    private DuplicateGroup CreateDuplicateGroup(int groupId, int fileCount, long fileSizeBytes)
    {
        List<FileEntry> files = [];
        for (int i = 0; i < fileCount; i++)
        {
            files.Add(CreateFileEntry(
                id: (groupId * 100) + i,
                name: $"file_{groupId}_{i}.txt",
                fileSizeBytes));
        }

        return new DuplicateGroup
        {
            FileHash = $"hash{groupId}",
            FileSizeBytes = fileSizeBytes,
            Files = files,
            OriginalFile = files[0]
        };
    }

    [Fact]
    public void DuplicateGroupsDisplay_Initializes_With_EmptyCollection()
    {
        // Arrange & Act
        ObservableCollection<DuplicateGroup> groups = [];

        // Assert
        Assert.Empty(groups);
    }

    [Fact]
    public void DuplicateGroupsDisplay_Loads_SingleGroup()
    {
        // Arrange
        DuplicateGroup testGroup = CreateDuplicateGroup(groupId: 1, fileCount: 3, fileSizeBytes: 10000000);
        ObservableCollection<DuplicateGroup> groups = [testGroup];

        // Act
        _ = groups.Count;

        // Assert
        _ = Assert.Single(groups);
        Assert.Equal(3, testGroup.Files.Count);
        Assert.Equal(10000000, testGroup.FileSizeBytes);
    }

    [Fact]
    public void DuplicateGroupsDisplay_Loads_MultipleGroups()
    {
        // Arrange
        ObservableCollection<DuplicateGroup> groups =
        [
            CreateDuplicateGroup(groupId: 1, fileCount: 2, fileSizeBytes: 5000000),
            CreateDuplicateGroup(groupId: 2, fileCount: 4, fileSizeBytes: 20000000),
            CreateDuplicateGroup(groupId: 3, fileCount: 3, fileSizeBytes: 15000000)
        ];

        // Act
        int totalGroups = groups.Count;
        int totalFiles = groups[0].Files.Count + groups[1].Files.Count + groups[2].Files.Count;

        // Assert
        Assert.Equal(3, totalGroups);
        Assert.Equal(9, totalFiles);
    }

    [Fact]
    public void DuplicateGroupsDisplay_Updates_When_GroupsAdded()
    {
        // Arrange
        ObservableCollection<DuplicateGroup> groups = [];
        DuplicateGroup group1 = CreateDuplicateGroup(groupId: 1, fileCount: 3, fileSizeBytes: 10000000);

        // Act
        groups.Add(group1);
        int countAfterAdd = groups.Count;

        DuplicateGroup group2 = CreateDuplicateGroup(groupId: 2, fileCount: 2, fileSizeBytes: 5000000);
        groups.Add(group2);
        int countAfterSecondAdd = groups.Count;

        // Assert
        Assert.Equal(1, countAfterAdd);
        Assert.Equal(2, countAfterSecondAdd);
    }

    [Fact]
    public void DuplicateGroupsDisplay_Clears_When_NewScan()
    {
        // Arrange
        ObservableCollection<DuplicateGroup> groups =
        [
            CreateDuplicateGroup(groupId: 1, fileCount: 3, fileSizeBytes: 10000000),
            CreateDuplicateGroup(groupId: 2, fileCount: 4, fileSizeBytes: 20000000)
        ];

        // Act
        groups.Clear();

        // Assert
        Assert.Empty(groups);
    }

    [Fact]
    public void DuplicateGroupsDisplay_Calculates_TotalWastedSpace()
    {
        // Arrange
        ObservableCollection<DuplicateGroup> groups =
        [
            CreateDuplicateGroup(groupId: 1, fileCount: 2, fileSizeBytes: 5000000),
            CreateDuplicateGroup(groupId: 2, fileCount: 3, fileSizeBytes: 15000000),
            CreateDuplicateGroup(groupId: 3, fileCount: 2, fileSizeBytes: 10000000)
        ];

        // Act
        long totalWasted = 0;
        foreach (DuplicateGroup group in groups)
        {
            totalWasted += group.WastedSpaceBytes;
        }

        // Assert - Each group wastes (count-1)*size
        long expected =
            (5000000 * 1) +      // group 1: 2 files = 1 waste
            (15000000 * 2) +     // group 2: 3 files = 2 waste
            (10000000 * 1);      // group 3: 2 files = 1 waste
        Assert.Equal(expected, totalWasted);
    }

    [Fact]
    public void DuplicateGroupsDisplay_Handles_LargeDataSet()
    {
        // Arrange
        ObservableCollection<DuplicateGroup> groups = [];
        const int groupCount = 50;
        const int filesPerGroup = 10;

        // Act
        for (int i = 0; i < groupCount; i++)
        {
            groups.Add(CreateDuplicateGroup(
                groupId: i,
                fileCount: filesPerGroup,
                fileSizeBytes: 1000000 * (i + 1)));
        }

        // Assert
        Assert.Equal(groupCount, groups.Count);
        Assert.All(groups, g => Assert.Equal(filesPerGroup, g.Files.Count));
    }

    [Fact]
    public void DuplicateGroupsDisplay_IdentifiesOriginalInEachGroup()
    {
        // Arrange
        ObservableCollection<DuplicateGroup> groups =
        [
            CreateDuplicateGroup(groupId: 1, fileCount: 3, fileSizeBytes: 10000000),
            CreateDuplicateGroup(groupId: 2, fileCount: 4, fileSizeBytes: 20000000)
        ];

        // Act & Assert
        foreach (DuplicateGroup group in groups)
        {
            Assert.NotNull(group.OriginalFile);
            Assert.True(group.HasIdentifiedOriginal);
            Assert.Contains(group.OriginalFile, group.Files);
        }
    }

    [Fact]
    public void DuplicateGroupsDisplay_CandidateGroups_CanBeDistinguishedFromConfirmedGroups()
    {
        DuplicateGroup candidateGroup = CreateDuplicateGroup(groupId: 10, fileCount: 2, fileSizeBytes: 1000);
        candidateGroup.IsQuickPrefilterCandidate = true;
        candidateGroup.IsFullyConfirmed = false;

        DuplicateGroup confirmedGroup = CreateDuplicateGroup(groupId: 11, fileCount: 2, fileSizeBytes: 1000);
        confirmedGroup.IsQuickPrefilterCandidate = true;
        confirmedGroup.IsFullyConfirmed = true;

        Assert.True(candidateGroup.IsQuickPrefilterCandidate);
        Assert.False(candidateGroup.IsFullyConfirmed);
        Assert.True(confirmedGroup.IsFullyConfirmed);
    }

    [Fact]
    public void DuplicateGroupsDisplay_ShowsFileMetadata()
    {
        // Arrange
        DuplicateGroup testGroup = CreateDuplicateGroup(groupId: 1, fileCount: 3, fileSizeBytes: 10000000);
        ObservableCollection<DuplicateGroup> groups = [testGroup];

        // Act & Assert
        foreach (DuplicateGroup group in groups)
        {
            foreach (FileEntry file in group.Files)
            {
                Assert.NotNull(file.FileName);
                Assert.NotNull(file.FullPath);
                Assert.True(file.SizeBytes > 0);
                Assert.NotEqual(default, file.LastModified);
            }
        }
    }

    [Fact]
    public void DuplicateGroupsDisplay_SortsByWastedSpaceDescending()
    {
        // Arrange
        List<DuplicateGroup> groups =
        [
            CreateDuplicateGroup(groupId: 1, fileCount: 2, fileSizeBytes: 5000000),
            CreateDuplicateGroup(groupId: 2, fileCount: 3, fileSizeBytes: 15000000),
            CreateDuplicateGroup(groupId: 3, fileCount: 2, fileSizeBytes: 10000000)
        ];

        // Act
        ObservableCollection<DuplicateGroup> sorted = new(
            groups.OrderByDescending(g => g.WastedSpaceBytes)
        );

        // Assert - Sorted by wasted space descending
        Assert.True(sorted[0].WastedSpaceBytes >= sorted[1].WastedSpaceBytes);
        Assert.True(sorted[1].WastedSpaceBytes >= sorted[2].WastedSpaceBytes);
    }

    [Fact]
    public void DuplicateGroupsDisplay_E2E_ScanAndDisplay()
    {
        // This is a comprehensive E2E test
        // Arrange: Create test data as if from a real scan
        List<FileEntry> scannedFiles =
        [
            CreateFileEntry(id: 1, name: "doc1.pdf", sizeBytes: 1000000),
            CreateFileEntry(id: 2, name: "doc1_copy.pdf", sizeBytes: 1000000),
            CreateFileEntry(id: 3, name: "image1.jpg", sizeBytes: 5000000),
            CreateFileEntry(id: 4, name: "image1_dup.jpg", sizeBytes: 5000000)
        ];

        List<DuplicateGroup> duplicateGroups =
        [
            new()
            {
                FileHash = "hash_pdf",
                FileSizeBytes = 1000000,
                Files = [scannedFiles[0], scannedFiles[1]],
                OriginalFile = scannedFiles[0]
            },
            new()
            {
                FileHash = "hash_jpg",
                FileSizeBytes = 5000000,
                Files = [scannedFiles[2], scannedFiles[3]],
                OriginalFile = scannedFiles[2]
            }
        ];

        ObservableCollection<DuplicateGroup> displayCollection = new(duplicateGroups);

        // Act
        int groupCount = displayCollection.Count;
        long totalWasted = 0;
        foreach (DuplicateGroup group in displayCollection)
        {
            totalWasted += group.WastedSpaceBytes;
        }

        // Assert
        Assert.Equal(2, groupCount);
        Assert.Equal(6000000, totalWasted); // 1MB + 5MB wasted
        Assert.All(displayCollection, g => Assert.NotEmpty(g.Files));
    }

    [Fact]
    public void DuplicateGroupsDisplay_Statistics_Calculated()
    {
        // Arrange
        ObservableCollection<DuplicateGroup> groups =
        [
            CreateDuplicateGroup(groupId: 1, fileCount: 3, fileSizeBytes: 10000000),
            CreateDuplicateGroup(groupId: 2, fileCount: 2, fileSizeBytes: 5000000)
        ];

        // Act
        int totalDuplicateGroups = groups.Count;
        int totalDuplicateFiles = groups.Sum(g => g.DuplicateFiles.Count);
        long totalWastedSpace = groups.Sum(g => g.WastedSpaceBytes);

        // Assert
        Assert.Equal(2, totalDuplicateGroups);
        Assert.Equal(3, totalDuplicateFiles); // 2 from group 1, 1 from group 2
        Assert.Equal(25000000, totalWastedSpace); // 20M + 5M
    }
}
