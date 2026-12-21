param([string]$Root = (Get-Location).Path)
$ErrorActionPreference = 'Stop'
function Find-One([string]$Name) {
    $items = @(Get-ChildItem -LiteralPath $Root -Recurse -File -Filter $Name | Where-Object { $_.FullName -notmatch '[\/](bin|obj|\.vs)[\/]' })
    if ($items.Count -ne 1) { throw "Expected one $Name, found $($items.Count). No files changed." }
    return $items[0].FullName
}
function Replace-One([string]$Text,[string]$Old,[string]$New,[string]$Label) {
    if (([regex]::Matches($Text,[regex]::Escape($Old))).Count -ne 1) { throw "Anchor missing or ambiguous: $Label. No files changed." }
    return $Text.Replace($Old,$New)
}
$vmPath = Find-One 'MainWindowViewModel.cs'
$xamlPath = Find-One 'ScannerPage.xaml'
$vm = [IO.File]::ReadAllText($vmPath)
$xaml = [IO.File]::ReadAllText($xamlPath)
if ($vm.Contains('BatchSourceUsagePoints') -or $xaml.Contains('FileVault disk delta chart')) {
    throw 'Increment 6 appears to be installed already. No files changed.'
}
if (-not $vm.Contains('StartBatchDiskMonitors()') -or -not $xaml.Contains('BatchCopySourceDriveMonitor')) {
    throw 'The previous C: and destination-drive monitors are required. No files changed.'
}
$nl = if ($vm.Contains("`r`n")) { "`r`n" } else { "`n" }
$vm = Replace-One $vm 'using System.Windows.Threading;' ('using System.Windows.Threading;' + $nl + 'using System.Windows.Media;') 'WPF chart imports'
$chartMembers = @'
    // Increment 6: bounded, in-memory disk usage history sampled every two seconds.
    // Delta = free bytes at start minus current free bytes. Positive means more used.
    private readonly List<(double Seconds, double DeltaGiB)> _batchSourceSamples = new();
    private readonly List<(double Seconds, double DeltaGiB)> _batchTargetSamples = new();
    private DateTime _batchChartStartUtc;
    private const int MaxBatchChartSamples = 300;
    private PointCollection _batchSourceUsagePoints = new();
    private PointCollection _batchTargetUsagePoints = new();
    private string _batchSourceChartRange = "Waiting for copy";
    private string _batchTargetChartRange = "Waiting for copy";
    private string _batchChartTimeLabel = "Elapsed: 0:00";

    public PointCollection BatchSourceUsagePoints
    {
        get => _batchSourceUsagePoints;
        private set { _batchSourceUsagePoints = value; OnPropertyChanged(nameof(BatchSourceUsagePoints)); }
    }
    public PointCollection BatchTargetUsagePoints
    {
        get => _batchTargetUsagePoints;
        private set { _batchTargetUsagePoints = value; OnPropertyChanged(nameof(BatchTargetUsagePoints)); }
    }
    public string BatchSourceChartRange
    {
        get => _batchSourceChartRange;
        private set { _batchSourceChartRange = value; OnPropertyChanged(nameof(BatchSourceChartRange)); }
    }
    public string BatchTargetChartRange
    {
        get => _batchTargetChartRange;
        private set { _batchTargetChartRange = value; OnPropertyChanged(nameof(BatchTargetChartRange)); }
    }
    public string BatchChartTimeLabel
    {
        get => _batchChartTimeLabel;
        private set { _batchChartTimeLabel = value; OnPropertyChanged(nameof(BatchChartTimeLabel)); }
    }

    private void ResetBatchCharts()
    {
        _batchSourceSamples.Clear();
        _batchTargetSamples.Clear();
        _batchChartStartUtc = DateTime.UtcNow;
        BatchSourceUsagePoints = new PointCollection();
        BatchTargetUsagePoints = new PointCollection();
        BatchSourceChartRange = "Waiting for first sample";
        BatchTargetChartRange = "Waiting for first sample";
        BatchChartTimeLabel = "Elapsed: 0:00";
        CaptureBatchChartSample();
    }

    private static void AddBoundedSample(List<(double Seconds, double DeltaGiB)> samples, double seconds, double delta)
    {
        samples.Add((seconds, delta));
        if (samples.Count > MaxBatchChartSamples) samples.RemoveAt(0);
    }

    private static PointCollection BuildUsageLine(List<(double Seconds, double DeltaGiB)> samples, double endSeconds)
    {
        // Fixed plot coordinates: x=30..510, y=10..130, zero baseline y=70.
        PointCollection points = new();
        double maxAbs = Math.Max(0.05, samples.Count == 0 ? 0.05 : samples.Max(s => Math.Abs(s.DeltaGiB)));
        double maxTime = Math.Max(2.0, endSeconds);
        foreach (var sample in samples)
        {
            double x = 30 + 480 * Math.Clamp(sample.Seconds / maxTime, 0, 1);
            double y = 70 - 60 * Math.Clamp(sample.DeltaGiB / maxAbs, -1, 1);
            points.Add(new Point(x, y));
        }
        points.Freeze();
        return points;
    }

    private static string UsageRangeLabel(List<(double Seconds, double DeltaGiB)> samples)
    {
        if (samples.Count == 0) return "No samples available";
        double peak = Math.Max(0.05, samples.Max(s => Math.Abs(s.DeltaGiB)));
        double latest = samples[^1].DeltaGiB;
        return $"Used-space delta: {latest:+0.000;-0.000;0.000} GiB | Y range: -{peak:N2} to +{peak:N2} GiB";
    }

    private void CaptureBatchChartSample()
    {
        double seconds = Math.Max(0, (DateTime.UtcNow - _batchChartStartUtc).TotalSeconds);
        string systemRoot = Path.GetPathRoot(Environment.GetFolderPath(Environment.SpecialFolder.Windows)) ?? @"C:\";
        long? sourceFree = ReadDriveFree(systemRoot);
        long? targetFree = string.IsNullOrWhiteSpace(BatchCopyDestinationFolder)
            ? null : ReadDriveFree(BatchCopyDestinationFolder);
        const double gib = 1024.0 * 1024 * 1024;
        if (sourceFree.HasValue && _batchSourceFreeAtStart.HasValue)
            AddBoundedSample(_batchSourceSamples, seconds, (_batchSourceFreeAtStart.Value - sourceFree.Value) / gib);
        if (targetFree.HasValue && _batchTargetFreeAtStart.HasValue)
            AddBoundedSample(_batchTargetSamples, seconds, (_batchTargetFreeAtStart.Value - targetFree.Value) / gib);
        BatchSourceUsagePoints = BuildUsageLine(_batchSourceSamples, seconds);
        BatchTargetUsagePoints = BuildUsageLine(_batchTargetSamples, seconds);
        BatchSourceChartRange = UsageRangeLabel(_batchSourceSamples);
        BatchTargetChartRange = UsageRangeLabel(_batchTargetSamples);
        BatchChartTimeLabel = $"Elapsed: {TimeSpan.FromSeconds(seconds):hh\:mm\:ss} | 2-second samples | most recent 300 points";
    }
'@
$vm = Replace-One $vm '    private DispatcherTimer? _batchDiskTimer;' ($chartMembers + $nl + '    private DispatcherTimer? _batchDiskTimer;') 'disk monitor member anchor'
$vm = Replace-One $vm '        _batchTargetFreeAtStart = ReadDriveFree(BatchCopyDestinationFolder);' ('        _batchTargetFreeAtStart = ReadDriveFree(BatchCopyDestinationFolder);' + $nl + '        ResetBatchCharts();') 'chart reset at copy start'
# Support Increment 5 (multi-line timer) or the original expression-bodied timer.
$timerOld = '    private void BatchDiskTimerTick(object? sender, EventArgs e) => UpdateBatchDiskMonitors();'
if ($vm.Contains($timerOld)) {
    $timerNew = '    private void BatchDiskTimerTick(object? sender, EventArgs e)' + $nl + '    {' + $nl + '        UpdateBatchDiskMonitors();' + $nl + '        CaptureBatchChartSample();' + $nl + '    }'
    $vm = Replace-One $vm $timerOld $timerNew 'expression-bodied timer'
} else {
    $timerOld = '        UpdateBatchDiskMonitors();' + $nl + '        UpdateBatchCopyElapsed();' + $nl + '    }'
    $timerNew = '        UpdateBatchDiskMonitors();' + $nl + '        UpdateBatchCopyElapsed();' + $nl + '        CaptureBatchChartSample();' + $nl + '    }'
    $vm = Replace-One $vm $timerOld $timerNew 'increment5 timer'
}
# Capture a final point before the disk timer is stopped.
if ($vm.Contains('            UpdateBatchCopyElapsed();' + $nl + '            StopBatchDiskMonitors();')) {
    $vm = Replace-One $vm ('            UpdateBatchCopyElapsed();' + $nl + '            StopBatchDiskMonitors();') ('            UpdateBatchCopyElapsed();' + $nl + '            CaptureBatchChartSample();' + $nl + '            StopBatchDiskMonitors();') 'final sample'
} else {
    $vm = Replace-One $vm '            StopBatchDiskMonitors();' ('            CaptureBatchChartSample();' + $nl + '            StopBatchDiskMonitors();') 'final sample'
}
$charts = @'
                            <!-- FileVault disk delta chart: Y is change in used GiB, X is elapsed time. -->
                            <Border Background="White" BorderBrush="#C2D4FF" BorderThickness="1"
                                    CornerRadius="4" Padding="10" Margin="0,0,0,8">
                                <StackPanel>
                                    <TextBlock Text="System drive used-space change over time" FontSize="12"
                                               FontWeight="SemiBold" Foreground="#495057" />
                                    <Viewbox Stretch="Uniform" StretchDirection="DownOnly" HorizontalAlignment="Left">
                                        <Canvas Width="520" Height="145" Background="#FAFCFF">
                                            <Line X1="30" Y1="10" X2="30" Y2="130" Stroke="#AAB4C0" />
                                            <Line X1="30" Y1="70" X2="510" Y2="70" Stroke="#AAB4C0" StrokeDashArray="3,3" />
                                            <Line X1="30" Y1="130" X2="510" Y2="130" Stroke="#AAB4C0" />
                                            <TextBlock Canvas.Left="1" Canvas.Top="7" Text="+" Foreground="#6C757D" />
                                            <TextBlock Canvas.Left="1" Canvas.Top="63" Text="0" Foreground="#6C757D" />
                                            <TextBlock Canvas.Left="1" Canvas.Top="119" Text="-" Foreground="#6C757D" />
                                            <Polyline Points="{Binding BatchSourceUsagePoints, Mode=OneWay}"
                                                      Stroke="#007BFF" StrokeThickness="2.5" StrokeLineJoin="Round" />
                                        </Canvas>
                                    </Viewbox>
                                    <TextBlock Text="{Binding BatchSourceChartRange}" FontSize="11" Foreground="#495057" TextWrapping="Wrap" />
                                    <TextBlock Text="{Binding BatchChartTimeLabel}" FontSize="10" Foreground="#6C757D" />
                                </StackPanel>
                            </Border>
                            <Border Background="White" BorderBrush="#A9DFBF" BorderThickness="1"
                                    CornerRadius="4" Padding="10" Margin="0,0,0,8">
                                <StackPanel>
                                    <TextBlock Text="Destination drive used-space change over time" FontSize="12"
                                               FontWeight="SemiBold" Foreground="#495057" />
                                    <Viewbox Stretch="Uniform" StretchDirection="DownOnly" HorizontalAlignment="Left">
                                        <Canvas Width="520" Height="145" Background="#FAFFFA">
                                            <Line X1="30" Y1="10" X2="30" Y2="130" Stroke="#AAB4C0" />
                                            <Line X1="30" Y1="70" X2="510" Y2="70" Stroke="#AAB4C0" StrokeDashArray="3,3" />
                                            <Line X1="30" Y1="130" X2="510" Y2="130" Stroke="#AAB4C0" />
                                            <TextBlock Canvas.Left="1" Canvas.Top="7" Text="+" Foreground="#6C757D" />
                                            <TextBlock Canvas.Left="1" Canvas.Top="63" Text="0" Foreground="#6C757D" />
                                            <TextBlock Canvas.Left="1" Canvas.Top="119" Text="-" Foreground="#6C757D" />
                                            <Polyline Points="{Binding BatchTargetUsagePoints, Mode=OneWay}"
                                                      Stroke="#28A745" StrokeThickness="2.5" StrokeLineJoin="Round" />
                                        </Canvas>
                                    </Viewbox>
                                    <TextBlock Text="{Binding BatchTargetChartRange}" FontSize="11" Foreground="#495057" TextWrapping="Wrap" />
                                    <TextBlock Text="{Binding BatchChartTimeLabel}" FontSize="10" Foreground="#6C757D" />
                                </StackPanel>
                            </Border>
                            <TextBlock Text="Positive values mean less free disk space than at start. Negative values mean space was freed. This is whole-drive activity, not FileVault-only usage."
                                       FontSize="10" Foreground="#6C757D" TextWrapping="Wrap" Margin="0,0,0,8" />
'@
# Insert after destination monitor and before existing progress counts grid.
$needle = '                                    <TextBlock Text="{Binding BatchCopyTargetDriveMonitor}" TextWrapping="Wrap" FontSize="12" Foreground="#212529" />'
if (([regex]::Matches($xaml,[regex]::Escape($needle))).Count -ne 1) { throw 'Destination monitor XAML not found. No files changed.' }
$pos = $xaml.IndexOf($needle)
$endBorder = $xaml.IndexOf('                            </Border>', $pos)
if ($endBorder -lt 0) { throw 'Destination monitor closing border not found.' }
$endBorder += '                            </Border>'.Length
$xaml = $xaml.Insert($endBorder, $nl + $charts)
# All preflight checks complete. Create backups and update.
foreach ($pair in @(@($vmPath,$vm),@($xamlPath,$xaml))) {
    $path = $pair[0]; $text = $pair[1]
    $backup = "$path.increment6.bak"
    if (-not (Test-Path -LiteralPath $backup)) { Copy-Item -LiteralPath $path -Destination $backup }
    [IO.File]::WriteAllText($path,$text,(New-Object System.Text.UTF8Encoding($true)))
    Write-Host "Updated $path" -ForegroundColor Green
}
Write-Host 'Increment 6 installed. Rebuild FileVault and test on a small batch.'
Write-Warning 'Charts show total drive free-space delta, not memory/RAM or FileVault-attributed bytes. Network drive capacity may be unavailable.'
