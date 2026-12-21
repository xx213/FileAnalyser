using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using FileVault.Desktop.Views;
using Microsoft.Extensions.DependencyInjection;

namespace FileVault.Desktop.ViewModels
{
    /// <summary>
    /// ViewModel for the main app shell, managing navigation between pages.
    /// </summary>
    public class AppViewModel : INotifyPropertyChanged
    {
        private object? _currentPage;
        private object? _currentDataContext;
        private string _currentPageTitle = "Home";
        private IServiceProvider? _serviceProvider;

        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged(string propertyName)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));

        protected bool Set<T>(ref T field, T value, [CallerMemberName] string propertyName = "")
        {
            if (EqualityComparer<T>.Default.Equals(field, value)) return false;
            field = value;
            OnPropertyChanged(propertyName);
            return true;
        }

        /// <summary>
        /// Gets or sets the currently displayed page content.
        /// </summary>
        public object? CurrentPage
        {
            get => _currentPage;
            set
            {
                if (Set(ref _currentPage, value))
                {
                    UpdatePageTitle();
                }
            }
        }

        /// <summary>
        /// Gets or sets the DataContext for the current page.
        /// </summary>
        public object? CurrentDataContext
        {
            get => _currentDataContext;
            set => Set(ref _currentDataContext, value);
        }

        /// <summary>
        /// Gets the title of the current page.
        /// </summary>
        public string CurrentPageTitle
        {
            get => _currentPageTitle;
            set => Set(ref _currentPageTitle, value);
        }

        /// <summary>
        /// Gets the command to navigate to Home page.
        /// </summary>
        public ICommand NavigateToHomeCommand { get; }

        /// <summary>
        /// Gets the command to navigate to Scanner page.
        /// </summary>
        public ICommand NavigateToScannerCommand { get; }

        /// <summary>
        /// Gets the command to navigate to Storage page.
        /// </summary>
        public ICommand NavigateToStorageCommand { get; }

        public AppViewModel()
        {
            NavigateToHomeCommand = new RelayCommand(NavigateToHome);
            NavigateToScannerCommand = new RelayCommand(NavigateToScanner);
            NavigateToStorageCommand = new RelayCommand(NavigateToStorage);

            // Resolve service provider for dependency injection
            _serviceProvider = (System.Windows.Application.Current as App)?.ServiceProvider;

            // Start on Home page
            NavigateToHome();
        }

        private void NavigateToHome()
        {
            CurrentPage = new HomePage();
            CurrentDataContext = null;
        }

        private void NavigateToScanner()
        {
            try
            {
                var page = new ScannerPage();

                // Get MainWindowViewModel from DI if available
                if (_serviceProvider != null)
                {
                    var viewModel = _serviceProvider.GetRequiredService<MainWindowViewModel>();
                    page.DataContext = viewModel;
                    CurrentDataContext = viewModel;
                }

                CurrentPage = page;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error navigating to Scanner: {ex.Message}");
                CurrentPage = new ScannerPage();
            }
        }

        private void NavigateToStorage()
        {
            try
            {
                var page = new StoragePage();

                // Get USBViewerViewModel from DI if available
                if (_serviceProvider != null)
                {
                    var viewModel = _serviceProvider.GetRequiredService<USBViewerViewModel>();
                    page.DataContext = viewModel;
                    CurrentDataContext = viewModel;

                    // Initialize the viewer
                    _ = viewModel.InitializeAsync();
                }

                CurrentPage = page;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error navigating to Storage: {ex.Message}");
                CurrentPage = new StoragePage();
            }
        }

        private void UpdatePageTitle()
        {
            CurrentPageTitle = CurrentPage?.GetType().Name switch
            {
                nameof(HomePage) => "Home",
                nameof(ScannerPage) => "Scanner",
                nameof(StoragePage) => "Storage",
                _ => "FileVault"
            };
        }
    }
}
