using OpenIGI.Game.Igi2.Computer;
using Xunit;

namespace OpenIGI.Game.Igi2.Tests;

/// <summary>The highlight sprite a level names, found in the table as <c>ComputerHilight_UpdateInternalDataHandler</c> finds it.</summary>
public sealed class Igi2ComputerMapMarkTests
{
    [Theory]
    [InlineData("COMPUTER:h_1.spr", "h_1")]
    [InlineData("COMPUTER:h_sentrygun.spr", "h_sentrygun")]
    [InlineData("h_b", "h_b")]
    [InlineData("COMPUTER:pointer.spr", null)]
    [InlineData("", null)]
    public void A_levels_sprite_name_finds_its_table_entry(string name, string? sprite) =>
        Assert.Equal(sprite, Igi2ComputerMapMark.HilightSprite(name));
}
