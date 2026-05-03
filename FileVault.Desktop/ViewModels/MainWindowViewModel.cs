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
    private readonly IFilterService _filterService;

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
    private string? _nameFilter;
    private string? _extensionFilter;
    private long _minSizeFilter = 0;
    private long _maxSizeFilter = 0;
    private DateTime? _fromDate;
    private DateTime? _toDate;
    private bool _cloudFilesOnly = false;
    private bool _localFilesOnly = false;
    private ObservableCollection<FileEntry> _filteredResults = new();
    private string _filterSummary = "No filters applied";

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
    /// Gets the collection of original files from detected duplicate groups.
    /// </summary>
    public ObservableCollection<FileEntry> OriginalFiles { get; } = new();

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
    /// Gets the command to apply filters to file results.
    /// </summary>
    public ICommand ApplyFiltersCommand { get; }

    /// <summary>
    /// Gets the command to clear all filters.
    /// </summary>
    public ICommand ClearFiltersCommand { get; }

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
        IFilterService filterService)
    {
        _fileScanner = fileScanner ?? throw new ArgumentNullException(nameof(fileScanner));
        _fileEntryRepository = fileEntryRepository ?? throw new ArgumentNullException(nameof(fileEntryRepository));
        _scanJobRepository = scanJobRepository ?? throw new ArgumentNullException(nameof(scanJobRepository));
        _duplicateDetectionService = duplicateDetectionService ?? throw new ArgumentNullException(nameof(duplicateDetectionService));
        _fileOpenService = fileOpenService ?? throw new ArgumentNullException(nameof(fileOpenService));
        _fileAnalysisService = fileAnalysisService ?? throw new ArgumentNullException(nameof(fileAnalysisService));
        _filterService = filterService ?? throw new ArgumentNullException(nameof(filterService));

        SelectFolderCommand = new RelayCommand(SelectFolder);
        StartScanCommand = new RelayCommand(async () => await StartScanAsync(), CanStartScan);
        CancelScanCommand = new RelayCommand(CancelScan, () => IsScanning);
        DetectDuplicatesCommand = new RelayCommand(async () => await DetectDuplicatesAsync(), () => FileResults.Count > 0 && !IsScanning);
        ToggleAdvancedOptionsCommand = new RelayCommand(() => ShowAdvancedDuplicateOptions = !ShowAdvancedDuplicateOptions);
        ToggleAdvancedStatisticsCommand = new RelayCommand(() => ShowAdvancedStatistics = !ShowAdvancedStatistics);
        ApplyFiltersCommand = new RelayCommand(async () => await ApplyFiltersAsync(), () => FileResults.Count > 0);
        ClearFiltersCommand = new RelayCommand(ClearFilters);
    }

    /// <summary>
    /// Selects a folder for scanning.
    /// </summary>
    private void SelectFolder()
    {
        try
        {
            var folderPath = BrowseForFolder();

            if (!string.IsNullOrWhiteSpace(folderPath) && Directory.Exists(folderPath))
            {
                FolderPath = folderPath;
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
    /// Opens folder browser dialog or fallback input.
    /// </summary>
    private string? BrowseForFolder()
    {
        try
        {
            // Try using Windows Forms FolderBrowserDialog
            var formType = Type.GetType("System.Windows.Forms.FolderBrowserDialog, System.Windows.Forms");
            if (formType != null)
            {
                dynamic dialog = Activator.CreateInstance(formType)!;
                dialog.Description = "Select a folder to scan for files";
                dialog.ShowNewFolderButton = false;

                // Call ShowDialog - returns DialogResult.OK (1)
                int result = dialog.ShowDialog();

                if (result == 1) // DialogResult.OK
                {
                    string selectedPath = dialog.SelectedPath;
                    return string.IsNullOrWhiteSpace(selectedPath) ? null : selectedPath;
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"FolderBrowserDialog error: {ex.Message}");
        }

        // Fallback to InputBox
        try
        {
            var result = Microsoft.VisualBasic.Interaction.InputBox(
                "Enter folder path to scan:",
                "Select Folder",
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments));

            return string.IsNullOrWhiteSpace(result) ? null : result;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"InputBox error: {ex.Message}");
            return null;
        }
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
            OriginalFiles.Clear();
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

            var filesToFilter = files?.ToList() ?? FileResults.ToList();

            var progress = new Progress<int>(p =>
            {
                ScanProgress = p;
                StatusMessage = $"Applying filters... {p}%";
            });

            var criteria = BuildFilterCriteria();

            if (!criteria.HasActiveFilters)
            {
                FilteredResults.Clear();
                foreach (var file in filesToFilter)
                {
                    FilteredResults.Add(file);
                }
                FilterSummary = $"No filters applied: {FilteredResults.Count} files";
                StatusMessage = FilterSummary;
                ScanProgress = 100;
                return;
            }

            var filtered = await _filterService.ApplyFiltersAsync(
                filesToFilter,
                criteria,
                progress,
                cancellationToken);

            FilteredResults.Clear();
            foreach (var file in filtered)
            {
                FilteredResults.Add(file);
            }

            var excludedCount = filesToFilter.Count - filtered.Count;
            var retentionPercentage = filesToFilter.Count > 0 
                ? (filtered.Count / (double)filesToFilter.Count) * 100 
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
        var criteria = new FilterCriteria
        {
            NamePattern = NameFilter,
            MinSizeBytes = MinSizeFilter > 0 ? MinSizeFilter : null,
            MaxSizeBytes = MaxSizeFilter > 0 ? MaxSizeFilter : null,
            FromDate = FromDate,
            ToDate = ToDate,
            CloudFilesOnly = CloudFilesOnly,
            LocalFilesOnly = LocalFilesOnly
        };

        // Parse extension filter (comma-separated)
        if (!string.IsNullOrWhiteSpace(ExtensionFilter))
        {
            var extensions = ExtensionFilter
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
