param([string]$Root = (Get-Location).Path)
$ErrorActionPreference = 'Stop'
function Find-One([string]$Name) {
    $items = @(Get-ChildItem -LiteralPath $Root -Recurse -File -Filter $Name | Where-Object { $_.FullName -notmatch '[\/](bin|obj|\.vs)[\/]' })
    if ($items.Count -ne 1) { throw "Expected one $Name; found $($items.Count). Nothing changed." }
    return $items[0].FullName
}
function Replace-One([string]$Text,[string]$Old,[string]$New,[string]$Label) {
    if (([regex]::Matches($Text,[regex]::Escape($Old))).Count -ne 1) { throw "Anchor missing or ambiguous: $Label. Nothing changed." }
    return $Text.Replace($Old,$New)
}
$vmPath = Find-One 'MainWindowViewModel.cs'
$xamlPath = Find-One 'ScannerPage.xaml'
$vm = [IO.File]::ReadAllText($vmPath)
$xaml = [IO.File]::ReadAllText($xamlPath)
if ($vm.Contains('BatchCopyElapsedFormatted') -or $xaml.Contains('Batch copy statistics')) { throw 'Batch statistics appear to be installed already. Nothing changed.' }
$nl = if ($vm.Contains("`r`n")) { "`r`n" } else { "`n" }
$fields = @'
    private DateTime? _batchCopyStartedUtc;
    private TimeSpan _batchCopyElapsed = TimeSpan.Zero;
    public string BatchCopyElapsedFormatted => _batchCopyElapsed.ToString(@"hh\:mm\:ss");
    public bool HasBatchCopyStarted => _batchCopyStartedUtc.HasValue;
    private void UpdateBatchCopyElapsed()
    {
        if (!_batchCopyStartedUtc.HasValue) return;
        _batchCopyElapsed = DateTime.UtcNow - _batchCopyStartedUtc.Value;
        OnPropertyChanged(nameof(BatchCopyElapsedFormatted));
    }
'@
$vm = Replace-One $vm '    private DispatcherTimer? _batchDiskTimer;' ($fields + $nl + '    private DispatcherTimer? _batchDiskTimer;') 'disk monitor fields'
$block_tick=@'
    private void BatchDiskTimerTick(object? sender, EventArgs e)
    {
        UpdateBatchDiskMonitors();
        UpdateBatchCopyElapsed();
    }
'@
$vm = Replace-One $vm '    private void BatchDiskTimerTick(object? sender, EventArgs e) => UpdateBatchDiskMonitors();' $block_tick 'disk timer tick'
$block_start=@'
        _batchCopyStartedUtc = DateTime.UtcNow;
        _batchCopyElapsed = TimeSpan.Zero;
        OnPropertyChanged(nameof(HasBatchCopyStarted));
        OnPropertyChanged(nameof(BatchCopyElapsedFormatted));
        IsBatchCopying = true;
'@
$vm = Replace-One $vm '        IsBatchCopying = true;' $block_start 'batch copy start'
$block_finish=@'
            UpdateBatchCopyElapsed();
            StopBatchDiskMonitors();
'@
$vm = Replace-One $vm '            StopBatchDiskMonitors();' $block_finish 'batch copy finish'
# UI is intentionally outside the IsBatchCopying-only progress border so it remains after completion.
$cards = @'
                    <!-- Batch copy statistics: processed is not necessarily copied successfully -->
                    <Border Background="White" BorderBrush="#DEE2E6" BorderThickness="1"
                            CornerRadius="6" Padding="16" Margin="0,0,0,12"
                            Visibility="{Binding HasBatchCopyStarted, Converter={StaticResource BoolToVisibilityConverter}}">
                        <StackPanel>
                            <TextBlock Text="Batch copy statistics" FontSize="16" FontWeight="SemiBold"
                                       Foreground="#212529" Margin="0,0,0,4" />
                            <TextBlock Text="Processed includes copied, skipped and failed files. These are operation counters, not verified backup totals."
                                       FontSize="11" Foreground="#6C757D" TextWrapping="Wrap" Margin="0,0,0,12" />
                            <UniformGrid Columns="3">
                                <Border Background="#EEF6FF" BorderBrush="#B6D4FF" BorderThickness="1"
                                        CornerRadius="4" Padding="14" Margin="0,0,8,0">
                                    <StackPanel>
                                        <TextBlock Text="Processed files" FontSize="11" Foreground="#6C757D" />
                                        <TextBlock Text="{Binding BatchCopyCompletedFiles, Mode=OneWay}" FontSize="20"
                                                   FontWeight="Bold" Foreground="#007BFF" />
                                    </StackPanel>
                                </Border>
                                <Border Background="#F0FFF0" BorderBrush="#A9DFBF" BorderThickness="1"
                                        CornerRadius="4" Padding="14" Margin="0,0,8,0">
                                    <StackPanel>
                                        <TextBlock Text="Files in batch" FontSize="11" Foreground="#6C757D" />
                                        <TextBlock Text="{Binding BatchCopyTotalFiles, Mode=OneWay}" FontSize="20"
                                                   FontWeight="Bold" Foreground="#28A745" />
                                    </StackPanel>
                                </Border>
                                <Border Background="#FFF5F5" BorderBrush="#F5C6CB" BorderThickness="1"
                                        CornerRadius="4" Padding="14">
                                    <StackPanel>
                                        <TextBlock Text="Elapsed time" FontSize="11" Foreground="#6C757D" />
                                        <TextBlock Text="{Binding BatchCopyElapsedFormatted, Mode=OneWay}" FontSize="20"
                                                   FontWeight="Bold" Foreground="#DC3545" />
                                    </StackPanel>
                                </Border>
                            </UniformGrid>
                        </StackPanel>
                    </Border>

'@
$xaml = Replace-One $xaml '                    <!-- Error display -->' ($cards + '                    <!-- Error display -->') 'batch copy error panel'
# Preflight complete. Back up before writing.
foreach ($pair in @(@($vmPath,$vm),@($xamlPath,$xaml))) {
    $path = $pair[0]; $text = $pair[1]
    $backup = "$path.increment5.bak"
    if (-not (Test-Path -LiteralPath $backup)) { Copy-Item -LiteralPath $path -Destination $backup }
    [IO.File]::WriteAllText($path,$text,(New-Object System.Text.UTF8Encoding($true)))
    Write-Host "Updated $path" -ForegroundColor Green
}
Write-Host 'Batch copy statistics added. Rebuild FileVault and test a small batch.'
