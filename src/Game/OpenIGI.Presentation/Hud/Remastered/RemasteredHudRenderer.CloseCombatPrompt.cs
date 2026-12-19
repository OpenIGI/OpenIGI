using OpenIGI.Core.Graphics;
using OpenIGI.Presentation.Hud.Remastered.Widgets;
using OpenIGI.Rendering;

namespace OpenIGI.Presentation.Hud.Remastered;

public sealed partial class RemasteredHudRenderer
{
    /// <inheritdoc/>
    public void DrawCloseCombatPrompt(
        SpriteBatch batch,
        in CloseCombatPromptView view,
        in Camera3D eye,
        float horizontalTangent,
        float aspectRatio,
        int screenWidth,
        int screenHeight)
    {
        ArgumentNullException.ThrowIfNull(batch);
        if (screenWidth <= 0 || screenHeight <= 0 || view.Opacity <= 0f ||
            view.Rows is not { Count: > 0 } rows || Overlay(batch, screenWidth, screenHeight) is not { } o)
        {
            return;
        }

        // The orbit can put the opponent behind the eye during a live input
        // window. Keep the controls in a fixed position throughout the move.
        DrawActionStrip(batch, o, rows, string.Empty, view.Opacity, view.Pop, view.Seconds);
    }
}
