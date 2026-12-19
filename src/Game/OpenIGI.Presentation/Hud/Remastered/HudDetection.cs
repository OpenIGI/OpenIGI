using OpenIGI.Core.Numerics;
using OpenIGI.Game.Ai;

namespace OpenIGI.Presentation.Hud.Remastered;

/// <summary>How far the soldiers are onto the player, as the threat display tells it: one word for all of them.</summary>
public enum HudDetectionLevel
{
    /// <summary>No one is noticing the player.</summary>
    None,

    /// <summary>Someone is noticing the player, not yet sure.</summary>
    Warning,

    /// <summary>Someone is sure of the player.</summary>
    Detected,

    /// <summary>They are fighting the player, and have been for a moment.</summary>
    Engaged,
}

/// <summary>A moment the threat display marks with a sound.</summary>
public enum HudDetectionCue
{
    /// <summary>Someone has started noticing the player.</summary>
    Warning,

    /// <summary>Someone is sure of the player.</summary>
    Detected,

    /// <summary>They have started fighting the player.</summary>
    Engaged,

    /// <summary>Those only noticing the player have given it up.</summary>
    Clear,

    /// <summary>Those who were sure of the player, or fighting it, have lost it.</summary>
    Escaped,
}

/// <summary>Where a soldier's blade is in its life: tracking him, draining once he has let the player go, or fading out empty.</summary>
public enum HudThreatStage
{
    /// <summary>He is noticing the player: the blade fills as he does.</summary>
    Tracking,

    /// <summary>He has let the player go: the blade drains.</summary>
    Draining,

    /// <summary>The blade has drained: it fades out.</summary>
    Fading,
}

/// <summary>One soldier's blade as the threat display keeps it between frames.</summary>
public sealed class HudThreatTrack
{
    internal HudThreatTrack(int key) => Key = key;

    /// <summary>Gets what tells the soldier apart from frame to frame.</summary>
    public int Key { get; }

    /// <summary>Gets the way he is, in radians clockwise from north, as he was last seen to be.</summary>
    public float WorldBearing { get; internal set; }

    /// <summary>Gets the way he is from the view's facing as of the last update, in radians clockwise: nought ahead.</summary>
    public float Bearing { get; internal set; }

    /// <summary>Gets how full his blade is, nought to one, before it is stepped.</summary>
    public float Fill { get; internal set; }

    /// <summary>Gets how full his blade is drawn: <see cref="Fill"/> in <see cref="HudDetection.Steps"/> steps, so each step shows.</summary>
    public float Shown => MathF.Round(Fill * HudDetection.Steps) / HudDetection.Steps;

    /// <summary>Gets how much of the blade shows, nought to one: up as he starts noticing, down once it has drained.</summary>
    public float Opacity { get; internal set; }

    /// <summary>Gets how far onto the player he was last seen to be, in the alert's words.</summary>
    public PlayerAlertStatus Tier { get; internal set; }

    /// <summary>Gets the point over his head his mark is drawn at, or <see langword="null"/>.</summary>
    public Vector3d? Mark { get; internal set; }

    /// <summary>Gets a value indicating whether he is among those noticing the player now.</summary>
    public bool Live { get; internal set; }

    /// <summary>Gets where the blade is in its life.</summary>
    public HudThreatStage Stage => Live ? HudThreatStage.Tracking : Fill > 0f ? HudThreatStage.Draining : HudThreatStage.Fading;

    /// <summary>Gets a value indicating whether he has the player: sure of it and onto it, now.</summary>
    public bool HasThem => Live && Tier is PlayerAlertStatus.Detected or PlayerAlertStatus.Alarm;

    internal float PulseAt { get; set; } = float.NegativeInfinity;

    internal float FlashAt { get; set; } = float.NegativeInfinity;
}

/// <summary>
/// The threat display's own reading of who is onto the player, kept between frames: one level for all of them, and a blade for
/// each of the few most onto the player that fills, drains and fades rather than blinking with the soldiers' own meters.
/// <b>Not retail.</b>
/// </summary>
/// <remarks>
/// <para>
/// The level rises at once and falls only after <see cref="HoldSeconds"/> with nothing higher, so a soldier glancing away does not
/// make it flicker; it reads detected at a full meter, and engaged once they have been fighting the player for
/// <see cref="EngagedDelaySeconds"/> -- leaving the fight clears it at once. Each change up, and each all-clear, is a
/// <see cref="HudDetectionCue"/>.
/// </para>
/// <para>
/// A blade appears over <see cref="FadeInSeconds"/>, follows its soldier, and once he lets the player go drains over
/// <see cref="DrainSeconds"/> then fades over <see cref="FadeOutSeconds"/>; noticed again on the way, it takes up from where it
/// is. Only the <see cref="MostShown"/> most onto the player have one. Becoming detected pulses the full blades; becoming engaged
/// flashes the blades of those fighting.
/// </para>
/// <para>
/// In a fight where they know where the player is -- engaged, within <see cref="QuietWithinMetres"/> of where they last knew it to
/// be, for <see cref="QuietAfterSeconds"/> -- the display goes quiet: the fight is plain to see. It comes back, and speaks again,
/// once the player has got that far from where they knew it to be.
/// </para>
/// <para>Driven by the seconds handed in, the simulation's, so a capture draws the same every run.</para>
/// </remarks>
public sealed class HudDetection
{
    /// <summary>How many steps a blade fills in.</summary>
    public const int Steps = 16;

    /// <summary>How many soldiers have a blade at once: those most onto the player.</summary>
    public const int MostShown = 4;

    /// <summary>How long the level holds with nothing higher before it falls, in seconds.</summary>
    public const float HoldSeconds = 1.5f;

    /// <summary>How long they must be fighting the player before the level reads engaged, in seconds.</summary>
    public const float EngagedDelaySeconds = 0.75f;

    /// <summary>How long a new blade takes to appear, in seconds.</summary>
    public const float FadeInSeconds = 0.2f;

    /// <summary>How long a full blade takes to drain once its soldier lets the player go, in seconds.</summary>
    public const float DrainSeconds = 0.6f;

    /// <summary>How long a drained blade takes to fade out, in seconds.</summary>
    public const float FadeOutSeconds = 0.4f;

    /// <summary>How near where they last knew the player to be it must stay, fighting, for the display to go quiet, in metres.</summary>
    public const float QuietWithinMetres = 8f;

    /// <summary>How long it must stay there before it does, in seconds.</summary>
    public const float QuietAfterSeconds = 4f;

    /// <summary>How long going quiet and coming back take, in seconds.</summary>
    public const float QuietFadeSeconds = 0.6f;

    /// <summary>How long a blade's pulse on becoming detected runs, in seconds.</summary>
    public const float PulseSeconds = 0.5f;

    /// <summary>How long a blade's flash on becoming engaged runs, in seconds.</summary>
    public const float FlashSeconds = 0.6f;

    private readonly List<HudThreatTrack> _tracks = [];
    private readonly List<HudThreat> _live = [];
    private readonly List<HudDetectionCue> _cues = [];
    private float? _seconds;
    private float _ratio;
    private float _holdLeft;
    private float _engagedFor;
    private bool _engaged;
    private float _quietFor;
    private HudDetectionLevel _peak;

    /// <summary>Gets the level now.</summary>
    public HudDetectionLevel Level { get; private set; }

    /// <summary>Gets the most any of them is onto the player as the level reads it, held a moment as it falls.</summary>
    public float Ratio => _ratio;

    /// <summary>Gets a value indicating whether the display has gone quiet in a fight where they know where the player is.</summary>
    public bool Quiet => _quietFor >= QuietAfterSeconds;

    /// <summary>Gets how far the display has gone quiet, nought (not at all) to one, easing either way.</summary>
    public float Quietness { get; private set; }

    /// <summary>Gets the blades, live and dying.</summary>
    public IReadOnlyList<HudThreatTrack> Tracks => _tracks;

    /// <summary>Gets the moments the last update came to, for their sounds.</summary>
    public IReadOnlyList<HudDetectionCue> Cues => _cues;

    /// <summary>Gets the seconds of the last update.</summary>
    public float Seconds { get; private set; }

    /// <summary>Gets how far a blade's pulse has to run, one as it begins to nought.</summary>
    /// <param name="track">The blade.</param>
    /// <returns>The pulse.</returns>
    public float Pulse(HudThreatTrack track) => Remaining(track?.PulseAt ?? float.NegativeInfinity, PulseSeconds);

    /// <summary>Gets how far a blade's flash has run, nought as it begins to one, or nought when it has none.</summary>
    /// <param name="track">The blade.</param>
    /// <returns>The flash's progress.</returns>
    public float Flash(HudThreatTrack track)
    {
        float left = Remaining(track?.FlashAt ?? float.NegativeInfinity, FlashSeconds);
        return left > 0f ? 1f - left : 0f;
    }

    /// <summary>Forgets everything, quietly: for a new level, or the clock going back.</summary>
    public void Reset()
    {
        _tracks.Clear();
        _cues.Clear();
        _ratio = 0f;
        _holdLeft = 0f;
        _engagedFor = 0f;
        _engaged = false;
        _quietFor = 0f;
        Quietness = 0f;
        Level = HudDetectionLevel.None;
        _peak = HudDetectionLevel.None;
    }

    /// <summary>Takes in a frame's soldiers.</summary>
    /// <param name="threats">Those noticing the player, each told apart by its key.</param>
    /// <param name="alert">How far the soldiers are onto the player, as the title's AI tells it.</param>
    /// <param name="heading">Where the view faces, in radians clockwise from north, or <see langword="null"/>.</param>
    /// <param name="lastKnownMetres">How far the player is from where they last knew it to be, in metres, or <see langword="null"/>.</param>
    /// <param name="seconds">The time now, in seconds.</param>
    public void Update(IReadOnlyList<HudThreat> threats, PlayerAlertStatus alert, float? heading, float? lastKnownMetres, float seconds)
    {
        ArgumentNullException.ThrowIfNull(threats);
        _cues.Clear();
        if (_seconds is { } before && seconds < before)
        {
            Reset();
        }

        float elapsed = _seconds is { } last ? Math.Clamp(seconds - last, 0f, 0.25f) : 0f;
        _seconds = seconds;
        Seconds = seconds;
        float facing = heading ?? 0f;

        float most = 0f;
        bool fighting = alert == PlayerAlertStatus.Detected;
        foreach (HudThreat threat in threats)
        {
            most = MathF.Max(most, threat.Awareness);
            fighting |= threat.Awareness >= 1f && threat.Tier is PlayerAlertStatus.Detected or PlayerAlertStatus.Alarm;
        }

        HudDetectionLevel was = Level;
        Level = Read(most, fighting, elapsed);
        Quieten(lastKnownMetres, elapsed);
        Follow(threats, facing, elapsed);
        Mark(was);
    }

    // The level: the most anyone is onto the player, at once as it rises and held a moment as it falls; engaged once they have
    // fought a moment.
    private HudDetectionLevel Read(float most, bool fighting, float elapsed)
    {
        if (most >= _ratio)
        {
            _ratio = most;
            _holdLeft = HoldSeconds;
        }
        else
        {
            _holdLeft -= elapsed;
            if (_holdLeft <= 0f)
            {
                _ratio = most;
                _holdLeft = 0f;
            }
        }

        _engagedFor = fighting ? _engagedFor + elapsed : 0f;
        _engaged = fighting && (_engaged || _engagedFor >= EngagedDelaySeconds);
        return _engaged ? HudDetectionLevel.Engaged
            : _ratio >= 1f ? HudDetectionLevel.Detected
            : _ratio > 0f ? HudDetectionLevel.Warning
            : HudDetectionLevel.None;
    }

    // Quiet in a fight where they know where the player is; back once the player is away from it.
    private void Quieten(float? lastKnownMetres, float elapsed)
    {
        bool known = Level == HudDetectionLevel.Engaged && lastKnownMetres is { } metres && metres <= QuietWithinMetres;
        _quietFor = known ? _quietFor + elapsed : 0f;
        float step = elapsed / QuietFadeSeconds;
        Quietness = Quiet ? MathF.Min(1f, Quietness + step) : MathF.Max(0f, Quietness - step);
    }

    // The blades: one for each of the few most onto the player, following him; the rest drain and fade.
    private void Follow(IReadOnlyList<HudThreat> threats, float facing, float elapsed)
    {
        _live.Clear();
        foreach (HudThreat threat in threats)
        {
            if (threat.Awareness > 0f)
            {
                _live.Add(threat);
            }
        }

        _live.Sort(static (a, b) => b.Awareness.CompareTo(a.Awareness));
        if (_live.Count > MostShown)
        {
            _live.RemoveRange(MostShown, _live.Count - MostShown);
        }

        foreach (HudThreatTrack track in _tracks)
        {
            track.Live = false;
        }

        foreach (HudThreat threat in _live)
        {
            HudThreatTrack track = Find(threat.Key) ?? Add(threat.Key);
            track.Live = true;
            track.Fill = Math.Clamp(threat.Awareness, 0f, 1f);
            track.Tier = threat.Tier;
            track.Mark = threat.Mark;
            track.WorldBearing = threat.Bearing + facing;
        }

        for (int i = _tracks.Count - 1; i >= 0; i--)
        {
            HudThreatTrack track = _tracks[i];
            if (track.Live)
            {
                track.Opacity = MathF.Min(1f, track.Opacity + (elapsed / FadeInSeconds));
            }
            else if (track.Fill > 0f)
            {
                track.Fill = MathF.Max(0f, track.Fill - (elapsed / DrainSeconds));
            }
            else
            {
                track.Opacity -= elapsed / FadeOutSeconds;
                if (track.Opacity <= 0f)
                {
                    _tracks.RemoveAt(i);
                    continue;
                }
            }

            track.Bearing = Wrap(track.WorldBearing - facing);
        }
    }

    // What the change of level comes to: a sound for each step up and for each all-clear -- an escape if they were ever sure of
    // the player since the last, a plain all-clear if not -- a pulse of the full blades on being detected and a flash of the
    // fighters' on being engaged. Quiet, the steps up are not told.
    private void Mark(HudDetectionLevel was)
    {
        if (Level == was)
        {
            return;
        }

        HudDetectionLevel peak = _peak;
        _peak = Level == HudDetectionLevel.None ? HudDetectionLevel.None : (HudDetectionLevel)Math.Max((int)_peak, (int)Level);

        if (Level > was)
        {
            foreach (HudThreatTrack track in _tracks)
            {
                if (Level == HudDetectionLevel.Detected && track.Live && track.Fill >= 1f)
                {
                    track.PulseAt = Seconds;
                }
                else if (Level == HudDetectionLevel.Engaged && track.HasThem)
                {
                    track.FlashAt = Seconds;
                }
            }

            if (!Quiet)
            {
                _cues.Add(Level switch
                {
                    HudDetectionLevel.Engaged => HudDetectionCue.Engaged,
                    HudDetectionLevel.Detected => HudDetectionCue.Detected,
                    _ => HudDetectionCue.Warning,
                });
            }
        }
        else if (Level == HudDetectionLevel.None)
        {
            _cues.Add(peak >= HudDetectionLevel.Detected ? HudDetectionCue.Escaped : HudDetectionCue.Clear);
        }
    }

    private HudThreatTrack? Find(int key)
    {
        foreach (HudThreatTrack track in _tracks)
        {
            if (track.Key == key)
            {
                return track;
            }
        }

        return null;
    }

    private HudThreatTrack Add(int key)
    {
        HudThreatTrack track = new(key);
        _tracks.Add(track);
        return track;
    }

    // An angle brought within a half turn either way.
    private static float Wrap(float radians) => radians - (MathF.Round(radians / MathF.Tau) * MathF.Tau);

    // What is left of a span begun at a time, one at its start to nought at its end.
    private float Remaining(float start, float length) =>
        Seconds < start || Seconds >= start + length ? 0f : 1f - ((Seconds - start) / length);
}
