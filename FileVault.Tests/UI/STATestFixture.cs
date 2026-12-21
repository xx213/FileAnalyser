using System.Windows;
using Xunit;

namespace FileVault.Tests.UI
{
    /// <summary>
    /// Fixture that initializes a WPF Application on an STA thread for UI tests.
    /// </summary>
    public class STATestFixture : IAsyncLifetime
    {
        private System.Windows.Application? _application;
        private Thread? _staThread;

        public async Task InitializeAsync()
        {
            // Only one app per test run
            if (System.Windows.Application.Current != null)
                return;

            var tcs = new TaskCompletionSource<bool>();

            _staThread = new Thread(() =>
            {
                try
                {
                    _application = new System.Windows.Application();
                    tcs.TrySetResult(true);
                    System.Windows.Threading.Dispatcher.Run();
                }
                catch (Exception ex)
                {
                    tcs.TrySetException(ex);
                }
            });

            _staThread.SetApartmentState(ApartmentState.STA);
            _staThread.IsBackground = true;
            _staThread.Start();

            await tcs.Task;
        }

        public Task DisposeAsync()
        {
            if (_application != null)
            {
                _application.Dispatcher.InvokeAsync(() => _application.Shutdown());
            }
            return Task.CompletedTask;
        }
    }
}
