using DualMod.AllTheCommands.Client.Ui;
using Xunit;

namespace DualMod.AllTheCommands.Client.Tests;

public class PagedRowsTests
{
    private static readonly int[] Ten = [.. Enumerable.Range(0, 10)];

    [Fact]
    public void Slice_FirstPage() => Assert.Equal([0, 1, 2, 3], PagedRows.Slice(Ten, 1, 4));

    [Fact]
    public void Slice_LastPartialPage() => Assert.Equal([8, 9], PagedRows.Slice(Ten, 3, 4));

    [Fact]
    public void Slice_PageBeyondEnd_Empty() => Assert.Empty(PagedRows.Slice(Ten, 4, 4));

    [Theory]
    [InlineData(0, 1)]
    [InlineData(3, 1)]
    [InlineData(4, 2)]
    [InlineData(9, 3)]
    public void PageOf_Index(int index, int page) => Assert.Equal(page, PagedRows.PageOf(index, 4));
}
