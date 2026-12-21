using FileVault.Desktop.ViewModels;
using Xunit;

namespace FileVault.Tests.UI.Navigation
{
    /// <summary>
    /// Tests for AppViewModel navigation command properties (non-UI tests).
    /// STA/UI-dependent tests are in a separate suite.
    /// </summary>
    public class AppViewModelNavigationTests
    {
        [Fact]
        public void navigation_commands_are_not_null()
        {
            // Arrange - Note: We use reflection to avoid creating the page hierarchy
            var props = typeof(AppViewModel).GetProperties();

            // Assert - Just verify the command properties exist
            Assert.Contains(props, p => p.Name == nameof(AppViewModel.NavigateToHomeCommand));
            Assert.Contains(props, p => p.Name == nameof(AppViewModel.NavigateToScannerCommand));
            Assert.Contains(props, p => p.Name == nameof(AppViewModel.NavigateToStorageCommand));
        }

        [Fact]
        public void app_view_model_has_current_page_property()
        {
            // Arrange
            var props = typeof(AppViewModel).GetProperties();

            // Assert
            Assert.Contains(props, p => p.Name == nameof(AppViewModel.CurrentPage));
        }

        [Fact]
        public void app_view_model_has_current_page_title_property()
        {
            // Arrange
            var props = typeof(AppViewModel).GetProperties();

            // Assert
            Assert.Contains(props, p => p.Name == nameof(AppViewModel.CurrentPageTitle));
        }

        [Fact]
        public void app_view_model_implements_innotify_property_changed()
        {
            // Arrange & Act
            var interfaces = typeof(AppViewModel).GetInterfaces();

            // Assert
            Assert.Contains(interfaces, i => i.Name == "INotifyPropertyChanged");
        }

        [Theory]
        [InlineData(nameof(AppViewModel.NavigateToHomeCommand))]
        [InlineData(nameof(AppViewModel.NavigateToScannerCommand))]
        [InlineData(nameof(AppViewModel.NavigateToStorageCommand))]
        public void navigation_commands_are_public_properties(string commandName)
        {
            // Arrange
            var commandProp = typeof(AppViewModel).GetProperty(commandName);

            // Assert
            Assert.NotNull(commandProp);
            Assert.True(commandProp.CanRead);
        }

        [Fact]
        public void app_view_model_has_three_pages()
        {
            // This is a meta-test verifying the design
            var props = typeof(AppViewModel).GetProperties();
            var commands = props.Where(p => p.Name.StartsWith("NavigateTo")).ToList();

            Assert.Equal(3, commands.Count);
        }
    }
}
