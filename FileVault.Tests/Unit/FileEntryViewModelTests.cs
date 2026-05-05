using FileVault.Data.Models;
using FileVault.Desktop.ViewModels;
using System.Windows.Media;

public class FileEntryViewModelTests
{
    [Fact]
    public void StatusColor_IsGreen_WhenOriginalAndNoDuplicates()
    {
        FileEntry model = new() { FileName = "a.txt" };
        FileEntryViewModel vm = new(model) { IsOriginal = true, HasDuplicates = false };
        Assert.Equal(Colors.LightGreen, ((SolidColorBrush)vm.StatusColor).Color);
    }

    [Fact]
    public void StatusColor_IsRed_WhenDuplicate()
    {
        FileEntry model = new() { FileName = "b.txt" };
        FileEntryViewModel vm = new(model) { IsDuplicate = true, HasDuplicates = true, IsOriginal = false };
        Assert.Equal(Colors.Red, ((SolidColorBrush)vm.StatusColor).Color);
    }

    [Fact]
    public void StatusColor_IsDarkBlue_WhenOriginalIdentifiedInDuplicateGroup()
    {
        FileEntry model = new() { FileName = "c.txt" };
        FileEntryViewModel vm = new(model) { IsOriginal = true, HasDuplicates = true, IsOriginalDeleted = false };
        Assert.Equal(Colors.DarkBlue, ((SolidColorBrush)vm.StatusColor).Color);
    }

    [Fact]
    public void StatusColor_IsLightBlue_WhenMarkedDuplicate()
    {
        FileEntry model = new() { FileName = "d.txt" };
        FileEntryViewModel vm = new(model) { IsMarkedDuplicate = true };
        Assert.Equal(Colors.LightBlue, ((SolidColorBrush)vm.StatusColor).Color);
    }

    [Fact]
    public void StatusColor_IsGoldenrod_WhenCandidateDuplicate()
    {
        FileEntry model = new() { FileName = "candidate.txt" };
        FileEntryViewModel vm = new(model) { IsCandidateDuplicate = true };
        Assert.Equal(Colors.Goldenrod, ((SolidColorBrush)vm.StatusColor).Color);
        Assert.Equal("◌", vm.StatusIcon);
    }

    [Fact]
    public void LocationIcon_IsCloud_ForCloudFiles()
    {
        FileEntry model = new() { FileName = "cloud.txt", IsCloudFile = true, CloudProvider = "OneDrive" };
        FileEntryViewModel vm = new(model);
        Assert.Equal("☁", vm.LocationIcon);
        Assert.Contains("Cloud", vm.LocationToolTip);
    }

    [Fact]
    public void LocationIcon_IsComputer_ForLocalFiles()
    {
        FileEntry model = new() { FileName = "local.txt", IsCloudFile = false };
        FileEntryViewModel vm = new(model);
        Assert.Equal("💻", vm.LocationIcon);
        Assert.Equal("Local file", vm.LocationToolTip);
    }
}
