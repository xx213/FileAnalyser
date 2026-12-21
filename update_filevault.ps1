param([string]$Root = (Get-Location).Path)
$ErrorActionPreference = 'Stop'
function Find-Source([string]$Name) {
    $items = @(Get-ChildItem -LiteralPath $Root -Filter $Name -File -Recurse | Where-Object { $_.FullName -notmatch '[\\/](bin|obj|\.vs)[\\/]' })
    if ($items.Count -ne 1) { throw "Expected one $Name, found $($items.Count)." }
    return $items[0].FullName
}
function Replace-Once([string]$Text,[string]$Old,[string]$New,[string]$Label) {
    $count = ([regex]::Matches($Text,[regex]::Escape($Old))).Count
    if ($count -ne 1) { throw "$Label expected once, found $count" }
    return $Text.Replace($Old,$New)
}
function Save-Source([string]$Path,[string]$Text) {
    $backup = "$Path.bak"
    if (-not (Test-Path -LiteralPath $backup)) { Copy-Item -LiteralPath $Path -Destination $backup }
    $enc = New-Object System.Text.UTF8Encoding($false)
    [System.IO.File]::WriteAllText($Path,$Text,$enc)
    Write-Host "Updated $Path" -ForegroundColor Green
}
$vm = Find-Source 'MainWindowViewModel.cs'
$view = Find-Source 'ScannerPage.xaml'
$svc = Find-Source 'ExportService.cs'
$v = [IO.File]::ReadAllText($vm)
$x = [IO.File]::ReadAllText($view)
$s = [IO.File]::ReadAllText($svc)
$nl = if ($v.Contains("`r`n")) { "`r`n" } else { "`n" }
$v = Replace-Once $v 'private string _batchCopyDestinationFolder = string.Empty;' ('private string _batchCopyDestinationFolder = string.Empty;' + $nl + '    private CancellationTokenSource? _batchCopyCancellationTokenSource;') 'Cancellation field'
$v = Replace-Once $v ('((RelayCommand)CopyAllFilesToFolderCommand).RaiseCanExecuteChanged();' + $nl + '        };') ('((RelayCommand)CopyAllFilesToFolderCommand).RaiseCanExecuteChanged();' + $nl + '            ((RelayCommand)BatchCopyCommand).RaiseCanExecuteChanged();' + $nl + '        };') 'FileResults notification'
$v = Replace-Once $v 'private bool CanBatchCopy() => !string.IsNullOrWhiteSpace(BatchCopyDestinationFolder) && !IsBatchCopying && FileResults.Count > 0;' 'private bool CanBatchCopy() => !string.IsNullOrWhiteSpace(BatchCopyDestinationFolder) && Directory.Exists(BatchCopyDestinationFolder) && !IsBatchCopying && !IsScanning && FileResults.Count > 0;' 'CanBatchCopy'
$v = Replace-Once $v ('((RelayCommand)CopyAllFilesToFolderCommand).RaiseCanExecuteChanged();' + $nl + '            }' + $nl + '        }' + $nl + '    }') ('((RelayCommand)CopyAllFilesToFolderCommand).RaiseCanExecuteChanged();' + $nl + '                ((RelayCommand)BatchCopyCommand).RaiseCanExecuteChanged();' + $nl + '            }' + $nl + '        }' + $nl + '    }') 'IsScanning notification'
$batch = @'
    private async Task BatchCopyAsync()
    {
        if (!CanBatchCopy()) return;
        string source = Path.GetFullPath(FolderPath);
        string destination = Path.GetFullPath(BatchCopyDestinationFolder);
        string prefix = Path.TrimEndingDirectorySeparator(source) + Path.DirectorySeparatorChar;
        if (string.Equals(Path.TrimEndingDirectorySeparator(source), Path.TrimEndingDirectorySeparator(destination), StringComparison.OrdinalIgnoreCase)
            || destination.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            BatchCopyErrorText = "Destination cannot be the source or a subfolder of it.";
            return;
        }
        List<FileEntry> files = FileResults.Select(f => f.Model).ToList();
        _batchCopyCancellationTokenSource = new CancellationTokenSource();
        CancellationToken token = _batchCopyCancellationTokenSource.Token;
        IsBatchCopying = true;
        BatchCopyErrorText = string.Empty;
        BatchCopyProgress = 0;
        BatchCopyCompletedFiles = 0;
        BatchCopyFailedFiles = 0;
        BatchCopyTotalFiles = files.Where(f => f.IsOnDisk && !string.IsNullOrWhiteSpace(f.FullPath))
            .Select(f => f.FullPath).Distinct(StringComparer.OrdinalIgnoreCase).LongCount();
        BatchCopyStatusMessage = "Copying files...";
        try
        {
            Progress<ExportProgressInfo> progress = new(info =>
            {
                if (!IsBatchCopying) return;
                BatchCopyProgress = info.Percentage;
                BatchCopyCompletedFiles = info.ProcessedFiles;
                BatchCopyStatusMessage = $"Processed {info.ProcessedFiles:N0} of {info.TotalFiles:N0} files";
            });
            Progress<string> current = new(path => CurrentExportingFileName = path);
            await _exportService.CopyAllFilesToFolderAsync(files, source, destination, progress, current, token);
            BatchCopyProgress = 100;
            BatchCopyStatusMessage = "Batch copy finished.";
            StatusMessage = $"Batch copy finished to {destination}";
        }
        catch (OperationCanceledException)
        {
            BatchCopyStatusMessage = "Batch copy cancelled";
            StatusMessage = "Batch copy cancelled";
        }
        catch (Exception ex)
        {
            BatchCopyErrorText = ex.ToString();
            BatchCopyStatusMessage = "Batch copy failed";
            StatusMessage = $"Batch copy failed: {ex.Message}";
        }
        finally
        {
            IsBatchCopying = false;
            CurrentExportingFileName = string.Empty;
            _batchCopyCancellationTokenSource?.Dispose();
            _batchCopyCancellationTokenSource = null;
        }
    }

    private void CancelBatchCopy()
    {
        if (!IsBatchCopying) return;
        BatchCopyStatusMessage = "Cancelling batch copy...";
        _batchCopyCancellationTokenSource?.Cancel();
    }

'@
$pattern = '(?s)    private async Task BatchCopyAsync\(\).*?(?=    /// <summary>\s*/// Shows a confirmation dialog)'
if (([regex]::Matches($v,$pattern)).Count -ne 1) { throw 'BatchCopyAsync section not found uniquely' }
$v = [regex]::Replace($v,$pattern,[System.Text.RegularExpressions.MatchEvaluator]{param($m) $batch},1)
$x = Replace-Once $x 'Click="BrowseButton_Click"' 'Command="{Binding BrowseBatchCopyDestinationCommand}"' 'Browse binding'
$x = $x.Replace(' IsEnabled="{Binding FileResults.Count, Converter={StaticResource IntGreaterThanZeroConverter}}"','')
foreach ($pair in @(@('File.FileName','FileName'),@('File.FilePath','FullPath'),@('File.FileSizeFormatted','SizeBytes'),@('File.ModificationDateFormatted','LastModified'))) {
    $x = $x.Replace(('Binding ' + $pair[0] + ','),('Binding ' + $pair[1] + ','))
}
$copy = @'
    public async Task CopyAllFilesToFolderAsync(
        IEnumerable<FileEntry> files,
        string sourceRoot,
        string destinationRoot,
        IProgress<ExportProgressInfo>? progress = null,
        IProgress<string>? currentFileProgress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceRoot);
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationRoot);
        string source = Path.GetFullPath(sourceRoot);
        string destination = Path.GetFullPath(destinationRoot);
        string prefix = Path.TrimEndingDirectorySeparator(source) + Path.DirectorySeparatorChar;
        if (string.Equals(Path.TrimEndingDirectorySeparator(source), Path.TrimEndingDirectorySeparator(destination), StringComparison.OrdinalIgnoreCase)
            || destination.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Destination must not be inside source.");

        List<FileEntry> list = files.Where(f => f.IsOnDisk && !string.IsNullOrWhiteSpace(f.FullPath))
            .GroupBy(f => f.FullPath, StringComparer.OrdinalIgnoreCase).Select(g => g.First()).ToList();
        long processed = 0;
        var failures = new List<string>();
        Directory.CreateDirectory(destination);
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
            string target = Path.Combine(destination, relative);
            bool created = false;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                if (!File.Exists(target))
                {
                    await using FileStream input = new(file.FullPath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, true);
                    await using FileStream output = new(target, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true);
                    created = true;
                    try { await input.CopyToAsync(output, cancellationToken); }
                    catch
                    {
                        await output.DisposeAsync();
                        try { File.Delete(target); } catch { }
                        throw;
                    }
                }
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex)
            {
                if (created) { try { File.Delete(target); } catch { } }
                failures.Add($"{file.FullPath}: {ex.Message}");
            }
            processed++;
            currentFileProgress?.Report(file.FullPath);
            progress?.Report(new ExportProgressInfo { ProcessedFiles = processed, TotalFiles = list.Count });
        }
        cancellationToken.ThrowIfCancellationRequested();
        if (failures.Count > 0)
            throw new IOException($"{failures.Count} file(s) could not be copied:\n" + string.Join("\n", failures.Take(20)));
    }
'@
$patternSvc = '(?s)    public async Task CopyAllFilesToFolderAsync\(.*?(?=\r?\n\}\s*$)'
if (([regex]::Matches($s,$patternSvc)).Count -ne 1) { throw 'CopyAllFilesToFolderAsync section not found uniquely' }
$s = [regex]::Replace($s,$patternSvc,[System.Text.RegularExpressions.MatchEvaluator]{param($m) $copy},1)
# All checks passed: write updated files and backups.
Save-Source $vm $v
Save-Source $view $x
Save-Source $svc $s
Write-Host 'Done. Original files saved with .bak suffix. Build and test in Visual Studio.'
