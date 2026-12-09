using OpenIGI.Game.Config;
using OpenIGI.Game.Modifiers;
using OpenIGI.Host.Multiplayer;

namespace OpenIGI.Host;

/// <summary>
/// The mission modifiers' strip: while a run is played under modifiers, an icon each down the left of the screen, and the
/// scoreboard's key (Tab unless rebound) held to open it out to every one's name, setting and what it does. On the score card
/// too, so the set a run was played under can be read again at its end. Not retail.
/// </summary>
/// <remarks>
/// In a session the key is the scoreboard's, so the strip stays closed there. The opening eases on the wall clock, the same
/// speed whatever the frame rate.
/// </remarks>
public sealed partial class GameHost
{
    // How long the strip takes to open out or close, in seconds.
    private const float ModifierStripSeconds = 0.22f;

    private float _modifierStripOpen;
    private long _modifierStripAt;

    // The strip over play or over the score card, after both, so it is opened over the card rather than under it.
    private void DrawModifierStrip(FrameLoopState state, bool showPlayerHud)
    {
        long now = _loop.TimeSource.Milliseconds;
        float elapsed = _modifierStripAt == 0 ? 0f : Math.Clamp((now - _modifierStripAt) / 1000f, 0f, 0.25f);
        _modifierStripAt = now;

        bool scoreCard = ShownScoreCard() is not null;
        bool inPlay = _playerMode && !_menuFlow.MenuMode && (showPlayerHud || scoreCard || ModifierCVars.NoHud.Value);
        string title = _titleRuntime.Title.Id;
        IReadOnlyList<ModifierInForce> modifiers = inPlay ? ModifierCaptions.InForce(MissionModifiers.Current, title) : [];
        bool held = modifiers.Count > 0
            && TickObserver is not ISessionScoreboard
            && !state.Console.IsOpen
            && _chatEntry is null
            && !_window.Input.Touch.InUse
            && ScoreboardHeld();
        float step = elapsed / ModifierStripSeconds;
        _modifierStripOpen = Math.Clamp(_modifierStripOpen + (held ? step : -step), 0f, 1f);
        if (modifiers.Count == 0 || _remasteredHud is not { IsReady: true } hud)
        {
            return;
        }

        // Eased out going up and in coming down, so it opens quickly and settles.
        float t = _modifierStripOpen;
        float eased = 1f - ((1f - t) * (1f - t) * (1f - t));
        string holdKey = _window.Input.Touch.InUse
            ? string.Empty
            : KeyLabel(PlayerProfileInputBindings.BoundKeyName(_configuration.Active, PlayerProfile.ScoreboardAction)) ?? "TAB";
        var strip = new Presentation.Hud.ModifierStrip(
            modifiers,
            ModifierCatalog.ScoreMultiplier(MissionModifiers.Current, title),
            holdKey,
            eased,
            ShowsClosed: !ModifierCVars.NoHud.Value || scoreCard);

        _device.Set2DProjection(SafeWindowWidth, SafeWindowHeight);
        state.Batch.Begin();
        hud.DrawModifierStrip(state.Batch, strip, SafeWindowWidth, SafeWindowHeight);
        state.Batch.End();
    }
}
