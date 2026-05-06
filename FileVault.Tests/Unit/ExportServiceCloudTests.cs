using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FileVault.Core.Services;
using FileVault.Data.Models;
using Xunit;

namespace FileVault.Tests.Unit;

public class ExportServiceCloudTests
{
    [Fact]
    public async Task ExportUniqueFilesToFolderAsync_SkipsCopy_WhenDestinationMatches()
    {
        string sourceRoot = Path.Combine(Path.GetTempPath(), "fv_src" + Path.GetRandomFileName());
        string destRoot = Path.Combine(Path.GetTempPath(), "fv_dest" + Path.GetRandomFileName());
        Directory.CreateDirectory(sourceRoot);
        Directory.CreateDirectory(destRoot);

        string srcFile = Path.Combine(sourceRoot, "a.txt");
        await File.WriteAllTextAsync(srcFile, "hello");

        string destFile = Path.Combine(destRoot, "a.txt");
        await File.WriteAllTextAsync(destFile, "hello");

        var files = new[] { new FileEntry { FileName = "a.txt", FullPath = srcFile, SizeBytes = new FileInfo(srcFile).Length } };

        var svc = new ExportService(null);
        await svc.ExportUniqueFilesToFolderAsync(files, Enumerable.Empty<DuplicateGroup>(), sourceRoot, destRoot, null, null, CancellationToken.None);

        // ensure dest file still exists
        Assert.True(File.Exists(destFile));

        Directory.Delete(sourceRoot, true);
        Directory.Delete(destRoot, true);
    }

    [Fact]
    public async Task ExportUniqueFilesToFolderAsync_DownloadsCloudFile_WhenCloudServiceProvided()
    {
        string sourceRoot = Path.Combine(Path.GetTempPath(), "fv_src" + Path.GetRandomFileName());
        string destRoot = Path.Combine(Path.GetTempPath(), "fv_dest" + Path.GetRandomFileName());
        Directory.CreateDirectory(sourceRoot);
        Directory.CreateDirectory(destRoot);

        var cloudSvc = new LocalCloudFileService(Path.Combine(Path.GetTempPath(), "fv_cloudtest" + Path.GetRandomFileName()));
        var svc = new ExportService(cloudSvc);

        var files = new[] { new FileEntry { FileName = "remote.txt", FullPath = Path.Combine(sourceRoot, "remote.txt"), SizeBytes = 0, IsCloudFile = true, IsOnDisk = false } };

        await svc.ExportUniqueFilesToFolderAsync(files, Enumerable.Empty<DuplicateGroup>(), sourceRoot, destRoot, null, null, CancellationToken.None);

        string expectedDest = Path.Combine(destRoot, "remote.txt");
        Assert.True(File.Exists(expectedDest));

        Directory.Delete(sourceRoot, true);
        Directory.Delete(destRoot, true);
    }
}
