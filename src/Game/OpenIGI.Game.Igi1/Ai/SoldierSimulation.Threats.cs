using OpenIGI.Core.Numerics;
using OpenIGI.Game.Ai;
using OpenIGI.Game.Igi1.Player;
using OpenIGI.Game.Player;
using OpenIGI.Game.Weapons;
using OpenIGI.Game.World;

namespace OpenIGI.Game.Igi1.Ai;

/// <content>Who is noticing the player, as a heads-up display marks them.</content>
public sealed partial class SoldierSimulation
{
    /// <summary>The ticks a soldier must hold the player in sight for before the mark counts him sure: a second and a half.</summary>
    public const int SureTicks = 45;

    private readonly List<(Vector3d Position, float Awareness, PlayerAlertStatus Tier)> _threats = [];
    private readonly Dictionary<Igi1HumanAi, int> _seenSince = [];

    /// <summary>
    /// The living soldiers that can see the player now, with where they stand and how long they have: from half as the sighting
    /// begins to whole after <see cref="SureTicks"/> ticks of it unbroken. Only a sighting counts: one alerted by an alarm or a
    /// sighting it has lost, or one behind a wall, gives the player nothing the player could not know.
    /// </summary>
    /// <returns>
    /// The soldiers, refilled each call, each with how far onto the player it is in the alert's words: the original's are all
    /// <see cref="PlayerAlertStatus.Detected"/>; the modern mind's say whether each is suspicious, searching or fighting.
    /// </returns>
    public IReadOnlyList<(Vector3d Position, float Awareness, PlayerAlertStatus Tier)> Threats()
    {
        _threats.Clear();
        if (StealthReadout is { } readout)
        {
            ModernThreats(readout);
            return _threats;
        }

        foreach ((SoldierView view, Igi1HumanAi brain) in Brains)
        {
            if (view.IsDead || !brain.PlayerIsEnemy || !brain.SeesPlayer)
            {
                _seenSince.Remove(brain);
                continue;
            }

            if (!_seenSince.TryGetValue(brain, out int since))
            {
                since = TickCount;
                _seenSince[brain] = since;
            }

            _threats.Add((view.Position, 0.5f + (0.5f * Math.Clamp((float)(TickCount - since) / SureTicks, 0f, 1f)), PlayerAlertStatus.Detected));
        }

        return _threats;
    }

    /// <summary>How far ahead the crosshair looks for a soldier, in world units: three hundred metres.</summary>
    public const double AimReachUnits = 300.0 * 4096.0;

    /// <summary>
    /// Whether a living enemy is under the crosshair: the nearest soldier along the view, as a round would meet him, one the
    /// player is an enemy to, with no wall nearer than him (the soldiers' own sight line, which sees through glass). <b>Not
    /// retail</b>: the remastered crosshair's mark.
    /// </summary>
    /// <param name="eye">Where the player looks from.</param>
    /// <param name="forward">Which way, of unit length.</param>
    /// <returns>Whether an enemy is there.</returns>
    public bool EnemyUnderAim(Vector3d eye, Vector3f forward)
    {
        Vector3d end = new(eye.X + (forward.X * AimReachUnits), eye.Y + (forward.Y * AimReachUnits), eye.Z + (forward.Z * AimReachUnits));
        if (!_bodies.TryNearest(eye, end, out HumanHit hit, out SoldierView? view) || view is null
            || (Brains.TryGetValue(view, out Igi1HumanAi? brain) && !brain.PlayerIsEnemy))
        {
            return false;
        }

        return Sight is not { } sight || !sight(eye, hit.Position, out WorldRayHit wall) || wall.Distance >= hit.Distance - 1.0;
    }

    /// <summary>How far the soldiers are onto the player, in Project I.G.I.'s own terms.</summary>
    /// <returns>
    /// Detected while any living soldier sees the player -- its AI has no stage short of seeing him; an alarm while one sounds;
    /// searching while a soldier still holds the alert a lost sighting or an alarm gave it; otherwise none.
    /// </returns>
    public PlayerAlertStatus AlertStatus()
    {
        if (StealthReadout is { } readout)
        {
            return ModernAlertStatus(readout);
        }

        bool alerted = false;
        foreach ((SoldierView view, Igi1HumanAi brain) in Brains)
        {
            if (view.IsDead || !brain.PlayerIsEnemy)
            {
                continue;
            }

            if (brain.SeesPlayer)
            {
                return PlayerAlertStatus.Detected;
            }

            alerted |= brain.Alerted;
        }

        return AnyAlarmOn ? PlayerAlertStatus.Alarm : alerted ? PlayerAlertStatus.Searching : PlayerAlertStatus.None;
    }

    private readonly List<(Vector3d Position, float Strength)> _glints = [];

    /// <summary>
    /// The snipers aiming at the player: living soldiers holding a scoped rifle (<see cref="ScopedWeapons"/>) who see the
    /// player now, each at his eye, as strong as he is sure of the player (<see cref="Threats"/>' sighting ramp).
    /// </summary>
    /// <returns>The scopes, refilled each call; call <see cref="Threats"/> first in the frame, which times the sightings.</returns>
    public IReadOnlyList<(Vector3d Position, float Strength)> ScopeGlints()
    {
        _glints.Clear();
        foreach ((SoldierView view, Igi1HumanAi brain) in Brains)
        {
            if (view.IsDead || !brain.PlayerIsEnemy || !brain.SeesPlayer
                || !ScopedWeapons.IsScoped(_context.FindAgent(view)?.WeaponType?.ScriptId))
            {
                continue;
            }

            float sure = _seenSince.TryGetValue(brain, out int since) ? Math.Clamp((float)(TickCount - since) / SureTicks, 0f, 1f) : 0f;
            _glints.Add((brain.EyePosition(), 0.5f + (0.5f * sure)));
        }

        return _glints;
    }

    /// <summary>Gets or sets the modern mind the level's guards are given, or <see langword="null"/> while they play as the original's. <b>Not retail.</b></summary>
    public Stealth.Igi1Stealth? Stealth { get; set; }

    /// <summary>
    /// Gets what the modern mind shows of itself this tick -- the host's own (<see cref="Stealth.Igi1Stealth.Readout"/>), or on a
    /// co-op client what the server last sent (<see cref="RemoteStealth"/>) -- or <see langword="null"/> where the guards play as
    /// the original's. <b>Not retail.</b>
    /// </summary>
    public OpenIGI.Game.Ai.Stealth.StealthReadout? StealthReadout => Stealth?.Readout ?? RemoteStealth;

    /// <summary>Gets or sets, on a co-op client under the modern mind, what the server last sent of it; <see langword="null"/> elsewhere.</summary>
    public OpenIGI.Game.Ai.Stealth.StealthReadout? RemoteStealth { get; set; }

    /// <summary>Gets or sets how the player's own visibility is worked out, under the modern mind; <see langword="null"/> for none.</summary>
    public Stealth.Igi1Visibility? PlayerVisibility { get; set; }

    /// <summary>Gets where the guards last knew the player to be, and how many seconds ago, under the modern mind.</summary>
    /// <param name="at">Where, in world units.</param>
    /// <param name="seconds">How long ago.</param>
    /// <returns>Whether they know of anywhere.</returns>
    public bool TryLastKnown(out Vector3d at, out float seconds)
    {
        if (StealthReadout is { HasLastKnown: true } readout)
        {
            (at, seconds) = (readout.LastKnown, readout.LastKnownAge / (float)OpenIGI.Game.Ai.Stealth.StealthTuning.TicksPerSecond);
            return true;
        }

        (at, seconds) = (default, 0f);
        return false;
    }

    // The modern mind's threats: every living guard whose meter on the player has anything, as full as it is, in his tier's words.
    private void ModernThreats(OpenIGI.Game.Ai.Stealth.StealthReadout readout)
    {
        foreach (SoldierView view in SoldierViews)
        {
            if (view.IsDead || !readout.TryGet(RuntimeIdOf(view), out OpenIGI.Game.Ai.Stealth.StealthGuardReadout guard) || guard.Awareness <= 0f)
            {
                continue;
            }

            _threats.Add((view.Position, guard.Awareness, TierWord(guard.Tier)));
        }
    }

    // A tier in the alert's words: one noticing but not yet suspicious is not yet anything.
    private static PlayerAlertStatus TierWord(OpenIGI.Game.Ai.Stealth.StealthTier tier) => tier switch
    {
        OpenIGI.Game.Ai.Stealth.StealthTier.Combat => PlayerAlertStatus.Detected,
        OpenIGI.Game.Ai.Stealth.StealthTier.Searching => PlayerAlertStatus.Searching,
        OpenIGI.Game.Ai.Stealth.StealthTier.Suspicious => PlayerAlertStatus.Suspicious,
        _ => PlayerAlertStatus.None,
    };

    // The modern mind's word for how far the guards are onto the player: the highest any living one is at -- detected only while
    // one fighting has the player in sight -- or the alarm while one sounds.
    private PlayerAlertStatus ModernAlertStatus(OpenIGI.Game.Ai.Stealth.StealthReadout readout)
    {
        OpenIGI.Game.Ai.Stealth.StealthTier most = OpenIGI.Game.Ai.Stealth.StealthTier.Unaware;
        foreach (OpenIGI.Game.Ai.Stealth.StealthGuardReadout guard in readout.Guards)
        {
            if (guard.Tier == OpenIGI.Game.Ai.Stealth.StealthTier.Combat && guard.Awareness >= 1f)
            {
                return PlayerAlertStatus.Detected;
            }

            if (guard.Tier > most)
            {
                most = guard.Tier;
            }
        }

        return most switch
        {
            _ when AnyAlarmOn || readout.Alert == OpenIGI.Game.Ai.Stealth.BaseAlert.Alarm => PlayerAlertStatus.Alarm,
            OpenIGI.Game.Ai.Stealth.StealthTier.Combat or OpenIGI.Game.Ai.Stealth.StealthTier.Searching => PlayerAlertStatus.Searching,
            OpenIGI.Game.Ai.Stealth.StealthTier.Suspicious => PlayerAlertStatus.Suspicious,
            _ => PlayerAlertStatus.None,
        };
    }
}
