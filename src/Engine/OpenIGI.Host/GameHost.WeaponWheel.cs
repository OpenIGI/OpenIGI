using OpenIGI.Game.Config;
using OpenIGI.Game.Player;
using OpenIGI.Host.Audio;
using OpenIGI.Rendering;

namespace OpenIGI.Host;

/// <summary>The remaster's weapon wheel: held open on its key, steered by the mouse, and the world slowed while it is.</summary>
/// <remarks>
/// <para>
/// <b>Not retail.</b> The wheel belongs to the remastered display (<see cref="HudCVars.RemasteredHud"/>) and to whichever player
/// stands in the mission, the game's own or a title's (<see cref="IWeaponWheelPlayer"/>). It opens only where the player would
/// take the look this frame -- not in a menu, the console, a computer, a cutscene, on a ladder or dead -- and any of those taking
/// the frame shuts it, choosing nothing.
/// </para>
/// <para>
/// While it is open the player is held still: the mouse steers the wheel and the keys do nothing. Time slows to
/// <see cref="WheelTimeScale"/> as it opens and comes back as it shuts, and every sound with the music is pitched down and muffled
/// with it (<see cref="OpenIGI.Audio.IAudioDevice.SetTimeWarp"/>), by pushing the clock's time base on by the share of each
/// frame not to be counted (<see cref="Engine.Time.GameClock.TimeAdjustMilliseconds"/>): the schedule stretches for both games
/// at once and nothing in either's tick changes. Not under lockstep, whose synthetic clock moves only as frames render, and
/// they render only as ticks fall due: pushing the schedule there would hold both still for ever.
/// </para>
/// </remarks>
public sealed partial class GameHost
{
    /// <summary>How fast the world runs while the wheel is fully open, against real time.</summary>
    public const float WheelTimeScale = 0.2f;

    /// <summary>The rate every sound plays at while the wheel is fully open: a little under an octave down.</summary>
    public const float WheelAudioPitch = 0.6f;

    private float _wheelTimeCarry;

    // Whether the clock ran faster than real time last frame: a replay run through or sought, its backlog let go of after.
    private bool _clockWasFast;
    private bool _wheelSteered;

    /// <summary>Gets the player whose weapons the wheel offers, the title's own or the game's.</summary>
    private IWeaponWheelPlayer? WheelPlayer => TitlePlayer as IWeaponWheelPlayer;

    /// <summary>Gets a value indicating whether the wheel holds the player's input this frame.</summary>
    private bool WheelHoldsInput => WheelPlayer?.Wheel.IsOpen == true;

    /// <summary>Opens, steers and closes the wheel, where the player would otherwise take the look this frame.</summary>
    /// <param name="rawX">The mouse's travel across this frame.</param>
    /// <param name="rawY">The mouse's travel down this frame.</param>
    /// <returns>Whether the wheel is open and has the mouse; the player then takes no look.</returns>
    private bool SteerWeaponWheel(float rawX, float rawY)
    {
        if (!HudCVars.RemasteredHud.Value || _mission.IsPlayerDead || WheelPlayer is not { } player)
        {
            return false;
        }

        WeaponWheel wheel = player.Wheel;
        bool held = PlayerProfileInputBindings.IsDown(
            _configuration.Active, _window.Input, PlayerInputBindings.ConfigName(PlayerAction.WeaponWheel));
        if (!wheel.IsOpen)
        {
            if (!held)
            {
                return false;
            }

            (IReadOnlyList<string> offered, int current) = player.WheelChoices();
            if (offered.Count == 0)
            {
                return false;
            }

            wheel.Open(offered.Count, current);
        }
        else if (!held)
        {
            int pick = wheel.Close();
            (IReadOnlyList<string> choices, _) = player.WheelChoices();
            if (pick >= 0 && pick < choices.Count)
            {
                // Handed to the player with the next tick's input, not now: a replay gives the pick back on that tick.
                _wheelPick = int.TryParse(choices[pick], System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out int number)
                    ? number
                    : null;
                PlayInterfaceSound(WeaponWheelSounds.ChooseSoundName, 0.8f);
            }

            return false;
        }

        _wheelSteered = true;
        if (wheel.Steer(rawX, rawY))
        {
            PlayInterfaceSound(WeaponWheelSounds.TickSoundName, 0.55f);
        }

        return true;
    }

    /// <summary>Ends the wheel's frame: shuts it if nothing steered it, eases it open or shut, and slows the clock by how open it is.</summary>
    /// <param name="elapsed">The real time since the last frame, in seconds.</param>
    private void FinishWeaponWheel(float elapsed)
    {
        WeaponWheel? wheel = WheelPlayer?.Wheel;
        if (wheel is { IsOpen: true } && !_wheelSteered)
        {
            wheel.Cancel();
        }

        _wheelSteered = false;
        wheel?.Animate(elapsed);
        float openness = _options.Lockstep ? 0f : wheel?.Openness ?? 0f;
        // A play-test run slower or faster from the editor scales the clock the same way, and so does a fight's window.
        float fight = FightTimeScale();
        float scale = (1f + ((WheelTimeScale - 1f) * openness)) * PlaytestTimeScale * HeadshotTimeScale(elapsed) * fight;

        // Faster than real time, never more ticks a frame than the clock may catch up on: past that the clock fell behind its
        // own schedule, and a replay run through at speed -- its opening cutscene, a seek -- went on at the catch-up's pace
        // until the debt was paid, ten times as fast at one times speed.
        if (scale > 1f && elapsed > 0f)
        {
            float most = (Engine.Time.GameClock.MaxCatchUpTicks - 2) / (elapsed * Math.Max(1, _loop.Clock.TickRate));
            scale = MathF.Min(scale, MathF.Max(1f, most));
        }

        // And back at speed, whatever such a stretch left the schedule owing is let go of, not run off at the catch-up's pace.
        if (_clockWasFast && scale <= 1f)
        {
            _loop.Clock.DropBacklog(_loop.TimeSource.Milliseconds);
        }

        _clockWasFast = scale > 1f;

        float stretch = (elapsed * 1000f * (1f - scale)) + _wheelTimeCarry;
        int whole = (int)stretch;
        _wheelTimeCarry = scale != 1f ? stretch - whole : 0f;
        _loop.Clock.TimeAdjustMilliseconds = whole;

        // And the world is heard slowed: every voice and the music pitched down and muffled as the wheel opens. The bomb's
        // concussion muffles it too, through the same filter, as the shock front stuns whoever it reaches.
        // A fight's slowed window is heard the same way, as deep as it is slowed.
        float heard = MathF.Max(openness, Math.Clamp((1f - fight) / (1f - Game.CloseCombat.Front.FrontSlowMotion.SpanScale), 0f, 1f));
        _audioOut.Device.SetTimeWarp(1f - ((1f - WheelAudioPitch) * heard), MathF.Max(heard, _blastStun * 0.85f));
    }

    // The clock the player's fight wants: slowed through a window to answer, in single player only. Like the headshot's, only
    // how fast the ticks come, and never where the clock is shared (a lockstep test, a multiplayer or co-op session).
    private float FightTimeScale() =>
        !_options.Lockstep && !Game.Player.PlayerCheatLock.IsHeld && !_mission.IsPlayerDead
        && TitlePlayer is Game.Player.IPlayerTimeScale player
            ? Math.Clamp(player.TimeScale, 0.01f, 1f)
            : 1f;

    private void PlayInterfaceSound(string name, float gain) => _audioOut.Sounds?.PlayExternal(name, gain: gain, priority: 180);

    private ShotTally? _heardTally;
    private int _heardHits;
    private int _heardKills;

    /// <summary>
    /// Ticks for the player's hits and kills since the last frame, the crosshair's sounds in either display: the title's player's
    /// tally, else the mission's. A kill sounds alone; a tally newly in hand sounds nothing.
    /// </summary>
    private void PlayHitSounds()
    {
        IShotTallySource? source = TitlePlayer is IShotTallySource { PlayerShots: not null } own ? own : _hosted as IShotTallySource;
        ShotTally? tally = source?.PlayerShots;
        NoteSoloKills(source, tally);

        // A session's hits on its other players come from its server: counted into the same tally, so they mark and sound as a
        // soldier's do, in either display.
        (TickObserver as ISessionScoreboard)?.CreditHits(tally);
        if (tally is null)
        {
            _heardTally = null;
            return;
        }

        if (!ReferenceEquals(tally, _heardTally))
        {
            _heardTally = tally;
            _heardHits = tally.Hits;
            _heardKills = tally.Kills;
            return;
        }

        if (tally.Kills > _heardKills && tally.LastKillHead)
        {
            BeginHeadshotSlowMotion();
        }

        if (HudCVars.SoundsHits)
        {
            PlayHitPools(HitSounds.Current, tally);
        }

        _heardHits = tally.Hits;
        _heardKills = tally.Kills;
    }

    // The mission modifiers' headshot slow motion: the clock stretched to a third for a moment of real time, eased back. Only
    // how fast the ticks come, never what they do, so a run's replay is the same either way; never where the clock is shared
    // (a lockstep test, a multiplayer session, which holds the cheats off for the same reason).
    private const float HeadshotSlowSeconds = 1.2f;
    private const float HeadshotSlowScale = 0.33f;
    private float _headshotSlowLeft;

    private void BeginHeadshotSlowMotion()
    {
        if (Game.Modifiers.ModifierCVars.HeadshotSlowMotion.Value && !_options.Lockstep && !Game.Player.PlayerCheatLock.IsHeld)
        {
            _headshotSlowLeft = HeadshotSlowSeconds;
        }
    }

    private float HeadshotTimeScale(float elapsed)
    {
        if (_headshotSlowLeft <= 0f)
        {
            return 1f;
        }

        _headshotSlowLeft = MathF.Max(0f, _headshotSlowLeft - elapsed);

        // Held for the first half, then eased back to speed over the second.
        float back = Math.Clamp(1f - (_headshotSlowLeft / (HeadshotSlowSeconds * 0.5f)), 0f, 1f);
        return HeadshotSlowScale + ((1f - HeadshotSlowScale) * back);
    }

    // A hit or a kill draws one sound from its own pool, and one from each impact pool: the round's strike plays with either.
    private void PlayHitPools(HitSoundFolder folder, ShotTally tally)
    {
        bool killed = tally.Kills > _heardKills;
        if (!killed && tally.Hits <= _heardHits)
        {
            return;
        }

        PlayOneOf(killed ? (tally.LastKillHead ? folder.HeadshotKill : folder.Kill) : folder.Hit);
        foreach (IReadOnlyList<string> impact in folder.Impacts)
        {
            PlayOneOf(impact);
        }
    }

    private void PlayOneOf(IReadOnlyList<string> pool)
    {
        if (pool.Count > 0)
        {
            PlayInterfaceSound(pool[Random.Shared.Next(pool.Count)], 1f);
        }
    }
}
