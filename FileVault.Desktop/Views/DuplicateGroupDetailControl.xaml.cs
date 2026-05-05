using FileVault.Core.Services;
using System.Windows;
using System.Windows.Controls;

namespace FileVault.Desktop.Views;

/// <summary>
/// DuplicateGroupDetailControl - Displays a single duplicate group with original file highlighted.
/// </summary>
public partial class DuplicateGroupDetailControl : UserControl
{
    /// <summary>
    /// Gets or sets the duplicate group to display.
    /// </summary>
    public DuplicateGroup? DuplicateGroup
    {
        get => (DuplicateGroup?)GetValue(DuplicateGroupProperty);
        set => SetValue(DuplicateGroupProperty, value);
    }

    /// <summary>
    /// Dependency property for DuplicateGroup binding.
    /// </summary>
    public static readonly DependencyProperty DuplicateGroupProperty =
        DependencyProperty.Register(
            nameof(DuplicateGroup),
            typeof(DuplicateGroup),
            typeof(DuplicateGroupDetailControl),
            new PropertyMetadata(null));

    /// <summary>
    /// Initializes a new instance of the DuplicateGroupDetailControl class.
    /// </summary>
    public DuplicateGroupDetailControl()
    {
        this.InitializeComponent();
    }
}
