using FileVault.Desktop.ViewModels;
using FileVault.Data.Models;
using Xunit;
using System.Windows.Media;

public class FileEntryViewModelTests
{
    [Fact]
    public void StatusColor_IsGreen_WhenOriginalAndNoDuplicates()
    {
        var model = new FileEntry { FileName = "a.txt" };
        var vm = new FileEntryViewModel(model) { IsOriginal = true, HasDuplicates = false };
        Assert.Equal(Colors.LightGreen, ((SolidColorBrush)vm.StatusColor).Color);
    }

    [Fact]
    public void StatusColor_IsRed_WhenDuplicate()
    {
        var model = new FileEntry { FileName = "b.txt" };
        var vm = new FileEntryViewModel(model) { IsDuplicate = true, HasDuplicates = true, IsOriginal = false };
        Assert.Equal(Colors.Red, ((SolidColorBrush)vm.StatusColor).Color);
    }

    [Fact]
    public void StatusColor_IsDarkBlue_WhenOriginalIdentifiedInDuplicateGroup()
    {
        var model = new FileEntry { FileName = "c.txt" };
        var vm = new FileEntryViewModel(model) { IsOriginal = true, HasDuplicates = true, IsOriginalDeleted = false };
        Assert.Equal(Colors.DarkBlue, ((SolidColorBrush)vm.StatusColor).Color);
    }

    [Fact]
    public void StatusColor_IsLightBlue_WhenMarkedDuplicate()
    {
        var model = new FileEntry { FileName = "d.txt" };
        var vm = new FileEntryViewModel(model) { IsMarkedDuplicate = true };
        Assert.Equal(Colors.LightBlue, ((SolidColorBrush)vm.StatusColor).Color);
    }

    [Fact]
    public void LocationIcon_IsCloud_ForCloudFiles()
    {
        var model = new FileEntry { FileName = "cloud.txt", IsCloudFile = true, CloudProvider = "OneDrive" };
        var vm = new FileEntryViewModel(model);
        Assert.Equal("☁", vm.LocationIcon);
        Assert.Contains("Cloud", vm.LocationToolTip);
    }

    [Fact]
    public void LocationIcon_IsComputer_ForLocalFiles()
    {
        var model = new FileEntry { FileName = "local.txt", IsCloudFile = false };
        var vm = new FileEntryViewModel(model);
        Assert.Equal("💻", vm.LocationIcon);
        Assert.Equal("Local file", vm.LocationToolTip);
    }
}
