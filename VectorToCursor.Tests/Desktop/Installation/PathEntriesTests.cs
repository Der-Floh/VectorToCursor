using VectorToCursor.Desktop.Installation;

namespace VectorToCursor.Tests.Desktop.Installation;

public sealed class PathEntriesTests
{
    private const string Folder = @"C:\Users\Test\AppData\Local\VectorToCursor\current";

    [Theory]
    [InlineData(Folder)]
    [InlineData(@"c:\users\test\appdata\local\vectortocursor\CURRENT")]
    [InlineData(Folder + @"\")]
    [InlineData("\"" + Folder + "\"")]
    [InlineData(" " + Folder + " ")]
    public void Remove_FolderListedInAnySpelling_RemovesIt(string entry) =>
        Assert.Equal(@"C:\Tools;%USERPROFILE%\bin", PathEntries.Remove($@"C:\Tools;{entry};%USERPROFILE%\bin", Folder));

    [Fact]
    public void Remove_EntryReferencingAnEnvironmentVariable_ComparesItsValue()
    {
        const string variable = "VECTORTOCURSOR_TESTS_PATH_ROOT";
        Environment.SetEnvironmentVariable(variable, @"C:\Users\Test\AppData\Local");
        try
        {
            Assert.Equal(@"C:\Tools", PathEntries.Remove($@"C:\Tools;%{variable}%\VectorToCursor\current", Folder));
        }
        finally
        {
            Environment.SetEnvironmentVariable(variable, null);
        }
    }

    [Theory]
    [InlineData(Folder, "")]
    [InlineData(Folder + @";C:\Tools", @"C:\Tools")]
    [InlineData(@"C:\Tools;" + Folder + ";", @"C:\Tools;")]
    [InlineData(Folder + @"\;C:\Tools;" + Folder, @"C:\Tools")]
    public void Remove_RemovesEveryEntryOfTheFolderAndItsSeparator(string path, string expected) => Assert.Equal(expected, PathEntries.Remove(path, Folder));

    [Theory]
    [InlineData("")]
    [InlineData(@"C:\Tools;;D:\Bin;")]
    [InlineData(@"C:\Users\Test\AppData\Local\VectorToCursor")]
    [InlineData(Folder + @"\bin")]
    public void Remove_FolderNotListed_KeepsThePathAsItIs(string path) => Assert.Equal(path, PathEntries.Remove(path, Folder));
}
