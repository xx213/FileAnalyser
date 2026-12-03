namespace FileVault.Desktop.ViewModels;

using FileVault.Core.Models;
using FileVault.Core.Services;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Input;

/// <summary>
/// ViewModel for the standalone USB/drive viewer page.
/// Manages the collection of attached drives and exposure of drive actions.
/// </summary>
public class USBViewerViewModel : INotifyPropertyChanged, IDisposable
{
    private readonly IUSBDriveDetector _driveDetector;
    private readonly IFileOpenService _fileOpenService;
    private readonly Action<string>? _onScanDriveRequested;

    private bool _isLoading = true;
    private bool _disposed = false;
    private ObservableCollection<DriveInfo> _drives = [];
    private string _statusMessage = "Initializing drive detection...";

    public event PropertyChangedEventHandler? PropertyChanged;

    public USBViewerViewModel(
        IUSBDriveDetector driveDetector,
        IFileOpenService fileOpenService,
        Action<string>? onScanDriveRequested = null)
    {
        _driveDetector = driveDetector ?? throw new ArgumentNullException(nameof(driveDetector));
        _fileOpenService = fileOpenService ?? throw new ArgumentNullException(nameof(fileOpenService));
        _onScanDriveRequested = onScanDriveRequested;

        // Wire up drive detection events
        _driveDetector.DriveDetected += OnDriveDetected;
        _driveDetector.DriveRemoved += OnDriveRemoved;
    }

    /// <summary>
    /// Gets the collection of detected drives.
    /// </summary>
    public ObservableCollection<DriveInfo> Drives
    {
        get => _drives;
        private set
        {
            if (_drives != value)
            {
                _drives = value;
                OnPropertyChanged(nameof(Drives));
            }
        }
    }

    /// <summary>
    /// Gets the current status message.
    /// </summary>
    public string StatusMessage
    {
        get => _statusMessage;
        private set
        {
            if (_statusMessage != value)
            {
                _statusMessage = value;
                OnPropertyChanged(nameof(StatusMessage));
            }
        }
    }

    /// <summary>
    /// Gets whether drives are currently being loaded.
    /// </summary>
    public bool IsLoading
    {
        get => _isLoading;
        private set
        {
            if (_isLoading != value)
            {
                _isLoading = value;
                OnPropertyChanged(nameof(IsLoading));
            }
        }
    }

    /// <summary>
    /// Command to refresh the drive list.
    /// </summary>
    public ICommand RefreshDrivesCommand => new AsyncRelayCommand(RefreshDrivesAsync);

    /// <summary>
    /// Command to open a drive folder in Windows Explorer.
    /// </summary>
    public ICommand OpenDriveFolderCommand => new RelayCommand<DriveInfo>(OpenDriveFolder);

    /// <summary>
    /// Command to set a drive for scanning (populates FolderPath without starting scan).
    /// </summary>
    public ICommand ScanDriveCommand => new RelayCommand<DriveInfo>(ScanDrive);

    /// <summary>
    /// Initializes the ViewModel and loads drives.
    /// </summary>
    public async Task InitializeAsync()
    {
        try
        {
            IsLoading = true;
            StatusMessage = "Loading attached drives...";

            // Load initial drives
            var drives = await _driveDetector.GetAllDrivesAsync();
            Drives = new ObservableCollection<DriveInfo>(drives.OrderBy(d => d.DriveLetter));

            // Start monitoring for changes
            _driveDetector.StartMonitoring();

            StatusMessage = Drives.Count == 0 
                ? "No drives detected" 
                : $"Found {Drives.Count} drive(s)";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error loading drives: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    private async Task RefreshDrivesAsync()
    {
        try
        {
            IsLoading = true;
            StatusMessage = "Refreshing drives...";

            var drives = await _driveDetector.GetAllDrivesAsync();
            Drives = new ObservableCollection<DriveInfo>(drives.OrderBy(d => d.DriveLetter));

            StatusMessage = Drives.Count == 0
                ? "No drives detected"
                : $"Found {Drives.Count} drive(s)";
        }
        catch (Exception ex)
        {
            StatusMessage = $"Error refreshing drives: {ex.Message}";
        }
        finally
        {
            IsLoading = false;
        }
    }

    private void OpenDriveFolder(DriveInfo? drive)
    {
        if (drive == null)
            return;

        try
        {
            _fileOpenService.OpenFolder(drive.DriveLetter);
        }
        catch (Exception ex)
        {
            StatusMessage = $"Failed to open {drive.DriveLetter}: {ex.Message}";
        }
    }

    private void ScanDrive(DriveInfo? drive)
    {
        if (drive == null)
            return;

        try
        {
            _onScanDriveRequested?.Invoke(drive.DriveLetter);
        }
        catch (Exception ex)
        {
            StatusMessage = $"Failed to set scan path: {ex.Message}";
        }
    }

    private void OnDriveDetected(object? sender, DriveDetectionEventArgs e)
    {
        // Add new drive to collection (WPF UI thread safety via ObservableCollection)
        var drive = e.Drive;
        bool exists = Drives.Any(d => d.Id == drive.Id);

        if (!exists)
        {
            var insertIndex = Drives.Count;
            for (int i = 0; i < Drives.Count; i++)
            {
                if (string.Compare(Drives[i].DriveLetter, drive.DriveLetter, StringComparison.OrdinalIgnoreCase) > 0)
                {
                    insertIndex = i;
                    break;
                }
            }

            if (insertIndex < Drives.Count)
                Drives.Insert(insertIndex, drive);
            else
                Drives.Add(drive);

            StatusMessage = $"Drive detected: {drive.VolumeName} ({drive.DriveLetter})";
        }
    }

    private void OnDriveRemoved(object? sender, DriveDetectionEventArgs e)
    {
        var drive = e.Drive;
        var existing = Drives.FirstOrDefault(d => d.Id == drive.Id);

        if (existing != null)
        {
            Drives.Remove(existing);
            StatusMessage = $"Drive removed: {existing.VolumeName} ({existing.DriveLetter})";
        }
    }

    protected void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _driveDetector.DriveDetected -= OnDriveDetected;
        _driveDetector.DriveRemoved -= OnDriveRemoved;
        _driveDetector.StopMonitoring();

        _disposed = true;
        GC.SuppressFinalize(this);
    }
}

/// <summary>
/// Simple relay command for synchronous operations.
/// </summary>
public class RelayCommand<T> : ICommand
{
    private readonly Action<T?>? _execute;
    private readonly Predicate<T?>? _canExecute;

    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }

    public RelayCommand(Action<T?>? execute, Predicate<T?>? canExecute = null)
    {
        _execute = execute;
        _canExecute = canExecute;
    }

    public bool CanExecute(object? parameter) => _canExecute?.Invoke((T?)parameter) ?? true;

    public void Execute(object? parameter) => _execute?.Invoke((T?)parameter);
}

/// <summary>
/// Async relay command for asynchronous operations.
/// </summary>
public class AsyncRelayCommand : ICommand
{
    private readonly Func<Task>? _execute;
    private readonly Predicate<object?>? _canExecute;
    private bool _isExecuting = false;

    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }

    public AsyncRelayCommand(Func<Task>? execute, Predicate<object?>? canExecute = null)
    {
        _execute = execute;
        _canExecute = canExecute;
    }

    public bool CanExecute(object? parameter) => !_isExecuting && (_canExecute?.Invoke(parameter) ?? true);

    public async void Execute(object? parameter)
    {
        if (_isExecuting)
            return;

        _isExecuting = true;
        try
        {
            await (_execute?.Invoke() ?? Task.CompletedTask);
        }
        finally
        {
            _isExecuting = false;
            CommandManager.InvalidateRequerySuggested();
        }
    }
}
