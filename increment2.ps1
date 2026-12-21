param([string]$Root = (Get-Location).Path)
$ErrorActionPreference = 'Stop'
function Find-One([string]$name) {
  $items=@(Get-ChildItem -LiteralPath $Root -Recurse -File -Filter $name | Where-Object { $_.FullName -notmatch '[\\/](bin|obj|\.vs)[\\/]' })
  if ($items.Count -ne 1) { throw "Expected one $name, found $($items.Count). No changes made." }
  return $items[0].FullName
}
function Replace-Once([string]$t,[string]$old,[string]$new,[string]$label) {
  if (([regex]::Matches($t,[regex]::Escape($old))).Count -ne 1) { throw "Missing or ambiguous $label. No changes made." }
  return $t.Replace($old,$new)
}
function Replace-Regex([string]$t,[string]$pattern,[string]$replacement,[string]$label) {
  if (([regex]::Matches($t,$pattern)).Count -ne 1) { throw "Missing or ambiguous $label. No changes made." }
  return [regex]::Replace($t,$pattern,[System.Text.RegularExpressions.MatchEvaluator]{param($m) $replacement},1)
}
function Save-Updated([string]$path,[string]$text) {
  $backup="$path.cloudbackup.bak"
  if (-not (Test-Path -LiteralPath $backup)) { Copy-Item -LiteralPath $path -Destination $backup }
  [IO.File]::WriteAllText($path,$text,(New-Object System.Text.UTF8Encoding($false)))
  Write-Host "Updated $path" -ForegroundColor Green
}
$scanner=Find-One 'FileScanner.cs'
$entry=Find-One 'FileEntryViewModel.cs'
$xaml=Find-One 'ScannerPage.xaml'
$export=Find-One 'ExportService.cs'
$cloud=Find-One 'LocalCloudFileService.cs'
$vm=Find-One 'MainWindowViewModel.cs'
$files=@{}
foreach($p in @($scanner,$entry,$xaml,$export,$cloud,$vm)) { $files[$p]=[IO.File]::ReadAllText($p) }
$f=$files[$scanner]; $e=$files[$entry]; $x=$files[$xaml]; $s=$files[$export]; $c=$files[$cloud]; $v=$files[$vm]
if ($s.Contains('FILEVAULT_INCREMENTAL_CLOUD_V1')) { throw 'Updater already applied.' }
# Scan attributes only. Never open file streams during discovery.
if (([regex]::Matches($f,'IsOnDisk = true,')).Count -ne 2) { throw 'Expected two scanner IsOnDisk assignments' }
$f=$f.Replace('IsOnDisk = true,','IsOnDisk = !IsCloudPlaceholder(fileInfo),')
$scanHelper=@'
    // Cloud Files API attributes: offline, recall-on-open, recall-on-data-access.
    // A placeholder may exist in the directory without its bytes being hydrated.
    private static bool IsCloudPlaceholder(FileInfo file)
    {
        FileAttributes a = file.Attributes;
        const FileAttributes RecallOnOpen = (FileAttributes)0x00040000;
        const FileAttributes RecallOnDataAccess = (FileAttributes)0x00400000;
        return (a & (FileAttributes.Offline | RecallOnOpen | RecallOnDataAccess)) != 0;
    }

'@
$f=Replace-Once $f '    private bool IsCloudFile(FileInfo fileInfo)' ($scanHelper + '    private bool IsCloudFile(FileInfo fileInfo)') 'cloud detection helper'
$f=Replace-Once $f 'if ((fileInfo.Attributes & (FileAttributes)0x00001000) != 0) // FILE_ATTRIBUTE_RECALL_ON_OPEN' 'if (IsCloudPlaceholder(fileInfo))' 'cloud attribute check'
# View model: cloud markers based on both cloud and local availability.
$e=Replace-Regex $e '(?m)^    public string LocationIcon =>[^\r\n]*;' '    public string LocationIcon => IsCloudFile ? (IsOnDisk ? "☁✓" : "☁") : "💻";' 'LocationIcon'
$tooltip=@'
    public string LocationToolTip => IsCloudFile
        ? $"Cloud file ({(string.IsNullOrWhiteSpace(CloudProvider) ? "provider unknown" : CloudProvider)}), {(IsOnDisk ? "locally available" : "online-only")}" 
        : "Local file";
'@
$e=Replace-Regex $e '(?s)    public string LocationToolTip =>.*?\n\s*: "Local file";' $tooltip 'LocationToolTip'
# Add status icon and tooltip in file row before name run, supports original or corrected XAML.
$icon=@'
                                                                <Run Text="{Binding LocationIcon, Mode=OneWay}" />
                                                                <Run Text="  " />
'@
# Anchor to All Files item: original has file-name run following emoji.
if (([regex]::Matches($x,'(?s)<!-- Virtualized file list -->.*?<Run Text="📄 " />')).Count -ne 1) { throw 'All-files icon anchor not found' }
$x=[regex]::Replace($x,'(?s)(<!-- Virtualized file list -->.*?<Run Text="📄 " />)',[System.Text.RegularExpressions.MatchEvaluator]{param($m) $m.Groups[1].Value + "`n" + $icon},1)
$x=$x.Replace('TextTrimming="CharacterEllipsis">' + "`n" + '                                                            <Run Text="📄 " />','TextTrimming="CharacterEllipsis" ToolTip="{Binding LocationToolTip}">' + "`n" + '                                                            <Run Text="📄 " />')
# Existing file name run may already be fixed; ensure no old File. bindings remain
foreach($pair in @(@('File.FileName','FileName'),@('File.FilePath','FullPath'),@('File.FileSizeFormatted','SizeBytes'),@('File.ModificationDateFormatted','LastModified'))) {
  $x=$x.Replace(('Binding '+$pair[0]+','),('Binding '+$pair[1]+','))
}
# Disable fabricated cloud content. Do not delete provider-managed files.
$c=@'
using FileVault.Data.Models;
namespace FileVault.Core.Services;

/// <summary>
/// Safety fallback. A provider-specific authenticated ICloudFileService must be
/// registered to retrieve genuine cloud-only content. Never fabricates bytes.
/// </summary>
public class LocalCloudFileService : ICloudFileService
{
    public LocalCloudFileService(string? tempRoot = null) { }
    public Task<CloudDownloadResult> DownloadToTempAsync(FileEntry file, string tempDirectory,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        // An online-only placeholder can exist on disk. Do not open it here:
        // opening it can hydrate into the provider cache on C:.
        if (!file.IsCloudFile && file.IsOnDisk && File.Exists(file.FullPath))
            return Task.FromResult(new CloudDownloadResult(file.FullPath, false));
        throw new NotSupportedException(
            $"No authenticated download adapter registered for cloud file: {file.FullPath}. " +
            "Configure a provider-specific OneDrive/SharePoint, Google Drive, Dropbox, iCloud or Nextcloud adapter.");
    }
    public Task<bool> TryDeleteLocalCopyAsync(string localPath,
        CancellationToken cancellationToken = default)
    {
        // Never delete paths we cannot prove this operation created.
        return Task.FromResult(false);
    }
}
'@
# Replace only CopyAllFilesToFolderAsync. Existing other exports stay untouched.
$copy=@'
    // FILEVAULT_INCREMENTAL_CLOUD_V1
    public async Task CopyAllFilesToFolderAsync(
        IEnumerable<FileEntry> files, string sourceRoot, string destinationRoot,
        IProgress<ExportProgressInfo>? progress = null,
        IProgress<string>? currentFileProgress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceRoot);
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationRoot);
        string source = Path.GetFullPath(sourceRoot);
        string dest = Path.GetFullPath(destinationRoot);
        string sourcePrefix = Path.TrimEndingDirectorySeparator(source) + Path.DirectorySeparatorChar;
        if (string.Equals(Path.TrimEndingDirectorySeparator(source), Path.TrimEndingDirectorySeparator(dest), StringComparison.OrdinalIgnoreCase)
            || dest.StartsWith(sourcePrefix, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Destination must not be inside source.");

        // Do not stage cloud data on C:. One operation-owned staging file per changed item,
        // in the same directory as the final destination.
        List<FileEntry> list = files.Where(f => !string.IsNullOrWhiteSpace(f.FullPath))
            .GroupBy(f => f.FullPath, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First()).ToList();
        Directory.CreateDirectory(dest);
        long processed = 0, copied = 0, skipped = 0;
        List<string> failures = new();
        progress?.Report(new ExportProgressInfo { ProcessedFiles = 0, TotalFiles = list.Count });
        foreach (FileEntry file in list)
        {
            cancellationToken.ThrowIfCancellationRequested();
            string relative = Path.GetRelativePath(source, file.FullPath);
            if (Path.IsPathRooted(relative) || relative == ".." || relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            {
                failures.Add($"Outside source: {file.FullPath}");
                processed++;
                progress?.Report(new ExportProgressInfo { ProcessedFiles = processed, TotalFiles = list.Count });
                continue;
            }
            string target = Path.Combine(dest, relative);
            string? stage = null;
            string? downloaded = null;
            bool ownsDownload = false;
            try
            {
                bool exists = File.Exists(target);
                if (exists)
                {
                    FileInfo old = new(target);
                    // UTC timestamp tolerance handles filesystem timestamp precision differences.
                    if (old.Length == file.SizeBytes && Math.Abs((old.LastWriteTimeUtc - file.LastModified.ToUniversalTime()).TotalSeconds) <= 2)
                    {
                        skipped++;
                        continue;
                    }
                }
                string dir = Path.GetDirectoryName(target)!;
                Directory.CreateDirectory(dir);
                stage = Path.Combine(dir, ".filevault-" + Guid.NewGuid().ToString("N") + ".partial");
                string inputPath = file.FullPath;
                if (file.IsCloudFile && !file.IsOnDisk)
                {
                    if (_cloudFileService == null)
                        throw new NotSupportedException("Cloud provider download adapter not configured.");
                    // Provider adapter receives a staging directory on the destination drive.
                    CloudDownloadResult dl = await _cloudFileService.DownloadToTempAsync(file, dir, cancellationToken);
                    if (string.IsNullOrWhiteSpace(dl.LocalPath) || !File.Exists(dl.LocalPath))
                        throw new IOException("Cloud provider did not return genuine local content.");
                    inputPath = dl.LocalPath;
                    downloaded = dl.LocalPath;
                    ownsDownload = dl.DownloadedNow;
                    // Reject adapter output outside destination drive staging; do not silently use C:.
                    string downloadFull = Path.GetFullPath(inputPath);
                    string driveRoot = Path.GetPathRoot(dest)!;
                    if (!downloadFull.StartsWith(driveRoot, StringComparison.OrdinalIgnoreCase))
                        throw new IOException("Cloud adapter staged content outside destination drive.");
                }
                await using (FileStream input = new(inputPath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, true))
                await using (FileStream output = new(stage, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true))
                    await input.CopyToAsync(output, cancellationToken);
                cancellationToken.ThrowIfCancellationRequested();
                FileInfo tempInfo = new(stage);
                if (tempInfo.Length != file.SizeBytes)
                    throw new IOException($"Size verification failed for {file.FullPath}: expected {file.SizeBytes}, got {tempInfo.Length}.");
                File.SetLastWriteTimeUtc(stage, file.LastModified.ToUniversalTime());
                // File.Move with overwrite is used only after staging completed successfully.
                if (File.Exists(target))
                {
                    string backup = Path.Combine(dir, ".filevault-" + Guid.NewGuid().ToString("N") + ".backup");
                    File.Replace(stage, target, backup);
                    stage = null;
                    try { File.Delete(backup); } catch { /* retained backup if cleanup fails */ }
                }
                else
                {
                    File.Move(stage, target);
                    stage = null;
                }
                copied++;
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex) { failures.Add($"{file.FullPath}: {ex.Message}"); }
            finally
            {
                if (stage != null) { try { File.Delete(stage); } catch { } }
                if (ownsDownload && downloaded != null && _cloudFileService != null)
                {
                    try { await _cloudFileService.TryDeleteLocalCopyAsync(downloaded, CancellationToken.None); }
                    catch { }
                }
                processed++;
                currentFileProgress?.Report(file.FullPath);
                progress?.Report(new ExportProgressInfo { ProcessedFiles = processed, TotalFiles = list.Count });
            }
        }
        cancellationToken.ThrowIfCancellationRequested();
        if (failures.Count > 0)
            throw new IOException($"Copied {copied}, skipped unchanged {skipped}, failed {failures.Count}:\n" + string.Join("\n", failures.Take(30)));
    }
'@
$s=Replace-Regex $s '(?s)    public async Task CopyAllFilesToFolderAsync\(.*?(?=\r?\n\}\s*$)' $copy 'incremental copy method'
# Ensure no stale simulated cloud content remains in the fallback.
# Update Batch Copy total count to include cloud-only files (if prior updater installed).
if ($v.Contains('files.Where(f => f.IsOnDisk && !string.IsNullOrWhiteSpace(f.FullPath))')) {
  $v=$v.Replace('files.Where(f => f.IsOnDisk && !string.IsNullOrWhiteSpace(f.FullPath))','files.Where(f => !string.IsNullOrWhiteSpace(f.FullPath))')
}
# Optional C: and target drive monitors are retained from prior updater.
# Preflight complete. Write only now, with backups.
Save-Updated $scanner $f
Save-Updated $entry $e
Save-Updated $xaml $x
Save-Updated $export $s
Save-Updated $cloud $c
if ($v -ne $files[$vm]) { Save-Updated $vm $v }
Write-Host 'Updated latest ScannerPage and MainWindowViewModel-compatible code.' -ForegroundColor Green
Write-Warning 'Cloud-only downloads require authenticated provider adapters. The fallback now refuses to fabricate content.'
Write-Warning 'Progress ProcessedFiles counts examined files, not successful copies. Existing target files are updated based on size and timestamp.'
