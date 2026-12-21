using FileVault.Desktop;
using Xunit;

namespace FileVault.Tests.UI.Application
{
    /// <summary>
    /// Tests for application structure and design (non-STA).
    /// Runtime initialization tests deferred to STA suite.
    /// </summary>
    public class ApplicationStartupTests
    {
        [Fact]
        public void app_exists_in_correct_namespace()
        {
            // Assert
            Assert.Equal("FileVault.Desktop", typeof(App).Namespace);
        }

        [Fact]
        public void main_window_exists_in_correct_namespace()
        {
            // Assert
            Assert.Equal("FileVault.Desktop", typeof(MainWindow).Namespace);
        }

        [Fact]
        public void app_is_wpf_application_subclass()
        {
            // Arrange
            var baseType = typeof(App).BaseType;

            // Assert
            Assert.NotNull(baseType);
            Assert.Equal("Application", baseType.Name);
        }

        [Fact]
        public void main_window_is_wpf_window_subclass()
        {
            // Arrange
            var baseType = typeof(MainWindow).BaseType;

            // Assert
            Assert.NotNull(baseType);
            Assert.Equal("Window", baseType.Name);
        }

        [Fact]
        public void app_has_service_provider_property()
        {
            // Arrange
            var prop = typeof(App).GetProperty(nameof(App.ServiceProvider));

            // Assert
            Assert.NotNull(prop);
            Assert.True(prop.CanRead);
        }

        [Fact]
        public void app_and_main_window_are_public()
        {
            // Assert
            Assert.True(typeof(App).IsPublic);
            Assert.True(typeof(MainWindow).IsPublic);
        }

        [Fact]
        public void main_window_has_parameterless_constructor()
        {
            // Arrange
            var constructor = typeof(MainWindow).GetConstructor(Type.EmptyTypes);

            // Assert
            Assert.NotNull(constructor);
        }
    }
}
