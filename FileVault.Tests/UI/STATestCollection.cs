using Xunit;

namespace FileVault.Tests.UI
{
    /// <summary>
    /// Collection definition for STA tests that need WPF UI components.
    /// </summary>
    [CollectionDefinition("STA Tests")]
    public class STATestCollection : ICollectionFixture<STATestFixture>
    {
        // This class has no code, and never creates an instance of itself.
        // It's used to define and configure the collection.
    }
}
