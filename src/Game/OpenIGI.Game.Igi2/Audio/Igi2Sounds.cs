using OpenIGI.Core.Numerics;
using OpenIGI.Engine.Audio;
using OpenIGI.Game.Igi2.Humans;
using OpenIGI.Game.Objects;
using OpenIGI.Game.Player;

namespace OpenIGI.Game.Igi2.Audio;

/// <summary>The level's sounds: the ones <c>SoundSys_NewSoundFn</c> (<c>igi2 0x42F6F0</c>) makes, each following what it hangs off.</summary>
/// <remarks>
/// <para>
/// Whether a sound is made is the definitions' answer alone: there is one for every name they define, whatever the
/// mixer does with it, so the game decides the same whether or not anything is heard. Retail's own answer differs only
/// when it has no sound at all (<c>SoundSys_isSoundDisabled</c>), which a played game never is.
/// </para>
/// <para>
/// A sound task asks its parent where it is every tick (<c>Attach_eAttachEvent</c>); a sound here is told by the
/// position it was made to follow, once a tick in <see cref="Run"/>.
/// </para>
/// </remarks>
/// <param name="definitions">The level's definitions.</param>
/// <param name="audio">The mixer, or <see langword="null"/> where nothing is heard.</param>
public sealed class Igi2Sounds(Igi2SoundDefinitions definitions, ITitleAudio? audio)
{
    /// <summary>The ticks a second the sound system counts in, <c>SoundSys_nFrequency</c>, which <c>Flow_SetFrequency</c> sets to the game's.</summary>
    public const int Frequency = 30;

    private readonly List<Igi2Sound> _playing = [];

    /// <summary>Gets the level's definitions.</summary>
    public Igi2SoundDefinitions Definitions { get; } = definitions ?? throw new ArgumentNullException(nameof(definitions));

    /// <summary>Gets the sample lengths available without a mixer, detached from their audio buffers.</summary>
    public IReadOnlyDictionary<string, double>? SampleLengths { get; init; }

    /// <summary>Gets the sounds made and not yet ended or deleted.</summary>
    public IReadOnlyList<Igi2Sound> Playing => _playing;

    /// <summary>Gets or sets the level's lip-sync tracks, or <see langword="null"/> for none.</summary>
    public Igi2LipSync? LipSync { get; set; }

    /// <summary>Makes a sound, <c>SoundSys_NewSoundFn</c> then <c>SoundSys_eSetPositionQTaskEvent</c>.</summary>
    /// <param name="name">The definition's name.</param>
    /// <param name="position">Where it starts.</param>
    /// <param name="follow">Where it is each tick after, or <see langword="null"/> to stay put.</param>
    /// <param name="looping">Whether it loops, or <see langword="null"/> for as its definition says.</param>
    /// <param name="parameters">
    /// What its owner hands it each tick (<c>SoundSys_eSoundUpdateParameterListQTaskEvent</c>), for a definition that is a set of
    /// sounds -- a car's group of start, stop and engine graphs -- or <see langword="null"/> for an owner that hands none.
    /// </param>
    /// <returns>The sound, or <see langword="null"/> for an empty name or one nothing defines.</returns>
    public Igi2Sound? New(string name, Vector3d position, Func<Vector3d>? follow = null, bool? looping = null, Func<IReadOnlyList<float>>? parameters = null) =>
        Make(name, position, follow, looping, parameters, atMicrophone: false);

    /// <summary>
    /// Makes a sound at the microphone, <c>SoundSys_NewSoundFn</c> then <c>SoundSys_SetSoundRelativeToMicrophone</c> with
    /// <c>isRelative</c> set: each sound of it loses its positional flag (bit 2, <c>SoundDefSound_SetRelativeToMicrophoneHandler</c>,
    /// <c>igi2 0x5759B0</c>), so it is heard flat however the camera moves. A status message's line and an ambient area's bed are.
    /// </summary>
    /// <param name="name">The definition's name.</param>
    /// <param name="microphone">Where the microphone is: what a set -- whose sounds are placed by their owner -- follows.</param>
    /// <param name="looping">Whether it loops, or <see langword="null"/> for as its definition says.</param>
    /// <returns>The sound, or <see langword="null"/> for an empty name or one nothing defines.</returns>
    /// <remarks>
    /// Placing a plain sound at the camera instead and moving it there once a tick left it behind the ear, which moves every
    /// frame: under a cutscene camera flying with a plane the line jumped across the stereo image and in and out of its falloff
    /// thirty times a second.
    /// </remarks>
    public Igi2Sound? AtMicrophone(string name, Func<Vector3d> microphone, bool? looping = null)
    {
        ArgumentNullException.ThrowIfNull(microphone);
        return Make(name, microphone(), microphone, looping, parameters: null, atMicrophone: true);
    }

    private Igi2Sound? Make(
        string name,
        Vector3d position,
        Func<Vector3d>? follow,
        bool? looping,
        Func<IReadOnlyList<float>>? parameters,
        bool atMicrophone)
    {
        Vector3d? heard = atMicrophone ? null : position;
        if (!Definitions.TryResolve(name, out SoundDefinition? definition) || definition is null)
        {
            // Some reload clips name the first game's clicks. A borrowed click is output only.
            // Its availability cannot create a task for AI, scripts or ambient areas to wait on.
            if (audio?.CanBorrow(name) == true)
            {
                audio.Play(name, heard, looping: false);
            }

            return null;
        }

        // A group, a graph or a trigger is instantiated whole and driven by its owner (SoundSys_NewSoundFn makes the definition's
        // tree as a child of the owner); a plain sound is one voice.
        SoundPlayback playback = new(PlaybackSeconds(definition, looping));
        Igi2Sound sound = definition.IsPlayable
            ? new(this, name, playback, audio?.Play(name, heard, looping), atMicrophone ? null : follow)
            : new(this, name, playback, null, follow, audio?.PlaySet(name), position, parameters);
        _playing.Add(sound);
        return sound;
    }

    /// <summary>
    /// How long a definition sounds, in ticks, <c>SoundSys_GetSoundLength</c> (<c>igi2 0x42F870</c>): the longest of its sounds,
    /// each its sample's length times the game's frequency, cut to a whole tick (<c>SoundDefSound_GetSoundLengthHandler</c>,
    /// <c>igi2ed 0x431930</c>, and the trigger's and the graph's alike), a group's the longest of its children's
    /// (<c>SoundDefGroup_GetSoundLengthHandler</c>, <c>0x4348D0</c>).
    /// </summary>
    /// <param name="name">The definition's name.</param>
    /// <returns>The ticks, or nought for a name nothing defines.</returns>
    /// <remarks>The dedicated server's handlers multiply by nought, having no samples; this is the client's answer.</remarks>
    public int LengthTicks(string name) =>
        Definitions.TryResolve(name, out SoundDefinition? definition) && definition is not null ? LengthTicks(definition, 0) : 0;

    // SoundDefGroup_RunHandler deletes an instance once its last child goes away.
    // Graphs and triggers are driven by their owner and survive individual samples.
    private double PlaybackSeconds(SoundDefinition definition, bool? looping)
    {
        if (definition.IsPlayable)
        {
            return (looping ?? definition.Loop) ? double.PositiveInfinity : SampleSeconds(definition.BankKey);
        }

        if (definition.Kind != SoundDefinitionKind.Group)
        {
            return double.PositiveInfinity;
        }

        double longest = 0.0;
        foreach (SoundDefinition child in definition.Children)
        {
            longest = Math.Max(longest, PlaybackSeconds(child, null));
        }

        return longest;
    }

    private double SampleSeconds(string key)
    {
        if (SampleLengths is { } lengths)
        {
            return lengths.GetValueOrDefault(key);
        }

        return audio?.SampleSeconds(key) ?? 0.0;
    }

    /// <summary>Runs the sounds one tick: each follows what it hangs off, and counts the time it has played.</summary>
    /// <remarks>One ended or deleted is let go.</remarks>
    public void Run()
    {
        for (int i = _playing.Count - 1; i >= 0; i--)
        {
            Igi2Sound sound = _playing[i];
            if (!sound.Tick())
            {
                _playing.RemoveAt(i);
            }
        }
    }

    private int LengthTicks(SoundDefinition definition, int longest)
    {
        if (definition.Kind == SoundDefinitionKind.Group)
        {
            foreach (SoundDefinition child in definition.Children)
            {
                longest = LengthTicks(child, longest);
            }

            return longest;
        }

        // The sample's length is taken as a float, then by the frequency, and cut.
        float seconds = (float)SampleSeconds(definition.BankKey);
        int ticks = Fpu.ToInt32((Fpu)(double)Frequency * seconds);
        return ticks > longest ? ticks : longest;
    }

    /// <summary>Lets go of a deleted sound.</summary>
    internal void Forget(Igi2Sound sound) => _playing.Remove(sound);

    /// <summary>
    /// Deletes every sound the level has made, <c>Game_KillSoundTasks</c> as <c>Game_LoadFromSlot</c> calls it: a save keeps no sound,
    /// and each owner makes again what it should be playing as it runs (an ambient area its bed, a sound generator what its save had
    /// playing).
    /// </summary>
    public void DeleteAll()
    {
        foreach (Igi2Sound sound in _playing.ToArray())
        {
            sound.Delete();
        }
    }
}

/// <summary>One sound the level made: its voice, and what it follows.</summary>
public sealed class Igi2Sound : IIgi2SoundInstance
{
    private readonly Igi2Sounds _owner;
    private readonly ITitleVoice? _voice;
    private readonly Func<Vector3d>? _follow;
    private readonly ITitleSoundSet? _set;
    private readonly Func<IReadOnlyList<float>>? _parameters;
    private readonly Vector3d _made;
    private bool _finished;
    private bool _deleted;

    internal Igi2Sound(
        Igi2Sounds owner,
        string name,
        SoundPlayback playback,
        ITitleVoice? voice,
        Func<Vector3d>? follow,
        ITitleSoundSet? set = null,
        Vector3d made = default,
        Func<IReadOnlyList<float>>? parameters = null)
    {
        Playback = playback;
        _owner = owner;
        Name = name;
        _voice = voice;
        _follow = follow;
        _set = set;
        _made = made;
        _parameters = parameters;
    }

    /// <summary>Gets the definition's name.</summary>
    public string Name { get; }

    /// <summary>Gets the timing a radio can save independently of the mixer's voice.</summary>
    internal SoundPlayback Playback { get; private set; }

    /// <summary>Gets how long it has played, in seconds.</summary>
    public float Seconds => Playback.Elapsed;

    /// <summary>Gets the sound's own volume, <c>vBaseVolume</c>: one unless set.</summary>
    public float BaseVolume { get; private set; } = 1f;

    /// <summary>Gets the share of its volume it plays at, <c>vRelativeVolume</c>: one unless set.</summary>
    public float RelativeVolume { get; private set; } = 1f;

    /// <inheritdoc/>
    /// <remarks>The voice sounds at the product of the two (<c>SoundSys_SetSoundVolumes</c>): a base below nought keeps the base.</remarks>
    public void SetVolumes(float baseVolume, float relativeVolume)
    {
        if (baseVolume >= 0f)
        {
            BaseVolume = baseVolume;
        }

        RelativeVolume = relativeVolume;
        _voice?.SetGain(((Fpu)BaseVolume * RelativeVolume).F);
    }

    /// <inheritdoc/>
    /// <remarks>
    /// Squad actions and ambient areas wait for this sound task. A stolen voice or a silent session
    /// leaves the wait unchanged. A loop or a driven sound set lasts until its owner deletes it.
    /// </remarks>
    public bool IsAlive => !_deleted && !_finished;

    /// <summary>
    /// Gets a value indicating whether its sample clock reached the end without an explicit deletion.
    /// </summary>
    public bool HasPlayedOut => !_deleted && _finished;

    /// <summary>Gets a value indicating whether it was deleted, by its owner or by a load (<see cref="Igi2Sounds.DeleteAll"/>).</summary>
    public bool IsDeleted => _deleted;

    /// <inheritdoc/>
    public void MoveToHuman()
    {
        if (_follow is not null)
        {
            _voice?.MoveTo(_follow());
        }
    }

    /// <inheritdoc/>
    public void Delete()
    {
        if (_deleted)
        {
            return;
        }

        _deleted = true;
        _voice?.Silence();
        _set?.Silence();
        _owner.Forget(this);
    }

    /// <summary>One tick: it follows, and its time goes on.</summary>
    internal bool Tick()
    {
        // SoundDefSound_RunHandler compares the sample duration to the previous elapsed time.
        // Only the simulation clock decides when references to this task expire.
        if (!Playback.Active)
        {
            _finished = true;
            return false;
        }

        Playback = Playback.Advance();
        MoveToHuman();
        _set?.Tick(_follow?.Invoke() ?? _made, _parameters?.Invoke() ?? []);
        return true;
    }
}
