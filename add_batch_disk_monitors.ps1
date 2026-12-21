param([string]$Root = (Get-Location).Path)
$ErrorActionPreference = 'Stop'
function Find-One([string]$name) {
  $a = @(Get-ChildItem -LiteralPath $Root -Filter $name -File -Recurse | Where-Object { $_.FullName -notmatch '[\\/](bin|obj|\.vs)[\\/]' })
  if ($a.Count -ne 1) { throw "Expected one $name, found $($a.Count)" }
  return $a[0].FullName
}
function Once([string]$text,[string]$old,[string]$new,[string]$label) {
  if (([regex]::Matches($text,[regex]::Escape($old))).Count -ne 1) { throw "Could not uniquely find $label. No files changed." }
  return $text.Replace($old,$new)
}
function Save([string]$path,[string]$content) {
  $backup = "$path.diskmonitor.bak"
  if (-not (Test-Path -LiteralPath $backup)) { Copy-Item -LiteralPath $path -Destination $backup }
  [IO.File]::WriteAllText($path,$content,(New-Object System.Text.UTF8Encoding($false)))
  Write-Host "Updated $path" -ForegroundColor Green
}
$vm=Find-One 'MainWindowViewModel.cs'; $xaml=Find-One 'ScannerPage.xaml'
$v=[IO.File]::ReadAllText($vm); $x=[IO.File]::ReadAllText($xaml)
if ($v.Contains('BatchCopySourceDriveMonitor')) { throw 'Disk monitors already installed.' }
$v=Once $v 'using System.Windows.Input;' "using System.Windows.Input;`nusing System.Windows.Threading;" 'DispatcherTimer import'
$members=@'
    private DispatcherTimer? _batchDiskTimer;
    private long? _batchSourceFreeAtStart;
    private long? _batchTargetFreeAtStart;
    private string _batchCopySourceDriveMonitor = "C: waiting for batch copy";
    private string _batchCopyTargetDriveMonitor = "Target: waiting for batch copy";

    public string BatchCopySourceDriveMonitor
    {
        get => _batchCopySourceDriveMonitor;
        private set { if (_batchCopySourceDriveMonitor != value) { _batchCopySourceDriveMonitor = value; OnPropertyChanged(nameof(BatchCopySourceDriveMonitor)); } }
    }
    public string BatchCopyTargetDriveMonitor
    {
        get => _batchCopyTargetDriveMonitor;
        private set { if (_batchCopyTargetDriveMonitor != value) { _batchCopyTargetDriveMonitor = value; OnPropertyChanged(nameof(BatchCopyTargetDriveMonitor)); } }
    }

    private static string DiskSize(long bytes) => $"{bytes / (1024.0 * 1024 * 1024):N2} GB";
    private static string DiskDelta(long startFree, long currentFree)
    {
        long usedChange = startFree - currentFree;
        return $"{(usedChange >= 0 ? "+" : "")}{usedChange / (1024.0 * 1024 * 1024):N3} GB used since start";
    }
    private static long? ReadDriveFree(string path)
    {
        try
        {
            string root = Path.GetPathRoot(Path.GetFullPath(path)) ?? string.Empty;
            // DriveInfo does not reliably report capacity for UNC shares.
            if (root.StartsWith(@"\\", StringComparison.Ordinal)) return null;
            DriveInfo drive = new(root);
            return drive.IsReady ? drive.AvailableFreeSpace : null;
        }
        catch { return null; }
    }
    private void UpdateBatchDiskMonitors()
    {
        string systemDrive = Path.GetPathRoot(Environment.GetFolderPath(Environment.SpecialFolder.Windows)) ?? @"C:\";
        long? cFree = ReadDriveFree(systemDrive);
        BatchCopySourceDriveMonitor = cFree.HasValue
            ? $"System drive {systemDrive} | Free: {DiskSize(cFree.Value)} | " +
              (_batchSourceFreeAtStart.HasValue ? DiskDelta(_batchSourceFreeAtStart.Value, cFree.Value) : "baseline unavailable")
            : $"System drive {systemDrive}: space unavailable";

        string target = BatchCopyDestinationFolder;
        long? targetFree = string.IsNullOrWhiteSpace(target) ? null : ReadDriveFree(target);
        BatchCopyTargetDriveMonitor = targetFree.HasValue
            ? $"Target {Path.GetPathRoot(Path.GetFullPath(target))} | Free: {DiskSize(targetFree.Value)} | " +
              (_batchTargetFreeAtStart.HasValue ? DiskDelta(_batchTargetFreeAtStart.Value, targetFree.Value) : "baseline unavailable")
            : "Target: capacity unavailable (network share or inaccessible drive)";
    }
    private void StartBatchDiskMonitors()
    {
        StopBatchDiskMonitors();
        string systemDrive = Path.GetPathRoot(Environment.GetFolderPath(Environment.SpecialFolder.Windows)) ?? @"C:\";
        _batchSourceFreeAtStart = ReadDriveFree(systemDrive);
        _batchTargetFreeAtStart = ReadDriveFree(BatchCopyDestinationFolder);
        UpdateBatchDiskMonitors();
        _batchDiskTimer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromSeconds(2)
        };
        _batchDiskTimer.Tick += BatchDiskTimerTick;
        _batchDiskTimer.Start();
    }
    private void BatchDiskTimerTick(object? sender, EventArgs e) => UpdateBatchDiskMonitors();
    private void StopBatchDiskMonitors()
    {
        if (_batchDiskTimer == null) return;
        _batchDiskTimer.Stop();
        _batchDiskTimer.Tick -= BatchDiskTimerTick;
        _batchDiskTimer = null;
        UpdateBatchDiskMonitors();
    }
'@
$v=Once $v '    private string _batchCopyDestinationFolder = string.Empty;' ($members + "`n    private string _batchCopyDestinationFolder = string.Empty;") 'monitor fields'
# Supports previously generated updater and original code.
$startPattern='(?s)(    private async Task BatchCopyAsync\(\)\s*\{.*?)(\s*IsBatchCopying = true;)'
if (([regex]::Matches($v,$startPattern)).Count -ne 1) { throw 'BatchCopyAsync start not found' }
$v=[regex]::Replace($v,$startPattern,[System.Text.RegularExpressions.MatchEvaluator]{param($m) $m.Groups[1].Value + $m.Groups[2].Value + "`n            StartBatchDiskMonitors();"},1)
# insert into finally only for BatchCopyAsync
$batchPattern='(?s)(    private async Task BatchCopyAsync\(\).*?finally\s*\{)(.*?)(\n\s*\}\s*\n\s*(?:/// <summary>|private void CancelBatchCopy))'
if (([regex]::Matches($v,$batchPattern)).Count -ne 1) { throw 'BatchCopyAsync finally not found' }
$v=[regex]::Replace($v,$batchPattern,[System.Text.RegularExpressions.MatchEvaluator]{param($m) $m.Groups[1].Value + "`n            StopBatchDiskMonitors();" + $m.Groups[2].Value + $m.Groups[3].Value},1)
$monitorXaml=@'
                            <!-- Live free-space monitors: delta is used-space change since copy began -->
                            <Border Background="#FFFFFF" BorderBrush="#C2D4FF" BorderThickness="1"
                                    CornerRadius="4" Padding="10" Margin="0,0,0,8">
                                <StackPanel>
                                    <TextBlock Text="System drive storage" FontWeight="SemiBold" FontSize="11" Foreground="#495057" />
                                    <TextBlock Text="{Binding BatchCopySourceDriveMonitor}" TextWrapping="Wrap" FontSize="12" Foreground="#212529" />
                                </StackPanel>
                            </Border>
                            <Border Background="#FFFFFF" BorderBrush="#A9DFBF" BorderThickness="1"
                                    CornerRadius="4" Padding="10" Margin="0,0,0,8">
                                <StackPanel>
                                    <TextBlock Text="Destination drive storage" FontWeight="SemiBold" FontSize="11" Foreground="#495057" />
                                    <TextBlock Text="{Binding BatchCopyTargetDriveMonitor}" TextWrapping="Wrap" FontSize="12" Foreground="#212529" />
                                </StackPanel>
                            </Border>
'@
# Place below batch progress bar, not scan progress bar.
$progressPattern='(<ProgressBar\s+Value="\{Binding BatchCopyProgress, Mode=OneWay\}"[^>]*\/>)'
if (([regex]::Matches($x,$progressPattern)).Count -ne 1) { throw 'Batch progress bar not found' }
$x=[regex]::Replace($x,$progressPattern,[System.Text.RegularExpressions.MatchEvaluator]{param($m) $m.Value + "`n" + $monitorXaml},1)
Save $vm $v
Save $xaml $x
Write-Host 'Disk monitors added. Existing files backed up as *.diskmonitor.bak.'
Write-Warning 'This monitors disk usage only. Batch Copy still skips cloud-only files; it does not download them. Other cloud export methods may still use the C: temp directory.'
