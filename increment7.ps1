param([string]$Root = (Get-Location).Path)
$ErrorActionPreference = 'Stop'
function Find-One([string]$Name) {
    $found = @(Get-ChildItem -LiteralPath $Root -Recurse -File -Filter $Name | Where-Object { $_.FullName -notmatch '[\/](bin|obj|\.vs)[\/]' })
    if ($found.Count -ne 1) { throw "Expected one $Name, found $($found.Count). No changes made." }
    return $found[0].FullName
}
function Replace-One([string]$Text,[string]$Old,[string]$New,[string]$Label) {
    if (([regex]::Matches($Text,[regex]::Escape($Old))).Count -ne 1) { throw "Anchor missing or ambiguous: $Label. No changes made." }
    return $Text.Replace($Old,$New)
}
$vmPath = Find-One 'MainWindowViewModel.cs'
$viewPath = Find-One 'ScannerPage.xaml'
$vm = [IO.File]::ReadAllText($vmPath)
$view = [IO.File]::ReadAllText($viewPath)
if ($vm.Contains('BatchCopyDiagnosticLogPath') -or $view.Contains('Batch Copy Diagnostics')) { throw 'Increment 7 already appears installed.' }
if (-not $vm.Contains('StartBatchDiskMonitors()') -or -not $view.Contains('BatchCopyTargetDriveMonitor')) { throw 'The Batch Copy disk monitors must be installed first.' }
$nl = if ($vm.Contains("`r`n")) { "`r`n" } else { "`n" }
$members = @'
    // Increment 7: diagnostic CSV is written on the destination drive, never intentionally on C:.
    // These are whole-volume observations and do not identify which process consumed space.
    private string _batchCopyDiagnosticLogPath = "Not started";
    private string _batchCopyDiagnosticStatus = "No diagnostics recorded yet.";
    private long _batchLogLastProcessed = -1;
    public string BatchCopyDiagnosticLogPath
    {
        get => _batchCopyDiagnosticLogPath;
        private set { _batchCopyDiagnosticLogPath = value; OnPropertyChanged(nameof(BatchCopyDiagnosticLogPath)); }
    }
    public string BatchCopyDiagnosticStatus
    {
        get => _batchCopyDiagnosticStatus;
        private set { _batchCopyDiagnosticStatus = value; OnPropertyChanged(nameof(BatchCopyDiagnosticStatus)); }
    }
    private static string CsvCell(string? value) => "\"" + (value ?? string.Empty).Replace("\"", "\"\"") + "\"";
    private void StartBatchDiagnostics()
    {
        _batchLogLastProcessed = -1;
        BatchCopyDiagnosticStatus = "Recording whole-drive disk samples every 2 seconds. This does not identify the responsible process.";
        try
        {
            string logDir = Path.Combine(BatchCopyDestinationFolder, ".filevault-logs");
            Directory.CreateDirectory(logDir);
            BatchCopyDiagnosticLogPath = Path.Combine(logDir, "batch-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff") + ".csv");
            File.WriteAllText(BatchCopyDiagnosticLogPath,
                "Utc,Event,ElapsedSeconds,SystemFreeGiB,SystemUsedDeltaGiB,TargetFreeGiB,TargetUsedDeltaGiB,FilesProcessed,FilesTotal,Message" + Environment.NewLine);
            WriteBatchDiagnostic("START", "Baseline captured. Positive delta means increased used space.");
        }
        catch (Exception ex)
        {
            BatchCopyDiagnosticLogPath = "Unavailable";
            BatchCopyDiagnosticStatus = "Cannot create diagnostic log: " + ex.Message;
        }
    }
    private void WriteBatchDiagnostic(string eventName, string message)
    {
        if (BatchCopyDiagnosticLogPath == "Unavailable" || BatchCopyDiagnosticLogPath == "Not started") return;
        try
        {
            string systemRoot = Path.GetPathRoot(Environment.GetFolderPath(Environment.SpecialFolder.Windows)) ?? @"C:\";
            long? systemFree = ReadDriveFree(systemRoot);
            long? targetFree = ReadDriveFree(BatchCopyDestinationFolder);
            const double gib = 1024.0 * 1024 * 1024;
            string Numeric(long? value) => value.HasValue ? (value.Value / gib).ToString("F5", System.Globalization.CultureInfo.InvariantCulture) : string.Empty;
            string Delta(long? start, long? now) => start.HasValue && now.HasValue
                ? ((start.Value - now.Value) / gib).ToString("F5", System.Globalization.CultureInfo.InvariantCulture) : string.Empty;
            double elapsed = _batchChartStartUtc == default ? 0 : Math.Max(0, (DateTime.UtcNow - _batchChartStartUtc).TotalSeconds);
            string row = string.Join(",", new[] {
                CsvCell(DateTime.UtcNow.ToString("O")), CsvCell(eventName),
                elapsed.ToString("F1", System.Globalization.CultureInfo.InvariantCulture),
                Numeric(systemFree), Delta(_batchSourceFreeAtStart, systemFree),
                Numeric(targetFree), Delta(_batchTargetFreeAtStart, targetFree),
                BatchCopyCompletedFiles.ToString(System.Globalization.CultureInfo.InvariantCulture),
                BatchCopyTotalFiles.ToString(System.Globalization.CultureInfo.InvariantCulture), CsvCell(message)
            });
            File.AppendAllText(BatchCopyDiagnosticLogPath, row + Environment.NewLine);
        }
        catch (Exception ex)
        {
            BatchCopyDiagnosticStatus = "Diagnostic logging stopped: " + ex.Message;
            BatchCopyDiagnosticLogPath = "Unavailable";
        }
    }
    private void SampleBatchDiagnostics()
    {
        if (!IsBatchCopying) return;
        WriteBatchDiagnostic("SAMPLE", "Whole-drive free-space measurement");
        if (BatchCopyCompletedFiles != _batchLogLastProcessed)
        {
            _batchLogLastProcessed = BatchCopyCompletedFiles;
            WriteBatchDiagnostic("PROGRESS", "Processed counter changed; includes copied, skipped and failed items");
        }
    }
'@
$vm = Replace-One $vm '    private DispatcherTimer? _batchDiskTimer;' ($members + $nl + '    private DispatcherTimer? _batchDiskTimer;') 'diagnostic members'
# Insert logging after chart reset, where start-of-copy baselines are ready.
$vm = Replace-One $vm '        ResetBatchCharts();' ('        ResetBatchCharts();' + $nl + '        StartBatchDiagnostics();') 'diagnostics startup'
# Chart timer is a stable anchor after increment 6.
$tickAnchor = '        CaptureBatchChartSample();' + $nl + '    }'
$vm = Replace-One $vm $tickAnchor ('        CaptureBatchChartSample();' + $nl + '        SampleBatchDiagnostics();' + $nl + '    }') 'timer diagnostic sampling'
# Add explicit lifecycle events in BatchCopyAsync only, using distinct status lines.
$vm = Replace-One $vm '            BatchCopyStatusMessage = "Batch copy finished.";' ('            WriteBatchDiagnostic("COMPLETE", "Copy service returned without exception; review progress and source content verification separately.");' + $nl + '            BatchCopyStatusMessage = "Batch copy finished.";') 'completion event'
$vm = Replace-One $vm '            BatchCopyStatusMessage = "Batch copy cancelled";' ('            WriteBatchDiagnostic("CANCELLED", "Cancellation requested or observed.");' + $nl + '            BatchCopyStatusMessage = "Batch copy cancelled";') 'cancellation event'
$vm = Replace-One $vm '            BatchCopyErrorText = ex.ToString();' ('            WriteBatchDiagnostic("ERROR", ex.GetType().Name + ": " + ex.Message);' + $nl + '            BatchCopyErrorText = ex.ToString();') 'error event'
$vm = Replace-One $vm '        BatchCopyStatusMessage = "Cancelling batch copy...";' ('        WriteBatchDiagnostic("CANCEL_REQUEST", "User requested cancellation.");' + $nl + '        BatchCopyStatusMessage = "Cancelling batch copy...";') 'cancel request event'
# Final snapshot after copy, without relying on timer still running.
$vm = Replace-One $vm '            StopBatchDiskMonitors();' ('            WriteBatchDiagnostic("END", "Final whole-drive sample. Provider-managed cloud caches may persist.");' + $nl + '            StopBatchDiskMonitors();') 'end event'
$panel = @'
                    <!-- Batch Copy Diagnostics: CSV stays on destination drive -->
                    <Border Background="#F8F9FA" BorderBrush="#DEE2E6" BorderThickness="1"
                            CornerRadius="4" Padding="12" Margin="0,0,0,12">
                        <StackPanel>
                            <TextBlock Text="Batch Copy Diagnostics" FontSize="14" FontWeight="SemiBold"
                                       Foreground="#212529" Margin="0,0,0,4" />
                            <TextBlock Text="Samples are logged every 2 seconds to the destination drive. Disk changes include Windows and other apps; this log cannot prove what caused C: usage."
                                       FontSize="11" Foreground="#6C757D" TextWrapping="Wrap" Margin="0,0,0,6" />
                            <TextBlock Text="{Binding BatchCopyDiagnosticStatus}" FontSize="11" Foreground="#495057" TextWrapping="Wrap" />
                            <TextBlock Text="{Binding BatchCopyDiagnosticLogPath}" FontSize="11" Foreground="#007BFF"
                                       TextWrapping="Wrap" Margin="0,4,0,0" />
                        </StackPanel>
                    </Border>
'@
$view = Replace-One $view '                    <!-- Error display -->' ($panel + '                    <!-- Error display -->') 'diagnostic panel'
foreach ($pair in @(@($vmPath,$vm),@($viewPath,$view))) {
    $path = $pair[0]; $text = $pair[1]; $backup = "$path.increment7.bak"
    if (-not (Test-Path -LiteralPath $backup)) { Copy-Item -LiteralPath $path -Destination $backup }
    [IO.File]::WriteAllText($path,$text,(New-Object System.Text.UTF8Encoding($true)))
    Write-Host "Updated $path" -ForegroundColor Green
}
Write-Host 'Increment 7 installed. Rebuild FileVault and run a small test copy.'
Write-Warning 'The log is a whole-drive diagnostic, not per-process attribution. No provider cache deletion is performed.'
