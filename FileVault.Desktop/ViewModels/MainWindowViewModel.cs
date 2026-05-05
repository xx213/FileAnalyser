using FileVault.Core.Scanning;
using FileVault.Core.Services;
using FileVault.Data.Models;
using FileVault.Data.Repositories;
using Microsoft.VisualBasic.FileIO;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Windows.Forms;
using System.Windows.Input;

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
    private readonly IExportService _exportService;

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
    private ObservableCollection<FileEntryViewModel> _fileResults = [];
    private ObservableCollection<DuplicateGroup> _duplicateGroups = [];
    private ObservableCollection<FileEntry> _originalFiles = [];
    private readonly HashSet<string> _keptFilePaths = new(StringComparer.OrdinalIgnoreCase);
    private readonly Stack<DeleteAction> _undoStack = new();
    private readonly Stack<DeleteAction> _redoStack = new();
    private bool _canUndo;
    private bool _canRedo;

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
    /// Gets the command to export a deduplicated library containing unique files and identified originals.
    /// </summary>
    public ICommand ExportDeduplicatedLibraryCommand { get; }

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
        IExportService? exportService = null)
    {
        _fileScanner = fileScanner ?? throw new ArgumentNullException(nameof(fileScanner));
        _fileEntryRepository = fileEntryRepository ?? throw new ArgumentNullException(nameof(fileEntryRepository));
        _scanJobRepository = scanJobRepository ?? throw new ArgumentNullException(nameof(scanJobRepository));
        _duplicateDetectionService = duplicateDetectionService ?? throw new ArgumentNullException(nameof(duplicateDetectionService));
        _fileOpenService = fileOpenService ?? throw new ArgumentNullException(nameof(fileOpenService));
        _fileAnalysisService = fileAnalysisService ?? throw new ArgumentNullException(nameof(fileAnalysisService));
        _filterService = filterService ?? throw new ArgumentNullException(nameof(filterService));
        _exportService = exportService ?? new ExportService();

        // Initialize database info
        InitializeDatabaseInfo();

        SelectFolderCommand = new RelayCommand(SelectFolder);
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
        };

        _duplicateGroups.CollectionChanged += (_, _) =>
        {
            ((RelayCommand)ExportDuplicatesJsonCommand).RaiseCanExecuteChanged();
            ((RelayCommand)KeepAllOriginalsCommand).RaiseCanExecuteChanged();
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
        ExportDeduplicatedLibraryCommand = new RelayCommand(async () => await ExportDeduplicatedLibraryAsync(), () => FileResults.Count > 0 && !IsScanning);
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
        Progress<int> progress = new(p =>
        {
            ScanProgress = p;
            StatusMessage = $"Exporting deduplicated library... {p}%";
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
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error exporting deduplicated library: {ex.Message}";
            ScanProgress = 0;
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
        try
        {
            // Use Windows Forms FolderBrowserDialog - native Windows folder explorer
            FolderBrowserDialog folderBrowserDialog = new()
            {
                Description = "Select a folder to scan for files",
                ShowNewFolderButton = false
            };

            if (folderBrowserDialog.ShowDialog() == System.Windows.Forms.DialogResult.OK)
            {
                return folderBrowserDialog.SelectedPath;
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"FolderBrowserDialog error: {ex.Message}");
            StatusMessage = $"Error opening folder browser: {ex.Message}";
        }

        return null;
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
        ScanProgress = 0;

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

            // Stream each discovered file straight to the DataGrid via progress callback
            Progress<ScanProgress> progress = new(p =>
            {
                OnScanProgress(p);

                if (p.LatestFile != null)
                {
                    FileEntryViewModel vm = new(p.LatestFile);
                    if (System.Windows.Application.Current?.Dispatcher != null)
                    {
                        _ = System.Windows.Application.Current.Dispatcher.BeginInvoke(() =>
                        {
                            FileResults.Add(vm);
                        });
                    }
                    else
                    {
                        FileResults.Add(vm);
                    }
                }
            });

            List<FileEntry> files = await _fileScanner.ScanAsync(
                FolderPath,
                options,
                progress,
                _scanCancellationTokenSource.Token);

            System.Diagnostics.Debug.WriteLine($"[SCAN] Scanner returned {files.Count} files");

            // Ensure every file is in FileResults (progress fires every 50 files;
            // files found between the last batch and end of scan need to be added)
            if (System.Windows.Application.Current?.Dispatcher != null)
            {
                System.Windows.Application.Current.Dispatcher.Invoke(() =>
                {
                    HashSet<string> existing = [.. FileResults.Select(f => f.FullPath)];
                    foreach (FileEntry file in files)
                    {
                        if (!existing.Contains(file.FullPath))
                        {
                            FileResults.Add(new FileEntryViewModel(file));
                        }
                    }
                    TotalFilesFound = FileResults.Count;
                    ScanProgress = 100;
                    StatusMessage = $"Scan complete: {FileResults.Count} files found";
                });
            }
            else
            {
                foreach (FileEntry file in files)
                {
                    if (!FileResults.Any(f => f.FullPath == file.FullPath))
                    {
                        FileResults.Add(new FileEntryViewModel(file));
                    }
                }
                TotalFilesFound = files.Count;
                ScanProgress = 100;
                StatusMessage = $"Scan complete: {files.Count} files found";
            }

            System.Diagnostics.Debug.WriteLine($"[SCAN] FileResults populated with {FileResults.Count} items");

            // Persist to DB and run statistics in a background task
            List<FileEntry> filesToSave = files.ToList();
            int jobId = scanJob.Id;
            _ = Task.Run(async () =>
            {
                try
                {
                    int savedCount = 0;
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
            StatusMessage = $"Access denied: {ex.Message}";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error: {ex.Message}";
            System.Diagnostics.Debug.WriteLine($"[SCAN] Fatal scan error: {ex}");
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
        FilterSummary = "No filters applied";
        StatusMessage = "Results cleared";
        ((RelayCommand)ClearResultsCommand).RaiseCanExecuteChanged();
        ((RelayCommand)DetectDuplicatesCommand).RaiseCanExecuteChanged();
        ((RelayCommand)ApplyFiltersCommand).RaiseCanExecuteChanged();
    }

    /// <summary>
    /// Handles progress updates from the file scanner.
    /// </summary>
    private void OnScanProgress(ScanProgress progress)
    {
        TotalFilesFound = progress.FilesScanned;
        TotalBytesScanned = progress.TotalBytes;
        StatusMessage = $"Found {progress.FilesScanned} files in {progress.FoldersScanned} folders";

        // Update progress bar (0-100%)
        // Cap at 95% during scan, will reach 100% when scan completes
        ScanProgress = Math.Min(95, progress.FilesScanned / Math.Max(1, progress.FilesScanned + 100.0) * 100);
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

            foreach (FileEntryViewModel file in FileResults)
            {
                file.ResetDuplicateState();
            }

            Progress<int> progress = new(p =>
            {
                ScanProgress = p;
                StatusMessage = $"{statusPrefix} {p}%";
            });

            List<DuplicateGroup> duplicates = await _duplicateDetectionService.DetectDuplicatesAsync(
                FileResults.Select(f => f.Model).ToList(),
                options,
                progress);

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

            TotalDuplicateGroups = duplicates.Count;
            TotalWastedSpaceBytes = duplicates.Sum(g => g.WastedSpaceBytes);

            DuplicateStatistics stats = _duplicateDetectionService.GetDuplicateStatistics(duplicates);
            StatusMessage = $"{statusPrefix} complete: Found {stats.TotalDuplicateGroups} duplicate groups, wasting {stats.FormattedWastedSpace}";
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

            // Run main analysis
            FileStatistics statistics = await _fileAnalysisService.AnalyzeFilesAsync(
                filesToAnalyze,
                progress,
                cancellationToken);

            FileStatistics = statistics;

            // Get type statistics
            Dictionary<string, FileTypeStatistics> typeStats = await _fileAnalysisService.GetStatisticsByTypeAsync(
                filesToAnalyze,
                cancellationToken);
            FileTypeStatistics = typeStats;

            // Get size ranges
            Dictionary<string, SizeRangeStatistics> sizeRanges = _fileAnalysisService.GetSizeRanges(filesToAnalyze);
            SizeRangeStatistics = sizeRanges;

            // Get largest files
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

        // Parse extension filter (comma-separated)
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
            // Snapshot state before mutating collections
            FileEntryViewModel? entry = FileResults.FirstOrDefault(f => f.FullPath == filePath);
            int entryIndex = entry != null ? FileResults.IndexOf(entry) : -1;

            List<AffectedGroupSnapshot> affectedGroups = DuplicateGroups
                .Where(g => g.Files.Any(f => f.FullPath == filePath))
                .Select(g => new AffectedGroupSnapshot(g, g.Files.ToList()))
                .ToList();

            // Send to Recycle Bin so the user can recover the file if needed
            if (System.IO.File.Exists(filePath))
            {
                FileSystem.DeleteFile(filePath, UIOption.OnlyErrorDialogs, RecycleOption.SendToRecycleBin);
            }

            // Remove from FileResults
            if (entry != null)
            {
                _ = FileResults.Remove(entry);
            }

            // Remove from any duplicate group that references this file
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

            // Push undo action — clear redo stack on new delete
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
    /// Undoes the last delete — restores the file entry and any removed duplicate groups
    /// in memory (the file itself remains in the Recycle Bin; collections are restored).
    /// </summary>
    public void UndoDelete()
    {
        if (_undoStack.Count == 0)
        {
            return;
        }

        DeleteAction action = _undoStack.Pop();

        // Restore FileEntry at its original index
        int insertAt = Math.Min(action.OriginalIndex, FileResults.Count);
        FileResults.Insert(insertAt, action.DeletedEntry);

        // Restore duplicate groups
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
    /// Redoes the last undone delete — removes the entry and groups again from collections
    /// (file is already in Recycle Bin).
    /// </summary>
    public void RedoDelete()
    {
        if (_redoStack.Count == 0)
        {
            return;
        }

        DeleteAction action = _redoStack.Pop();
        string filePath = action.DeletedEntry.FullPath;

        // Remove from FileResults
        FileEntryViewModel? entry = FileResults.FirstOrDefault(f => f.FullPath == filePath);
        if (entry != null)
        {
            _ = FileResults.Remove(entry);
        }

        // Mutate groups and remove any that drop below 2 files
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

    /// <summary>
    /// Prompts user for a save path and exports FileResults to CSV.
    /// </summary>
    public async Task ExportCsvAsync()
    {
        if (FileResults.Count == 0)
        {
            return;
        }

        string? path = PromptSaveFilePath("CSV Files (*.csv)|*.csv", "FileVault-Export.csv");
        if (string.IsNullOrEmpty(path))
        {
            return;
        }

        try
        {
            StatusMessage = "Exporting to CSV…";
            await _exportService.ExportToCsvAsync(FileResults.Select(f => f.Model), path);
            StatusMessage = $"Exported {FileResults.Count} files to {System.IO.Path.GetFileName(path)}";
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

        string? path = PromptSaveFilePath("JSON Files (*.json)|*.json", "FileVault-Export.json");
        if (string.IsNullOrEmpty(path))
        {
            return;
        }

        try
        {
            StatusMessage = "Exporting to JSON…";
            await _exportService.ExportToJsonAsync(FileResults.Select(f => f.Model), path);
            StatusMessage = $"Exported {FileResults.Count} files to {System.IO.Path.GetFileName(path)}";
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
        Progress<int> progress = new(p =>
        {
            ScanProgress = p;
            StatusMessage = $"Exporting original files... {p}%";
        });
        try
        {
            await _exportService.ExportOriginalsToFolderAsync(
                DuplicateGroups.ToList(),
                FolderPath,
                destination,
                progress);
            StatusMessage = $"Export complete: originals copied to {destination}";
            ScanProgress = 100;
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error exporting originals: {ex.Message}";
            ScanProgress = 0;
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
