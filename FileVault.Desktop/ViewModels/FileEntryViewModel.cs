using FileVault.Data.Models;
using System.ComponentModel;
using System.Windows.Media;

namespace FileVault.Desktop.ViewModels;

public class FileEntryViewModel : INotifyPropertyChanged
{
    private bool _isOriginal;
    private bool _isDuplicate;
    private bool _hasDuplicates;
    private bool _isOriginalDeleted;
    private bool _isMarkedDuplicate;
    private bool _isCandidateDuplicate;
    private bool _isExportProcessed;

    public FileEntry Model { get; }

    public FileEntryViewModel(FileEntry model)
    {
        Model = model ?? throw new ArgumentNullException(nameof(model));
    }

    // Compatibility properties for existing XAML bindings
    public FileEntry File => Model;

    public string FilePath => Model.FullPath;

    public string FileSizeFormatted =>
        SizeBytes < 1024
            ? $"{SizeBytes} B"
            : SizeBytes < 1024L * 1024
                ? $"{SizeBytes / 1024.0:F1} KB"
                : SizeBytes < 1024L * 1024 * 1024
                    ? $"{SizeBytes / (1024.0 * 1024):F1} MB"
                    : $"{SizeBytes / (1024.0 * 1024 * 1024):F2} GB";

    public string ModificationDateFormatted =>
        LastModified.ToString("dd/MM/yyyy HH:mm");

    public string FileName => Model.FileName;
    public string FileType => Model.FileType;
    public long SizeBytes => Model.SizeBytes;
    public string FullPath => Model.FullPath;
    public DateTime LastModified => Model.LastModified;
    public bool IsCloudFile => Model.IsCloudFile;
    public string? CloudProvider => Model.CloudProvider;
    public bool IsOnDisk => Model.IsOnDisk;
    public string DirectoryPath => Model.DirectoryPath;

    // UI-specific properties (to be set by MainWindowViewModel)
    public bool IsOriginal
    {
        get => _isOriginal;
        set
        {
            if (_isOriginal == value)
            {
                return;
            }

            _isOriginal = value;
            RaiseStatusChanged();
        }
    }

    public bool IsCandidateDuplicate
    {
        get => _isCandidateDuplicate;
        set
        {
            if (_isCandidateDuplicate == value)
            {
                return;
            }

            _isCandidateDuplicate = value;
            RaiseStatusChanged();
        }
    }

    public bool IsDuplicate
    {
        get => _isDuplicate;
        set
        {
            if (_isDuplicate == value)
            {
                return;
            }

            _isDuplicate = value;
            RaiseStatusChanged();
        }
    }

    public bool HasDuplicates
    {
        get => _hasDuplicates;
        set
        {
            if (_hasDuplicates == value)
            {
                return;
            }

            _hasDuplicates = value;
            RaiseStatusChanged();
        }
    }

    public bool IsOriginalDeleted
    {
        get => _isOriginalDeleted;
        set
        {
            if (_isOriginalDeleted == value)
            {
                return;
            }

            _isOriginalDeleted = value;
            RaiseStatusChanged();
        }
    }

    public bool IsMarkedDuplicate
    {
        get => _isMarkedDuplicate;
        set
        {
            if (_isMarkedDuplicate == value)
            {
                return;
            }

            _isMarkedDuplicate = value;
            RaiseStatusChanged();
        }
    }

    public string LocationIcon => IsCloudFile ? (IsOnDisk ? "☁✓" : "☁") : "💻";

    public string LocationToolTip => IsCloudFile
        ? $"Cloud file ({(string.IsNullOrWhiteSpace(CloudProvider) ? "provider unknown" : CloudProvider)}), {(IsOnDisk ? "locally available" : "online-only")}"
        : "Local file";

    /// <summary>
    /// Indicates the file has been processed by an export operation in this session.
    /// </summary>
    public bool IsExportProcessed
    {
        get => _isExportProcessed;
        set
        {
            if (_isExportProcessed == value) return;
            _isExportProcessed = value;
            OnPropertyChanged(nameof(IsExportProcessed));
            RaiseStatusChanged();
        }
    }

    public string StatusIcon => IsOriginal
        ? "★"
        : IsCandidateDuplicate
            ? "◌"
        : IsMarkedDuplicate || IsDuplicate || HasDuplicates
            ? "⧉"
            : "✓";

    public string ExportProcessedIcon => IsExportProcessed ? "⬇️" : string.Empty;

    public string StatusToolTip => IsOriginal
        ? "Original file"
        : IsCandidateDuplicate
            ? "Candidate duplicate from quick prefilter"
        : IsMarkedDuplicate
            ? "Marked duplicate file"
            : IsDuplicate || HasDuplicates
                ? "Duplicate detected"
                : "No duplicate found";

    public Brush StatusColor
    {
        get
        {
            if (IsOriginal && HasDuplicates && !IsOriginalDeleted)
            {
                return new SolidColorBrush(Colors.DarkBlue); // Dark blue: original with duplicates
            }

            if (IsCandidateDuplicate)
            {
                return new SolidColorBrush(Colors.Goldenrod); // Step 1 candidate duplicate
            }

            if (IsMarkedDuplicate)
            {
                return new SolidColorBrush(Colors.LightBlue); // Light blue: marked as duplicate
            }

            if ((IsDuplicate || HasDuplicates) && !IsOriginal)
            {
                return new SolidColorBrush(Colors.Red); // Red: duplicate
            }

            return new SolidColorBrush(Colors.LightGreen); // Green: no duplicate found
        }
    }

    public Brush StatusForeground => IsOriginal || ((IsDuplicate || HasDuplicates) && !IsMarkedDuplicate)
        ? new SolidColorBrush(Colors.White)
        : new SolidColorBrush(Colors.Black);

    public void ResetDuplicateState()
    {
        _isOriginal = false;
        _isDuplicate = false;
        _hasDuplicates = false;
        _isOriginalDeleted = false;
        _isMarkedDuplicate = false;
        _isCandidateDuplicate = false;
        RaiseStatusChanged();
    }

    private void RaiseStatusChanged()
    {
        OnPropertyChanged(nameof(IsOriginal));
        OnPropertyChanged(nameof(IsDuplicate));
        OnPropertyChanged(nameof(HasDuplicates));
        OnPropertyChanged(nameof(IsOriginalDeleted));
        OnPropertyChanged(nameof(IsMarkedDuplicate));
        OnPropertyChanged(nameof(IsCandidateDuplicate));
        OnPropertyChanged(nameof(IsExportProcessed));
        OnPropertyChanged(nameof(ExportProcessedIcon));
        OnPropertyChanged(nameof(StatusColor));
        OnPropertyChanged(nameof(StatusForeground));
        OnPropertyChanged(nameof(StatusIcon));
        OnPropertyChanged(nameof(StatusToolTip));
        OnPropertyChanged(nameof(LocationIcon));
        OnPropertyChanged(nameof(LocationToolTip));
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void OnPropertyChanged(string propertyName) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
