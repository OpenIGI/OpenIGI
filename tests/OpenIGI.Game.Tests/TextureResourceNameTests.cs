using OpenIGI.Game.World;
using Xunit;

namespace OpenIGI.Game.Tests;

public sealed class TextureResourceNameTests
{
    [Fact]
    public void Resource_keys_round_trip_without_changing_the_texture_name()
    {
        const string key = "detail/Mixed.Case_1";
        Assert.Equal(key, LoadedPack.TextureName(LoadedPack.TextureResourceName(key)));
        Assert.Equal(key, LoadedPack.TextureName("local:TEXTURES/" + key + ".TEX"));
    }

    [Theory]
    [InlineData("LOCAL:textures/.tex")]
    [InlineData("LOCAL:textures/model.mef")]
    [InlineData("LOCAL:other/model.tex")]
    [InlineData("LOCAL:textures/model.tex.bak")]
    [InlineData("model.tex")]
    public void Other_resources_have_no_pack_texture_name(string path) => Assert.Null(LoadedPack.TextureName(path));
}
