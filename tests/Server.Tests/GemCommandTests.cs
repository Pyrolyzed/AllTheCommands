using DualMod.AllTheCommands.Server;
using Xunit;

namespace AllTheCommands.Server.Tests;

/// <summary>This mod's /gem (GemGatewayCommand.cs): any level and quality, made as close to them as a gem can be.</summary>
public sealed class GemCommandTests
{
    [Fact]
    public void Reads_the_name_then_the_level_and_quality()
    {
        Assert.Equal(("Herald of Ice", 40, 40), GemCommand.Parse(["Herald", "of", "Ice", "40", "40"], out _));
        Assert.Equal(("Herald of Ice", 7, 0), GemCommand.Parse(["Herald", "of", "Ice", "7"], out _));
        Assert.Equal(("Herald of Ice", 1, 0), GemCommand.Parse(["Herald", "of", "Ice"], out _));
        // A third trailing number is part of the name, as GM Commands reads it.
        Assert.Equal(("Gem 3", 20, 20), GemCommand.Parse(["Gem", "3", "20", "20"], out _));
        // A name alone is never taken for a level.
        Assert.Equal(("20", 1, 0), GemCommand.Parse(["20"], out _));
    }

    [Fact]
    public void Refuses_no_name_and_numbers_below_the_floor()
    {
        Assert.Null(GemCommand.Parse([], out string? error));
        Assert.NotNull(error);
        Assert.Null(GemCommand.Parse(["Fireball", "0"], out error));
        Assert.Equal("The level is 1 or more.", error);
        Assert.Null(GemCommand.Parse(["Fireball", "20", "-1"], out error));
        Assert.Equal("The quality is 0 or more.", error);
    }

    [Fact]
    public void A_level_up_to_the_cap_is_made_as_asked()
    {
        var plan = GemCommand.Decide("Fireball", 20, 23, cap: 20, "Fireball");
        Assert.Equal((20, false, 23, (string?)null), (plan.Level, plan.Corrupted, plan.Quality, plan.Note));
    }

    [Fact]
    public void One_past_the_cap_is_the_corrupted_level()
    {
        var plan = GemCommand.Decide("Fireball", 21, 0, cap: 20, "Fireball");
        Assert.Equal((21, true, (string?)null), (plan.Level, plan.Corrupted, plan.Note));
    }

    [Fact]
    public void Past_what_a_gem_can_be_it_is_made_at_the_most_and_says_so()
    {
        var plan = GemCommand.Decide("Herald of Ice", 40, 300, cap: 20, "Herald of Ice");
        Assert.Equal((21, true, GemCommand.MaxQuality), (plan.Level, plan.Corrupted, plan.Quality));
        Assert.Contains("up to level 21", plan.Note);
        Assert.Contains("up to 255%", plan.Note);
        // A gem whose experience table goes to 40 is made at 40.
        Assert.Equal((40, false), (GemCommand.Decide("x", 40, 40, cap: 40, "x").Level, GemCommand.Decide("x", 40, 40, cap: 40, "x").Corrupted));
    }
}
