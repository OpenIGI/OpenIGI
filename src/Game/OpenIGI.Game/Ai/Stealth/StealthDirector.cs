using OpenIGI.Core.Numerics;
using OpenIGI.Game.Animation;

namespace OpenIGI.Game.Ai.Stealth;

/// <summary>
/// The modern mind's view of the whole base: how it stands (<see cref="BaseAlert"/>), what its guards know of each intruder, and
/// every guard's mind, for a display to read. <b>Not retail.</b>
/// </summary>
/// <remarks>One per level, made when the level's guards are given the modern mind; ticked once a tick before they think.</remarks>
public sealed partial class StealthDirector : IStealthBodyEvents
{
    // A second: how long an accurate shooter keeps his place without renewing it.
    private const int AccurateClaimTicks = StealthTuning.TicksPerSecond;

    private readonly List<GuardMind> _minds = [];
    private readonly Dictionary<int, Knowledge> _lastKnown = [];

    // The base's beliefs of where the intruders it lost are, one a graph searched and intruder; and what each searched graph's
    // nodes see of each other. Made on a graph's first search, kept while searched.
    private readonly List<OccupancyMap> _maps = [];
    private readonly Dictionary<SearchGraph, NodeVisibilityCache> _sight = [];
    private readonly List<Vector3d> _taken = [];
    private int _raysLeft;

    // Who fires accurately at whom, and when each last said so: at most StealthTuning.AccurateShooters per target.
    private readonly List<AccurateClaim> _accurate = [];

    /// <summary>Initializes a new instance of the <see cref="StealthDirector"/> class.</summary>
    /// <param name="tuning">The numbers the base's guards play by.</param>
    public StealthDirector(StealthTuning tuning)
    {
        Tuning = tuning ?? throw new ArgumentNullException(nameof(tuning));
        Barks = new BarkGovernor(tuning);
    }

    /// <summary>Gets the numbers the base's guards play by.</summary>
    public StealthTuning Tuning { get; }

    /// <summary>Gets who of the base's guards may call out, and when.</summary>
    public BarkGovernor Barks { get; }

    /// <summary>Gets how the base stands.</summary>
    public BaseAlert Alert { get; private set; }

    /// <summary>Gets the tick it was last ticked on.</summary>
    public int Tick { get; private set; }

    /// <summary>Gets every guard's mind, in the order they were made.</summary>
    public IReadOnlyList<GuardMind> Minds => _minds;

    /// <summary>
    /// Fills a readout with what the base shows of itself to one human: its alert, where it last knew him and how long ago -- only
    /// while a living guard is still after him, fighting or searching for him -- and each living guard with anything on him. A
    /// guard with nothing on his mind is left out, glance about as he may.
    /// </summary>
    /// <param name="into">The readout, refilled.</param>
    /// <param name="humanId">The human.</param>
    public void Fill(StealthReadout into, int humanId)
    {
        ArgumentNullException.ThrowIfNull(into);
        into.Clear();
        into.Alert = Alert;
        if (Hunted(humanId) && TryLastKnown(humanId, out Vector3d at, out int when))
        {
            into.HasLastKnown = true;
            into.LastKnown = at;
            into.LastKnownAge = Math.Max(0, Tick - when);
        }

        foreach (GuardMind mind in _minds)
        {
            if (!mind.Agent.Alive)
            {
                continue;
            }

            float awareness = mind.Tier == StealthTier.Combat && mind.FocusHuman == humanId && mind.Find(humanId) is { SeenNow: true }
                ? 1f
                : mind.AwarenessOf(humanId);
            BodyPeek peek = mind.Peek.Pose(Tick);
            BodyReaction reaction = mind.ReactionAt(Tick);
            BodyGesture gesture = mind.GestureAt(Tick);
            if (awareness > 0f || mind.Tier != StealthTier.Unaware || peek.Kind != PeekKind.None || reaction.Kind != ReactionKind.None || !gesture.IsNone)
            {
                BodyLook look = mind.Look;
                into.Add(new StealthGuardReadout(mind.Agent.Id, mind.Tier, awareness, look.Turn, peek, reaction, look.Trunk, look.Nod, gesture, mind.GunUp, mind.TorchOn && mind.Agent.Alive));
            }
        }

        into.Seal();
    }

    /// <summary>Gets whom the base last learned anything of: an intruder's id, or <see cref="NoIntruder"/> before it has.</summary>
    public int LastIntruder { get; private set; } = NoIntruder;

    /// <summary>The intruder a search is about when the base knows of nobody yet: a body found, a call for help.</summary>
    public const int NoIntruder = int.MinValue;

    /// <summary>Gets the beliefs of where lost intruders are, for a display to read.</summary>
    public IReadOnlyList<OccupancyMap> Maps => _maps;

    /// <summary>Gets a value indicating whether the base is on alert or more: every eye sharper.</summary>
    public bool Heightened => Alert != BaseAlert.Calm;

    /// <summary>Makes a mind for one guard.</summary>
    /// <param name="agent">The guard.</param>
    /// <returns>His mind.</returns>
    public GuardMind Enlist(IStealthAgent agent)
    {
        GuardMind mind = new(agent, this);
        _minds.Add(mind);
        return mind;
    }

    /// <summary>Gets whether a living guard is after a human: fighting him, or searching for him.</summary>
    /// <param name="humanId">The human.</param>
    /// <returns>Whether one is.</returns>
    public bool Hunted(int humanId)
    {
        foreach (GuardMind mind in _minds)
        {
            if (mind.Agent.Alive
                && ((mind.Tier == StealthTier.Combat && mind.FocusHuman == humanId)
                    || (mind.Tier == StealthTier.Searching && mind.SearchSubject == humanId)))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Lets go of a guard's mind: he is gone from the level.</summary>
    /// <param name="mind">His mind.</param>
    public void Discharge(GuardMind mind) => _minds.Remove(mind);

    /// <summary>Opens a tick: the searchers' sight lines are dealt out afresh, and the beliefs spread or are let go.</summary>
    /// <param name="tick">The tick.</param>
    public void BeginTick(int tick)
    {
        Tick = tick;
        _raysLeft = Tuning.SearchRaysPerTick;
        _tacticalRaysLeft = Tuning.TacticalRaysPerTick;
        WatchBase(tick);
        WatchNeighbours(tick);
        PressPinned(tick);
        if (tick % Tuning.RoleTicks == 0)
        {
            AssignRoles(tick);
        }
        if (tick % Tuning.SearchDiffuseTicks != 0)
        {
            return;
        }

        for (int i = _maps.Count - 1; i >= 0; i--)
        {
            OccupancyMap map = _maps[i];
            if (tick - map.UsedTick > Tuning.SearchMapIdleTicks)
            {
                _maps.RemoveAt(i);
            }
            else
            {
                map.Diffuse(Tuning.SearchDiffuseShare);
            }
        }
    }

    /// <summary>Raises the base's state to at least a level: it never falls back to calm once something has happened.</summary>
    /// <param name="alert">The level.</param>
    public void Raise(BaseAlert alert)
    {
        if (alert == BaseAlert.Alarm)
        {
            _alarmQuietTick = Tick;
        }

        if (alert > Alert)
        {
            Alert = alert;
        }
    }

    /// <summary>Lowers the base from the alarm to alert, once the alarm is over.</summary>
    public void StandDownAlarm()
    {
        if (Alert == BaseAlert.Alarm)
        {
            Alert = BaseAlert.Alert;
        }
    }

    /// <summary>Notes where a guard saw an intruder, for the base to search from.</summary>
    /// <param name="humanId">The intruder.</param>
    /// <param name="at">Where, in world units.</param>
    /// <param name="tick">When.</param>
    public void ReportSighting(int humanId, Vector3d at, int tick) => Inform(humanId, at, tick, spread: 0.0);

    /// <summary>
    /// Notes where the base now believes an intruder to be: seen there, heard about there, or found to have been there. What is
    /// newer replaces what is older, and a search about him lays its belief afresh from it.
    /// </summary>
    /// <param name="humanId">The intruder, or <see cref="NoIntruder"/>.</param>
    /// <param name="at">Where, in world units.</param>
    /// <param name="tick">When.</param>
    /// <param name="spread">How far from there he may be, in world units: nought for a sighting.</param>
    public void Inform(int humanId, Vector3d at, int tick, double spread)
    {
        bool previous = _lastKnown.TryGetValue(humanId, out Knowledge known);
        if (!previous || tick > known.Tick || (tick == known.Tick && spread <= known.Spread))
        {
            // Only infer a direction from consecutive, precise reports. Several witnesses
            // reporting the same sighting on one tick must not erase the measured motion.
            Vector3d heading = default;
            if (previous && !known.Lost && known.Spread == 0 && spread == 0 && tick - known.Tick <= StealthTuning.TicksPerSecond)
            {
                int elapsed = tick - known.Tick;
                Vector3d delta = new(at.X - known.At.X, at.Y - known.At.Y, 0);
                double length = Math.Sqrt(Vector3d.Dot(delta, delta));
                double seconds = elapsed / (double)StealthTuning.TicksPerSecond;
                if (elapsed == 0 && known.At == at)
                {
                    heading = known.Heading;
                }
                else if (length > seconds * StealthTuning.Metre && length <= seconds * 10 * StealthTuning.Metre)
                {
                    heading = delta * (1.0 / length);
                }
            }

            _lastKnown[humanId] = new Knowledge(at, tick, spread, Heading: heading);
        }

        LastIntruder = humanId;
    }

    /// <summary>Gets where the base last knew an intruder to be.</summary>
    /// <param name="humanId">The intruder.</param>
    /// <param name="at">Where, in world units.</param>
    /// <param name="tick">When.</param>
    /// <returns>Whether the base knows anything of them.</returns>
    public bool TryLastKnown(int humanId, out Vector3d at, out int tick)
    {
        if (_lastKnown.TryGetValue(humanId, out Knowledge known))
        {
            (at, tick) = (known.At, known.Tick);
            return true;
        }

        (at, tick) = (default, -1);
        return false;
    }

    /// <summary>Gets the most any guard has on a human, and the tier of the guard most onto them.</summary>
    /// <param name="humanId">The human.</param>
    /// <returns>The greatest awareness, and the highest tier among the guards that have any.</returns>
    public (float Awareness, StealthTier Tier) MostOnto(int humanId)
    {
        float awareness = 0f;
        StealthTier tier = StealthTier.Unaware;
        foreach (GuardMind mind in _minds)
        {
            float own = mind.AwarenessOf(humanId);
            awareness = Math.Max(awareness, own);
            if (mind.Tier > tier)
            {
                tier = mind.Tier;
            }
        }

        return (awareness, tier);
    }

    /// <summary>Gets how many living guards fight a human.</summary>
    /// <param name="humanId">The human.</param>
    /// <returns>The count.</returns>
    public int FightersOf(int humanId)
    {
        int fighters = 0;
        foreach (GuardMind mind in _minds)
        {
            if (mind.Tier == StealthTier.Combat && mind.FocusHuman == humanId && mind.Agent.Alive)
            {
                fighters++;
            }
        }

        return fighters;
    }

    /// <summary>
    /// Asks to be one of the few guards firing accurately at a human this tick; the rest suppress (the shooter genre's
    /// "only two shoot to kill" fairness). A guard keeps his place for as long as he keeps asking.
    /// </summary>
    /// <param name="guard">The guard's id.</param>
    /// <param name="humanId">Whom he fires at.</param>
    /// <param name="tick">The tick.</param>
    /// <returns>Whether he may fire accurately.</returns>
    public bool ClaimAccurate(int guard, int humanId, int tick)
    {
        // Claims not renewed within a second lapse.
        for (int i = _accurate.Count - 1; i >= 0; i--)
        {
            if (tick - _accurate[i].Tick > AccurateClaimTicks)
            {
                _accurate.RemoveAt(i);
            }
        }

        int mine = -1;
        int others = 0;
        for (int i = 0; i < _accurate.Count; i++)
        {
            AccurateClaim claim = _accurate[i];
            if (claim.Guard == guard)
            {
                mine = i;
            }
            else if (claim.Human == humanId)
            {
                others++;
            }
        }

        if (mine >= 0 && _accurate[mine].Human == humanId)
        {
            _accurate[mine] = new AccurateClaim(guard, humanId, tick);
            return true;
        }

        if (others >= Tuning.AccurateShooters)
        {
            if (mine >= 0)
            {
                _accurate.RemoveAt(mine);
            }

            return false;
        }

        if (mine >= 0)
        {
            _accurate[mine] = new AccurateClaim(guard, humanId, tick);
        }
        else
        {
            _accurate.Add(new AccurateClaim(guard, humanId, tick));
        }

        return true;
    }

    /// <summary>Gets whether any living guard of the director's but the shooter stands in a line of fire.</summary>
    /// <param name="shooter">Who fires.</param>
    /// <param name="from">Where the round leaves, in world units.</param>
    /// <param name="to">Where it goes, in world units.</param>
    /// <returns>Whether someone is in the way.</returns>
    public bool FriendInLine(IStealthAgent shooter, Vector3d from, Vector3d to) =>
        FriendInLine(shooter, from, to, Tuning.FriendlyLineRadius);

    private bool FriendInLine(IStealthAgent shooter, Vector3d from, Vector3d to, double radius)
    {
        foreach (GuardMind mind in _minds)
        {
            IStealthAgent friend = mind.Agent;
            if (!ReferenceEquals(friend, shooter) && friend.Alive && LineOfFire.Blocks(from, to, friend.Feet, radius))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Gets the belief a searcher walks by: of the intruder he searches for, over his graph, laid afresh from what the base last
    /// learned of him whenever that is newer than what it was laid from.
    /// </summary>
    /// <param name="humanId">The intruder.</param>
    /// <param name="graph">The searcher's graph.</param>
    /// <param name="tick">The tick.</param>
    /// <returns>The belief, or <see langword="null"/> while the base knows nothing of him.</returns>
    public OccupancyMap? MapFor(int humanId, SearchGraph graph, int tick)
    {
        ArgumentNullException.ThrowIfNull(graph);
        OccupancyMap? map = null;
        foreach (OccupancyMap each in _maps)
        {
            if (each.Subject == humanId && ReferenceEquals(each.Graph, graph))
            {
                map = each;
                break;
            }
        }

        if (!_lastKnown.TryGetValue(humanId, out Knowledge known))
        {
            return map;
        }

        if (map is null)
        {
            map = new OccupancyMap(graph, humanId);
            _maps.Add(map);
        }

        double radius = Math.Max(Tuning.SearchSeedRadius, known.Spread * Tuning.SearchSeedSpreadScale);
        if (known.Lost && (known.Tick > map.SeedTick || !map.AfterFight))
        {
            // A fight lost him: the ring stands for the time he has had to get clear of the place.
            map.SeedAfterFight(known.At, Tuning.SearchRingInner, Tuning.SearchRingInner + Tuning.SearchRingWidth, radius, known.Tick, Tuning.ExhaustedBelief, known.Heading);
        }
        else if (known.Tick > map.SeedTick)
        {
            map.Seed(known.At, radius, known.Tick, Tuning.ExhaustedBelief);

            // He has had since then to move: the belief is spread for that time at once.
            int steps = Math.Min((tick - known.Tick) / Tuning.SearchDiffuseTicks, Tuning.SearchMostCatchUpSteps);
            for (int i = 0; i < steps; i++)
            {
                map.Diffuse(Tuning.SearchDiffuseShare);
            }
        }

        map.UsedTick = tick;
        return map;
    }

    /// <summary>
    /// A searcher looks about him: every node of the belief within his reach that he can see from where he stands is cleared. Sight
    /// lines not yet known are cast from the rays the tick has left, and kept.
    /// </summary>
    /// <param name="searcher">The searcher.</param>
    /// <param name="map">The belief.</param>
    /// <param name="tick">The tick.</param>
    /// <param name="headTurn">How far his head is turned from his body (<see cref="GuardMind.HeadTurn"/>): he sees along it, not his body.</param>
    public void Look(IStealthAgent searcher, OccupancyMap map, int tick, float headTurn = 0f)
    {
        ArgumentNullException.ThrowIfNull(searcher);
        ArgumentNullException.ThrowIfNull(map);
        if (((tick + searcher.Id) & int.MaxValue) % Tuning.SearchClearTicks != 0)
        {
            return;
        }

        SearchGraph graph = map.Graph;
        Vector3d feet = searcher.Feet;
        int standing = graph.Nearest(feet);
        if (standing < 0)
        {
            return;
        }

        if (!_sight.TryGetValue(graph, out NodeVisibilityCache? sight))
        {
            sight = new NodeVisibilityCache(graph);
            _sight[graph] = sight;
        }

        // His gaze: where he faces, turned clockwise by his head (his right is the facing's (y, -x)).
        Vector3d facing = searcher.Forward;
        (double sin, double cos) = headTurn == 0f ? (0.0, 1.0) : SimMath.SinCos(headTurn);
        Vector3d forward = new((facing.X * cos) + (facing.Y * sin), (facing.Y * cos) - (facing.X * sin), 0.0);
        bool cleared = false;
        for (int i = 0; i < graph.Count; i++)
        {
            if (map[i] == 0f)
            {
                continue;
            }

            Vector3d at = graph.Position(i);
            double distance = SearchGraph.Spread(feet, at);
            if (distance > Tuning.SearchClearRange)
            {
                continue;
            }

            if (distance <= Tuning.SearchClearNear)
            {
                map.Clear(i);
                cleared = true;
                continue;
            }

            // Only what lies before his eyes: what is behind him waits for him to turn.
            double dx = at.X - feet.X, dy = at.Y - feet.Y;
            double level = Math.Sqrt((dx * dx) + (dy * dy));
            if (level > 0.0 && ((dx * forward.X) + (dy * forward.Y)) / level < Tuning.SearchClearConeCosine)
            {
                continue;
            }

            if (sight.Sees(standing, i, Tuning.SearchEyeHeight, Tuning.SearchTargetHeight, searcher, ref _raysLeft) == true)
            {
                map.Clear(i);
                cleared = true;
            }
        }

        if (cleared)
        {
            map.Total(Tuning.ExhaustedBelief);
        }
    }

    /// <summary>Gets where a searcher should look next: the most belief for the least walk, away from where the others are going.</summary>
    /// <param name="searcher">The searcher.</param>
    /// <param name="map">The belief.</param>
    /// <returns>The node, or -1 for nowhere left worth a walk.</returns>
    public int NextGoal(IStealthAgent searcher, OccupancyMap map)
    {
        ArgumentNullException.ThrowIfNull(searcher);
        ArgumentNullException.ThrowIfNull(map);
        _taken.Clear();
        foreach (GuardMind mind in _minds)
        {
            if (ReferenceEquals(mind.Agent, searcher) || !mind.Agent.Alive)
            {
                continue;
            }

            // Where the others are going is taken: their goals, the very place those rallying go to, and where a searcher with
            // neither stands looking about him.
            if (mind.HasSearchGoal)
            {
                _taken.Add(mind.SearchGoal);
            }
            else if (mind.Rallying)
            {
                _taken.Add(mind.Focus);
            }
            else if (mind.Tier == StealthTier.Searching)
            {
                _taken.Add(mind.Agent.Feet);
            }
        }

        // After a fight no searcher is sent to stand right on top of whom they hunt, wherever he has got to.
        return map.BestGoal(
            searcher.Feet,
            Tuning.SearchGoalHalfCost,
            System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_taken),
            Tuning.SearchClaimRadius,
            Tuning.SearchLeastGoalShare,
            map.AfterFight ? searcher.WhereIs(map.Subject) : null,
            Tuning.SearchKeepOffIntruder,
            PathsOf(map.Graph).DistancesFrom(map.Graph.Nearest(searcher.Feet)));
    }

    private readonly record struct AccurateClaim(int Guard, int Human, int Tick);

    /// <summary>Gets whether where the base last knew a human is only known about -- heard, not seen: he may be some way from it.</summary>
    /// <param name="humanId">The human.</param>
    /// <returns>Whether it is.</returns>
    internal bool KnownOnlyAbout(int humanId) => _lastKnown.TryGetValue(humanId, out Knowledge known) && known.Spread > 0.0;

    // What the base knows of an intruder: where, when, how far off that he may be, and whether a fight has since lost him there.
    private readonly record struct Knowledge(Vector3d At, int Tick, double Spread, bool Lost = false, Vector3d Heading = default);

    // A fight has lost whom it fought where the base last knew him: the search for him is laid out for that.
    private void LostInFight(int humanId)
    {
        if (_lastKnown.TryGetValue(humanId, out Knowledge known))
        {
            _lastKnown[humanId] = known with { Lost = true };
        }
    }
}
