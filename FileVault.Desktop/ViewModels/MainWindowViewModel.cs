using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Windows.Input;
using FileVault.Core.Scanning;
using FileVault.Core.Services;
using FileVault.Data.Models;
using FileVault.Data.Repositories;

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

    private string _folderPath = string.Empty;
    private string _statusMessage = "Ready to scan";
    private double _scanProgress = 0;
    private bool _isScanning = false;
    private int _totalFilesFound = 0;
    private long _totalBytesScanned = 0;
    private int _totalDuplicateGroups = 0;
    private long _totalWastedSpaceBytes = 0;
    private bool _showAdvancedDuplicateOptions = false;
    private bool _showAdvancedStatistics = false;
    private DuplicateDetectionOptions _duplicateDetectionOptions = new();
    private FileStatistics _fileStatistics = new();
    private Dictionary<string, FileTypeStatistics> _fileTypeStatistics = new();
    private Dictionary<string, SizeRangeStatistics> _sizeRangeStatistics = new();
    private ObservableCollection<FileEntry> _largestFiles = new();

    /// <summary>
    /// Gets or sets the selected folder path for scanning.
    /// </summary>
    public string FolderPath
    {
        get => _folderPath;
        set
        {
            if (_folderPath != value)
            {
                _folderPath = value;
                OnPropertyChanged(nameof(FolderPath));
                ((RelayCommand)StartScanCommand).RaiseCanExecuteChanged();
            }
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
            }
        }
    }

    /// <summary>
    /// Gets the total number of files found in current scan.
    /// </summary>
    public int TotalFilesFound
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
    public ObservableCollection<FileEntry> FileResults { get; } = new();

    /// <summary>
    /// Gets the collection of detected duplicate groups.
    /// </summary>
    public ObservableCollection<DuplicateGroup> DuplicateGroups { get; } = new();

    /// <summary>
    /// Gets the total number of duplicate groups found.
    /// </summary>
    public int TotalDuplicateGroups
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
    /// Gets the human-readable formatted wasted space.
    /// </summary>
    public string FormattedWastedSpace
    {
        get
        {
            const long kb = 1024;
            const long mb = kb * 1024;
            const long gb = mb * 1024;

            if (TotalWastedSpaceBytes >= gb)
                return $"{TotalWastedSpaceBytes / (double)gb:F2} GB";
            if (TotalWastedSpaceBytes >= mb)
                return $"{TotalWastedSpaceBytes / (double)mb:F2} MB";
            if (TotalWastedSpaceBytes >= kb)
                return $"{TotalWastedSpaceBytes / (double)kb:F2} KB";

            return $"{TotalWastedSpaceBytes} Bytes";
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
        IFileAnalysisService fileAnalysisService)
    {
        _fileScanner = fileScanner ?? throw new ArgumentNullException(nameof(fileScanner));
        _fileEntryRepository = fileEntryRepository ?? throw new ArgumentNullException(nameof(fileEntryRepository));
        _scanJobRepository = scanJobRepository ?? throw new ArgumentNullException(nameof(scanJobRepository));
        _duplicateDetectionService = duplicateDetectionService ?? throw new ArgumentNullException(nameof(duplicateDetectionService));
        _fileOpenService = fileOpenService ?? throw new ArgumentNullException(nameof(fileOpenService));
        _fileAnalysisService = fileAnalysisService ?? throw new ArgumentNullException(nameof(fileAnalysisService));

        SelectFolderCommand = new RelayCommand(SelectFolder);
        StartScanCommand = new RelayCommand(async () => await StartScanAsync(), CanStartScan);
        CancelScanCommand = new RelayCommand(CancelScan, () => IsScanning);
        DetectDuplicatesCommand = new RelayCommand(async () => await DetectDuplicatesAsync(), () => FileResults.Count > 0 && !IsScanning);
        ToggleAdvancedOptionsCommand = new RelayCommand(() => ShowAdvancedDuplicateOptions = !ShowAdvancedDuplicateOptions);
        ToggleAdvancedStatisticsCommand = new RelayCommand(() => ShowAdvancedStatistics = !ShowAdvancedStatistics);
    }

    /// <summary>
    /// Selects a folder for scanning (allows manual entry or dialog).
    /// </summary>
    private void SelectFolder()
    {
        // Folder selection would be implemented here
        // Could use platform-specific dialogs or allow manual entry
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
        TotalFilesFound = 0;
        TotalBytesScanned = 0;
        ScanProgress = 0;

        _scanCancellationTokenSource = new CancellationTokenSource();

        try
        {
            StatusMessage = $"Scanning {FolderPath}...";

            var options = new FileScannerOptions
            {
                IsRecursive = true,
                DetectCloudFiles = true,
                BatchSize = 500
            };

            var progress = new Progress<ScanProgress>(OnScanProgress);

            var files = await _fileScanner.ScanAsync(
                FolderPath,
                options,
                progress,
                _scanCancellationTokenSource.Token);

            // Create scan job record
            var scanJob = new ScanJob
            {
                StartPath = FolderPath,
                Status = "Completed",
                TotalFilesFound = files.Count,
                IsRecursive = true,
                CompletedAt = DateTime.UtcNow
            };

            await _scanJobRepository.AddAsync(scanJob);

            // Save files to database
            if (files.Count > 0)
            {
                foreach (var file in files)
                {
                    file.ScanJobId = scanJob.Id;
                    FileResults.Add(file);
                }

                await _fileEntryRepository.AddRangeAsync(files);
            }

            StatusMessage = $"Scan complete: {files.Count} files found";
            ScanProgress = 100;
        }
        catch (OperationCanceledException)
        {
            StatusMessage = "Scan cancelled";
            ScanProgress = 0;
        }
        catch (UnauthorizedAccessException ex)
        {
            StatusMessage = $"Access denied: {ex.Message}";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error: {ex.Message}";
        }
        finally
        {
            IsScanning = false;
            _scanCancellationTokenSource?.Dispose();
            _scanCancellationTokenSource = null;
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
    /// Handles progress updates from the file scanner.
    /// </summary>
    private void OnScanProgress(ScanProgress progress)
    {
        TotalFilesFound = progress.FilesScanned;
        TotalBytesScanned = progress.TotalBytes;
        StatusMessage = $"Found {progress.FilesScanned} files in {progress.FoldersScanned} folders";

        // Estimate progress percentage
        if (progress.Elapsed.TotalSeconds > 0)
        {
            ScanProgress = Math.Min(95, progress.FilesScanned * 0.1);
        }
    }

    /// <summary>
    /// Detects duplicate files in the current file results.
    /// </summary>
    private async Task DetectDuplicatesAsync()
    {
        if (FileResults.Count == 0)
        {
            StatusMessage = "No files to analyze for duplicates";
            return;
        }

        try
        {
            StatusMessage = "Detecting duplicates...";
            DuplicateGroups.Clear();
            TotalDuplicateGroups = 0;
            TotalWastedSpaceBytes = 0;

            var progress = new Progress<int>(p =>
            {
                ScanProgress = p;
                StatusMessage = $"Detecting duplicates... {p}%";
            });

            var duplicates = await _duplicateDetectionService.DetectDuplicatesAsync(
                FileResults.ToList(),
                DuplicateDetectionOptions,
                progress);

            foreach (var group in duplicates)
            {
                DuplicateGroups.Add(group);
            }

            TotalDuplicateGroups = duplicates.Count;
            TotalWastedSpaceBytes = duplicates.Sum(g => g.WastedSpaceBytes);

            var stats = _duplicateDetectionService.GetDuplicateStatistics(duplicates);
            StatusMessage = $"Found {stats.TotalDuplicateGroups} duplicate groups, wasting {stats.FormattedWastedSpace}";
            ScanProgress = 100;
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error detecting duplicates: {ex.Message}";
            ScanProgress = 0;
        }
    }

    /// <summary>
    /// Analyzes file statistics for the current file results.
    /// </summary>
    public async Task AnalyzeStatisticsAsync(IEnumerable<FileEntry>? files = null, CancellationToken cancellationToken = default)
    {
        var filesToAnalyze = files?.ToList() ?? FileResults.ToList();

        if (filesToAnalyze.Count == 0)
        {
            StatusMessage = "No files to analyze";
            return;
        }

        try
        {
            StatusMessage = "Analyzing file statistics...";

            var progress = new Progress<int>(p =>
            {
                ScanProgress = p;
                StatusMessage = $"Analyzing statistics... {p}%";
            });

            // Run main analysis
            var statistics = await _fileAnalysisService.AnalyzeFilesAsync(
                filesToAnalyze,
                progress,
                cancellationToken);

            FileStatistics = statistics;

            // Get type statistics
            var typeStats = await _fileAnalysisService.GetStatisticsByTypeAsync(
                filesToAnalyze,
                cancellationToken);
            FileTypeStatistics = typeStats;

            // Get size ranges
            var sizeRanges = _fileAnalysisService.GetSizeRanges(filesToAnalyze);
            SizeRangeStatistics = sizeRanges;

            // Get largest files
            var largest = _fileAnalysisService.GetLargestFiles(filesToAnalyze, 10);
            LargestFiles.Clear();
            foreach (var file in largest)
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
    /// Gets a command that opens a specific file.
    /// </summary>
    public RelayCommand GetOpenFileCommand(string filePath)
    {
        return new RelayCommand(
            () => OpenFile(filePath),
            () => _fileOpenService.CanOpenFile(filePath)
        );
    }

    /// <summary>
    /// Gets a command that opens the folder containing a file.
    /// </summary>
    public RelayCommand GetOpenFolderCommand(string filePath)
    {
        return new RelayCommand(
            () => OpenFileFolder(filePath),
            () => _fileOpenService.CanOpenFile(filePath)
        );
    }
}

/// <summary>
/// Simple relay command implementation for MVVM pattern.
/// </summary>
public class RelayCommand : ICommand
{
    private readonly Action? _execute;
    private readonly Action<object?>? _executeWithParam;
    private readonly Func<bool>? _canExecute;

    /// <summary>
    /// Initializes a new instance with an action and optional can-execute predicate.
    /// </summary>
    public RelayCommand(Action execute, Func<bool>? canExecute = null)
    {
        _execute = execute ?? throw new ArgumentNullException(nameof(execute));
        _canExecute = canExecute;
    }

    /// <summary>
    /// Initializes a new instance with a parameterized action and optional can-execute predicate.
    /// </summary>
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

    /// <summary>
    /// Raises the CanExecuteChanged event to notify UI of command availability changes.
    /// </summary>
    public void RaiseCanExecuteChanged()
    {
        CanExecuteChanged?.Invoke(this, EventArgs.Empty);
    }
}
