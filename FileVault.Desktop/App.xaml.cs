using FileVault.Core.Scanning;
using FileVault.Core.Services;
using FileVault.Data.Context;
using FileVault.Data.Repositories;
using FileVault.Desktop.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using System.Windows;

namespace FileVault.Desktop;

/// <summary>
/// Interaction logic for App.xaml
/// Manages application lifetime and dependency injection setup.
/// </summary>
public partial class App : Application
{
    private IServiceProvider? _serviceProvider;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Build the dependency injection container
        ServiceCollection services = new();
        ConfigureServices(services);
        _serviceProvider = services.BuildServiceProvider();

        // Ensure the SQLite database exists (creates it on first run)
        using (IServiceScope scope = _serviceProvider.CreateScope())
        {
            FileVaultContext db = scope.ServiceProvider.GetRequiredService<FileVaultContext>();
            _ = db.Database.EnsureCreated();
        }

        // Create and show the main window with injected ViewModel
        MainWindow mainWindow = new()
        {
            DataContext = _serviceProvider.GetRequiredService<MainWindowViewModel>()
        };
        mainWindow.Show();
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        // Register DbContext
        _ = services.AddDbContext<FileVaultContext>();

        // Register Repositories
        _ = services.AddScoped<IFileEntryRepository, FileEntryRepository>();
        _ = services.AddScoped<IScanJobRepository, ScanJobRepository>();

        // Register Services
        _ = services.AddScoped<IFileScanner, FileScanner>();
        _ = services.AddScoped<IDuplicateDetectionService, DuplicateDetectionService>();
        _ = services.AddScoped<IFileOpenService, FileOpenService>();
        _ = services.AddScoped<IFileAnalysisService, FileAnalysisService>();
        _ = services.AddScoped<IFilterService, FilterService>();
        _ = services.AddScoped<IExportService, ExportService>();
        _ = services.AddSingleton<IDiskTypeDetector, WindowsDiskTypeDetector>();

        // Register ViewModels
        _ = services.AddScoped<MainWindowViewModel>();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        base.OnExit(e);
        if (_serviceProvider is IAsyncDisposable asyncDisposable)
        {
            asyncDisposable.DisposeAsync().GetAwaiter().GetResult();
        }
    }
}

