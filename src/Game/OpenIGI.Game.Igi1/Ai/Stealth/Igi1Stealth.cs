using OpenIGI.Core.Numerics;
using OpenIGI.Game.Ai;
using OpenIGI.Game.Ai.Stealth;
using OpenIGI.Game.World;

namespace OpenIGI.Game.Igi1.Ai.Stealth;

/// <summary>
/// The modern mind (<see cref="AiModel.Modern"/>) given to a Project I.G.I. level's guards: the base's
/// <see cref="StealthDirector"/>, what its guards read of the world -- the light a human stands in, how he moves -- and a
/// <see cref="Igi1StealthGuard"/> attached to each guard the mind can run. <b>Not retail.</b>
/// </summary>
public sealed class Igi1Stealth : IDisposable, IGuardNoiseShaper
{
    // How fast a human must move to be walking or running to a watcher, in world units a tick: half a metre and three metres a second.
    private const double WalkingPerTick = 0.5 * StealthTuning.Metre / StealthTuning.TicksPerSecond;
    private const double RunningPerTick = 3.0 * StealthTuning.Metre / StealthTuning.TicksPerSecond;

    private readonly SoldierSimulation? _soldiers;
    // How high the middle of a human is, standing and crouched, in metres: what a torch's beam has to catch.
    private const double StandingMiddle = 1.0;
    private const double CrouchedMiddle = 0.6;

    private readonly IBakedLight? _light;
    private readonly Dictionary<int, Motion> _motion = [];

    // Each soldier task's runtime id, as a body's sighting is first translated.
    private readonly Dictionary<int, int> _runtimeIds = [];

    // Each guard's soldier, by runtime id, as his health is first asked.
    private readonly Dictionary<int, OpenIGI.Game.Igi1.Player.SoldierView> _views = [];
    private readonly Dictionary<OpenIGI.Formats.Ai.GraphFile, SearchGraph> _graphs = new(ReferenceEqualityComparer.Instance);
    private IDisposable? _attachment;

    /// <summary>Initializes a new instance of the <see cref="Igi1Stealth"/> class over no level: guards are given its mind one by one.</summary>
    /// <param name="director">The base.</param>
    /// <param name="light">The light the guards see by, or <see langword="null"/> for <see cref="TargetVisibility.NeutralLight"/> everywhere.</param>
    internal Igi1Stealth(StealthDirector director, IBakedLight? light = null)
        : this(null, director, light)
    {
    }

    private Igi1Stealth(SoldierSimulation? soldiers, StealthDirector director, IBakedLight? light)
    {
        _soldiers = soldiers;
        Director = director;
        _light = light;
    }

    /// <summary>Gets the base.</summary>
    public StealthDirector Director { get; }

    /// <summary>
    /// Gets or sets a value indicating whether it is night over the level as it is played: by the clock, which can take any
    /// level into the night or out of it. As the level was made, until the clock says.
    /// </summary>
    public bool Night { get; set; }

    /// <summary>Gets a value indicating whether the level was made as a night, so that its baked light is a night's.</summary>
    public bool MadeAsNight { get; private init; }

    /// <summary>
    /// Gets what the base shows of itself to the player this tick (<see cref="StealthDirector.Fill"/>): what the display reads
    /// and every co-op client is sent. Refilled when asked on a tick it was not yet filled for.
    /// </summary>
    public StealthReadout Readout
    {
        get
        {
            if (_readTick != Director.Tick)
            {
                _readTick = Director.Tick;
                Director.Fill(_readout, AiDetectionCandidate.PlayerId);
            }

            return _readout;
        }
    }

    private readonly StealthReadout _readout = new();
    private int _readTick = -1;

    // Which of the game's shouts a guard made last, from nought, or -1 before any.
    private int _lastShout = -1;

    /// <summary>
    /// Gets what the player's hands tell the guards of what they did to one of them: the garrote, a knock-out, a body dragged off
    /// and hidden. Each takes the guard's runtime id (<see cref="Igi1HumanAi.RuntimeId"/>).
    /// </summary>
    public IStealthBodyEvents BodyEvents => Director;

    /// <summary>Gets the runtime id of the guard a level task declares: what a sweep names a human by, as his mind names him.</summary>
    /// <param name="soldierId">The soldier's task id.</param>
    /// <returns>His runtime id, or the task id for a soldier the level does not have.</returns>
    internal int RuntimeIdOf(int soldierId)
    {
        if (_runtimeIds.TryGetValue(soldierId, out int known))
        {
            return known;
        }

        int found = soldierId;
        if (_soldiers is not null)
        {
            foreach (OpenIGI.Game.Igi1.Player.SoldierView view in _soldiers.SoldierViews)
            {
                if (view.Soldier.Id == soldierId)
                {
                    found = _soldiers.RuntimeIdOf(view);
                    break;
                }
            }
        }

        _runtimeIds[soldierId] = found;
        return found;
    }

    /// <summary>Gets whether a soldier, by his task id, is on the same side as a guard: his friend, whose fire is no intruder's.</summary>
    /// <param name="brain">The guard's brain.</param>
    /// <param name="soldierId">The other soldier's task id; the player's id, or any id the level has no soldier for, is no friend.</param>
    /// <returns>Whether they are on one side.</returns>
    internal bool SameSide(Igi1HumanAi brain, int soldierId)
    {
        if (_soldiers is null || soldierId == AiDetectionCandidate.PlayerId)
        {
            return false;
        }

        int? own = null;
        int? other = null;
        foreach (OpenIGI.Game.Igi1.Player.SoldierView view in _soldiers.SoldierViews)
        {
            if (view.Soldier.Id == soldierId)
            {
                other = view.Soldier.Team;
            }

            if (ReferenceEquals(_soldiers.BrainOf(view), brain))
            {
                own = view.Soldier.Team;
            }
        }

        return own is { } mine && other == mine;
    }

    /// <summary>Gets how much of a guard's health is left, nought to one.</summary>
    /// <param name="brain">His brain.</param>
    /// <returns>The share; one for a guard the level does not have.</returns>
    internal float HealthOf(Igi1HumanAi brain)
    {
        if (_soldiers is null)
        {
            return 1f;
        }

        if (!_views.TryGetValue(brain.RuntimeId, out OpenIGI.Game.Igi1.Player.SoldierView? view))
        {
            foreach (OpenIGI.Game.Igi1.Player.SoldierView candidate in _soldiers.SoldierViews)
            {
                if (ReferenceEquals(_soldiers.BrainOf(candidate), brain))
                {
                    view = candidate;
                    _views[brain.RuntimeId] = candidate;
                    break;
                }
            }
        }

        return view?.Health?.RemainingFraction ?? 1f;
    }

    /// <summary>Gets the switches an alarm control is set off by.</summary>
    /// <param name="controlId">The control.</param>
    /// <returns>Their task ids; none without a level.</returns>
    internal IReadOnlyList<int> AlarmSwitchesOf(int controlId) => _soldiers?.AlarmControls?.SwitchesOf(controlId) ?? [];

    /// <summary>Forgets the level played on, for a save to be read onto it: its guards are made afresh, and their minds with them.</summary>
    internal void ResetForLoad()
    {
        Director.Reset();
        _motion.Clear();
        _runtimeIds.Clear();
        _views.Clear();
        _readTick = -1;
    }

    /// <summary>Gets the statement a save keeps the base's state in, or reads it back from: nothing at all without the modern mind.</summary>
    /// <param name="soldiers">The level's soldiers.</param>
    /// <returns>The section.</returns>
    public static OpenIGI.Game.Saves.ISaveSection SaveSection(SoldierSimulation soldiers) => new StealthSection(soldiers);

    // The base's state as one statement of a save. Written only with the modern mind; read by any game, which without it passes it by.
    private sealed class StealthSection(SoldierSimulation soldiers) : OpenIGI.Game.Saves.ISaveSection
    {
        public string CallName => "Igi1Stealth";

        public string Write() => soldiers.Stealth is { } stealth ? Section(stealth).Write() : string.Empty;

        public void Read(OpenIGI.Game.Saves.ISaveArguments arguments)
        {
            if (soldiers.Stealth is { } stealth)
            {
                Section(stealth).Read(arguments);
            }
        }

        public void LoadDone()
        {
        }

        private OpenIGI.Game.Saves.ExchangedSection Section(Igi1Stealth stealth) =>
            new(CallName, exchange => stealth.Director.Exchange(exchange, soldiers.TickCount));
    }

    /// <summary>Gives the modern mind to every guard of the level it can run, and to every one made after.</summary>
    /// <param name="soldiers">The level's soldiers.</param>
    /// <param name="difficulty">The difficulty the guards play at.</param>
    /// <param name="light">The light the level bakes, where it bakes any.</param>
    /// <param name="night">Whether the level was made as a night: its sky painted dark, its light baked with its lamps lit.</param>
    /// <returns>The mind, which <see cref="Dispose"/> takes away again.</returns>
    public static Igi1Stealth Attach(SoldierSimulation soldiers, AiDifficulty difficulty, IBakedLight? light, bool night = false)
    {
        ArgumentNullException.ThrowIfNull(soldiers);
        Igi1Stealth stealth = new(soldiers, new StealthDirector(StealthTuning.For(difficulty)), light) { MadeAsNight = night, Night = night };
        soldiers.Stealth = stealth;
        soldiers.NoiseShaper = stealth;
        stealth._attachment = soldiers.AttachGuardBehaviour(control => Runs(control.Guard) ? new Igi1StealthGuard(control, stealth) : null);
        return stealth;
    }

    /// <summary>Gets whether the modern mind can run a soldier: a guard or a patrol of the other side, not manning a gun.</summary>
    /// <param name="brain">His brain.</param>
    /// <returns>Whether it can.</returns>
    public static bool Runs(Igi1HumanAi brain)
    {
        ArgumentNullException.ThrowIfNull(brain);
        return brain.PlayerIsEnemy
            && brain.Arm is AiCombatArm.Guard or AiCombatArm.Patrol
            && brain.GunnerId < 0
            && !brain.IsMounted;
    }

    /// <summary>Gets the mind of a guard, or <see langword="null"/> for one it does not run.</summary>
    /// <param name="brain">His brain.</param>
    /// <returns>His mind.</returns>
    public GuardMind? MindOf(Igi1HumanAi brain) =>
        brain?.BehaviourOf<Igi1StealthGuard>() is { } guard && ReferenceEquals(guard.Stealth, this) ? guard.Mind : null;

    /// <summary>Gets how easily a human is made out where he stands now.</summary>
    /// <param name="candidate">The human, as a sweep offers him.</param>
    /// <param name="tick">The tick.</param>
    /// <returns>The visibility, nought to one (<see cref="TargetVisibility"/>).</returns>
    internal (float Visibility, TargetStance Stance) VisibilityOf(in AiDetectionCandidate candidate, int tick)
    {
        float light = LightOn(candidate.Feet, candidate.Crouching);
        StealthGait gait = GaitOf(candidate.Id, candidate.Feet, tick);
        TargetStance stance = gait == StealthGait.Running ? TargetStance.Running
            : candidate.Crouching ? TargetStance.Crouched
            : TargetStance.Standing;
        return (TargetVisibility.Of(light, candidate.Crouching, gait, flash: false), stance);
    }

    /// <summary>Gets the player as the soldier now ticking sees them, or <see langword="null"/> with no soldiers attached.</summary>
    internal SoldierEnemy? Enemy => _soldiers?.Enemy?.Invoke();

    /// <summary>Gets how far something thrown to draw a guard carries as it lands, in world units.</summary>
    public double DistractionRadius => Director.Tuning.Events.Of(HeardEvent.ThrownObject).Range;

    /// <summary>Gets how far a noise carries to the modern mind's guards: the remaster's hearing model.</summary>
    /// <param name="noise">The noise.</param>
    /// <returns>
    /// A quiet shot of the player's eight metres, a round's impact at least eight, a footstep by the player's crouch and gait,
    /// anything else as the game has it.
    /// </returns>
    public double Radius(in GuardNoise noise) => noise.Kind switch
    {
        GuardNoiseKind.Gunshot when noise.FromPlayer => HearingModel.ShotRadius(noise.Radius),
        GuardNoiseKind.Impact => Math.Max(noise.Radius, Director.Tuning.Events.Of(HeardEvent.RoundStrike).Range),
        GuardNoiseKind.Footstep => HearingModel.FootstepRadius(noise.Radius, noise.Crouched, GaitOf(AiDetectionCandidate.PlayerId, noise.At, _soldiers?.TickCount ?? 0)),
        _ => noise.Radius,
    };

    /// <summary>Gets how much of a guard's accuracy is left against a human for how he was last seen moving and how dim he stands.</summary>
    /// <param name="humanId">The human.</param>
    /// <returns>The share, from <see cref="FireController.AccuracyScaleFor"/>; 1 for a human never watched.</returns>
    internal float AccuracyAgainst(int humanId)
    {
        if (!_motion.TryGetValue(humanId, out Motion motion))
        {
            return 1f;
        }

        return FireController.AccuracyScaleFor(motion.Gait, LightOn(motion.Feet, crouching: false));
    }

    /// <summary>Gets the light the level bakes at a place: neutral where it bakes none.</summary>
    /// <param name="feet">The place, in world units.</param>
    /// <returns>The light, as <see cref="TargetVisibility"/> measures it.</returns>
    internal float LightAt(Vector3d feet) => _light?.LightAt(feet) ?? TargetVisibility.NeutralLight;

    /// <summary>
    /// Gets the light a guard stands in at this hour, for the torch he carries: by day full light, whatever the level bakes --
    /// its shade is no darkness; by night what a level made as a night bakes, its lamps' light in it; and in a night the clock
    /// brought to a level made by day, whose bake knows no lamp, the dark.
    /// </summary>
    /// <param name="feet">Where he stands, in world units.</param>
    /// <returns>The light, as <see cref="TargetVisibility"/> measures it.</returns>
    internal float LightByTheHour(Vector3d feet) =>
        !Night ? TargetVisibility.FullLight
        : MadeAsNight ? LightAt(feet)
        : TargetVisibility.DarkLight;

    // The light on a human standing or crouched at a place: the level's own, or full light in the beam of a guard's torch.
    private float LightOn(Vector3d feet, bool crouching)
    {
        float light = LightAt(feet);
        Vector3d middle = new(feet.X, feet.Y, feet.Z + ((crouching ? CrouchedMiddle : StandingMiddle) * StealthTuning.Metre));
        return light < TargetVisibility.FullLight && Director.InATorchBeam(middle) ? TargetVisibility.FullLight : light;
    }

    /// <summary>Gets a graph of the level's as the modern mind searches it, packed once and shared by every guard who walks it.</summary>
    /// <param name="graph">The graph.</param>
    /// <returns>Its search graph.</returns>
    internal SearchGraph SearchGraphOf(OpenIGI.Formats.Ai.GraphFile graph)
    {
        if (!_graphs.TryGetValue(graph, out SearchGraph? search))
        {
            search = SearchGraph.Of(graph);
            _graphs[graph] = search;
        }

        return search;
    }

    /// <summary>
    /// Collects what the AI debug view (<c>ai_debug</c>) draws of the guards and the base near an eye: each guard's tier and why,
    /// at 2 his focus, search goal, squad move and gaze, the intruders' last known places and the base's bodies, at 3 the search's belief on
    /// every node.
    /// </summary>
    /// <param name="eye">Where the eye is, in metres.</param>
    /// <param name="range">How far out to look, in metres.</param>
    /// <param name="level">How much to draw: 1 to 3.</param>
    /// <param name="into">Receives the marks, in metres.</param>
    public void CollectDebugMarks(Vector3d eye, double range, int level, List<AiDebugMark> into)
    {
        ArgumentNullException.ThrowIfNull(into);
        const double Head = 2.1;
        foreach (GuardMind mind in Director.Minds)
        {
            if (mind.Agent is not Igi1StealthGuard guard || !guard.Alive)
            {
                continue;
            }

            Vector3d feet = WorldScene.ToMetres(guard.Feet);
            if (Vector3d.Distance(feet, eye) > range)
            {
                continue;
            }

            uint color = TierColor(mind.Tier);
            Vector3d head = new(feet.X, feet.Y, feet.Z + Head);
            string fire = mind.Tier == StealthTier.Combat && guard.LastFire.Why != FireHold.None ? $" · hold: {guard.LastFire.Why}" : string.Empty;
            string role = mind.Role != SquadRole.None ? $" · {mind.Role}" : string.Empty;
            into.Add(new AiDebugMark(
                head,
                head,
                color,
                string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{mind.Tier}/{mind.Step} {mind.HighestAwareness:F2} {mind.Reason}{role}{fire}")));
            if (level < 2)
            {
                continue;
            }

            Vector3d forward = guard.Forward;
            into.Add(new AiDebugMark(head, new Vector3d(head.X + (forward.X * 2.0), head.Y + (forward.Y * 2.0), head.Z), 0xFFFFFFB0, null));
            if (mind.Tier != StealthTier.Unaware)
            {
                Vector3d focus = WorldScene.ToMetres(mind.Focus);
                into.Add(new AiDebugMark(head, new Vector3d(focus.X, focus.Y, focus.Z + 0.2), color, null));
            }

            if (mind.HasSearchGoal)
            {
                Vector3d goal = WorldScene.ToMetres(mind.SearchGoal);
                into.Add(new AiDebugMark(new Vector3d(goal.X, goal.Y, goal.Z + 0.5), feet, 0x40E0FFFF, "goal"));
            }

            if (mind.HasMoveGoal)
            {
                Vector3d to = WorldScene.ToMetres(mind.MoveGoal);
                into.Add(new AiDebugMark(new Vector3d(to.X, to.Y, to.Z + 0.5), feet, RoleColor(mind.Role), mind.Role.ToString()));
            }
        }

        if (level < 2)
        {
            return;
        }

        if (Director.LastIntruder != StealthDirector.NoIntruder && Director.TryLastKnown(Director.LastIntruder, out Vector3d known, out int when))
        {
            Vector3d at = WorldScene.ToMetres(known);
            string age = string.Create(System.Globalization.CultureInfo.InvariantCulture, $"last known ({(Director.Tick - when) / (double)StealthTuning.TicksPerSecond:F0} s)");
            into.Add(new AiDebugMark(new Vector3d(at.X, at.Y, at.Z + 1.8), at, 0xFF40FFFF, age));
        }

        foreach (StealthBody body in Director.Bodies.Values)
        {
            Vector3d lies = WorldScene.ToMetres(body.At);
            if (Vector3d.Distance(lies, eye) <= range)
            {
                string handled = body.Handling == StealthBodyHandling.None ? string.Empty : $" ({body.Handling})";
                into.Add(new AiDebugMark(new Vector3d(lies.X, lies.Y, lies.Z + 0.6), lies, 0xC0C0C0FF, $"{body.State}{handled}"));
            }
        }

        if (level < 3)
        {
            return;
        }

        foreach (OccupancyMap map in Director.Maps)
        {
            for (int i = 0; i < map.Graph.Count; i++)
            {
                float p = map.Probability(i);
                if (p < 0.002f)
                {
                    continue;
                }

                Vector3d node = WorldScene.ToMetres(map.Graph.Position(i));
                if (Vector3d.Distance(node, eye) > range)
                {
                    continue;
                }

                double height = Math.Min(3.0, 0.1 + (p * 20.0));
                string? label = p >= 0.03f ? string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{p:P0}") : null;
                into.Add(new AiDebugMark(new Vector3d(node.X, node.Y, node.Z + height), node, 0xB060FFD0, label));
            }
        }
    }

    // Each tier's colour in the debug view: calm green, suspicious yellow, searching orange, fighting red.
    // Flank magenta, closing in orange, falling back blue, the rest white.
    private static uint RoleColor(SquadRole role) => role switch
    {
        SquadRole.Flank => 0xFF40FFFF,
        SquadRole.Advance => 0xFFA040FF,
        SquadRole.Retreat => 0x4080FFFF,
        _ => 0xFFFFFFFF,
    };

    private static uint TierColor(StealthTier tier) => tier switch
    {
        StealthTier.Suspicious => 0xFFD040FF,
        StealthTier.Searching => 0xFF8030FF,
        StealthTier.Combat => 0xFF3030FF,
        _ => 0x50E070FF,
    };

    /// <summary>Lets go of every guard's mind: each goes back to his script.</summary>
    public void Dispose()
    {
        _attachment?.Dispose();
        _attachment = null;
        if (_soldiers is not null && ReferenceEquals(_soldiers.Stealth, this))
        {
            _soldiers.Stealth = null;
        }

        if (_soldiers is not null && ReferenceEquals(_soldiers.NoiseShaper, this))
        {
            _soldiers.NoiseShaper = null;
        }
    }

    // How a human moves, read from how far his feet went since they were last read on an earlier tick.
    private StealthGait GaitOf(int humanId, Vector3d feet, int tick)
    {
        if (!_motion.TryGetValue(humanId, out Motion motion))
        {
            _motion[humanId] = new Motion(feet, tick, StealthGait.Still);
            return StealthGait.Still;
        }

        if (tick <= motion.Tick)
        {
            return motion.Gait;
        }

        int ticks = tick - motion.Tick;
        StealthGait gait = GaitFor(feet, motion.Feet, ticks);
        _motion[humanId] = new Motion(feet, tick, gait, (feet - motion.Feet) * (1.0 / ticks));
        return gait;
    }

    /// <summary>Gets the next shout at an enemy found for a guard to make: any of the game's but the one made last.</summary>
    /// <param name="random">The guard's own stream of chance.</param>
    /// <returns>The sound's name.</returns>
    internal string NextShout(Func<int, int> random)
    {
        int pick = random(_lastShout < 0 ? GuardShout.Count : GuardShout.Count - 1);
        _lastShout = _lastShout >= 0 && pick >= _lastShout ? pick + 1 : pick;
        return GuardShout.Name(_lastShout + 1);
    }

    /// <summary>Gets where a human's feet were when he was last watched, and how far they went each tick then.</summary>
    /// <param name="humanId">The human.</param>
    /// <param name="feet">Where his feet were, in world units.</param>
    /// <param name="perTick">How far they went a tick.</param>
    /// <returns>Whether he has been watched at all.</returns>
    internal bool TryMotion(int humanId, out Vector3d feet, out Vector3d perTick)
    {
        bool known = _motion.TryGetValue(humanId, out Motion motion);
        (feet, perTick) = (motion.Feet, motion.PerTick);
        return known;
    }

    /// <summary>Gets the gait a human moved at: still, walking or running, by how far it went across the ground.</summary>
    /// <param name="feet">Where its feet are now.</param>
    /// <param name="before">Where they were.</param>
    /// <param name="ticks">How many ticks ago; one or more.</param>
    /// <returns>The gait.</returns>
    internal static StealthGait GaitFor(Vector3d feet, Vector3d before, int ticks)
    {
        double dx = feet.X - before.X, dy = feet.Y - before.Y;
        double perTick = Math.Sqrt((dx * dx) + (dy * dy)) / Math.Max(1, ticks);
        return perTick >= RunningPerTick ? StealthGait.Running
            : perTick >= WalkingPerTick ? StealthGait.Walking
            : StealthGait.Still;
    }

    private readonly record struct Motion(Vector3d Feet, int Tick, StealthGait Gait, Vector3d PerTick = default);
}
