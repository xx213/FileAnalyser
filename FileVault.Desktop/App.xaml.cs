using System.Windows;
using FileVault.Core.Scanning;
using FileVault.Core.Services;
using FileVault.Data.Context;
using FileVault.Data.Repositories;
using FileVault.Desktop.ViewModels;
using Microsoft.Extensions.DependencyInjection;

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
        var services = new ServiceCollection();
        ConfigureServices(services);
        _serviceProvider = services.BuildServiceProvider();

        // Ensure the SQLite database exists (creates it on first run)
        using (var scope = _serviceProvider.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FileVaultContext>();
            db.Database.EnsureCreated();
        }

        // Create and show the main window with injected ViewModel
        var mainWindow = new MainWindow
        {
            DataContext = _serviceProvider.GetRequiredService<MainWindowViewModel>()
        };
        mainWindow.Show();
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        // Register DbContext
        services.AddDbContext<FileVaultContext>();

        // Register Repositories
        services.AddScoped<IFileEntryRepository, FileEntryRepository>();
        services.AddScoped<IScanJobRepository, ScanJobRepository>();

        // Register Services
        services.AddScoped<IFileScanner, FileScanner>();
        services.AddScoped<IDuplicateDetectionService, DuplicateDetectionService>();
        services.AddScoped<IFileOpenService, FileOpenService>();
        services.AddScoped<IFileAnalysisService, FileAnalysisService>();
        services.AddScoped<IFilterService, FilterService>();
        services.AddScoped<IExportService, ExportService>();

        // Register ViewModels
        services.AddScoped<MainWindowViewModel>();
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

