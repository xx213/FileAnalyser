param([string]$Root = (Get-Location).Path)
$ErrorActionPreference = 'Stop'
function Find-One([string]$name) {
    $a = @(Get-ChildItem -LiteralPath $Root -Recurse -File -Filter $name | Where-Object { $_.FullName -notmatch '[\/](bin|obj|\.vs)[\/]' })
    if ($a.Count -ne 1) { throw "Expected exactly one $name, found $($a.Count). No files modified." }
    return $a[0].FullName
}
function Once([string]$text,[string]$old,[string]$new,[string]$label) {
    if (([regex]::Matches($text,[regex]::Escape($old))).Count -ne 1) { throw "Anchor missing/ambiguous: $label. No files modified." }
    return $text.Replace($old,$new)
}
function RegexOnce([string]$text,[string]$pattern,[string]$new,[string]$label) {
    if (([regex]::Matches($text,$pattern)).Count -ne 1) { throw "Anchor missing/ambiguous: $label. No files modified." }
    return [regex]::Replace($text,$pattern,[System.Text.RegularExpressions.MatchEvaluator]{param($m) $m.Result($new)},1)
}
$scanPath=Find-One 'FileScanner.cs'
$vmPath=Find-One 'MainWindowViewModel.cs'
$viewPath=Find-One 'ScannerPage.xaml'
$scan=[IO.File]::ReadAllText($scanPath)
$vm=[IO.File]::ReadAllText($vmPath)
$view=[IO.File]::ReadAllText($viewPath)
if ($scan.Contains('FILEVAULT_SCAN_AUDIT_V4')) { throw 'increment4 already applied.' }
$fields=@'
    // FILEVAULT_SCAN_AUDIT_V4: metadata-only scan diagnostics.
    private long _auditFoldersEncountered;
    private long _auditFoldersEntered;
    private long _auditFoldersSkippedLinks;
    private long _auditFoldersExcluded;
    private long _auditFoldersAccessDenied;
    private long _auditFoldersIoErrors;
    private long _auditFilesFiltered;
    private long _auditHiddenFiltered;
    private long _auditReadOnlyFiltered;
    private long _auditFilesAccessDenied;
    private long _auditFilesIoErrors;
    private long _auditCloudOnly;
    private long _auditCloudLocal;
    private readonly List<string> _auditWarnings = new();
    private const int AuditWarningLimit = 100;

    public string LastScanAuditReport { get; private set; } = "No scan audit available.";
    private void AuditWarning(string kind, string path)
    {
        if (_auditWarnings.Count < AuditWarningLimit)
            _auditWarnings.Add($"{kind}: {path}");
    }
    private void ResetScanAudit()
    {
        _auditFoldersEncountered = 1; // selected root
        _auditFoldersEntered = 0;
        _auditFoldersSkippedLinks = 0;
        _auditFoldersExcluded = 0;
        _auditFoldersAccessDenied = 0;
        _auditFoldersIoErrors = 0;
        _auditFilesFiltered = 0;
        _auditHiddenFiltered = 0;
        _auditReadOnlyFiltered = 0;
        _auditFilesAccessDenied = 0;
        _auditFilesIoErrors = 0;
        _auditCloudOnly = 0;
        _auditCloudLocal = 0;
        _auditWarnings.Clear();
        LastScanAuditReport = "Scanning...";
    }
    private void FinishScanAudit(int filesFound)
    {
        LastScanAuditReport =
            $"Files identified: {filesFound:N0}\n" +
            $"Folders encountered (including root): {_auditFoldersEncountered:N0}\n" +
            $"Folders entered: {_auditFoldersEntered:N0}\n" +
            $"Folders skipped (links): {_auditFoldersSkippedLinks:N0}\n" +
            $"Folders excluded by name: {_auditFoldersExcluded:N0}\n" +
            $"Folders inaccessible: {_auditFoldersAccessDenied:N0}\n" +
            $"Folder I/O errors: {_auditFoldersIoErrors:N0}\n" +
            $"Files filtered: {_auditFilesFiltered:N0} (hidden: {_auditHiddenFiltered:N0}, read-only: {_auditReadOnlyFiltered:N0})\n" +
            $"File access errors: {_auditFilesAccessDenied:N0}; file I/O errors: {_auditFilesIoErrors:N0}\n" +
            $"Cloud-only files: {_auditCloudOnly:N0}; cloud locally available: {_auditCloudLocal:N0}\n" +
            "Note: files inside inaccessible or skipped folders cannot be counted. Explorer totals may also differ.\n" +
            (_auditWarnings.Count > 0 ? "\nFirst warnings (up to 100):\n" + string.Join("\n", _auditWarnings) : "No scan warnings recorded.");
    }
    private void AuditFilteredFile(FileInfo info, FileScannerOptions options)
    {
        _auditFilesFiltered++;
        if (options.SkipHiddenFiles && (info.Attributes & FileAttributes.Hidden) != 0) _auditHiddenFiltered++;
        if (options.SkipReadOnlyFiles && (info.Attributes & FileAttributes.ReadOnly) != 0) _auditReadOnlyFiltered++;
    }
'@
$scan=Once $scan '    private volatile bool _isCancelled = false;' ('    private volatile bool _isCancelled = false;' + "`n" + $fields) 'scanner audit fields'
$scan=RegexOnce $scan '(?s)(public async Task<List<FileEntry>> ScanAsync\(.*?_isCancelled = false;)' ('$1' + "`n        ResetScanAudit();") 'sequential scan reset'
$scan=Once $scan '            return results;' ('            FinishScanAudit(results.Count);' + "`n" + '            return results;') 'sequential scan report'
# On failed scan, still preserve a partial report.
$scan=RegexOnce $scan '(?s)(public async Task<List<FileEntry>> ScanAsync\(.*?)(            scanProgress.ErrorMessage = "Scan was cancelled";)' ('$1' + '            FinishScanAudit(results.Count);' + "`n" + '$2') 'cancel audit'
$scan=Once $scan '            scanProgress.ErrorMessage = $"Access denied: {ex.Message}";' ('            FinishScanAudit(results.Count);' + "`n" + '            scanProgress.ErrorMessage = $"Access denied: {ex.Message}";') 'access audit'
$scan=RegexOnce $scan '(?s)(public async Task<List<FileEntry>> ScanAsync\(.*?)(            scanProgress.ErrorMessage = \$"Scan failed: \{ex.Message\}";)' ('$1' + '            FinishScanAudit(results.Count);' + "`n" + '$2') 'failed audit'
# Sequential recursive method only, before the parallel method declaration.
$cut=$scan.IndexOf('    public async Task<List<FileEntry>> ScanAsyncParallel(')
if($cut -lt 0) { throw 'Parallel scan boundary missing' }
$head=$scan.Substring(0,$cut); $tail=$scan.Substring($cut)
$head=Once $head '        // Check depth limit' ('        _auditFoldersEntered++;' + "`n" + '        // Check depth limit') 'folders entered'
$snippet1=@'
                if (!ShouldIncludeFile(fileInfo, options))
                {
                    AuditFilteredFile(fileInfo, options);
                    continue;
                }
'@
$head=RegexOnce $head '(?s)                if \(!ShouldIncludeFile\(fileInfo, options\)\)\s*\{\s*continue;\s*\}' $snippet1 'filter accounting'
$snippet2=@'
                if (entry.IsCloudFile)
                {
                    if (entry.IsOnDisk) _auditCloudLocal++;
                    else _auditCloudOnly++;
                }
                results.Add(entry);
'@
$head=Once $head '                results.Add(entry);' $snippet2 'cloud counts'
# File-specific catches in sequential foreach
$snippet3=@'
            catch (UnauthorizedAccessException ex)
            {
                _auditFilesAccessDenied++;
                AuditWarning("File access denied", filePath);
                _logger?.LogWarning($"Access denied to file {filePath}: {ex.Message}");
            }
'@
$head=RegexOnce $head '(?s)            catch \(UnauthorizedAccessException ex\)\s*\{\s*_logger\?\.LogWarning\(\$"Access denied to file \{filePath\}: \{ex.Message\}"\);\s*\}' $snippet3 'file access error'
$snippet4=@'
            catch (IOException ex)
            {
                _auditFilesIoErrors++;
                AuditWarning("File I/O error", filePath);
                _logger?.LogWarning($"Error reading file {filePath}: {ex.Message}");
            }
'@
$head=RegexOnce $head '(?s)            catch \(IOException ex\)\s*\{\s*_logger\?\.LogWarning\(\$"Error reading file \{filePath\}: \{ex.Message\}"\);\s*\}' $snippet4 'file IO error'
# Directory enumeration catches (file enumeration and subfolder enumeration)
$head=$head.Replace('scanProgress.Errors.Add(directoryPath);','scanProgress.Errors.Add(directoryPath);')
# Count directory enumeration failures in the sequential method (2 of each).
$head=RegexOnce $head '(?s)(files = Directory.GetFiles\(directoryPath\);.*?catch \(UnauthorizedAccessException ex\)\s*\{)(.*?)(\n        \})' ('$1' + "`n            _auditFoldersAccessDenied++;`n            AuditWarning(`"Cannot list files`", directoryPath);" + '$2$3') 'file enumeration access'
$head=RegexOnce $head '(?s)(files = Directory.GetFiles\(directoryPath\);.*?catch \(IOException ex\)\s*\{)(.*?)(\n        \})' ('$1' + "`n            _auditFoldersIoErrors++;`n            AuditWarning(`"File listing I/O`", directoryPath);" + '$2$3') 'file enumeration IO'
$head=RegexOnce $head '(?s)(directories = Directory.GetDirectories\(directoryPath\);.*?catch \(UnauthorizedAccessException ex\)\s*\{)(.*?)(\n            \})' ('$1' + "`n                _auditFoldersAccessDenied++;`n                AuditWarning(`"Cannot list subfolders`", directoryPath);" + '$2$3') 'directory enumeration access'
$head=RegexOnce $head '(?s)(directories = Directory.GetDirectories\(directoryPath\);.*?catch \(IOException ex\)\s*\{)(.*?)(\n            \})' ('$1' + "`n                _auditFoldersIoErrors++;`n                AuditWarning(`"Folder listing I/O`", directoryPath);" + '$2$3') 'directory enumeration IO'
$head=Once $head '                string dirName = Path.GetFileName(subDir);' ('                _auditFoldersEncountered++;' + "`n" + '                string dirName = Path.GetFileName(subDir);') 'folder encountered'
$head=Once $head '                if (options.ExcludeFolders.Contains(dirName))' '                if (options.ExcludeFolders.Contains(dirName))' 'folder exclude anchor'
$head=RegexOnce $head '(?s)(if \(options.ExcludeFolders.Contains\(dirName\)\)\s*\{)(.*?)(\n                    continue;)' ('$1' + "`n                    _auditFoldersExcluded++;`n                    AuditWarning(`"Excluded folder`", subDir);" + '$2$3') 'excluded folders'
$head=RegexOnce $head '(?s)(if \(!options.FollowSymbolicLinks && IsSymbolicLink\(subDir\)\)\s*\{)(.*?)(\n                    continue;)' ('$1' + "`n                    _auditFoldersSkippedLinks++;`n                    AuditWarning(`"Skipped link`", subDir);" + '$2$3') 'linked folders'
$head=RegexOnce $head '(?s)(catch \(Exception ex\)\s*\{\s*_logger\?\.LogWarning\(\$"Error scanning subdirectory \{subDir\}: \{ex.Message\}"\);)' ('$1' + "`n                    AuditWarning(`"Subdirectory error`", subDir);") 'subdirectory errors'
$scan=$head+$tail
# ViewModel: report updated on successful scan or scan failure.
$snippet5=@'
    private string _scanErrorText = string.Empty;
    private string _scanCompletenessReport = "Run a scan to see completeness diagnostics.";
    public string ScanCompletenessReport
    {
        get => _scanCompletenessReport;
        private set
        {
            if (_scanCompletenessReport == value) return;
            _scanCompletenessReport = value;
            OnPropertyChanged(nameof(ScanCompletenessReport));
        }
    }
'@
$vm=Once $vm '    private string _scanErrorText = string.Empty;' $snippet5 'viewmodel audit property'
$vm=Once $vm '        ScanErrorText = string.Empty;' ('        ScanErrorText = string.Empty;' + "`n" + '        ScanCompletenessReport = "Scanning...";') 'reset audit UI'
$snippet6=@'
            System.Diagnostics.Debug.WriteLine($"[SCAN] Scanner returned {files.Count} files");
            ScanCompletenessReport = _fileScanner is FileScanner audited
                ? audited.LastScanAuditReport
                : "The injected scanner does not expose FileScanner diagnostics.";
'@
$vm=Once $vm '            System.Diagnostics.Debug.WriteLine($"[SCAN] Scanner returned {files.Count} files");' $snippet6 'completed audit UI'
# Add in finally so cancelled/failed scan still reports partial audit.
$vm=RegexOnce $vm '(?s)(finally\s*\{\s*)(FlushPendingScanResults\(force: true\);)' ('$1' + 'if (_fileScanner is FileScanner auditedScanner)' + "`n                ScanCompletenessReport = auditedScanner.LastScanAuditReport;`n            " + '$2') 'final audit UI'
# Show diagnostics beneath scan error panel and above Step 3.
$panel=@'
                    <!-- Scan completeness diagnostics; metadata only, no cloud downloads -->
                    <Expander Header="Scan completeness report" Margin="0,10,0,0" IsExpanded="False">
                        <TextBox Text="{Binding ScanCompletenessReport, Mode=OneWay}"
                                 IsReadOnly="True" FontFamily="Consolas" FontSize="11"
                                 TextWrapping="NoWrap" AcceptsReturn="True"
                                 VerticalScrollBarVisibility="Auto"
                                 HorizontalScrollBarVisibility="Auto"
                                 MaxHeight="260" Padding="8" />
                    </Expander>
'@
$view=Once $view '            <!-- STEP 3 - View Results -->' ($panel + "`n            <!-- STEP 3 - View Results -->") 'audit panel'
# Commit after every preflight succeeds. Backups remain even if a later write fails.
foreach($pair in @(@($scanPath,$scan),@($vmPath,$vm),@($viewPath,$view))) {
    $path=$pair[0]; $text=$pair[1]; $bak="$path.increment4.bak"
    if (-not (Test-Path -LiteralPath $bak)) { Copy-Item -LiteralPath $path -Destination $bak }
    [IO.File]::WriteAllText($path,$text,(New-Object System.Text.UTF8Encoding($true)))
    Write-Host "Updated $path" -ForegroundColor Green
}
Write-Host 'Scan audit installed. Rebuild and rescan; expand Scan completeness report.'
Write-Warning 'This audit counts exclusions and failures; it cannot count files hidden inside inaccessible or skipped folders.'
