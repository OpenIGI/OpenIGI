using OpenIGI.Core.Graphics;
using OpenIGI.Rendering;

namespace OpenIGI.Presentation.Hud.Remastered.Widgets;

/// <summary>One neutral shaded sheet, tinted like the active title's status sprites.</summary>
internal sealed class CombatActionArt(IGraphicsDevice device) : IDisposable
{
    private TextureHandle? _texture;

    // Tile order in assets/combat-actions.png. Resolve before capitalising or clipping the verb.
    public static int Tile(string verb) => verb switch
    {
        "Fight" => 0,
        "Garrote" => 1,
        "Counter" => 2,
        "Fight to kill" or "Finish off" => 3,
        "Choke out" => 4,
        "Snap neck" => 5,
        "Attack" or "Strike" => 6,
        "Knock out" => 7,
        "Drag body" => 8,
        "Drop body" => 9,
        "Roll off" or "Heave over" => 11,
        _ => -1,
    };

    public void Draw(SpriteBatch batch, int tile, float left, float middle, float size, Bgra32 tint)
    {
        _texture ??= Upload();
        RectF uv = new((tile % 4) / 4f, (tile / 4) / 3f, 1f / 4f, 1f / 3f);
        RectF destination = new(MathF.Round(left), MathF.Round(middle - (size * .5f)), size, size);
        batch.Draw(_texture.Value, destination, uv, tint);
    }

    public void Dispose()
    {
        if (_texture is { } texture)
        {
            device.DestroyTexture(texture);
            _texture = null;
        }
    }

    private TextureHandle Upload()
    {
        using Stream stream = typeof(CombatActionArt).Assembly.GetManifestResourceStream("OpenIGI.Presentation.combat-actions.png")
            ?? throw new InvalidOperationException("Missing combat action artwork.");
        byte[] data = new byte[stream.Length];
        stream.ReadExactly(data);
        var (pixels, width, height) = PngReader.Read(data);
        return device.CreateTexture(new TextureDescription(width, height), pixels);
    }
}
