using FileVault.Desktop.Converters;
using Xunit;

namespace FileVault.Tests.UI.Converters
{
    /// <summary>
    /// Tests for UI value converters.
    /// </summary>
    public class ConverterTests
    {
        [Fact]
        public void bool_to_visibility_converter_implements_ivalue_converter()
        {
            // Arrange
            var converterType = typeof(BoolToVisibilityConverter);

            // Assert
            Assert.True(converterType.GetInterfaces().Any(i => i.Name == "IValueConverter"));
        }

        [Fact]
        public void inverse_bool_to_visibility_converter_implements_ivalue_converter()
        {
            // Arrange
            var converterType = typeof(InverseBoolToVisibilityConverter);

            // Assert
            Assert.True(converterType.GetInterfaces().Any(i => i.Name == "IValueConverter"));
        }

        [Fact]
        public void bool_to_visibility_converter_has_convert_method()
        {
            // Arrange
            var method = typeof(BoolToVisibilityConverter).GetMethod("Convert");

            // Assert
            Assert.NotNull(method);
        }

        [Fact]
        public void bool_to_visibility_converter_has_convert_back_method()
        {
            // Arrange
            var method = typeof(BoolToVisibilityConverter).GetMethod("ConvertBack");

            // Assert
            Assert.NotNull(method);
        }

        [Fact]
        public void inverse_converter_has_convert_method()
        {
            // Arrange
            var method = typeof(InverseBoolToVisibilityConverter).GetMethod("Convert");

            // Assert
            Assert.NotNull(method);
        }

        [Fact]
        public void inverse_converter_has_convert_back_method()
        {
            // Arrange
            var method = typeof(InverseBoolToVisibilityConverter).GetMethod("ConvertBack");

            // Assert
            Assert.NotNull(method);
        }

        [Fact]
        public void converters_exist_in_correct_namespace()
        {
            // Assert
            Assert.Equal("FileVault.Desktop.Converters", typeof(BoolToVisibilityConverter).Namespace);
            Assert.Equal("FileVault.Desktop.Converters", typeof(InverseBoolToVisibilityConverter).Namespace);
        }

        [Fact]
        public void converters_are_public()
        {
            // Assert
            Assert.True(typeof(BoolToVisibilityConverter).IsPublic);
            Assert.True(typeof(InverseBoolToVisibilityConverter).IsPublic);
        }
    }
}
