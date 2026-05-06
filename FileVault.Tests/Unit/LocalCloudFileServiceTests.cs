using System.IO;
using System.Threading.Tasks;
using FileVault.Core.Services;
using FileVault.Data.Models;
using Xunit;

namespace FileVault.Tests.Unit;

public class LocalCloudFileServiceTests
{
    [Fact]
    public async Task DownloadToTempAsync_ReturnsLocalPath_WhenFileExistsLocally()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), "fv_test" + Path.GetRandomFileName());
        Directory.CreateDirectory(tempDir);
        string localFile = Path.Combine(tempDir, "exists.txt");
        await File.WriteAllTextAsync(localFile, "hi");

        var svc = new LocalCloudFileService(tempDir);
        var fe = new FileEntry { FileName = "exists.txt", FullPath = localFile, SizeBytes = 2 };

        var res = await svc.DownloadToTempAsync(fe, tempDir);
        Assert.False(res.DownloadedNow);
        Assert.Equal(localFile, res.LocalPath);

        Directory.Delete(tempDir, true);
    }

    [Fact]
    public async Task DownloadToTempAsync_CreatesTempFile_WhenNotOnDisk()
    {
        string tempDir = Path.Combine(Path.GetTempPath(), "fv_test" + Path.GetRandomFileName());
        Directory.CreateDirectory(tempDir);

        var svc = new LocalCloudFileService(tempDir);
        var fe = new FileEntry { FileName = "remote.txt", FullPath = "C:\\no_such_path\\remote.txt", SizeBytes = 100 };

        var res = await svc.DownloadToTempAsync(fe, tempDir);
        Assert.True(res.DownloadedNow);
        Assert.True(File.Exists(res.LocalPath));

        // cleanup
        if (File.Exists(res.LocalPath)) File.Delete(res.LocalPath);
        Directory.Delete(tempDir, true);
    }
}
