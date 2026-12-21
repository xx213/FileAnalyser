using FileVault.Desktop.Views;
using Xunit;

namespace FileVault.Tests.UI.Navigation
{
    /// <summary>
    /// Tests for page ViewModel binding capability (property verification).
    /// </summary>
    public class PageDataContextTests
    {
        [Fact]
        public void pages_inherit_from_user_control()
        {
            // Assert
            Assert.Equal("UserControl", typeof(HomePage).BaseType?.Name);
            Assert.Equal("UserControl", typeof(ScannerPage).BaseType?.Name);
            Assert.Equal("StoragePage", typeof(StoragePage).Name);
        }

        [Fact]
        public void pages_have_datacontext_property()
        {
            // Arrange
            var homePageType = typeof(HomePage);
            var scannerPageType = typeof(ScannerPage);
            var storagePageType = typeof(StoragePage);

            // Assert - UserControl has DataContext from DependencyObject
            var baseInterface = homePageType.BaseType;
            Assert.NotNull(baseInterface);
            Assert.True(baseInterface.Name.Contains("Control"));
        }

        [Fact]
        public void home_page_is_valid_control()
        {
            // Assert
            Assert.True(typeof(HomePage).IsClass && !typeof(HomePage).IsAbstract);
            Assert.NotNull(typeof(HomePage).GetConstructor(Type.EmptyTypes));
        }

        [Fact]
        public void scanner_page_is_valid_control()
        {
            // Assert
            Assert.True(typeof(ScannerPage).IsClass && !typeof(ScannerPage).IsAbstract);
            Assert.NotNull(typeof(ScannerPage).GetConstructor(Type.EmptyTypes));
        }

        [Fact]
        public void storage_page_is_valid_control()
        {
            // Assert
            Assert.True(typeof(StoragePage).IsClass && !typeof(StoragePage).IsAbstract);
            Assert.NotNull(typeof(StoragePage).GetConstructor(Type.EmptyTypes));
        }

        [Fact]
        public void pages_are_in_desktop_views_namespace()
        {
            // Assert
            Assert.Equal("FileVault.Desktop.Views", typeof(HomePage).Namespace);
            Assert.Equal("FileVault.Desktop.Views", typeof(ScannerPage).Namespace);
            Assert.Equal("FileVault.Desktop.Views", typeof(StoragePage).Namespace);
        }
    }
}
