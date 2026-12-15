using DualMod.AllTheCommands.Client.Foulborn;
using Xunit;

namespace AllTheCommands.Client.Tests;

public sealed class ItemArtFitTests
{
    [Fact]
    public void Fits_Unchanged_WhenSmallEnough() => Assert.Equal((94f, 94f), ItemArtView.Fit(2, 2, 100f, 100f));

    [Fact]
    public void Tall_ShrinksToHeight_KeepsRatio()
    {
        var (w, h) = ItemArtView.Fit(2, 4, 84f, 76f);
        Assert.Equal(76f, h, 3);
        Assert.Equal(38f, w, 3);
    }

    [Fact]
    public void NoSize_TreatedAsOneCell() => Assert.Equal((47f, 47f), ItemArtView.Fit(0, 0, 100f, 100f));
}
