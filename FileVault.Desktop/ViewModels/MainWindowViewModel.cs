using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Windows.Input;
using FileVault.Core.Scanning;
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

    private string _folderPath = string.Empty;
    private string _statusMessage = "Ready to scan";
    private double _scanProgress = 0;
    private bool _isScanning = false;
    private int _totalFilesFound = 0;
    private long _totalBytesScanned = 0;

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

    private CancellationTokenSource? _scanCancellationTokenSource;

    /// <summary>
    /// Initializes a new instance of the MainWindowViewModel class.
    /// </summary>
    public MainWindowViewModel(
        IFileScanner fileScanner,
        IFileEntryRepository fileEntryRepository,
        IScanJobRepository scanJobRepository)
    {
        _fileScanner = fileScanner ?? throw new ArgumentNullException(nameof(fileScanner));
        _fileEntryRepository = fileEntryRepository ?? throw new ArgumentNullException(nameof(fileEntryRepository));
        _scanJobRepository = scanJobRepository ?? throw new ArgumentNullException(nameof(scanJobRepository));

        SelectFolderCommand = new RelayCommand(SelectFolder);
        StartScanCommand = new RelayCommand(async () => await StartScanAsync(), CanStartScan);
        CancelScanCommand = new RelayCommand(CancelScan, () => IsScanning);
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
