using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using FileVault.Desktop.ViewModels;

namespace FileVault.Desktop.Views;

public partial class DuplicateFilesCollapsibleGroup : UserControl
{
    public static readonly DependencyProperty DuplicateFilesProperty = DependencyProperty.Register(
        nameof(DuplicateFiles), typeof(ObservableCollection<FileEntryViewModel>), typeof(DuplicateFilesCollapsibleGroup), new PropertyMetadata(null));

    public ObservableCollection<FileEntryViewModel> DuplicateFiles
    {
        get => (ObservableCollection<FileEntryViewModel>)GetValue(DuplicateFilesProperty);
        set => SetValue(DuplicateFilesProperty, value);
    }

    public DuplicateFilesCollapsibleGroup()
    {
        InitializeComponent();
    }
}
