using VectorToCursor.Saving;

namespace VectorToCursor.Tests.Saving;

public sealed class UniqueFileNamesTests
{
    [Fact]
    public void Reserve_NumbersNamesThatOnlyDifferInCaseOrNotAtAll()
    {
        UniqueFileNames names = new();

        string[] reserved = [.. new[] { "arrow.cur", "Arrow.cur", "arrow.ani", "arrow (2).cur", "arrow.cur" }.Select(names.Reserve)];

        Assert.Equal(["arrow.cur", "Arrow (2).cur", "arrow.ani", "arrow (2) (2).cur", "arrow (3).cur"], reserved);
    }
}
