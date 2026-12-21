using FileVault.Desktop.ViewModels;
using System.Windows.Controls;

namespace FileVault.Desktop.Views
{
    public partial class ScannerPage : UserControl
    {
        public ScannerPage()
        {
            InitializeComponent();
        }

        /// <summary>
        /// Event handler for browse button - opens folder dialog and sets destination.
        /// </summary>
        private void BrowseButton_Click(object sender, System.Windows.RoutedEventArgs e)
        {
            System.Diagnostics.Debug.WriteLine("===== BrowseButton_Click START =====");
            try
            {
                System.Diagnostics.Debug.WriteLine($"DataContext type: {DataContext?.GetType().FullName ?? "NULL"}");
                System.Diagnostics.Debug.WriteLine($"DataContext: {DataContext}");

                if (DataContext is MainWindowViewModel vm)
                {
                    System.Diagnostics.Debug.WriteLine("DataContext IS MainWindowViewModel ✓");
                    System.Diagnostics.Debug.WriteLine($"BrowseBatchCopyDestinationCommand: {vm.BrowseBatchCopyDestinationCommand}");

                    if (vm.BrowseBatchCopyDestinationCommand is System.Windows.Input.ICommand cmd)
                    {
                        System.Diagnostics.Debug.WriteLine("Command IS ICommand ✓");
                        System.Diagnostics.Debug.WriteLine("Calling Execute(null)...");
                        cmd.Execute(null);
                        System.Diagnostics.Debug.WriteLine("Execute completed");
                    }
                    else
                    {
                        System.Diagnostics.Debug.WriteLine($"Command is NOT ICommand, it's: {vm.BrowseBatchCopyDestinationCommand?.GetType().Name ?? "null"}");
                    }
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine($"DataContext is NOT MainWindowViewModel, it's: {DataContext?.GetType().Name ?? "null"}");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Exception: {ex.GetType().Name}: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"StackTrace: {ex.StackTrace}");
            }
            System.Diagnostics.Debug.WriteLine("===== BrowseButton_Click END =====\n");
        }
    }
}
