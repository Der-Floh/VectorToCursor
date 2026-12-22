using VectorToCursor.Desktop.Installation;

namespace VectorToCursor.Tests.Desktop.Installation;

public sealed class CommandLineVersionCleanupTests
{
    private const string Folder = @"C:\Users\Test\AppData\Local\VectorToCursor\current";

    [Fact]
    public void RemoveFolder_ListedFolder_StoresThePathWithoutIt()
    {
        FakeUserPathStore store = new($@"%USERPROFILE%\bin;{Folder};C:\Tools");

        CommandLineVersionCleanup.RemoveFolder(store, Folder + @"\");

        Assert.Equal(@"%USERPROFILE%\bin;C:\Tools", store.Value);
    }

    [Fact]
    public void RemoveFolder_FolderNotListed_LeavesThePathUnwritten()
    {
        FakeUserPathStore store = new(@"C:\Tools");

        CommandLineVersionCleanup.RemoveFolder(store, Folder);

        Assert.Equal(0, store.WriteCount);
    }
}
