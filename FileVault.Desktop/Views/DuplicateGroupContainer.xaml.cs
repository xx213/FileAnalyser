using System.Windows;
using System.Windows.Controls;

namespace FileVault.Desktop.Views;

public partial class DuplicateGroupContainer : UserControl
{
    public static readonly DependencyProperty GroupHeaderProperty = DependencyProperty.Register(
        nameof(GroupHeader), typeof(string), typeof(DuplicateGroupContainer), new PropertyMetadata(string.Empty));

    public string GroupHeader
    {
        get => (string)GetValue(GroupHeaderProperty);
        set => SetValue(GroupHeaderProperty, value);
    }

    public DuplicateGroupContainer()
    {
        InitializeComponent();
    }
}
