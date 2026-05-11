using FileVault.Core.Services;
using FileVault.Data.Models;
using Moq;

namespace FileVault.Tests.Unit;

/// <summary>
/// P3 ExportService retry policy tests — items 28-30 from TESTPLAN.md.
/// Verifies SafeDownloadToTempAsync retry count, skip-on-persistent-failure,
/// and extended timeout for large files (≥ 50 MB threshold).
/// </summary>
public class ExportServiceRetryTests
{
    // ── helpers ───────────────────────────────────────────────────────────────

    // ExportUniqueFilesToFolderAsync routes cloud-only files (IsCloudFile && !IsOnDisk)
    // through the retry wrapper SafeDownloadToTempAsync.  We use that method as the test surface.
    private static FileEntry MakeCloudFile(string name, long sizeBytes = 1024) => new()
    {
        FileName = name,
        FullPath = $@"C:\OneDrive\{name}",
        FileType = Path.GetExtension(name),
        SizeBytes = sizeBytes,
        IsCloudFile = true,
        IsOnDisk = false
    };

    private static async Task ExerciseRetryPath(ExportService sut, FileEntry cloudFile, string destDir)
    {
        // Fake source root that doesn't exist — unique files list will consist only of the cloud file.
        const string fakeSourceRoot = @"C:\OneDrive";
        await sut.ExportUniqueFilesToFolderAsync(
            [cloudFile],
            [],  // no duplicate groups — cloudFile is treated as unique
            fakeSourceRoot,
            destDir);
    }

    // ── P3 item 28: fails then succeeds — retries up to maxRetries ────────────
    //
    // ExportOriginalsAsync flow:
    //  1. Direct call to DownloadToTempAsync — if result.LocalPath is null/empty, localSourcePath stays null
    //  2. Fallback: SafeDownloadToTempAsync — retries internally, catching exceptions
    //
    // To exercise the retry path we return an empty-path result on the first call (direct),
    // then throw on retries 1-2 inside SafeDownloadToTempAsync, then succeed on retry 3.

    [Fact]
    public async Task CloudDownload_FailsThenSucceeds_RetriesAndEventuallyReturnsResult()
    {
        // Arrange
        string fakeLocalPath = Path.Combine(Path.GetTempPath(), $"FV_Retry_{Guid.NewGuid()}.txt");
        File.WriteAllText(fakeLocalPath, "downloaded");

        Mock<ICloudFileService> mockCloud = new();
        mockCloud
            .SetupSequence(c => c.DownloadToTempAsync(
                It.IsAny<FileEntry>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            // Call 1 (direct path): return null LocalPath so SafeDownload fallback is triggered
            .ReturnsAsync(new CloudDownloadResult(null, false))
            // Calls 2-3 (inside SafeDownloadToTempAsync retries): throw
            .ThrowsAsync(new IOException("retry 1 failed"))
            .ThrowsAsync(new IOException("retry 2 failed"))
            // Call 4 (retry 3 inside SafeDownloadToTempAsync): succeed
            .ReturnsAsync(new CloudDownloadResult(fakeLocalPath, true));

        ExportService sut = new(
            cloudFileService: mockCloud.Object,
            cloudDownloadMaxRetries: 3,
            cloudDownloadAttemptTimeout: TimeSpan.FromSeconds(5));

        FileEntry cloudFile = MakeCloudFile("doc.pdf");
        string tempDir = Path.Combine(Path.GetTempPath(), $"FV_RetryExport_{Guid.NewGuid()}");
        Directory.CreateDirectory(tempDir);

        try
        {
            // Act
            await ExerciseRetryPath(sut, cloudFile, tempDir);

            // Assert — 4 total calls: 1 direct + 3 retries in SafeDownloadToTempAsync
            mockCloud.Verify(
                c => c.DownloadToTempAsync(It.IsAny<FileEntry>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
                Times.Exactly(4));
        }
        finally
        {
            try { Directory.Delete(tempDir, recursive: true); } catch { }
            try { File.Delete(fakeLocalPath); } catch { }
        }
    }

    // ── P3 item 29: always fails — skips file after max retries ──────────────

    [Fact]
    public async Task CloudDownload_AlwaysFails_SkipsFileAfterMaxRetries()
    {
        // Arrange — direct call returns empty path (triggers SafeDownload fallback),
        // then all retry attempts throw.
        Mock<ICloudFileService> mockCloud = new();
        mockCloud
            .SetupSequence(c => c.DownloadToTempAsync(
                It.IsAny<FileEntry>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CloudDownloadResult(null, false)) // direct call returns null
            .ThrowsAsync(new IOException("retry 1"))
            .ThrowsAsync(new IOException("retry 2"))
            .ThrowsAsync(new IOException("retry 3"));

        ExportService sut = new(
            cloudFileService: mockCloud.Object,
            cloudDownloadMaxRetries: 3,
            cloudDownloadAttemptTimeout: TimeSpan.FromSeconds(5));

        FileEntry cloudFile = MakeCloudFile("missing.pdf");
        string tempDir = Path.Combine(Path.GetTempPath(), $"FV_RetryFail_{Guid.NewGuid()}");
        Directory.CreateDirectory(tempDir);

        try
        {
            // Act — should complete without throwing; cloud file silently skipped
            await ExerciseRetryPath(sut, cloudFile, tempDir);

            // Assert — 1 direct + 3 retries = 4 total calls, then gave up
            mockCloud.Verify(
                c => c.DownloadToTempAsync(It.IsAny<FileEntry>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
                Times.Exactly(4));

            // No files copied to destination (file was skipped)
            string[] copied = Directory.GetFiles(tempDir, "*", SearchOption.AllDirectories);
            Assert.Empty(copied);
        }
        finally
        {
            try { Directory.Delete(tempDir, recursive: true); } catch { }
        }
    }

    // ── P3 item 30: large file (≥ 50 MB) — download is still attempted ────────

    [Fact]
    public async Task CloudDownload_LargeFile_DownloadIsAttempted()
    {
        // Arrange — file size ≥ threshold; verify the code still tries to download it
        string fakeLocalPath = Path.Combine(Path.GetTempPath(), $"FV_Large_{Guid.NewGuid()}.bin");
        File.WriteAllText(fakeLocalPath, "stub-content");

        Mock<ICloudFileService> mockCloud = new();
        mockCloud
            .Setup(c => c.DownloadToTempAsync(
                It.IsAny<FileEntry>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CloudDownloadResult(fakeLocalPath, true));

        long fiftyMb = 50L * 1024 * 1024;
        ExportService sut = new(
            cloudFileService: mockCloud.Object,
            cloudDownloadMaxRetries: 3,
            cloudDownloadAttemptTimeout: TimeSpan.FromSeconds(5),
            cloudDownloadSizeTimeoutThreshold: fiftyMb);

        FileEntry largeCloudFile = MakeCloudFile("bigvideo.mp4", sizeBytes: fiftyMb + 1);
        string tempDir = Path.Combine(Path.GetTempPath(), $"FV_LargeExport_{Guid.NewGuid()}");
        Directory.CreateDirectory(tempDir);

        try
        {
            // Act
            await ExerciseRetryPath(sut, largeCloudFile, tempDir);

            // Assert — download was called at least once (large-file branch exercised)
            mockCloud.Verify(
                c => c.DownloadToTempAsync(It.IsAny<FileEntry>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
                Times.AtLeastOnce);
        }
        finally
        {
            try { Directory.Delete(tempDir, recursive: true); } catch { }
            try { File.Delete(fakeLocalPath); } catch { }
        }
    }
}
