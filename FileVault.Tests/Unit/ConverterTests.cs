using FileVault.Desktop.Converters;
using System.Globalization;
using System.Windows;

namespace FileVault.Tests.Unit;

/// <summary>
/// Unit tests for BoolToVisibilityConverter and InverseBoolToVisibilityConverter.
/// These converters are used inside DuplicateGroupDetailControl to show/hide the
/// original-file section and the "cannot identify original" error message.
/// </summary>
public class BoolToVisibilityConverterTests
{
    private readonly BoolToVisibilityConverter _converter = new();

    [Fact]
    public void Convert_True_ReturnsVisible()
    {
        object result = _converter.Convert(true, typeof(Visibility), null, CultureInfo.InvariantCulture);
        Assert.Equal(Visibility.Visible, result);
    }

    [Fact]
    public void Convert_False_ReturnsCollapsed()
    {
        object result = _converter.Convert(false, typeof(Visibility), null, CultureInfo.InvariantCulture);
        Assert.Equal(Visibility.Collapsed, result);
    }

    [Fact]
    public void Convert_Null_ReturnsCollapsed()
    {
        object result = _converter.Convert(null, typeof(Visibility), null, CultureInfo.InvariantCulture);
        Assert.Equal(Visibility.Collapsed, result);
    }

    [Fact]
    public void Convert_NonBool_ReturnsCollapsed()
    {
        object result = _converter.Convert("yes", typeof(Visibility), null, CultureInfo.InvariantCulture);
        Assert.Equal(Visibility.Collapsed, result);
    }

    [Fact]
    public void ConvertBack_Visible_ReturnsTrue()
    {
        object result = _converter.ConvertBack(Visibility.Visible, typeof(bool), null, CultureInfo.InvariantCulture);
        Assert.Equal(true, result);
    }

    [Fact]
    public void ConvertBack_Collapsed_ReturnsFalse()
    {
        object result = _converter.ConvertBack(Visibility.Collapsed, typeof(bool), null, CultureInfo.InvariantCulture);
        Assert.Equal(false, result);
    }

    [Fact]
    public void ConvertBack_Hidden_ReturnsFalse()
    {
        object result = _converter.ConvertBack(Visibility.Hidden, typeof(bool), null, CultureInfo.InvariantCulture);
        Assert.Equal(false, result);
    }
}

/// <summary>
/// Unit tests for InverseBoolToVisibilityConverter — used to show the
/// "Original file could not be identified" error row when HasIdentifiedOriginal is false.
/// </summary>
public class InverseBoolToVisibilityConverterTests
{
    private readonly InverseBoolToVisibilityConverter _converter = new();

    [Fact]
    public void Convert_True_ReturnsCollapsed()
    {
        object result = _converter.Convert(true, typeof(Visibility), null, CultureInfo.InvariantCulture);
        Assert.Equal(Visibility.Collapsed, result);
    }

    [Fact]
    public void Convert_False_ReturnsVisible()
    {
        object result = _converter.Convert(false, typeof(Visibility), null, CultureInfo.InvariantCulture);
        Assert.Equal(Visibility.Visible, result);
    }

    [Fact]
    public void Convert_Null_ReturnsVisible()
    {
        object result = _converter.Convert(null, typeof(Visibility), null, CultureInfo.InvariantCulture);
        Assert.Equal(Visibility.Visible, result);
    }

    [Fact]
    public void Convert_NonBool_ReturnsVisible()
    {
        object result = _converter.Convert("yes", typeof(Visibility), null, CultureInfo.InvariantCulture);
        Assert.Equal(Visibility.Visible, result);
    }

    [Fact]
    public void ConvertBack_Collapsed_ReturnsTrue()
    {
        object result = _converter.ConvertBack(Visibility.Collapsed, typeof(bool), null, CultureInfo.InvariantCulture);
        Assert.Equal(true, result);
    }

    [Fact]
    public void ConvertBack_Visible_ReturnsFalse()
    {
        object result = _converter.ConvertBack(Visibility.Visible, typeof(bool), null, CultureInfo.InvariantCulture);
        Assert.Equal(false, result);
    }
}
