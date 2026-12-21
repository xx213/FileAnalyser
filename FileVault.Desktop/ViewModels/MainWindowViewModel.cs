using FileVault.Core.Scanning;
using FileVault.Core.Services;
using FileVault.Data.Models;
using FileVault.Data.Repositories;
using Microsoft.VisualBasic.FileIO;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace FileVault.Desktop.ViewModels;

/// <summary>
/// ViewModel for the main application window.
/// Manages folder selection, scanning operations, and results display.
/// </summary>
public class MainWindowViewModel : INotifyPropertyChanged
{
    private readonly IFileScanner _fileScanner;
    private readonly IFileEntryRepository _fileEntryRepository;
    private readonly IScanJobRepository _scanJobRepository;
    private readonly IDuplicateDetectionService _duplicateDetectionService;
    private readonly IFileOpenService _fileOpenService;
    private readonly IFileAnalysisService _fileAnalysisService;
    private readonly IFilterService _filterService;
    private readonly IBatchCopyService _batchCopyService;
    private readonly IExportService _exportService;
    private readonly IDiskTypeDetector _diskTypeDetector;

    private string _folderPath = string.Empty;
    private string _statusMessage = "Ready to scan";
    private double _scanProgress = 0;
    private string _currentExportingFileName = string.Empty;
    private bool _isScanning = false;
    private long _totalFilesFound = 0;
    private long _totalBytesScanned = 0;
    private long _totalDuplicateGroups = 0;
    private long _totalWastedSpaceBytes = 0;
    private long _foldersScannedCount = 0;
    private DateTime? _scanStartTime;
    private TimeSpan _elapsedTime = TimeSpan.Zero;
    private bool _showAdvancedDuplicateOptions = false;
    private bool _showAdvancedStatistics = false;
    private DuplicateDetectionOptions _duplicateDetectionOptions = new();
    private FileStatistics _fileStatistics = new();
    private Dictionary<string, FileTypeStatistics> _fileTypeStatistics = [];
    private Dictionary<string, SizeRangeStatistics> _sizeRangeStatistics = [];
    private ObservableCollection<FileEntry> _largestFiles = [];
    private string? _nameFilter;
    private string? _extensionFilter;
    private long _minSizeFilter = 0;
    private long _maxSizeFilter = 0;
    private DateTime? _fromDate;
    private DateTime? _toDate;
    private bool _cloudFilesOnly = false;
    private bool _localFilesOnly = false;
    private ObservableCollection<FileEntry> _filteredResults = [];
    private string _filterSummary = "No filters applied";
    private string _databaseInfo = "Database: SQLite (FileVault.db)";
    private RangeObservableCollection<FileEntryViewModel> _fileResults = [];
    private ObservableCollection<DuplicateGroup> _duplicateGroups = [];
    private ObservableCollection<FileEntry> _originalFiles = [];
    private readonly HashSet<string> _keptFilePaths = new(StringComparer.OrdinalIgnoreCase);
    private readonly Stack<DeleteAction> _undoStack = new();
    private readonly Stack<DeleteAction> _redoStack = new();
    private bool _canUndo;
    private bool _canRedo;
    private bool _hasDuplicateAnalysisRun;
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
        //BatchChartTimeLabel = $"Elapsed: {TimeSpan.FromSeconds(seconds):hh:mm:ss} | 2-second samples | most recent 300 points";
    }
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
        ResetBatchCharts();
        UpdateBatchDiskMonitors();
        _batchDiskTimer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromSeconds(2)
        };
        _batchDiskTimer.Tick += BatchDiskTimerTick;
        _batchDiskTimer.Start();
    }
    private void BatchDiskTimerTick(object? sender, EventArgs e)
    {
        UpdateBatchDiskMonitors();
        UpdateBatchCopyElapsed();
        CaptureBatchChartSample();
    }
    private void StopBatchDiskMonitors()
    {
        if (_batchDiskTimer == null) return;
        _batchDiskTimer.Stop();
        _batchDiskTimer.Tick -= BatchDiskTimerTick;
        _batchDiskTimer = null;
        UpdateBatchDiskMonitors();
    }
    private string _batchCopyDestinationFolder = string.Empty;
    private CancellationTokenSource? _batchCopyCancellationTokenSource;
    private bool _isBatchCopying = false;
    private double _batchCopyProgress = 0;
    private string _batchCopyStatusMessage = string.Empty;
    private long _batchCopyCompletedFiles = 0;
    private long _batchCopyTotalFiles = 0;
    private long _batchCopyFailedFiles = 0;
    private string _batchCopyErrorText = string.Empty;
    private const int FileCountUpdateBatchSize = 25;
    private const int FileTableUpdateBatchSize = 100;
    private readonly List<FileEntryViewModel> _pendingScanFileResults = [];
    private readonly object _pendingScanFileResultsLock = new();
    private string _currentOperationName = "Idle";
    private long _operationFilesProcessed;
    private long _operationTotalFiles;
    private TimeSpan _operationElapsed = TimeSpan.Zero;
    private long _lastOperationProgressUpdateFilesProcessed;
    private string _duplicateProgressPhase = "Idle";
    private long _currentDuplicateGroupSizeBytes;
    private long _currentDuplicateGroupFileCount;
    private long _currentDuplicateGroupProcessedFiles;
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

    /// <summary>Gets or sets the selected folder path for scanning.</summary>
    public string FolderPath
    {
        get => _folderPath;
        set
        {
            if (_folderPath != value)
            {
                _folderPath = value;
                OnPropertyChanged(nameof(FolderPath));
                OnPropertyChanged(nameof(HasFolderSelected));
                ((RelayCommand)StartScanCommand).RaiseCanExecuteChanged();
            }
        }
    }

    /// <summary>Gets or sets the destination folder for batch copy operations.</summary>
    public string BatchCopyDestinationFolder
    {
        get => _batchCopyDestinationFolder;
        set
        {
            if (_batchCopyDestinationFolder != value)
            {
                _batchCopyDestinationFolder = value;
                OnPropertyChanged(nameof(BatchCopyDestinationFolder));
                ((RelayCommand)BatchCopyCommand).RaiseCanExecuteChanged();
            }
        }
    }

    /// <summary>Gets a value indicating whether a batch copy is in progress.</summary>
    public bool IsBatchCopying
    {
        get => _isBatchCopying;
        private set
        {
            if (_isBatchCopying != value)
            {
                _isBatchCopying = value;
                OnPropertyChanged(nameof(IsBatchCopying));
                ((RelayCommand)BatchCopyCommand).RaiseCanExecuteChanged();
                ((RelayCommand)CancelBatchCopyCommand).RaiseCanExecuteChanged();
            }
        }
    }

    /// <summary>Gets the progress percentage (0-100) of the current batch copy operation.</summary>
    public double BatchCopyProgress
    {
        get => _batchCopyProgress;
        private set
        {
            if (_batchCopyProgress != value)
            {
                _batchCopyProgress = value;
                OnPropertyChanged(nameof(BatchCopyProgress));
            }
        }
    }

    /// <summary>Gets the status message for the current batch copy operation.</summary>
    public string BatchCopyStatusMessage
    {
        get => _batchCopyStatusMessage;
        private set
        {
            if (_batchCopyStatusMessage != value)
            {
                _batchCopyStatusMessage = value;
                OnPropertyChanged(nameof(BatchCopyStatusMessage));
            }
        }
    }

    /// <summary>Gets the number of files successfully copied in the current batch copy operation.</summary>
    public long BatchCopyCompletedFiles
    {
        get => _batchCopyCompletedFiles;
        private set
        {
            if (_batchCopyCompletedFiles != value)
            {
                _batchCopyCompletedFiles = value;
                OnPropertyChanged(nameof(BatchCopyCompletedFiles));
            }
        }
    }

    /// <summary>Gets the total number of files to copy in the current batch copy operation.</summary>
    public long BatchCopyTotalFiles
    {
        get => _batchCopyTotalFiles;
        private set
        {
            if (_batchCopyTotalFiles != value)
            {
                _batchCopyTotalFiles = value;
                OnPropertyChanged(nameof(BatchCopyTotalFiles));
            }
        }
    }

    /// <summary>Gets the number of files that failed to copy in the current batch copy operation.</summary>
    public long BatchCopyFailedFiles
    {
        get => _batchCopyFailedFiles;
        private set
        {
            if (_batchCopyFailedFiles != value)
            {
                _batchCopyFailedFiles = value;
                OnPropertyChanged(nameof(BatchCopyFailedFiles));
            }
        }
    }

    /// <summary>Gets any error message from the most recent batch copy operation.</summary>
    public string BatchCopyErrorText
    {
        get => _batchCopyErrorText;
        private set
        {
            if (_batchCopyErrorText != value)
            {
                _batchCopyErrorText = value;
                OnPropertyChanged(nameof(BatchCopyErrorText));
            }
        }
    }

    /// <summary>True once a valid folder has been selected — drives badge visibility.</summary>
    public bool HasFolderSelected => !string.IsNullOrWhiteSpace(_folderPath);

    private DriveStorageType _detectedDriveType = DriveStorageType.Unknown;

    /// <summary>
    /// Gets the detected storage type for the selected folder's drive.
    /// </summary>
    public DriveStorageType DetectedDriveType
    {
        get => _detectedDriveType;
        private set
        {
            if (_detectedDriveType != value)
            {
                _detectedDriveType = value;
                OnPropertyChanged(nameof(DetectedDriveType));
                OnPropertyChanged(nameof(DetectedDriveTypeLabel));
            }
        }
    }

    /// <summary>
    /// Human-readable label shown in the UI for the detected drive type.
    /// </summary>
    public string DetectedDriveTypeLabel => _detectedDriveType switch
    {
        DriveStorageType.HDD => "💿  HDD — sequential I/O optimisation active",
        DriveStorageType.SSD => "⚡  SATA SSD — parallel I/O optimisation active",
        DriveStorageType.NVMe => "🚀  NVMe — maximum parallel I/O active",
        DriveStorageType.Network => "🌐  Network drive — moderate parallelism active",
        _ => "❓  Drive type unknown — HDD-safe defaults active"
    };

    /// <summary>
    /// Gets how many files in the current duplicate group have been processed so far.
    /// </summary>
    public long CurrentDuplicateGroupProcessedFiles
    {
        get => _currentDuplicateGroupProcessedFiles;
        private set
        {
            if (_currentDuplicateGroupProcessedFiles != value)
            {
                _currentDuplicateGroupProcessedFiles = value;
                OnPropertyChanged(nameof(CurrentDuplicateGroupProcessedFiles));
                OnPropertyChanged(nameof(DuplicateGroupProgressText));
            }
        }
    }

    /// <summary>
    /// Gets the current duplicate-detection phase.
    /// </summary>
    public string DuplicateProgressPhase
    {
        get => _duplicateProgressPhase;
        private set
        {
            if (_duplicateProgressPhase != value)
            {
                _duplicateProgressPhase = value;
                OnPropertyChanged(nameof(DuplicateProgressPhase));
            }
        }
    }

    /// <summary>
    /// Gets the size in bytes of the duplicate group currently being processed.
    /// </summary>
    public long CurrentDuplicateGroupSizeBytes
    {
        get => _currentDuplicateGroupSizeBytes;
        private set
        {
            if (_currentDuplicateGroupSizeBytes != value)
            {
                _currentDuplicateGroupSizeBytes = value;
                OnPropertyChanged(nameof(CurrentDuplicateGroupSizeBytes));
                OnPropertyChanged(nameof(DuplicateGroupProgressText));
            }
        }
    }

    /// <summary>
    /// Gets the number of files in the duplicate group currently being processed.
    /// </summary>
    public long CurrentDuplicateGroupFileCount
    {
        get => _currentDuplicateGroupFileCount;
        private set
        {
            if (_currentDuplicateGroupFileCount != value)
            {
                _currentDuplicateGroupFileCount = value;
                OnPropertyChanged(nameof(CurrentDuplicateGroupFileCount));
                OnPropertyChanged(nameof(DuplicateGroupProgressText));
            }
        }
    }

    /// <summary>
    /// Gets a text summary of the current duplicate group progress.
    /// </summary>
    public string DuplicateGroupProgressText => $"Phase: {DuplicateProgressPhase} | Group Size: {CurrentDuplicateGroupSizeBytes:N0} bytes | Group Progress: {CurrentDuplicateGroupProcessedFiles:N0}/{CurrentDuplicateGroupFileCount:N0}";

    /// <summary>
    /// Gets the current long-running operation name shown in the progress monitor.
    /// </summary>
    public string CurrentOperationName
    {
        get => _currentOperationName;
        private set
        {
            if (_currentOperationName != value)
            {
                _currentOperationName = value;
                OnPropertyChanged(nameof(CurrentOperationName));
                OnPropertyChanged(nameof(OperationProgressText));
            }
        }
    }

    /// <summary>
    /// Gets how many files have been processed for the current long-running operation.
    /// </summary>
    public long OperationFilesProcessed
    {
        get => _operationFilesProcessed;
        private set
        {
            if (_operationFilesProcessed != value)
            {
                _operationFilesProcessed = value;
                OnPropertyChanged(nameof(OperationFilesProcessed));
                OnPropertyChanged(nameof(OperationFilesRemaining));
                OnPropertyChanged(nameof(OperationEstimatedTimeRemaining));
                OnPropertyChanged(nameof(OperationProgressText));
            }
        }
    }

    /// <summary>
    /// Gets the total number of files expected for the current long-running operation.
    /// </summary>
    public long OperationTotalFiles
    {
        get => _operationTotalFiles;
        private set
        {
            if (_operationTotalFiles != value)
            {
                _operationTotalFiles = value;
                OnPropertyChanged(nameof(OperationTotalFiles));
                OnPropertyChanged(nameof(OperationFilesRemaining));
                OnPropertyChanged(nameof(OperationEstimatedTimeRemaining));
                OnPropertyChanged(nameof(OperationProgressText));
            }
        }
    }

    /// <summary>
    /// Gets how much time has elapsed for the current long-running operation.
    /// </summary>
    public TimeSpan OperationElapsed
    {
        get => _operationElapsed;
        private set
        {
            if (_operationElapsed != value)
            {
                _operationElapsed = value;
                OnPropertyChanged(nameof(OperationElapsed));
                OnPropertyChanged(nameof(OperationEstimatedTimeRemaining));
                OnPropertyChanged(nameof(OperationProgressText));
            }
        }
    }

    /// <summary>
    /// Gets the remaining files for the current long-running operation.
    /// </summary>
    public long OperationFilesRemaining => Math.Max(0L, OperationTotalFiles - OperationFilesProcessed);

    /// <summary>
    /// Gets the estimated time remaining for the current long-running operation.
    /// </summary>
    public TimeSpan? OperationEstimatedTimeRemaining
    {
        get
        {
            if (OperationFilesProcessed <= 0 || OperationTotalFiles <= 0 || OperationElapsed <= TimeSpan.Zero)
            {
                return null;
            }

            double averageSecondsPerFile = OperationElapsed.TotalSeconds / OperationFilesProcessed;
            double remainingSeconds = averageSecondsPerFile * OperationFilesRemaining;
            return TimeSpan.FromSeconds(Math.Max(0, remainingSeconds));
        }
    }

    /// <summary>
    /// Gets a compact text summary for the current long-running operation.
    /// </summary>
    public string OperationProgressText
    {
        get
        {
            string etaText = OperationEstimatedTimeRemaining.HasValue
                ? $"ETA {OperationEstimatedTimeRemaining.Value:hh\\:mm\\:ss}"
                : "ETA --:--:--";

            return $"{CurrentOperationName}: {OperationFilesProcessed}/{OperationTotalFiles} done, {OperationFilesRemaining} remaining, elapsed {OperationElapsed:hh\\:mm\\:ss}, {etaText}";
        }
    }

    /// <summary>
    /// Gets whether duplicate analysis has been run against the current file results.
    /// Used to enable exports that depend on duplicate classification.
    /// </summary>
    public bool HasDuplicateAnalysisRun
    {
        get => _hasDuplicateAnalysisRun;
        private set
        {
            if (_hasDuplicateAnalysisRun != value)
            {
                _hasDuplicateAnalysisRun = value;
                OnPropertyChanged(nameof(HasDuplicateAnalysisRun));
            }
        }
    }

    /// <summary>
    /// Gets a summary of the current duplicate detection stage results.
    /// </summary>
    public string DuplicateDetectionStageSummary
    {
        get
        {
            if (DuplicateGroups.Count == 0)
            {
                return "No duplicate stage results yet";
            }

            int candidateCount = DuplicateGroups.Count(g => g.IsQuickPrefilterCandidate && !g.IsFullyConfirmed);
            int confirmedCount = DuplicateGroups.Count(g => g.IsFullyConfirmed);

            return $"Step 1 candidates: {candidateCount} | Step 2 confirmed: {confirmedCount}";
        }
    }

    /// <summary>
    /// Gets or sets the current status message.
    /// </summary>
    public string StatusMessage
    {
        get => _statusMessage;
        set
        {
            if (_statusMessage != value)
            {
                _statusMessage = value;
                OnPropertyChanged(nameof(StatusMessage));
            }
        }
    }

    /// <summary>
    /// Full diagnostic text for the last scan error — selectable/copyable in the UI
    /// so it can be pasted straight into Copilot. Empty when no error has occurred.
    /// </summary>
    public string ScanErrorText
    {
        get => _scanErrorText;
        private set
        {
            if (_scanErrorText != value)
            {
                _scanErrorText = value;
                OnPropertyChanged(nameof(ScanErrorText));
                OnPropertyChanged(nameof(HasScanError));
            }
        }
    }

    /// <summary>
    /// True while ScanErrorText is non-empty — drives Visibility of the error panel.
    /// </summary>
    public bool HasScanError => !string.IsNullOrEmpty(ScanErrorText);

    /// <summary>
    /// Name of the file currently being exported, shown in the UI beside the export progress.
    /// </summary>
    public string CurrentExportingFileName
    {
        get => _currentExportingFileName;
        private set
        {
            if (_currentExportingFileName != value)
            {
                _currentExportingFileName = value;
                OnPropertyChanged(nameof(CurrentExportingFileName));
            }
        }
    }

    /// <summary>
    /// Gets or sets the scan progress percentage (0-100).
    /// </summary>
    public double ScanProgress
    {
        get => _scanProgress;
        set
        {
            if (_scanProgress != value)
            {
                _scanProgress = value;
                OnPropertyChanged(nameof(ScanProgress));
            }
        }
    }

    /// <summary>
    /// Gets or sets whether a scan is currently in progress.
    /// </summary>
    public bool IsScanning
    {
        get => _isScanning;
        set
        {
            if (_isScanning != value)
            {
                _isScanning = value;
                OnPropertyChanged(nameof(IsScanning));
                ((RelayCommand)StartScanCommand).RaiseCanExecuteChanged();
                ((RelayCommand)CancelScanCommand).RaiseCanExecuteChanged();
                ((RelayCommand)ClearResultsCommand).RaiseCanExecuteChanged();
                ((RelayCommand)DetectDuplicatesCommand).RaiseCanExecuteChanged();
                ((RelayCommand)QuickIdentifyDuplicatesCommand).RaiseCanExecuteChanged();
                ((RelayCommand)ConfirmDuplicatesCommand).RaiseCanExecuteChanged();
                ((RelayCommand)ExportCsvCommand).RaiseCanExecuteChanged();
                ((RelayCommand)ExportJsonCommand).RaiseCanExecuteChanged();
                ((RelayCommand)CopyAllFilesToFolderCommand).RaiseCanExecuteChanged();
                ((RelayCommand)BatchCopyCommand).RaiseCanExecuteChanged();
            }
        }
    }

    /// <summary>
    /// Gets the total number of files found in current scan.
    /// </summary>
    public long TotalFilesFound
    {
        get => _totalFilesFound;
        private set
        {
            if (_totalFilesFound != value)
            {
                _totalFilesFound = value;
                OnPropertyChanged(nameof(TotalFilesFound));
            }
        }
    }

    /// <summary>
    /// Gets the total bytes scanned in current scan.
    /// </summary>
    public long TotalBytesScanned
    {
        get => _totalBytesScanned;
        private set
        {
            if (_totalBytesScanned != value)
            {
                _totalBytesScanned = value;
                OnPropertyChanged(nameof(TotalBytesScanned));
            }
        }
    }

    /// <summary>
    /// Gets the collection of discovered files.
    /// </summary>
    public ObservableCollection<FileEntryViewModel> FileResults
    {
        get => _fileResults;
    }

    /// <summary>
    /// Adds a file entry to the file results by wrapping it in a view model.
    /// Kept to ease compatibility with existing tests and call sites.
    /// </summary>
    public void AddFileResult(FileEntry file)
    {
        ArgumentNullException.ThrowIfNull(file);
        _fileResults.Add(new FileEntryViewModel(file));
    }

    /// <summary>
    /// Gets the collection of detected duplicate groups.
    /// </summary>
    public ObservableCollection<DuplicateGroup> DuplicateGroups
    {
        get => _duplicateGroups;
    }

    /// <summary>
    /// Gets the collection of original files from detected duplicate groups.
    /// </summary>
    public ObservableCollection<FileEntry> OriginalFiles
    {
        get => _originalFiles;
    }

    /// <summary>
    /// Gets the total number of duplicate groups found.
    /// </summary>
    public long TotalDuplicateGroups
    {
        get => _totalDuplicateGroups;
        private set
        {
            if (_totalDuplicateGroups != value)
            {
                _totalDuplicateGroups = value;
                OnPropertyChanged(nameof(TotalDuplicateGroups));
            }
        }
    }

    /// <summary>
    /// Gets the total space wasted by duplicates (in bytes).
    /// </summary>
    public long TotalWastedSpaceBytes
    {
        get => _totalWastedSpaceBytes;
        private set
        {
            if (_totalWastedSpaceBytes != value)
            {
                _totalWastedSpaceBytes = value;
                OnPropertyChanged(nameof(TotalWastedSpaceBytes));
            }
        }
    }

    /// <summary>
    /// Gets the number of folders scanned during the last scan.
    /// </summary>
    public long FoldersScannedCount
    {
        get => _foldersScannedCount;
        private set
        {
            if (_foldersScannedCount != value)
            {
                _foldersScannedCount = value;
                OnPropertyChanged(nameof(FoldersScannedCount));
            }
        }
    }

    /// <summary>
    /// Gets the elapsed time of the current operation formatted as HH:MM:SS.
    /// </summary>
    public string ElapsedTimeFormatted
    {
        get => _elapsedTime.ToString(@"hh\:mm\:ss");
    }

    /// <summary>
    /// Gets the human-readable formatted wasted space.
    /// </summary>
    public string FormattedWastedSpace
    {
        get
        {
            const long kb = 1024;
            const long mb = kb * 1024;
            const long gb = mb * 1024;

            return TotalWastedSpaceBytes >= gb
                ? $"{TotalWastedSpaceBytes / (double)gb:F2} GB"
                : TotalWastedSpaceBytes >= mb
                ? $"{TotalWastedSpaceBytes / (double)mb:F2} MB"
                : TotalWastedSpaceBytes >= kb ? $"{TotalWastedSpaceBytes / (double)kb:F2} KB" : $"{TotalWastedSpaceBytes} Bytes";
        }
    }

    /// <summary>
    /// Gets or sets whether to show advanced duplicate detection options.
    /// </summary>
    public bool ShowAdvancedDuplicateOptions
    {
        get => _showAdvancedDuplicateOptions;
        set
        {
            if (_showAdvancedDuplicateOptions != value)
            {
                _showAdvancedDuplicateOptions = value;
                OnPropertyChanged(nameof(ShowAdvancedDuplicateOptions));
            }
        }
    }

    /// <summary>
    /// Gets or sets the duplicate detection options.
    /// </summary>
    public DuplicateDetectionOptions DuplicateDetectionOptions
    {
        get => _duplicateDetectionOptions;
        set
        {
            if (_duplicateDetectionOptions != value)
            {
                _duplicateDetectionOptions = value;
                OnPropertyChanged(nameof(DuplicateDetectionOptions));
            }
        }
    }

    /// <summary>
    /// Gets or sets whether to show advanced statistics.
    /// </summary>
    public bool ShowAdvancedStatistics
    {
        get => _showAdvancedStatistics;
        set
        {
            if (_showAdvancedStatistics != value)
            {
                _showAdvancedStatistics = value;
                OnPropertyChanged(nameof(ShowAdvancedStatistics));
            }
        }
    }

    /// <summary>
    /// Gets the overall file statistics from the last analysis.
    /// </summary>
    public FileStatistics FileStatistics
    {
        get => _fileStatistics;
        private set
        {
            if (_fileStatistics != value)
            {
                _fileStatistics = value;
                OnPropertyChanged(nameof(FileStatistics));
            }
        }
    }

    /// <summary>
    /// Gets file statistics broken down by type.
    /// </summary>
    public Dictionary<string, FileTypeStatistics> FileTypeStatistics
    {
        get => _fileTypeStatistics;
        private set
        {
            if (_fileTypeStatistics != value)
            {
                _fileTypeStatistics = value;
                OnPropertyChanged(nameof(FileTypeStatistics));
            }
        }
    }

    /// <summary>
    /// Gets file statistics by size range.
    /// </summary>
    public Dictionary<string, SizeRangeStatistics> SizeRangeStatistics
    {
        get => _sizeRangeStatistics;
        private set
        {
            if (_sizeRangeStatistics != value)
            {
                _sizeRangeStatistics = value;
                OnPropertyChanged(nameof(SizeRangeStatistics));
            }
        }
    }

    /// <summary>
    /// Gets the largest files found in the scan.
    /// </summary>
    public ObservableCollection<FileEntry> LargestFiles
    {
        get => _largestFiles;
        private set
        {
            if (_largestFiles != value)
            {
                _largestFiles = value;
                OnPropertyChanged(nameof(LargestFiles));
            }
        }
    }

    /// <summary>
    /// Gets or sets the name filter pattern (e.g., "*.txt").
    /// </summary>
    public string? NameFilter
    {
        get => _nameFilter;
        set
        {
            if (_nameFilter != value)
            {
                _nameFilter = value;
                OnPropertyChanged(nameof(NameFilter));
            }
        }
    }

    /// <summary>
    /// Gets or sets the extension filter (comma-separated, e.g., ".txt,.pdf").
    /// </summary>
    public string? ExtensionFilter
    {
        get => _extensionFilter;
        set
        {
            if (_extensionFilter != value)
            {
                _extensionFilter = value;
                OnPropertyChanged(nameof(ExtensionFilter));
            }
        }
    }

    /// <summary>
    /// Gets or sets the minimum file size filter in bytes.
    /// </summary>
    public long MinSizeFilter
    {
        get => _minSizeFilter;
        set
        {
            if (_minSizeFilter != value)
            {
                _minSizeFilter = value;
                OnPropertyChanged(nameof(MinSizeFilter));
            }
        }
    }

    /// <summary>
    /// Gets or sets the maximum file size filter in bytes (0 = no limit).
    /// </summary>
    public long MaxSizeFilter
    {
        get => _maxSizeFilter;
        set
        {
            if (_maxSizeFilter != value)
            {
                _maxSizeFilter = value;
                OnPropertyChanged(nameof(MaxSizeFilter));
            }
        }
    }

    /// <summary>
    /// Gets or sets the from date for file modification date filter.
    /// </summary>
    public DateTime? FromDate
    {
        get => _fromDate;
        set
        {
            if (_fromDate != value)
            {
                _fromDate = value;
                OnPropertyChanged(nameof(FromDate));
            }
        }
    }

    /// <summary>
    /// Gets or sets the to date for file modification date filter.
    /// </summary>
    public DateTime? ToDate
    {
        get => _toDate;
        set
        {
            if (_toDate != value)
            {
                _toDate = value;
                OnPropertyChanged(nameof(ToDate));
            }
        }
    }

    /// <summary>
    /// Gets or sets whether to show only cloud files.
    /// </summary>
    public bool CloudFilesOnly
    {
        get => _cloudFilesOnly;
        set
        {
            if (_cloudFilesOnly != value)
            {
                _cloudFilesOnly = value;
                OnPropertyChanged(nameof(CloudFilesOnly));
            }
        }
    }

    /// <summary>
    /// Gets or sets whether to show only local (non-cloud) files.
    /// </summary>
    public bool LocalFilesOnly
    {
        get => _localFilesOnly;
        set
        {
            if (_localFilesOnly != value)
            {
                _localFilesOnly = value;
                OnPropertyChanged(nameof(LocalFilesOnly));
            }
        }
    }

    /// <summary>
    /// Gets the filtered file results.
    /// </summary>
    public ObservableCollection<FileEntry> FilteredResults
    {
        get => _filteredResults;
        private set
        {
            if (_filteredResults != value)
            {
                _filteredResults = value;
                OnPropertyChanged(nameof(FilteredResults));
            }
        }
    }

    /// <summary>
    /// Gets a summary of applied filters.
    /// </summary>
    public string FilterSummary
    {
        get => _filterSummary;
        private set
        {
            if (_filterSummary != value)
            {
                _filterSummary = value;
                OnPropertyChanged(nameof(FilterSummary));
            }
        }
    }

    /// <summary>
    /// Gets database connection information.
    /// </summary>
    public string DatabaseInfo
    {
        get => _databaseInfo;
        private set
        {
            if (_databaseInfo != value)
            {
                _databaseInfo = value;
                OnPropertyChanged(nameof(DatabaseInfo));
            }
        }
    }

    /// <summary>
    /// Gets the current filter criteria.
    /// </summary>
    public FilterCriteria FilterCriteria => BuildFilterCriteria();

    /// <summary>
    /// Gets the command to toggle advanced statistics display.
    /// </summary>
    public ICommand ToggleAdvancedStatisticsCommand { get; }

    /// <summary>
    /// Gets the command to toggle advanced duplicate options.
    /// </summary>
    public ICommand ToggleAdvancedOptionsCommand { get; }

    /// <summary>
    /// Gets the command to select a folder.
    /// </summary>
    public ICommand SelectFolderCommand { get; }

    /// <summary>
    /// Gets the command to browse for a batch copy destination folder.
    /// </summary>
    public ICommand BrowseBatchCopyDestinationCommand { get; }

    /// <summary>
    /// Gets the command to start a batch copy operation.
    /// </summary>
    public ICommand BatchCopyCommand { get; }

    /// <summary>
    /// Gets the command to cancel a batch copy operation.
    /// </summary>
    public ICommand CancelBatchCopyCommand { get; }

    /// <summary>
    /// Gets the command to start scanning.
    /// </summary>
    public ICommand StartScanCommand { get; }

    /// <summary>
    /// Gets the command to cancel scanning.
    /// </summary>
    public ICommand CancelScanCommand { get; }

    /// <summary>
    /// Gets the command to detect duplicates in current results.
    /// </summary>
    public ICommand DetectDuplicatesCommand { get; }

    /// <summary>
    /// Gets the command to run Step 1 quick identify / prefilter duplicate detection.
    /// </summary>
    public ICommand QuickIdentifyDuplicatesCommand { get; }

    /// <summary>
    /// Gets the command to run Step 2 full duplicate confirmation.
    /// </summary>
    public ICommand ConfirmDuplicatesCommand { get; }

    /// <summary>
    /// Gets the command to apply filters to file results.
    /// </summary>
    public ICommand ApplyFiltersCommand { get; }

    /// <summary>
    /// Gets the command to clear all filters.
    /// </summary>
    public ICommand ClearFiltersCommand { get; }

    /// <summary>
    /// Gets the command to clear all found files from the results list.
    /// </summary>
    public ICommand ClearResultsCommand { get; }

    /// <summary>
    /// Gets the command to open a selected file with its default application.
    /// Parameter: full file path (string).
    /// </summary>
    public ICommand OpenFileCommand { get; }

    /// <summary>
    /// Gets the command to open the folder containing a selected file in Explorer.
    /// Parameter: full file path (string).
    /// </summary>
    public ICommand OpenFolderCommand { get; }

    /// <summary>
    /// Gets the command to mark a file as "kept" (original; no duplicate will be deleted in its place).
    /// Parameter: full file path (string).
    /// </summary>
    public ICommand KeepFileCommand { get; }

    /// <summary>
    /// Gets the command to delete a duplicate file from disk and remove it from results.
    /// Parameter: full file path (string).
    /// </summary>
    public ICommand DeleteFileCommand { get; }

    /// <summary>
    /// Gets the command to export file results to a CSV file.
    /// </summary>
    public ICommand ExportCsvCommand { get; }

    /// <summary>
    /// Gets the command to export file results to a JSON file.
    /// </summary>
    public ICommand ExportJsonCommand { get; }

    /// <summary>
    /// Gets the command to export duplicate groups to a JSON file.
    /// </summary>
    public ICommand ExportDuplicatesJsonCommand { get; }

    /// <summary>
    /// Gets the command to mark all suggested original files as files to keep.
    /// </summary>
    public ICommand KeepAllOriginalsCommand { get; }

    /// <summary>
    /// Gets the command to export all original files to a selected folder.
    /// </summary>
    public ICommand ExportOriginalsCommand { get; }

    /// <summary>
    /// Gets the command to export uniquely identified files to a selected folder.
    /// </summary>
    public ICommand ExportUniqueFilesCommand { get; }

    /// <summary>
    /// Gets the command to export a deduplicated library containing unique files and identified originals.
    /// </summary>
    public ICommand ExportDeduplicatedLibraryCommand { get; }

    /// <summary>
    /// Gets the command to delete all duplicate files in-place, keeping the identified original in each group.
    /// </summary>
    public ICommand DeleteDuplicatesCommand { get; }

    /// <summary>
    /// Gets the command to copy all scanned files to a new folder, preserving the folder structure.
    /// Available immediately after a scan — no duplicate detection required.
    /// </summary>
    public ICommand CopyAllFilesToFolderCommand { get; }

    /// <summary>
    /// Gets the command to undo the last delete operation.
    /// Restores the deleted file entry and any removed duplicate groups in memory.
    /// </summary>
    public ICommand UndoDeleteCommand { get; private set; } = null!;

    /// <summary>
    /// Gets the command to redo the last undone delete operation.
    /// </summary>
    public ICommand RedoDeleteCommand { get; private set; } = null!;

    /// <summary>
    /// Gets whether there is a delete action available to undo.
    /// </summary>
    public bool CanUndo
    {
        get => _canUndo;
        private set { _canUndo = value; OnPropertyChanged(nameof(CanUndo)); }
    }

    /// <summary>
    /// Gets whether there is a delete action available to redo.
    /// </summary>
    public bool CanRedo
    {
        get => _canRedo;
        private set { _canRedo = value; OnPropertyChanged(nameof(CanRedo)); }
    }

    private CancellationTokenSource? _scanCancellationTokenSource;

    /// <summary>
    /// Initializes a new instance of the MainWindowViewModel class.
    /// </summary>
    public MainWindowViewModel(
        IFileScanner fileScanner,
        IFileEntryRepository fileEntryRepository,
        IScanJobRepository scanJobRepository,
        IDuplicateDetectionService duplicateDetectionService,
        IFileOpenService fileOpenService,
        IFileAnalysisService fileAnalysisService,
        IFilterService filterService,
        IDiskTypeDetector diskTypeDetector,
        IBatchCopyService batchCopyService,
        IExportService? exportService = null)
    {
        _fileScanner = fileScanner ?? throw new ArgumentNullException(nameof(fileScanner));
        _fileEntryRepository = fileEntryRepository ?? throw new ArgumentNullException(nameof(fileEntryRepository));
        _scanJobRepository = scanJobRepository ?? throw new ArgumentNullException(nameof(scanJobRepository));
        _duplicateDetectionService = duplicateDetectionService ?? throw new ArgumentNullException(nameof(duplicateDetectionService));
        _fileOpenService = fileOpenService ?? throw new ArgumentNullException(nameof(fileOpenService));
        _fileAnalysisService = fileAnalysisService ?? throw new ArgumentNullException(nameof(fileAnalysisService));
        _filterService = filterService ?? throw new ArgumentNullException(nameof(filterService));
        _diskTypeDetector = diskTypeDetector ?? throw new ArgumentNullException(nameof(diskTypeDetector));
        _batchCopyService = batchCopyService ?? throw new ArgumentNullException(nameof(batchCopyService));
        _exportService = exportService ?? new ExportService();

        // Initialize database info
        InitializeDatabaseInfo();

        SelectFolderCommand = new RelayCommand(SelectFolder);
        BrowseBatchCopyDestinationCommand = new RelayCommand(BrowseBatchCopyDestination);
        BatchCopyCommand = new RelayCommand(async () => await BatchCopyAsync(), CanBatchCopy);
        CancelBatchCopyCommand = new RelayCommand(CancelBatchCopy, () => IsBatchCopying);
        StartScanCommand = new RelayCommand(async () => await StartScanAsync(), CanStartScan);
        CancelScanCommand = new RelayCommand(CancelScan, () => IsScanning);
        DetectDuplicatesCommand = new RelayCommand(async () => await DetectDuplicatesAsync(), () => FileResults.Count > 0 && !IsScanning);
        QuickIdentifyDuplicatesCommand = new RelayCommand(async () => await QuickIdentifyDuplicatesAsync(), () => FileResults.Count > 0 && !IsScanning);
        ConfirmDuplicatesCommand = new RelayCommand(async () => await ConfirmDuplicatesAsync(), () => FileResults.Count > 0 && !IsScanning);

        _fileResults.CollectionChanged += (_, _) =>
        {
            ((RelayCommand)DetectDuplicatesCommand).RaiseCanExecuteChanged();
            ((RelayCommand)QuickIdentifyDuplicatesCommand).RaiseCanExecuteChanged();
            ((RelayCommand)ConfirmDuplicatesCommand).RaiseCanExecuteChanged();
            ((RelayCommand)ClearResultsCommand).RaiseCanExecuteChanged();
            ((RelayCommand)ApplyFiltersCommand).RaiseCanExecuteChanged();
            ((RelayCommand)ExportCsvCommand).RaiseCanExecuteChanged();
            ((RelayCommand)ExportJsonCommand).RaiseCanExecuteChanged();
            ((RelayCommand)CopyAllFilesToFolderCommand).RaiseCanExecuteChanged();
            ((RelayCommand)BatchCopyCommand).RaiseCanExecuteChanged();
        };

        _duplicateGroups.CollectionChanged += (_, _) =>
        {
            ((RelayCommand)ExportDuplicatesJsonCommand).RaiseCanExecuteChanged();
            ((RelayCommand)KeepAllOriginalsCommand).RaiseCanExecuteChanged();
            ((RelayCommand)ExportUniqueFilesCommand).RaiseCanExecuteChanged();
            ((RelayCommand)DeleteDuplicatesCommand).RaiseCanExecuteChanged();
            OnPropertyChanged(nameof(DuplicateDetectionStageSummary));
        };
        _originalFiles.CollectionChanged += (_, _) => ((RelayCommand)KeepAllOriginalsCommand).RaiseCanExecuteChanged();
        ToggleAdvancedOptionsCommand = new RelayCommand(() => ShowAdvancedDuplicateOptions = !ShowAdvancedDuplicateOptions);
        ToggleAdvancedStatisticsCommand = new RelayCommand(() => ShowAdvancedStatistics = !ShowAdvancedStatistics);
        ApplyFiltersCommand = new RelayCommand(async () => await ApplyFiltersAsync(), () => FileResults.Count > 0);
        ClearFiltersCommand = new RelayCommand(ClearFilters);
        ClearResultsCommand = new RelayCommand(ClearResults, () => FileResults.Count > 0 && !IsScanning);

        OpenFileCommand = new RelayCommand(
            param => { if (param is string path) { OpenFile(path); } },
            () => true);

        OpenFolderCommand = new RelayCommand(
            param => { if (param is string path) { OpenFileFolder(path); } },
            () => true);

        KeepFileCommand = new RelayCommand(
            param => { if (param is string path) { KeepFile(path); } },
            () => true);

        DeleteFileCommand = new RelayCommand(
            param => { if (param is string path) { DeleteFile(path); } },
            () => true);

        UndoDeleteCommand = new RelayCommand(UndoDelete, () => CanUndo);
        RedoDeleteCommand = new RelayCommand(RedoDelete, () => CanRedo);

        ExportCsvCommand = new RelayCommand(
            async () => await ExportCsvAsync(),
            () => FileResults.Count > 0 && !IsScanning);

        ExportJsonCommand = new RelayCommand(
            async () => await ExportJsonAsync(),
            () => FileResults.Count > 0 && !IsScanning);

        ExportDuplicatesJsonCommand = new RelayCommand(
            async () => await ExportDuplicatesJsonAsync(),
            () => DuplicateGroups.Count > 0 && !IsScanning);

        KeepAllOriginalsCommand = new RelayCommand(
            KeepAllOriginals,
            () => OriginalFiles.Count > 0 && !IsScanning);

        ExportOriginalsCommand = new RelayCommand(async () => await ExportOriginalsAsync(), () => DuplicateGroups.Count > 0 && !IsScanning);
        ExportUniqueFilesCommand = new RelayCommand(async () => await ExportUniqueFilesAsync(), () => FileResults.Count > 0 && HasDuplicateAnalysisRun && !IsScanning);
        ExportDeduplicatedLibraryCommand = new RelayCommand(async () => await ExportDeduplicatedLibraryAsync(), () => FileResults.Count > 0 && !IsScanning);
        DeleteDuplicatesCommand = new RelayCommand(async () => await DeleteDuplicatesAsync(), () => DuplicateGroups.Any(g => g.HasIdentifiedOriginal && g.DuplicateFiles.Count > 0) && !IsScanning);
        CopyAllFilesToFolderCommand = new RelayCommand(async () => await CopyAllFilesToFolderAsync(), () => FileResults.Count > 0 && !IsScanning);
    }

    /// <summary>
    /// Initializes database connection information.
    /// </summary>
    private void InitializeDatabaseInfo()
    {
        try
        {
            string dbPath = Path.Combine(AppContext.BaseDirectory, "FileVault.db");
            bool dbExists = File.Exists(dbPath);
            string dbStatus = dbExists ? "✓ Connected" : "○ Not Yet Created";
            DatabaseInfo = $"Database: SQLite ({dbStatus}) - FileVault.db";
        }
        catch
        {
            DatabaseInfo = "Database: SQLite - FileVault.db";
        }
    }

    /// <summary>
    /// Exports a deduplicated library to a selected folder, including unique files and identified originals.
    /// </summary>
    internal async Task ExportDeduplicatedLibraryAsync()
    {
        if (FileResults.Count == 0)
        {
            StatusMessage = "No files available to export.";
            return;
        }

        string? destination = BrowseForFolder();
        if (string.IsNullOrWhiteSpace(destination) || !Directory.Exists(destination))
        {
            StatusMessage = "Invalid destination folder.";
            return;
        }

        StatusMessage = "Exporting deduplicated library...";
        ScanProgress = 0;
        StartOperationProgress("Export deduplicated library", CountDeduplicatedFilesForExport());
        DateTime operationStart = DateTime.UtcNow;
        Progress<ExportProgressInfo> progress = new(info =>
        {
            ScanProgress = info.Percentage;
            StatusMessage = $"Exporting deduplicated library... {info.Percentage}%";
            UpdateOperationProgress(
                info.ProcessedFiles,
                DateTime.UtcNow - operationStart,
                force: info.Percentage >= 100 || info.ProcessedFiles - _lastOperationProgressUpdateFilesProcessed >= FileCountUpdateBatchSize);
        });

        try
        {
            await _exportService.ExportDeduplicatedLibraryToFolderAsync(
                FileResults.Select(f => f.Model),
                DuplicateGroups,
                FolderPath,
                destination,
                progress);

            StatusMessage = $"Export complete: deduplicated library copied to {destination}";
            ScanProgress = 100;
            CompleteOperationProgress(DateTime.UtcNow - operationStart);
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error exporting deduplicated library: {ex.Message}";
            ScanProgress = 0;
            CompleteOperationProgress(OperationElapsed);
        }
    }

    /// <summary>
    /// Copies all scanned files to a user-selected folder, preserving the folder structure.
    /// Available after any scan — duplicate detection is not required.
    /// </summary>
    internal async Task CopyAllFilesToFolderAsync()
    {
        if (FileResults.Count == 0)
        {
            StatusMessage = "No files to copy. Run a scan first.";
            return;
        }

        string? destination = BrowseForFolder();
        if (string.IsNullOrWhiteSpace(destination) || !Directory.Exists(destination))
        {
            StatusMessage = "Invalid destination folder.";
            return;
        }

        StatusMessage = "Copying files to folder...";
        ScanProgress = 0;
        long totalFiles = FileResults.Count;
        StartOperationProgress("Copy all files", totalFiles);
        DateTime operationStart = DateTime.UtcNow;

        Progress<ExportProgressInfo> progress = new(info =>
        {
            ScanProgress = info.Percentage;
            StatusMessage = $"Copying files... {info.Percentage}%";
            UpdateOperationProgress(
                info.ProcessedFiles,
                DateTime.UtcNow - operationStart,
                force: info.Percentage >= 100 || info.ProcessedFiles - _lastOperationProgressUpdateFilesProcessed >= FileCountUpdateBatchSize);
        });

        Progress<string> currentFileProgress = new(name =>
        {
            CurrentExportingFileName = name;
        });

        try
        {
            await _exportService.CopyAllFilesToFolderAsync(
                FileResults.Select(f => f.Model),
                FolderPath,
                destination,
                progress,
                currentFileProgress);

            StatusMessage = $"Copy complete — {totalFiles} file(s) copied to {destination}";
            ScanProgress = 100;
            CompleteOperationProgress(DateTime.UtcNow - operationStart);
            CurrentExportingFileName = string.Empty;
            _fileOpenService.OpenFolder(destination);
        }
        catch (OperationCanceledException)
        {
            StatusMessage = "Copy cancelled.";
            ScanProgress = 0;
            CompleteOperationProgress(OperationElapsed);
            CurrentExportingFileName = string.Empty;
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error copying files: {ex.Message}";
            ScanProgress = 0;
            CompleteOperationProgress(OperationElapsed);
            CurrentExportingFileName = string.Empty;
        }
    }

    /// <summary>
    /// Deletes all duplicate files in-place, preserving the identified original in each group.
    /// Shows a confirmation dialog before proceeding.
    /// </summary>
    internal async Task DeleteDuplicatesAsync()
    {
        List<DuplicateGroup> actionableGroups = DuplicateGroups
            .Where(g => g.HasIdentifiedOriginal && g.DuplicateFiles.Count > 0)
            .ToList();

        if (actionableGroups.Count == 0)
        {
            StatusMessage = "No duplicate files to delete. Run duplicate detection first.";
            return;
        }

        long totalToDelete = actionableGroups.Sum(g => (long)g.DuplicateFiles.Count);

        if (!ConfirmDeleteDuplicates(totalToDelete))
            return;

        StatusMessage = "Deleting duplicate files...";
        ScanProgress = 0;
        StartOperationProgress("Delete duplicates", totalToDelete);
        DateTime operationStart = DateTime.UtcNow;

        Progress<ExportProgressInfo> progress = new(info =>
        {
            ScanProgress = info.Percentage;
            StatusMessage = $"Deleting duplicates... {info.Percentage}%";
            UpdateOperationProgress(
                info.ProcessedFiles,
                DateTime.UtcNow - operationStart,
                force: info.Percentage >= 100 || info.ProcessedFiles - _lastOperationProgressUpdateFilesProcessed >= FileCountUpdateBatchSize);
        });

        Progress<string> currentFileProgress = new(name =>
        {
            CurrentExportingFileName = name;
        });

        try
        {
            long deleted = await _exportService.DeleteDuplicatesAsync(
                actionableGroups,
                progress,
                currentFileProgress);

            StatusMessage = $"Deleted {deleted} duplicate file(s). Originals preserved.";
            ScanProgress = 100;
            CompleteOperationProgress(DateTime.UtcNow - operationStart);
            CurrentExportingFileName = string.Empty;
        }
        catch (OperationCanceledException)
        {
            StatusMessage = "Delete cancelled.";
            ScanProgress = 0;
            CompleteOperationProgress(OperationElapsed);
            CurrentExportingFileName = string.Empty;
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error deleting duplicates: {ex.Message}";
            ScanProgress = 0;
            CompleteOperationProgress(OperationElapsed);
            CurrentExportingFileName = string.Empty;
        }
    }

    /// <summary>
    /// Selects a folder for scanning.
    /// </summary>
    private void SelectFolder()
    {
        try
        {
            string? folderPath = BrowseForFolder();

            if (!string.IsNullOrWhiteSpace(folderPath) && Directory.Exists(folderPath))
            {
                FolderPath = folderPath;
                DetectedDriveType = _diskTypeDetector.DetectForPath(folderPath);
                StatusMessage = $"Selected: {folderPath}";
            }
            else if (!string.IsNullOrWhiteSpace(folderPath))
            {
                StatusMessage = $"Invalid folder path: {folderPath}";
            }
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error selecting folder: {ex.Message}";
        }
    }

    /// <summary>
    /// Opens the native Windows folder picker dialog.
    /// </summary>
    protected virtual string? BrowseForFolder()
    {
        System.Diagnostics.Debug.WriteLine("===== BrowseForFolder START =====");
        try
        {
            System.Diagnostics.Debug.WriteLine("Creating FolderBrowserDialog...");
            // Use Windows Forms FolderBrowserDialog - native Windows folder explorer
            FolderBrowserDialog folderBrowserDialog = new()
            {
                Description = "Select a folder to scan for files",
                ShowNewFolderButton = false
            };

            System.Diagnostics.Debug.WriteLine("Calling ShowDialog()...");
            var result = folderBrowserDialog.ShowDialog();
            System.Diagnostics.Debug.WriteLine($"ShowDialog returned: {result}");

            if (result == System.Windows.Forms.DialogResult.OK)
            {
                System.Diagnostics.Debug.WriteLine($"Dialog OK, SelectedPath: {folderBrowserDialog.SelectedPath}");
                return folderBrowserDialog.SelectedPath;
            }
            else
            {
                System.Diagnostics.Debug.WriteLine($"Dialog not OK (result={result})");
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Exception in BrowseForFolder: {ex.GetType().Name}: {ex.Message}");
            System.Diagnostics.Debug.WriteLine($"StackTrace: {ex.StackTrace}");
            StatusMessage = $"Error opening folder browser: {ex.Message}";
        }

        System.Diagnostics.Debug.WriteLine("===== BrowseForFolder END, returning NULL =====\n");
        return null;
    }

    /// <summary>
    /// Opens a folder browser for selecting the batch copy destination.
    /// </summary>
    private void BrowseBatchCopyDestination()
    {
        System.Diagnostics.Debug.WriteLine("===== BrowseBatchCopyDestination START =====");
        try
        {
            System.Diagnostics.Debug.WriteLine("Calling BrowseForFolder()...");
            string? destination = BrowseForFolder();
            System.Diagnostics.Debug.WriteLine($"BrowseForFolder returned: {destination ?? "NULL"}");

            if (!string.IsNullOrWhiteSpace(destination) && Directory.Exists(destination))
            {
                System.Diagnostics.Debug.WriteLine($"Setting BatchCopyDestinationFolder to: {destination}");
                BatchCopyDestinationFolder = destination;
                StatusMessage = $"Batch copy destination: {destination}";
                System.Diagnostics.Debug.WriteLine("BatchCopyDestinationFolder set successfully");
            }
            else
            {
                System.Diagnostics.Debug.WriteLine($"Destination invalid or doesn't exist: {destination}");
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Exception in BrowseBatchCopyDestination: {ex.GetType().Name}: {ex.Message}");
            System.Diagnostics.Debug.WriteLine($"StackTrace: {ex.StackTrace}");
            StatusMessage = $"Error selecting batch copy destination: {ex.Message}";
        }
        System.Diagnostics.Debug.WriteLine("===== BrowseBatchCopyDestination END =====\n");
    }

    /// <summary>
    /// Determines if the BatchCopyCommand can execute.
    /// </summary>
    private bool CanBatchCopy() => !string.IsNullOrWhiteSpace(BatchCopyDestinationFolder) && Directory.Exists(BatchCopyDestinationFolder) && !IsBatchCopying && !IsScanning && FileResults.Count > 0;

    /// <summary>
    /// Starts a batch copy operation to the destination folder.
    /// </summary>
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
        _batchCopyStartedUtc = DateTime.UtcNow;
        _batchCopyElapsed = TimeSpan.Zero;
        OnPropertyChanged(nameof(HasBatchCopyStarted));
        OnPropertyChanged(nameof(BatchCopyElapsedFormatted));
        IsBatchCopying = true;
        StartBatchDiskMonitors();
        BatchCopyErrorText = string.Empty;
        BatchCopyProgress = 0;
        BatchCopyCompletedFiles = 0;
        BatchCopyFailedFiles = 0;
        BatchCopyTotalFiles = files.Where(f => !string.IsNullOrWhiteSpace(f.FullPath))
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
            UpdateBatchCopyElapsed();
            CaptureBatchChartSample();
            StopBatchDiskMonitors();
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
    /// <summary>
    /// Shows a confirmation dialog before deleting duplicates. Virtual to allow override in tests.
    /// </summary>
    protected virtual bool ConfirmDeleteDuplicates(long count)
    {
        MessageBoxResult result = System.Windows.MessageBox.Show(
            $"This will permanently delete {count} duplicate file(s) from disk, keeping the identified original in each group.\n\nThis cannot be undone. Continue?",
            "Delete Duplicates",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);
        return result == MessageBoxResult.Yes;
    }

    /// <summary>
    /// Determines whether the scan command can execute.
    /// </summary>
    private bool CanStartScan()
    {
        return !IsScanning && !string.IsNullOrWhiteSpace(FolderPath) && Directory.Exists(FolderPath);
    }

    /// <summary>
    /// Starts a new folder scan asynchronously.
    /// </summary>
    private async Task StartScanAsync()
    {
        if (!Directory.Exists(FolderPath))
        {
            StatusMessage = "Invalid folder path";
            return;
        }

        IsScanning = true;
        FileResults.Clear();
        DuplicateGroups.Clear();
        OriginalFiles.Clear();
        TotalFilesFound = 0;
        TotalBytesScanned = 0;
        TotalDuplicateGroups = 0;
        TotalWastedSpaceBytes = 0;
        FoldersScannedCount = 0;
        _elapsedTime = TimeSpan.Zero;
        _scanStartTime = DateTime.UtcNow;
        ScanProgress = 0;
        HasDuplicateAnalysisRun = false;
        ScanErrorText = string.Empty;
        ScanCompletenessReport = "Scanning...";
        lock (_pendingScanFileResultsLock)
        {
            _pendingScanFileResults.Clear();
        }

        _scanCancellationTokenSource = new CancellationTokenSource();

        // Create scan job record in DB before starting (DB must exist)
        ScanJob scanJob = new()
        {
            StartPath = FolderPath,
            Status = "Running",
            IsRecursive = true
        };

        try
        {
            await _scanJobRepository.AddAsync(scanJob);
            System.Diagnostics.Debug.WriteLine($"[SCAN] Created scan job with ID {scanJob.Id}");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[SCAN] Could not create scan job in DB: {ex.Message}");
            // Non-fatal: continue scan even if DB is unavailable
        }

        try
        {
            StatusMessage = $"Scanning {FolderPath}...";

            FileScannerOptions options = new()
            {
                IsRecursive = true,
                DetectCloudFiles = true,
                BatchSize = 500
            };

            // ----------------------------------------------------------------
            // Progress<T> callbacks are marshalled to the UI thread by WPF's
            // SynchronizationContext, but ONLY when the scanner runs on a
            // background thread.  Wrapping ScanAsync in Task.Run ensures the
            // UI thread stays free to process those callbacks as they arrive,
            // giving the live-streaming "100 files at a time" behaviour.
            // ----------------------------------------------------------------
            Progress<ScanProgress> progress = new(batch =>
            {
                // Add the delta batch to the observable collection in one call
                // (RangeObservableCollection fires a single CollectionChanged)
                if (batch.NewFiles.Count > 0)
                {
                    _fileResults.AddRange(batch.NewFiles.Select(f => new FileEntryViewModel(f)));
                }

                OnScanProgress(batch);
            });

            List<FileEntry> files = await Task.Run(
                () => _fileScanner.ScanAsync(
                    FolderPath,
                    options,
                    progress,
                    _scanCancellationTokenSource.Token),
                _scanCancellationTokenSource.Token);

            System.Diagnostics.Debug.WriteLine($"[SCAN] Scanner returned {files.Count} files");
            ScanCompletenessReport = _fileScanner is FileScanner audited
                ? audited.LastScanAuditReport
                : "The injected scanner does not expose FileScanner diagnostics.";

            // Ensure every file is in FileResults (progress fires every 50 files;
            // files found between the last batch and end of scan need to be added)
            FlushPendingScanResults(force: true);
            if (System.Windows.Application.Current?.Dispatcher != null)
            {
                System.Windows.Application.Current.Dispatcher.Invoke(() =>
                {
                    HashSet<string> existing = [.. FileResults.Select(f => f.FullPath)];
                    List<FileEntryViewModel> missing = files
                        .Where(f => !existing.Contains(f.FullPath))
                        .Select(f => new FileEntryViewModel(f))
                        .ToList();

                    if (missing.Count > 0)
                    {
                        _fileResults.AddRange(missing);
                    }

                    TotalFilesFound = FileResults.Count;
                    ScanProgress = 100;
                    // StatusMessage already set by OnScanProgress IsComplete handler
                });
            }
            else
            {
                HashSet<string> existing = [.. FileResults.Select(f => f.FullPath)];
                List<FileEntryViewModel> missing = files
                    .Where(f => !existing.Contains(f.FullPath))
                    .Select(f => new FileEntryViewModel(f))
                    .ToList();
                if (missing.Count > 0)
                {
                    _fileResults.AddRange(missing);
                }
                TotalFilesFound = files.Count;
                ScanProgress = 100;
                // StatusMessage already set by OnScanProgress IsComplete handler
            }

            System.Diagnostics.Debug.WriteLine($"[SCAN] FileResults populated with {FileResults.Count} items");

            // Persist to DB and run statistics in a background task
            List<FileEntry> filesToSave = files.ToList();
            long jobId = scanJob.Id;
            _ = Task.Run(async () =>
            {
                try
                {
                    long savedCount = 0;

                    if (jobId > 0)
                    {
                        foreach (FileEntry file in filesToSave)
                        {
                            try
                            {
                                file.ScanJobId = jobId;
                                await _fileEntryRepository.AddAsync(file);
                                savedCount++;
                            }
                            catch (Exception ex)
                            {
                                System.Diagnostics.Debug.WriteLine($"[SCAN] Error saving file {file.FileName}: {ex.Message}");
                            }
                        }
                    }
                    else
                    {
                        System.Diagnostics.Debug.WriteLine("[SCAN] Skipping file persistence — scan job was not saved to DB (Id == 0).");
                    }

                    System.Diagnostics.Debug.WriteLine($"[SCAN] Background save complete: {savedCount}/{filesToSave.Count}");

                    // Update scan job status
                    try
                    {
                        scanJob.Status = "Completed";
                        scanJob.TotalFilesFound = savedCount;
                        scanJob.CompletedAt = DateTime.UtcNow;
                        await _scanJobRepository.UpdateAsync(scanJob);
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"[SCAN] Error updating scan job: {ex.Message}");
                    }

                    if (System.Windows.Application.Current?.Dispatcher != null)
                    {
                        System.Windows.Application.Current.Dispatcher.Invoke(InitializeDatabaseInfo);
                    }
                    else
                    {
                        InitializeDatabaseInfo();
                    }

                    try
                    {
                        await AnalyzeStatisticsAsync(filesToSave, CancellationToken.None);
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"[SCAN] Statistics analysis error: {ex.Message}");
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"[SCAN] Background save task error: {ex.Message}");
                }
            });
        }
        catch (OperationCanceledException)
        {
            StatusMessage = "Scan cancelled";
            ScanProgress = 0;
        }
        catch (UnauthorizedAccessException ex)
        {
            string msg = BuildScanErrorReport("UnauthorizedAccessException", ex);
            StatusMessage = "Scan failed — see error panel below";
            ScanErrorText = msg;
        }
        catch (Exception ex)
        {
            string msg = BuildScanErrorReport(ex.GetType().Name, ex);
            StatusMessage = "Scan failed — see error panel below";
            ScanErrorText = msg;
            System.Diagnostics.Debug.WriteLine($"[SCAN] Fatal scan error: {ex}");
        }
        finally
        {
            if (_fileScanner is FileScanner auditedScanner)
                ScanCompletenessReport = auditedScanner.LastScanAuditReport;
            FlushPendingScanResults(force: true);
            IsScanning = false;
            _scanCancellationTokenSource?.Dispose();
            _scanCancellationTokenSource = null;
        }
    }

    private void QueueScanResultForTable(FileEntry file)
    {
        List<FileEntryViewModel>? batch = null;

        lock (_pendingScanFileResultsLock)
        {
            _pendingScanFileResults.Add(new FileEntryViewModel(file));
            if (_pendingScanFileResults.Count >= FileTableUpdateBatchSize)
            {
                batch = [.. _pendingScanFileResults];
                _pendingScanFileResults.Clear();
            }
        }

        if (batch != null)
        {
            AddScanResultsToTable(batch, useSynchronousDispatch: false);
        }
    }

    internal void FlushPendingScanResults(bool force)
    {
        if (!force)
        {
            return;
        }

        List<FileEntryViewModel> batch;
        lock (_pendingScanFileResultsLock)
        {
            if (_pendingScanFileResults.Count == 0)
            {
                return;
            }

            batch = [.. _pendingScanFileResults];
            _pendingScanFileResults.Clear();
        }

        AddScanResultsToTable(batch, useSynchronousDispatch: true);
    }

    private void AddScanResultsToTable(List<FileEntryViewModel> batch, bool useSynchronousDispatch)
    {
        if (batch.Count == 0)
        {
            return;
        }

        void AddBatch()
        {
            _fileResults.AddRange(batch);
            TotalFilesFound = _fileResults.Count;
            // Notify commands that depend on FileResults.Count
            ((RelayCommand)BatchCopyCommand).RaiseCanExecuteChanged();
        }

        if (System.Windows.Application.Current?.Dispatcher != null)
        {
            if (useSynchronousDispatch)
            {
                System.Windows.Application.Current.Dispatcher.Invoke(AddBatch);
            }
            else
            {
                _ = System.Windows.Application.Current.Dispatcher.BeginInvoke(AddBatch);
            }
        }
        else
        {
            AddBatch();
        }
    }

    /// <summary>
    /// Cancels the current scan operation.
    /// </summary>
    private void CancelScan()
    {
        _scanCancellationTokenSource?.Cancel();
    }

    /// <summary>
    /// Clears all discovered files from the results list and resets related state.
    /// </summary>
    private void ClearResults()
    {
        FileResults.Clear();
        DuplicateGroups.Clear();
        OriginalFiles.Clear();
        FilteredResults.Clear();
        TotalFilesFound = 0;
        TotalBytesScanned = 0;
        TotalDuplicateGroups = 0;
        TotalWastedSpaceBytes = 0;
        ScanProgress = 0;
        HasDuplicateAnalysisRun = false;
        FilterSummary = "No filters applied";
        StatusMessage = "Results cleared";
        ((RelayCommand)ClearResultsCommand).RaiseCanExecuteChanged();
        ((RelayCommand)DetectDuplicatesCommand).RaiseCanExecuteChanged();
        ((RelayCommand)ApplyFiltersCommand).RaiseCanExecuteChanged();
        ((RelayCommand)ExportUniqueFilesCommand).RaiseCanExecuteChanged();
        ((RelayCommand)ExportCsvCommand).RaiseCanExecuteChanged();
        ((RelayCommand)ExportJsonCommand).RaiseCanExecuteChanged();
        ((RelayCommand)CopyAllFilesToFolderCommand).RaiseCanExecuteChanged();
    }

    /// <summary>
    /// Builds a full diagnostic error string that can be selected, copied and
    /// pasted directly into Copilot to diagnose the failure.
    /// </summary>
    private string BuildScanErrorReport(string errorType, Exception ex)
    {
        return $"""
            FILEVAULT SCAN ERROR — paste this into Copilot to diagnose
            ============================================================
            Error type : {errorType}
            Message    : {ex.Message}
            Folder     : {FolderPath}
            Time (UTC) : {DateTime.UtcNow:O}
            Files found: {TotalFilesFound}
            ------------------------------------------------------------
            Stack trace:
            {ex.StackTrace}
            ------------------------------------------------------------
            Inner exception: {ex.InnerException?.ToString() ?? "(none)"}
            ============================================================
            """;
    }

    /// <summary>
    /// Handles progress updates from the file scanner.
    /// </summary>
    private void OnScanProgress(ScanProgress progress)
    {
        // Skip straggling updates after scan was cancelled
        // (but still process if this is a unit test calling the method directly)
        if (!IsScanning && StatusMessage == "Scan cancelled")
        {
            return;
        }

        TotalBytesScanned = progress.TotalBytes;
        FoldersScannedCount = progress.FoldersScanned;

        // Update elapsed time
        if (_scanStartTime.HasValue)
        {
            _elapsedTime = DateTime.UtcNow - _scanStartTime.Value;
            OnPropertyChanged(nameof(ElapsedTimeFormatted));
        }

        if (progress.IsComplete)
        {
            TotalFilesFound = progress.FilesScanned;
            string completionText = $"Scan complete — {progress.FilesScanned} files found";
            if (progress.Errors.Count > 0)
            {
                completionText += $" ({progress.Errors.Count} directories skipped)";
            }
            StatusMessage = completionText;
            ScanProgress = 100;
        }
        else
        {
            // Batch the TotalFilesFound binding update every 25 files to avoid flooding the UI thread
            if (progress.FilesScanned % 25 == 0)
            {
                TotalFilesFound = progress.FilesScanned;
            }

            StatusMessage = $"Found {progress.FilesScanned} files in {progress.FoldersScanned} folders";
            // Cap at 95% during scan; reaches 100% on completion
            ScanProgress = Math.Min(95, progress.FilesScanned / Math.Max(1, progress.FilesScanned + 100.0) * 100);
        }
    }

    /// <summary>
    /// Detects duplicate files in the current file results.
    /// </summary>
    private async Task DetectDuplicatesAsync()
    {
        await RunDuplicateDetectionAsync(DuplicateDetectionOptions, "Detecting duplicates...");
    }

    /// <summary>
    /// Runs Step 1 quick identify / prefilter duplicate detection.
    /// </summary>
    internal async Task QuickIdentifyDuplicatesAsync()
    {
        DuplicateDetectionOptions options = new()
        {
            DetectionMethod = DuplicateDetectionOptions.DetectionMethod,
            CompareSizeFirst = DuplicateDetectionOptions.CompareSizeFirst,
            SimilarityThreshold = DuplicateDetectionOptions.SimilarityThreshold,
            IgnoreCloudFiles = true,
            FollowSymlinks = DuplicateDetectionOptions.FollowSymlinks,
            MaxFileSizeToHash = DuplicateDetectionOptions.MaxFileSizeToHash,
            UseFastHashing = DuplicateDetectionOptions.UseFastHashing,
            IncludeExtensions = DuplicateDetectionOptions.IncludeExtensions,
            ExcludeExtensions = DuplicateDetectionOptions.ExcludeExtensions,
            MinFileSizeBytes = DuplicateDetectionOptions.MinFileSizeBytes,
            EnableQuickPrefilter = true
        };

        await RunDuplicateDetectionAsync(options, "Step 1 quick identify...");
    }

    /// <summary>
    /// Runs Step 2 full duplicate confirmation.
    /// </summary>
    internal async Task ConfirmDuplicatesAsync()
    {
        DuplicateDetectionOptions options = new()
        {
            DetectionMethod = DuplicateDetectionOptions.DetectionMethod,
            CompareSizeFirst = DuplicateDetectionOptions.CompareSizeFirst,
            SimilarityThreshold = DuplicateDetectionOptions.SimilarityThreshold,
            IgnoreCloudFiles = DuplicateDetectionOptions.IgnoreCloudFiles,
            FollowSymlinks = DuplicateDetectionOptions.FollowSymlinks,
            MaxFileSizeToHash = DuplicateDetectionOptions.MaxFileSizeToHash,
            UseFastHashing = DuplicateDetectionOptions.UseFastHashing,
            IncludeExtensions = DuplicateDetectionOptions.IncludeExtensions,
            ExcludeExtensions = DuplicateDetectionOptions.ExcludeExtensions,
            MinFileSizeBytes = DuplicateDetectionOptions.MinFileSizeBytes,
            EnableQuickPrefilter = true
        };

        await RunDuplicateDetectionAsync(options, "Step 2 full identification...");
    }

    private async Task RunDuplicateDetectionAsync(DuplicateDetectionOptions options, string statusPrefix)
    {
        if (FileResults.Count == 0)
        {
            StatusMessage = "No files to analyze for duplicates";
            return;
        }

        try
        {
            StatusMessage = statusPrefix;
            DuplicateGroups.Clear();
            OriginalFiles.Clear();
            TotalDuplicateGroups = 0;
            TotalWastedSpaceBytes = 0;
            long candidateFileCount = CountDuplicateDetectionCandidateFiles(options);
            StartOperationProgress(statusPrefix, candidateFileCount);

            foreach (FileEntryViewModel file in FileResults)
            {
                file.ResetDuplicateState();
            }

            DateTime operationStart = DateTime.UtcNow;
            Progress<DuplicateDetectionProgressInfo> progress = new(info =>
            {
                ScanProgress = info.Percentage;
                StatusMessage = $"{statusPrefix} {info.Percentage}%";
                DuplicateProgressPhase = info.Phase;
                CurrentDuplicateGroupSizeBytes = info.CurrentGroupSizeBytes;
                CurrentDuplicateGroupFileCount = info.CurrentGroupFileCount;
                CurrentDuplicateGroupProcessedFiles = info.CurrentGroupProcessedFiles;
                UpdateOperationProgress(
                    info.ProcessedFiles,
                    DateTime.UtcNow - operationStart,
                    force: info.Percentage >= 100 || info.ProcessedFiles - _lastOperationProgressUpdateFilesProcessed >= FileCountUpdateBatchSize);
            });

            List<DuplicateGroup> duplicates = await _duplicateDetectionService.DetectDuplicatesAsync(
                FileResults.Select(f => f.Model).ToList(),
                options,
                progress,
                strategy: DuplicateDetectionStrategy.For(_detectedDriveType));

            foreach (DuplicateGroup group in duplicates)
            {
                DuplicateGroups.Add(group);

                foreach (FileEntry file in group.Files)
                {
                    FileEntryViewModel? fileVm = FileResults.FirstOrDefault(f => string.Equals(f.FullPath, file.FullPath, StringComparison.OrdinalIgnoreCase));
                    if (fileVm == null)
                    {
                        continue;
                    }

                    fileVm.HasDuplicates = true;

                    if (group.IsQuickPrefilterCandidate && !group.IsFullyConfirmed)
                    {
                        fileVm.IsCandidateDuplicate = true;
                        continue;
                    }

                    if (group.OriginalFile != null && string.Equals(group.OriginalFile.FullPath, file.FullPath, StringComparison.OrdinalIgnoreCase))
                    {
                        fileVm.IsOriginal = true;
                    }
                    else
                    {
                        fileVm.IsDuplicate = true;
                        fileVm.IsMarkedDuplicate = true;
                    }
                }

                // Track the original file separately
                if (group.HasIdentifiedOriginal && group.OriginalFile != null)
                {
                    // Avoid adding duplicate entries (same file might be original in multiple comparisons)
                    if (!OriginalFiles.Any(f => f.Id == group.OriginalFile.Id))
                    {
                        OriginalFiles.Add(group.OriginalFile);
                    }
                }
            }

            HasDuplicateAnalysisRun = true;
            ((RelayCommand)ExportUniqueFilesCommand).RaiseCanExecuteChanged();
            ((RelayCommand)DeleteDuplicatesCommand).RaiseCanExecuteChanged();

            TotalDuplicateGroups = duplicates.Count;
            TotalWastedSpaceBytes = duplicates.Sum(g => g.WastedSpaceBytes);

            DuplicateStatistics stats = _duplicateDetectionService.GetDuplicateStatistics(duplicates);
            StatusMessage = $"{statusPrefix} complete: Found {stats.TotalDuplicateGroups} duplicate groups, wasting {stats.FormattedWastedSpace}";
            ScanProgress = 100;
            CompleteOperationProgress(DateTime.UtcNow - operationStart);
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error detecting duplicates: {ex.Message}";
            ScanProgress = 0;
            CompleteOperationProgress(OperationElapsed);
        }
    }

    private void StartOperationProgress(string operationName, long totalFiles)
    {
        CurrentOperationName = operationName;
        OperationTotalFiles = Math.Max(0L, totalFiles);
        OperationFilesProcessed = 0;
        OperationElapsed = TimeSpan.Zero;
        _lastOperationProgressUpdateFilesProcessed = 0;
    }

    private void UpdateOperationProgress(long filesProcessed, TimeSpan elapsed, bool force)
    {
        long normalizedProcessed = Math.Min(OperationTotalFiles, Math.Max(0L, filesProcessed));
        if (!force && normalizedProcessed - _lastOperationProgressUpdateFilesProcessed < FileCountUpdateBatchSize)
        {
            return;
        }

        OperationFilesProcessed = normalizedProcessed;
        OperationElapsed = elapsed;
        _lastOperationProgressUpdateFilesProcessed = normalizedProcessed;
    }

    private void CompleteOperationProgress(TimeSpan elapsed)
    {
        OperationFilesProcessed = OperationTotalFiles;
        OperationElapsed = elapsed;
        _lastOperationProgressUpdateFilesProcessed = OperationFilesProcessed;
    }

    /// <summary>
    /// Analyzes file statistics for the current file results.
    /// </summary>
    public async Task AnalyzeStatisticsAsync(IEnumerable<FileEntry>? files = null, CancellationToken cancellationToken = default)
    {
        List<FileEntry> filesToAnalyze = files?.ToList() ?? FileResults.Select(f => f.Model).ToList();

        if (filesToAnalyze.Count == 0)
        {
            StatusMessage = "No files to analyze";
            return;
        }

        try
        {
            StatusMessage = "Analyzing file statistics...";

            Progress<int> progress = new(p =>
            {
                ScanProgress = p;
                StatusMessage = $"Analyzing statistics... {p}%";
            });

            FileStatistics statistics = await _fileAnalysisService.AnalyzeFilesAsync(
                filesToAnalyze,
                progress,
                cancellationToken);

            FileStatistics = statistics;

            Dictionary<string, FileTypeStatistics> typeStats = await _fileAnalysisService.GetStatisticsByTypeAsync(
                filesToAnalyze,
                cancellationToken);
            FileTypeStatistics = typeStats;

            Dictionary<string, SizeRangeStatistics> sizeRanges = _fileAnalysisService.GetSizeRanges(filesToAnalyze);
            SizeRangeStatistics = sizeRanges;

            List<FileEntry> largest = _fileAnalysisService.GetLargestFiles(filesToAnalyze, 10);
            LargestFiles.Clear();
            foreach (FileEntry file in largest)
            {
                LargestFiles.Add(file);
            }

            StatusMessage = $"Analysis complete: {statistics.TotalFileCount} files, {statistics.FormattedTotalBytes} total";
            ScanProgress = 100;
        }
        catch (OperationCanceledException)
        {
            StatusMessage = "Analysis cancelled";
            ScanProgress = 0;
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error analyzing statistics: {ex.Message}";
            ScanProgress = 0;
        }
    }

    /// <summary>
    /// Applies active filters to file results asynchronously.
    /// </summary>
    public async Task ApplyFiltersAsync(IEnumerable<FileEntry>? files = null, CancellationToken cancellationToken = default)
    {
        if (FileResults.Count == 0)
        {
            StatusMessage = "No files to filter";
            FilteredResults.Clear();
            FilterSummary = "No files to filter";
            return;
        }

        try
        {
            StatusMessage = "Applying filters...";
            ScanProgress = 0;

            List<FileEntry> filesToFilter = files?.ToList() ?? FileResults.Select(f => f.Model).ToList();

            Progress<int> progress = new(p =>
            {
                ScanProgress = p;
                StatusMessage = $"Applying filters... {p}%";
            });

            FilterCriteria criteria = BuildFilterCriteria();

            if (!criteria.HasActiveFilters)
            {
                FilteredResults.Clear();
                foreach (FileEntry? file in filesToFilter)
                {
                    FilteredResults.Add(file);
                }
                FilterSummary = $"No filters applied: {FilteredResults.Count} files";
                StatusMessage = FilterSummary;
                ScanProgress = 100;
                return;
            }

            List<FileEntry> filtered = await _filterService.ApplyFiltersAsync(
                filesToFilter,
                criteria,
                progress,
                cancellationToken);

            FilteredResults.Clear();
            foreach (FileEntry file in filtered)
            {
                FilteredResults.Add(file);
            }

            int excludedCount = filesToFilter.Count - filtered.Count;
            double retentionPercentage = filesToFilter.Count > 0
                ? filtered.Count / (double)filesToFilter.Count * 100
                : 0;

            FilterSummary = $"Filtered: {filtered.Count} of {filesToFilter.Count} files ({retentionPercentage:F1}% retained), {excludedCount} excluded";
            StatusMessage = FilterSummary;
            ScanProgress = 100;
        }
        catch (OperationCanceledException)
        {
            StatusMessage = "Filter operation cancelled";
            ScanProgress = 0;
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error applying filters: {ex.Message}";
            ScanProgress = 0;
        }
    }

    /// <summary>
    /// Clears all active filters and resets the filter state.
    /// </summary>
    public void ClearFilters()
    {
        NameFilter = null;
        ExtensionFilter = null;
        MinSizeFilter = 0;
        MaxSizeFilter = 0;
        FromDate = null;
        ToDate = null;
        CloudFilesOnly = false;
        LocalFilesOnly = false;

        FilteredResults.Clear();
        FilterSummary = "No filters applied";
        StatusMessage = "Filters cleared";
    }

    /// <summary>
    /// Builds a FilterCriteria object from current filter property values.
    /// </summary>
    private FilterCriteria BuildFilterCriteria()
    {
        FilterCriteria criteria = new()
        {
            NamePattern = NameFilter,
            MinSizeBytes = MinSizeFilter > 0 ? MinSizeFilter : null,
            MaxSizeBytes = MaxSizeFilter > 0 ? MaxSizeFilter : null,
            FromDate = FromDate,
            ToDate = ToDate,
            CloudFilesOnly = CloudFilesOnly,
            LocalFilesOnly = LocalFilesOnly
        };

        if (!string.IsNullOrWhiteSpace(ExtensionFilter))
        {
            List<string> extensions = ExtensionFilter
                .Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(e => e.Trim())
                .ToList();

            criteria.IncludeExtensions = extensions;
        }

        return criteria;
    }

    /// <summary>
    /// Raises the PropertyChanged event for data binding.
    /// </summary>
    protected void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    /// <summary>
    /// Occurs when a property value changes.
    /// </summary>
    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>
    /// Opens a file with its default associated application.
    /// </summary>
    public void OpenFile(string filePath)
    {
        try
        {
            _fileOpenService.OpenFile(filePath);
        }
        catch (Exception ex)
        {
            StatusMessage = $"Cannot open file: {ex.Message}";
        }
    }

    /// <summary>
    /// Opens the containing folder of a file in Explorer.
    /// </summary>
    public void OpenFileFolder(string filePath)
    {
        try
        {
            _fileOpenService.OpenContainingFolder(filePath);
        }
        catch (Exception ex)
        {
            StatusMessage = $"Cannot open folder: {ex.Message}";
        }
    }

    /// <summary>
    /// Marks a file as kept (the preferred original in its duplicate group).
    /// </summary>
    public void KeepFile(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            return;
        }

        _ = _keptFilePaths.Add(filePath);
        string fileName = Path.GetFileName(filePath);
        StatusMessage = $"Keeping: {fileName}";
    }

    /// <summary>
    /// Marks every suggested original file as a file to keep.
    /// </summary>
    public void KeepAllOriginals()
    {
        if (OriginalFiles.Count == 0)
        {
            StatusMessage = "No suggested original files to keep.";
            return;
        }

        int keptCount = 0;
        foreach (FileEntry file in OriginalFiles)
        {
            if (string.IsNullOrWhiteSpace(file.FullPath))
            {
                continue;
            }

            if (_keptFilePaths.Add(file.FullPath))
            {
                keptCount++;
            }
        }

        StatusMessage = keptCount == 1
            ? "Marked 1 suggested original file to keep."
            : $"Marked {keptCount} suggested original files to keep.";
    }

    /// <summary>
    /// Deletes a duplicate file by sending it to the Recycle Bin and removes it from
    /// results and duplicate groups. Pushes a DeleteAction onto the undo stack.
    /// </summary>
    public void DeleteFile(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            return;
        }

        try
        {
            FileEntryViewModel? entry = FileResults.FirstOrDefault(f => f.FullPath == filePath);
            int entryIndex = entry != null ? FileResults.IndexOf(entry) : -1;

            List<AffectedGroupSnapshot> affectedGroups = DuplicateGroups
                .Where(g => g.Files.Any(f => f.FullPath == filePath))
                .Select(g => new AffectedGroupSnapshot(g, g.Files.ToList()))
                .ToList();

            if (System.IO.File.Exists(filePath))
            {
                FileSystem.DeleteFile(filePath, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
            }

            if (entry != null)
            {
                _ = FileResults.Remove(entry);
            }

            List<DuplicateGroup> groupsToRemove = [];
            foreach (DuplicateGroup group in DuplicateGroups)
            {
                _ = group.Files.RemoveAll(f => f.FullPath == filePath);
                if (group.Files.Count < 2)
                {
                    groupsToRemove.Add(group);
                }
            }
            foreach (DuplicateGroup group in groupsToRemove)
            {
                _ = DuplicateGroups.Remove(group);
            }

            TotalDuplicateGroups = DuplicateGroups.Count;
            TotalWastedSpaceBytes = DuplicateGroups.Sum(g => g.WastedSpaceBytes);

            if (entry != null)
            {
                _undoStack.Push(new DeleteAction(entry, entryIndex, affectedGroups, groupsToRemove));
                _redoStack.Clear();
                CanUndo = true;
                CanRedo = false;
                ((RelayCommand)UndoDeleteCommand).RaiseCanExecuteChanged();
                ((RelayCommand)RedoDeleteCommand).RaiseCanExecuteChanged();
            }

            string fileName = Path.GetFileName(filePath);
            StatusMessage = $"Deleted: {fileName} (Ctrl+Z to undo)";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Cannot delete file: {ex.Message}";
        }
    }

    /// <summary>
    /// Undoes the last delete.
    /// </summary>
    public void UndoDelete()
    {
        if (_undoStack.Count == 0)
        {
            return;
        }

        DeleteAction action = _undoStack.Pop();
        int insertAt = Math.Min(action.OriginalIndex, FileResults.Count);
        FileResults.Insert(insertAt, action.DeletedEntry);

        foreach (AffectedGroupSnapshot snapshot in action.AffectedGroups)
        {
            snapshot.Group.Files.Clear();
            foreach (FileEntry f in snapshot.OriginalFiles)
            {
                snapshot.Group.Files.Add(f);
            }

            if (!DuplicateGroups.Contains(snapshot.Group))
            {
                DuplicateGroups.Add(snapshot.Group);
            }
        }

        TotalDuplicateGroups = DuplicateGroups.Count;
        TotalWastedSpaceBytes = DuplicateGroups.Sum(g => g.WastedSpaceBytes);

        _redoStack.Push(action);
        CanUndo = _undoStack.Count > 0;
        CanRedo = true;
        ((RelayCommand)UndoDeleteCommand).RaiseCanExecuteChanged();
        ((RelayCommand)RedoDeleteCommand).RaiseCanExecuteChanged();

        string fileName = Path.GetFileName(action.DeletedEntry.FullPath);
        StatusMessage = $"Undo: restored {fileName}";
    }

    /// <summary>
    /// Redoes the last undone delete.
    /// </summary>
    public void RedoDelete()
    {
        if (_redoStack.Count == 0)
        {
            return;
        }

        DeleteAction action = _redoStack.Pop();
        string filePath = action.DeletedEntry.FullPath;

        FileEntryViewModel? entry = FileResults.FirstOrDefault(f => f.FullPath == filePath);
        if (entry != null)
        {
            _ = FileResults.Remove(entry);
        }

        List<DuplicateGroup> groupsToRemove = [];
        foreach (DuplicateGroup group in DuplicateGroups)
        {
            _ = group.Files.RemoveAll(f => f.FullPath == filePath);
            if (group.Files.Count < 2)
            {
                groupsToRemove.Add(group);
            }
        }
        foreach (DuplicateGroup group in groupsToRemove)
        {
            _ = DuplicateGroups.Remove(group);
        }

        TotalDuplicateGroups = DuplicateGroups.Count;
        TotalWastedSpaceBytes = DuplicateGroups.Sum(g => g.WastedSpaceBytes);

        _undoStack.Push(action);
        CanUndo = true;
        CanRedo = _redoStack.Count > 0;
        ((RelayCommand)UndoDeleteCommand).RaiseCanExecuteChanged();
        ((RelayCommand)RedoDeleteCommand).RaiseCanExecuteChanged();

        string fileName = Path.GetFileName(filePath);
        StatusMessage = $"Redo: deleted {fileName}";
    }

    /// <summary>
    /// Gets a command that opens a specific file.
    /// </summary>
    public RelayCommand GetOpenFileCommand(string filePath)
    {
        return new RelayCommand(
            () => OpenFile(filePath),
            () => _fileOpenService.CanOpenFile(filePath));
    }

    /// <summary>
    /// Gets a command that opens the folder containing a file.
    /// </summary>
    public RelayCommand GetOpenFolderCommand(string filePath)
    {
        return new RelayCommand(
            () => OpenFileFolder(filePath),
            () => _fileOpenService.CanOpenFile(filePath));
    }

    /// <summary>
    /// Builds a slug filename from the scanned folder path, e.g. C:\a\b → c-a-b.
    /// </summary>
    private string BuildExportFileName(string extension)
    {
        if (string.IsNullOrWhiteSpace(FolderPath))
            return $"FileVault-Export{extension}";

        string[] parts = FolderPath.Split(
            [Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar, ':'],
            StringSplitOptions.RemoveEmptyEntries);
        string slug = string.Join("-", parts).ToLowerInvariant().Replace(" ", "_");
        foreach (char c in Path.GetInvalidFileNameChars())
            slug = slug.Replace(c.ToString(), string.Empty);
        return $"{slug}{extension}";
    }

    /// <summary>
    /// Prompts user for a save path and exports FileResults to CSV.
    /// </summary>
    public async Task ExportCsvAsync()
    {
        if (FileResults.Count == 0)
        {
            return;
        }

        string? path = PromptSaveFilePath("CSV Files (*.csv)|*.csv", BuildExportFileName(".csv"));
        if (string.IsNullOrEmpty(path))
        {
            return;
        }

        try
        {
            StatusMessage = "Exporting to CSV…";
            await _exportService.ExportToCsvAsync(FileResults.Select(f => f.Model), path);
            StatusMessage = $"Exported {FileResults.Count} files to {System.IO.Path.GetFileName(path)}";
            _fileOpenService.OpenFile(path);
        }
        catch (Exception ex)
        {
            StatusMessage = $"Export failed: {ex.Message}";
        }
    }

    /// <summary>
    /// Prompts user for a save path and exports FileResults to JSON.
    /// </summary>
    public async Task ExportJsonAsync()
    {
        if (FileResults.Count == 0)
        {
            return;
        }

        string? path = PromptSaveFilePath("JSON Files (*.json)|*.json", BuildExportFileName(".json"));
        if (string.IsNullOrEmpty(path))
        {
            return;
        }

        try
        {
            StatusMessage = "Exporting to JSON…";
            await _exportService.ExportToJsonAsync(FileResults.Select(f => f.Model), path);
            StatusMessage = $"Exported {FileResults.Count} files to {System.IO.Path.GetFileName(path)}";
            _fileOpenService.OpenFile(path);
        }
        catch (Exception ex)
        {
            StatusMessage = $"Export failed: {ex.Message}";
        }
    }

    /// <summary>
    /// Prompts user for a save path and exports DuplicateGroups to JSON.
    /// </summary>
    public async Task ExportDuplicatesJsonAsync()
    {
        if (DuplicateGroups.Count == 0)
        {
            return;
        }

        string? path = PromptSaveFilePath("JSON Files (*.json)|*.json", "FileVault-Duplicates.json");
        if (string.IsNullOrEmpty(path))
        {
            return;
        }

        try
        {
            StatusMessage = "Exporting duplicates to JSON…";
            await _exportService.ExportDuplicatesToJsonAsync(DuplicateGroups, path);
            StatusMessage = $"Exported {DuplicateGroups.Count} duplicate groups to {System.IO.Path.GetFileName(path)}";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Export failed: {ex.Message}";
        }
    }

    /// <summary>
    /// Exports all original files from duplicate groups to a selected folder, preserving folder structure.
    /// </summary>
    internal async Task ExportOriginalsAsync()
    {
        if (DuplicateGroups.Count == 0)
        {
            StatusMessage = "No duplicate groups to export originals from.";
            return;
        }

        string? destination = BrowseForFolder();
        if (string.IsNullOrWhiteSpace(destination) || !Directory.Exists(destination))
        {
            StatusMessage = "Invalid destination folder.";
            return;
        }

        StatusMessage = "Exporting original files...";
        ScanProgress = 0;
        StartOperationProgress("Export original files", CountOriginalFilesForExport());
        DateTime operationStart = DateTime.UtcNow;
        Progress<ExportProgressInfo> progress = new(info =>
        {
            ScanProgress = info.Percentage;
            StatusMessage = $"Exporting original files... {info.Percentage}%";
            UpdateOperationProgress(
                info.ProcessedFiles,
                DateTime.UtcNow - operationStart,
                force: info.Percentage >= 100 || info.ProcessedFiles - _lastOperationProgressUpdateFilesProcessed >= FileCountUpdateBatchSize);
        });
        Progress<string> currentFileProgress = new(name =>
        {
            CurrentExportingFileName = name ?? string.Empty;
            // Mark the corresponding FileEntryViewModel as exported-processed so UI shows marker
            if (!string.IsNullOrWhiteSpace(name))
            {
                // Use dispatcher to ensure UI thread update
                System.Windows.Application.Current.Dispatcher.Invoke(() =>
                {
                    FileEntryViewModel? fevm = FileResults.FirstOrDefault(f => string.Equals(f.FullPath, name, StringComparison.OrdinalIgnoreCase));
                    if (fevm != null)
                    {
                        fevm.IsExportProcessed = true;
                    }
                });
            }
        });
        try
        {
            await _exportService.ExportOriginalsToFolderAsync(
                DuplicateGroups.ToList(),
                FolderPath,
                destination,
                progress,
                currentFileProgress);
            StatusMessage = $"Export complete: originals copied to {destination}";
            ScanProgress = 100;
            CompleteOperationProgress(DateTime.UtcNow - operationStart);
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error exporting originals: {ex.Message}";
            ScanProgress = 0;
            CompleteOperationProgress(OperationElapsed);
        }
    }

    /// <summary>
    /// Exports uniquely identified files to a selected folder, preserving folder structure.
    /// </summary>
    internal async Task ExportUniqueFilesAsync()
    {
        if (FileResults.Count == 0)
        {
            StatusMessage = "No files available to export.";
            return;
        }

        string? destination = BrowseForFolder();
        if (string.IsNullOrWhiteSpace(destination) || !Directory.Exists(destination))
        {
            StatusMessage = "Invalid destination folder.";
            return;
        }

        StatusMessage = "Exporting unique files...";
        ScanProgress = 0;
        StartOperationProgress("Export unique files", CountUniqueFilesForExport());
        DateTime operationStart = DateTime.UtcNow;
        Progress<ExportProgressInfo> progress = new(info =>
        {
            ScanProgress = info.Percentage;
            StatusMessage = $"Exporting unique files... {info.Percentage}%";
            UpdateOperationProgress(
                info.ProcessedFiles,
                DateTime.UtcNow - operationStart,
                force: info.Percentage >= 100 || info.ProcessedFiles - _lastOperationProgressUpdateFilesProcessed >= FileCountUpdateBatchSize);
        });

        try
        {
            await _exportService.ExportUniqueFilesToFolderAsync(
                FileResults.Select(f => f.Model),
                DuplicateGroups,
                FolderPath,
                destination,
                progress);

            StatusMessage = $"Export complete: unique files copied to {destination}";
            ScanProgress = 100;
            CompleteOperationProgress(DateTime.UtcNow - operationStart);
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error exporting unique files: {ex.Message}";
            ScanProgress = 0;
            CompleteOperationProgress(OperationElapsed);
        }
    }

    /// <summary>
    /// Shows a SaveFileDialog and returns the chosen path, or null if cancelled.
    /// Virtual to allow override in tests.
    /// </summary>
    protected virtual string? PromptSaveFilePath(string filter, string defaultName)
    {
        Microsoft.Win32.SaveFileDialog dlg = new()
        {
            Filter = filter,
            FileName = defaultName,
            DefaultExt = System.IO.Path.GetExtension(defaultName)
        };
        return dlg.ShowDialog() == true ? dlg.FileName : null;
    }

    private long CountOriginalFilesForExport()
    {
        return DuplicateGroups
            .Where(g => g.OriginalFile != null && !string.IsNullOrWhiteSpace(g.OriginalFile.FullPath))
            .Select(g => g.OriginalFile!.FullPath)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .LongCount();
    }

    private long CountUniqueFilesForExport()
    {
        HashSet<string> duplicatePaths = new(
            DuplicateGroups.SelectMany(g => g.Files)
                .Select(f => f.FullPath),
            StringComparer.OrdinalIgnoreCase);

        return FileResults
            .Select(f => f.Model)
            .Where(f => !duplicatePaths.Contains(f.FullPath))
            .Select(f => f.FullPath)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .LongCount();
    }

    private long CountDeduplicatedFilesForExport()
    {
        HashSet<string> duplicatePaths = new(
            DuplicateGroups.SelectMany(g => g.Files)
                .Select(f => f.FullPath),
            StringComparer.OrdinalIgnoreCase);

        HashSet<string> originalPaths = new(
            DuplicateGroups
                .Where(g => g.OriginalFile != null)
                .Select(g => g.OriginalFile!.FullPath),
            StringComparer.OrdinalIgnoreCase);

        return FileResults
            .Select(f => f.Model)
            .Where(f => originalPaths.Contains(f.FullPath) || !duplicatePaths.Contains(f.FullPath))
            .Select(f => f.FullPath)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .LongCount();
    }

    private long CountDuplicateDetectionCandidateFiles(DuplicateDetectionOptions options)
    {
        IEnumerable<FileEntry> filteredFiles = FileResults
            .Select(f => f.Model)
            .Where(f => f.SizeBytes >= options.MinFileSizeBytes)
            .Where(f => options.MaxFileSizeToHash <= 0 || f.SizeBytes <= options.MaxFileSizeToHash)
            .Where(f => !options.IgnoreCloudFiles || !f.IsCloudFile)
            .Where(f => options.IncludeExtensions == null || options.IncludeExtensions.Any(e => e.Equals(Path.GetExtension(f.FileName), StringComparison.OrdinalIgnoreCase)))
            .Where(f => options.ExcludeExtensions == null || !options.ExcludeExtensions.Any(e => e.Equals(Path.GetExtension(f.FileName), StringComparison.OrdinalIgnoreCase)));

        return filteredFiles
            .GroupBy(f => f.SizeBytes)
            .Where(g => g.Count() > 1)
            .Sum(g => g.Count());
    }
}

/// <summary>
/// Represents a snapshot of a DuplicateGroup's file list before a delete operation,
/// used to restore the group during an undo.
/// </summary>
internal sealed record AffectedGroupSnapshot(DuplicateGroup Group, List<FileEntry> OriginalFiles);

/// <summary>
/// Captures all state needed to undo or redo a single file delete operation.
/// </summary>
internal sealed record DeleteAction(
    FileEntryViewModel DeletedEntry,
    int OriginalIndex,
    List<AffectedGroupSnapshot> AffectedGroups,
    List<DuplicateGroup> RemovedGroups);

/// <summary>
/// Simple relay command implementation for MVVM pattern.
/// </summary>
public class RelayCommand : ICommand
{
    private readonly Action? _execute;
    private readonly Action<object?>? _executeWithParam;
    private readonly Func<bool>? _canExecute;

    public RelayCommand(Action execute, Func<bool>? canExecute = null)
    {
        _execute = execute ?? throw new ArgumentNullException(nameof(execute));
        _canExecute = canExecute;
    }

    public RelayCommand(Action<object?> execute, Func<bool>? canExecute = null)
    {
        _executeWithParam = execute ?? throw new ArgumentNullException(nameof(execute));
        _canExecute = canExecute;
    }

    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parameter)
    {
        return _canExecute?.Invoke() ?? true;
    }

    public void Execute(object? parameter)
    {
        if (_execute != null)
        {
            _execute();
        }
        else if (_executeWithParam != null)
        {
            _executeWithParam(parameter);
        }
    }

    public void RaiseCanExecuteChanged()
    {
        CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }
}
