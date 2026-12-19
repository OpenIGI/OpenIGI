using OpenIGI.Presentation.Rendering;
using OpenIGI.Rendering;

namespace OpenIGI.Host;

/// <content>
/// The guards' last known place, shown as the player was there: a copy of the player's body that follows them while the guards
/// have them, holds still where the guards lose them, and is drawn through walls by the ghost pass in its own pale colours while
/// they hunt. Part of the remastered display's threat marks (<see cref="HudCVars.HudThreat"/>); never during a race, whose ghost
/// the pass is drawing. <b>Not retail.</b>
/// </content>
public sealed partial class GameHost
{
    // Whether the last known place is shown at all.
    private bool LastKnownShown =>
        !Racing && HudCVars.HudThreat.Value && RemasteredHudPresentation.UsesRemasteredHud(HudCVars.RemasteredHud.Value);

    // After a tick of the level: the copy posed as the player now is, or held where the guards lost them.
    private void LastKnownTicked() =>
        _soldiers?.FollowLastKnown(LastKnownShown ? GhostSource()?.GhostFrame() : null);

    // The copy handed to the picture's ghost pass, while it shows.
    private void DrawLastKnown(in Core.Graphics.Camera3D eye)
    {
        if (LastKnownShown)
        {
            _soldiers?.DrawLastKnown(eye, _loop.TimeSource.Milliseconds / 1000.0);
        }
    }
}
