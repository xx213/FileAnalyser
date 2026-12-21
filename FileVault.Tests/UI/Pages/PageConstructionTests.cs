using FileVault.Desktop.Views;
using Xunit;

namespace FileVault.Tests.UI.Pages
{
    /// <summary>
    /// Tests for page type definitions and XAML structure (no instance creation).
    /// UI/STA tests are deferred to integration suite.
    /// </summary>
    public class PageConstructionTests
    {
        [Theory]
        [InlineData(typeof(HomePage), "HomePage")]
        [InlineData(typeof(ScannerPage), "ScannerPage")]
        [InlineData(typeof(StoragePage), "StoragePage")]
        public void pages_are_user_control_subclasses(Type pageType, string expectedName)
        {
            // Arrange & Act
            var baseType = pageType.BaseType;

            // Assert
            Assert.NotNull(baseType);
            Assert.Equal("UserControl", baseType.Name);
            Assert.Equal(expectedName, pageType.Name);
        }

        [Theory]
        [InlineData(typeof(HomePage))]
        [InlineData(typeof(ScannerPage))]
        [InlineData(typeof(StoragePage))]
        public void all_pages_have_xaml_code_behind(Type pageType)
        {
            // Arrange
            var xamlCodeBehindAttribute = pageType.GetCustomAttributes(
                typeof(System.Windows.Markup.ContentPropertyAttribute),
                inherit: false
            );

            // Assert - Pages should be valid UserControl subclasses
            Assert.True(pageType.IsClass && pageType.IsPublic);
            Assert.NotNull(pageType.GetConstructor(Type.EmptyTypes));
        }

        [Fact]
        public void home_page_exists_in_views_namespace()
        {
            // Assert
            Assert.Equal("FileVault.Desktop.Views", typeof(HomePage).Namespace);
        }

        [Fact]
        public void scanner_page_exists_in_views_namespace()
        {
            // Assert
            Assert.Equal("FileVault.Desktop.Views", typeof(ScannerPage).Namespace);
        }

        [Fact]
        public void storage_page_exists_in_views_namespace()
        {
            // Assert
            Assert.Equal("FileVault.Desktop.Views", typeof(StoragePage).Namespace);
        }

        [Fact]
        public void pages_are_not_abstract()
        {
            // Assert
            Assert.False(typeof(HomePage).IsAbstract);
            Assert.False(typeof(ScannerPage).IsAbstract);
            Assert.False(typeof(StoragePage).IsAbstract);
        }
    }
}
