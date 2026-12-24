using OpenIGI.Core.Numerics;
using OpenIGI.Game.Animation;

namespace OpenIGI.Game.Ai.Stealth;

/// <content>
/// The squad: the guards fighting one enemy dealt roles once a second -- two keep his head down, one goes round his side out of
/// his sight, the rest close on him one at a time, cover to cover; a grenade where he has dug in; the badly hurt fall back -- and
/// where each is best to stand, weighed by cover, a line of fire, range, spacing and the walk there (F.E.A.R.'s and Killzone's
/// way). <b>Not retail.</b>
/// </content>
public sealed partial class StealthDirector
{
    // The height a tactical sight line is cast from and to: a standing man's eye, and an enemy's chest.
    private const double TacticalEyeHeight = 1.6 * StealthTuning.Metre;
    private const double TacticalTargetHeight = 1.0 * StealthTuning.Metre;

    // How near another guard a place may be and still be counted well spaced; how far a flank keeps from the group.
    private const double SpacingMetres = 5.0 * StealthTuning.Metre;
    private const double FlankApart = 6.0 * StealthTuning.Metre;

    // How much better a place must score than where he stands for him to move to it.
    private const double MoveMargin = 0.5;

    private readonly Dictionary<SearchGraph, CoverMap> _cover = [];
    private readonly Dictionary<SearchGraph, GraphPathSearch> _paths = [];
    private readonly Dictionary<SearchGraph, float[]> _exposure = [];
    private readonly Dictionary<int, Contact> _contacts = [];
    private readonly List<GuardMind> _group = [];
    private readonly List<int> _threats = [];
    private int _tacticalRaysLeft;
    private int _grenadeTick = -1_000_000;
    private int _round;

    /// <summary>Gets the cover map of a graph, made on first asking.</summary>
    /// <param name="graph">The graph.</param>
    /// <returns>Its cover.</returns>
    public CoverMap CoverOf(SearchGraph graph)
    {
        ArgumentNullException.ThrowIfNull(graph);
        if (!_cover.TryGetValue(graph, out CoverMap? cover))
        {
            cover = new CoverMap(graph, Tuning);
            _cover[graph] = cover;
        }

        return cover;
    }

    /// <summary>Gets the path search of a graph, made on first asking.</summary>
    /// <param name="graph">The graph.</param>
    /// <returns>Its search.</returns>
    public GraphPathSearch PathsOf(SearchGraph graph)
    {
        ArgumentNullException.ThrowIfNull(graph);
        if (!_paths.TryGetValue(graph, out GraphPathSearch? paths))
        {
            paths = new GraphPathSearch(graph);
            _paths[graph] = paths;
        }

        return paths;
    }

    private NodeVisibilityCache SightOf(SearchGraph graph)
    {
        if (!_sight.TryGetValue(graph, out NodeVisibilityCache? sight))
        {
            sight = new NodeVisibilityCache(graph);
            _sight[graph] = sight;
        }

        return sight;
    }

    // Once a second: each enemy fought, the guards fighting him grouped, nearest first, and each given his part.
    private void AssignRoles(int tick)
    {
        _round++;
        _threats.Clear();
        foreach (GuardMind mind in _minds)
        {
            if (!InTheFight(mind))
            {
                mind.SetRole(SquadRole.None, tick);
            }
            else if (!_threats.Contains(mind.FocusHuman))
            {
                _threats.Add(mind.FocusHuman);
            }
        }

        foreach (int threat in _threats)
        {
            if (TryLastKnown(threat, out Vector3d at, out int known))
            {
                AssignRoles(threat, at, known, tick);
            }
        }
    }

    // One who has made the enemy out and told nobody yet fights alone, where he sees him: the base may know of that enemy
    // only from somewhere else, some time ago.
    private static bool InTheFight(GuardMind mind) => mind.Tier == StealthTier.Combat && mind.Agent.Alive && !mind.KeepsItToHimself;

    private void AssignRoles(int threat, Vector3d at, int known, int tick)
    {
        _group.Clear();
        foreach (GuardMind mind in _minds)
        {
            if (InTheFight(mind) && mind.FocusHuman == threat)
            {
                // Nearest first, then by id: the same order every run.
                double distance = Vector3d.Distance(mind.Agent.Feet, at);
                int i = _group.Count;
                while (i > 0 && Closer(distance, mind, _group[i - 1], at))
                {
                    i--;
                }

                _group.Insert(i, mind);
            }
        }

        if (!_contacts.TryGetValue(threat, out Contact? contact))
        {
            contact = new Contact();
            _contacts[threat] = contact;
        }

        // A fight on him begun this second: its clock starts now.
        if (contact.Round != _round - 1)
        {
            contact.Since = tick;
        }

        contact.Round = _round;
        int members = 0;
        bool anySees = false;
        foreach (GuardMind mind in _group)
        {
            if (members < Tuning.SquadMost && Vector3d.Distance(mind.Agent.Feet, at) <= Tuning.SquadRange)
            {
                members++;
                anySees |= mind.Find(threat) is { SeenNow: true };
            }
        }

        // Those past the group close in; the badly hurt fall back; a flank under way runs on.
        for (int i = 0; i < _group.Count; i++)
        {
            GuardMind mind = _group[i];
            if (i >= members)
            {
                Deal(mind, SquadRole.Advance, tick);
            }
            else if (mind.Role == SquadRole.Retreat || mind.Agent.Health < Tuning.RetreatHealth)
            {
                Deal(mind, SquadRole.Retreat, tick);
            }
            else if (mind.Role == SquadRole.Flank && !mind.FlankDone && tick - mind.RoleTick < Tuning.FlankTicks)
            {
                Deal(mind, SquadRole.Flank, tick);
            }
        }

        // Prefer a stationary gun with a clear lane. A blocked or moving guard can
        // still fill a vacancy, but should not displace someone who can cover him.
        int suppressing = 0;
        bool covered = false;
        for (int pass = 0; pass < 3 && suppressing < Tuning.Suppressors; pass++)
        {
            for (int i = 0; i < members && suppressing < Tuning.Suppressors; i++)
            {
                GuardMind mind = _group[i];
                if (mind.RoleRound == _round)
                {
                    continue;
                }

                bool sees = mind.Find(threat) is { SeenNow: true };
                if (pass == 2 || (sees && (pass == 1 || (!mind.Agent.Moving && !mind.Agent.FireBlocked))))
                {
                    covered |= pass == 0;
                    Deal(mind, SquadRole.Suppress, tick);
                    suppressing++;
                }
            }
        }

        // One goes round his side, with three or more to hold him -- once nobody has hit him for a while, or a grenade has gone in.
        bool flanking = false;
        for (int i = 0; i < members; i++)
        {
            flanking |= _group[i].Role == SquadRole.Flank && _group[i].RoleRound == _round;
        }

        if (!flanking && members >= 3 && FlankDue(contact, tick))
        {
            // With the target hidden the others can hold the original approach
            // while one circles to watch a different way out.
            for (int i = 0; !covered && i < members; i++)
            {
                GuardMind holder = _group[i];
                covered = holder.RoleRound == _round && holder.Role == SquadRole.Suppress
                    && !holder.Agent.Moving && !holder.Agent.FireBlocked
                    && (!anySees || ClearLane(holder.Agent, holder.Agent.Feet, at));
            }

            for (int i = members - 1; covered && i >= 0; i--)
            {
                GuardMind mind = _group[i];
                if (mind.RoleRound == _round)
                {
                    continue;
                }

                int goal = FindFlank(mind, at, members, concealed: !anySees, out Vector3d? watch);
                if (goal >= 0)
                {
                    Deal(mind, SquadRole.Flank, tick);
                    mind.FlankGoal = goal;
                    mind.FlankWatch = watch;
                    contact.FlankTick = tick;
                    break;
                }
            }
        }

        // A grenade where he has sat unseen a while, thrown by one in range with no friend near where it lands.
        if (!anySees && tick - known >= Tuning.DugInTicks && tick - _grenadeTick >= Tuning.GrenadeTicks && !FriendNear(at, Tuning.GrenadeFriendRadius))
        {
            for (int i = 0; i < members; i++)
            {
                GuardMind mind = _group[i];
                double distance = Vector3d.Distance(mind.Agent.Feet, at);
                bool free = mind.RoleRound != _round || mind.Role == SquadRole.Suppress;
                if (free && mind.Agent.CanThrowGrenade && distance >= Tuning.GrenadeNear && distance <= Tuning.GrenadeFar)
                {
                    mind.RoleRound = 0;
                    Deal(mind, SquadRole.Grenade, tick);
                    _grenadeTick = tick;
                    break;
                }
            }
        }

        for (int i = 0; i < members; i++)
        {
            if (_group[i].RoleRound != _round)
            {
                Deal(_group[i], SquadRole.Advance, tick);
            }
        }

        // Those closing in move one at a time: the next once the last has got where he was going and a moment has passed.
        GuardMind? mover = contact.Mover;
        bool done = mover is null || mover.Role != SquadRole.Advance || !mover.Agent.Alive || mover.FocusHuman != threat
            || (!mover.Agent.Moving && tick - contact.MoverTick >= Tuning.BoundTicks);
        if (done)
        {
            if (mover is not null && mover.FocusHuman == threat)
            {
                mover.MayBound = false;
            }

            int start = mover is null ? -1 : _group.IndexOf(mover);
            contact.Mover = null;
            for (int step = 1; step <= _group.Count; step++)
            {
                GuardMind next = _group[(start + step + _group.Count) % _group.Count];
                if (next.Role == SquadRole.Advance)
                {
                    contact.Mover = next;
                    contact.MoverTick = tick;
                    next.MayBound = true;
                    break;
                }
            }
        }
    }

    /// <summary>Tells the base a guard's round has hit someone: whoever he fights has been hit, and no flank is called for yet.</summary>
    /// <param name="shooterId">The guard who fired it.</param>
    /// <param name="tick">The tick.</param>
    public void ReportHit(int shooterId, int tick)
    {
        if (MindOf(shooterId) is { Tier: StealthTier.Combat } shooter && _contacts.TryGetValue(shooter.FocusHuman, out Contact? contact))
        {
            contact.HitTick = tick;
        }
    }

    // Whether a flank on an enemy is called for: nobody has hit him since the fight on him began, the last hit and the last flank
    // sent, for long enough; or a grenade thrown since the last flank has had its moment.
    private bool FlankDue(Contact contact, int tick)
    {
        int quietSince = Math.Max(contact.Since, Math.Max(contact.HitTick, contact.FlankTick));
        bool grenade = _grenadeTick >= contact.Since && _grenadeTick > contact.FlankTick && tick - _grenadeTick >= Tuning.FlankAfterGrenadeTicks;
        return tick - quietSince >= Tuning.FlankAfterNoHitTicks || grenade;
    }

    /// <summary>
    /// Chooses where a guard whose fire keeps missing moves to: the place within <see cref="StealthTuning.MoveCloserReach"/> of
    /// him, nearer his enemy than he is, whose distance from the enemy is nearest <see cref="StealthTuning.MoveCloserShare"/> of
    /// his own, that sees the enemy and that no friend has or is making for. Close enough to him already, he stays.
    /// </summary>
    /// <param name="mind">The guard.</param>
    /// <param name="threat">Where the enemy is, in world units.</param>
    /// <returns>The node, by index in his graph; -1 to stay.</returns>
    public int ChooseCloser(GuardMind mind, Vector3d threat)
    {
        ArgumentNullException.ThrowIfNull(mind);
        IStealthAgent agent = mind.Agent;
        Vector3d feet = agent.Feet;
        double now = Vector3d.Distance(feet, threat);
        if (agent.SearchGraph is not { } graph || now <= Tuning.AdvanceRange)
        {
            return -1;
        }

        int standing = graph.Nearest(feet);
        ReadOnlySpan<double> walks = PathsOf(graph).DistancesFrom(standing, Tuning.MoveCloserReach);
        double wanted = now * Tuning.MoveCloserShare;
        int best = -1;
        double bestOff = double.MaxValue;
        for (int i = 0; i < graph.Count; i++)
        {
            Vector3d node = graph.Position(i);
            double range = Vector3d.Distance(node, threat);
            double off = Math.Abs(range - wanted);
            if (i != standing && range < now && off < bestOff && walks[i] <= Tuning.MoveCloserReach
                && Vector3d.Distance(node, feet) <= Tuning.MoveCloserReach && !Claimed(mind, node)
                && ClearLane(agent, node, threat))
            {
                (best, bestOff) = (i, off);
            }
        }

        return best;
    }

    // Test the actual reported position, which may be on the other side of a wall
    // from its nearest graph node. Never promise a firing lane on an untested ray.
    private bool ClearLane(IStealthAgent guard, Vector3d node, Vector3d threat)
    {
        Vector3d eye = node + new Vector3d(0, 0, TacticalEyeHeight);
        Vector3d aim = threat + new Vector3d(0, 0, TacticalTargetHeight);
        if (_tacticalRaysLeft <= 0 || FriendInLine(guard, eye, aim))
        {
            return false;
        }

        _tacticalRaysLeft--;
        return guard.CanSee(eye, aim);
    }

    // A teammate has stayed in his sights. Try only a single connected step, with a clear line from there.
    internal int ClearShotBeside(GuardMind mind, Vector3d threat)
    {
        IStealthAgent guard = mind.Agent;
        if (guard.SearchGraph is not { } graph)
        {
            return -1;
        }

        int from = graph.Nearest(guard.Feet);
        if (from < 0)
        {
            return -1;
        }

        Vector3d aim = threat + new Vector3d(0, 0, TacticalTargetHeight);
        // The walker stops within the node radius. Leave room for landing short of its centre.
        double clearance = Tuning.FriendlyLineRadius + (0.5 * StealthTuning.Metre);
        int best = -1;
        double nearest = Tuning.CoverRadius;
        foreach (int i in graph.Neighbours(from))
        {
            Vector3d node = graph.Position(i);
            double distance = Vector3d.Distance(node, guard.Feet);
            Vector3d eye = node + new Vector3d(0, 0, TacticalEyeHeight);
            if (distance > nearest || Vector3d.Distance(node, threat) < 4.0 * StealthTuning.Metre
                || _tacticalRaysLeft <= 0 || Claimed(mind, node) || FriendInLine(guard, eye, aim, clearance))
            {
                continue;
            }

            _tacticalRaysLeft--;
            if (guard.CanSee(eye, aim))
            {
                (best, nearest) = (i, distance);
            }
        }

        return best;
    }

    private void Deal(GuardMind mind, SquadRole role, int tick)
    {
        mind.SetRole(role, tick);
        mind.RoleRound = _round;
    }

    // Keep a covering gun in place while a partner is committed to a flank or bound.
    internal bool CoveringMove(GuardMind holder)
    {
        foreach (GuardMind other in _minds)
        {
            if (other != holder && other.FocusHuman == holder.FocusHuman && InTheFight(other)
                && ((other.Role == SquadRole.Flank && !other.FlankDone)
                    || (other.Role == SquadRole.Advance && (other.MayBound || other.Agent.Moving))))
            {
                return true;
            }
        }

        return false;
    }

    private static bool Closer(double distance, GuardMind mind, GuardMind than, Vector3d at)
    {
        double other = Vector3d.Distance(than.Agent.Feet, at);
        return distance < other || (distance == other && mind.Agent.Id < than.Agent.Id);
    }

    private bool FriendNear(Vector3d at, double radius)
    {
        foreach (GuardMind mind in _minds)
        {
            if (mind.Agent.Alive && Vector3d.Distance(mind.Agent.Feet, at) < radius)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Chooses where a guard is best to stand for his part in the fight, among the nodes round him: cover from the enemy, a line
    /// of fire to him, the range his part wants, room from the others, and a short walk -- or none, if where he stands is as good.
    /// </summary>
    /// <param name="mind">The guard.</param>
    /// <param name="threat">Where the enemy is, in world units.</param>
    /// <param name="role">His part.</param>
    /// <returns>The node, by index in his graph; -1 to stay.</returns>
    public int ChoosePosition(GuardMind mind, Vector3d threat, SquadRole role) =>
        Choose(mind, threat, role, Tuning.PositionRadius, need: null, out _);

    /// <summary>
    /// Chooses where a guard hit on the move is best to go: the nearest good cover from the enemy within
    /// <see cref="StealthTuning.CoverRadius"/>, a line of fire from it counting as well -- or none, if where he stands is as good.
    /// </summary>
    /// <param name="mind">The guard.</param>
    /// <param name="threat">Where the enemy is, in world units.</param>
    /// <returns>The node, by index in his graph; -1 to stay.</returns>
    public int ChooseCover(GuardMind mind, Vector3d threat) => ChooseCover(mind, threat, CoverNeed.Hit, out _);

    /// <summary>
    /// Chooses the cover a guard is best to go to within <see cref="StealthTuning.CoverRadius"/>: none nearer the enemy than four
    /// metres; past a walk of <see cref="StealthTuning.CoverFarWalk"/>, none farther from him than
    /// <see cref="StealthTuning.CoverFarRangeShare"/> of the range now; for a guard closing in, only cover nearer him, by
    /// <see cref="StealthTuning.AdvanceCoverShare"/>, than the guard is now. Fighting, he takes only cover he can fire from.
    /// </summary>
    /// <param name="mind">The guard.</param>
    /// <param name="threat">Where the enemy is, in world units.</param>
    /// <param name="need">Why he looks for cover.</param>
    /// <param name="felt">Whether every place within reach was felt this tick: if not, a choice of none may be revised later.</param>
    /// <returns>The node, by index in his graph; -1 to stay.</returns>
    public int ChooseCover(GuardMind mind, Vector3d threat, CoverNeed need, out bool felt) =>
        Choose(mind, threat, SquadRole.Suppress, Tuning.CoverRadius, need, out felt);

    /// <summary>
    /// Whether a guard stands at cover from the enemy he can fight from: within <see cref="StealthTuning.CoverReach"/> of a node
    /// with something between it and him, that he sees him from standing, or leaning out round it.
    /// </summary>
    /// <param name="mind">The guard.</param>
    /// <param name="threat">Where the enemy is, in world units.</param>
    /// <returns>Whether he does; <see langword="null"/> if it could not be felt this tick.</returns>
    public bool? AtCover(GuardMind mind, Vector3d threat) => CoverWhereHeStands(mind, threat) switch
    {
        null => null,
        { } spot => spot.Fightable,
    };

    /// <summary>
    /// Gets how a guard fights from the cover where he stands: over it, crouched behind it, when it is low and he sees the enemy
    /// standing; round its right edge, else its left, when he sees him leaning out and not standing; not at all where there is
    /// no cover, or none he can see past.
    /// </summary>
    /// <param name="mind">The guard.</param>
    /// <param name="threat">Where the enemy is, in world units.</param>
    /// <returns>How he peeks; <see langword="null"/> if it could not be felt this tick.</returns>
    public PeekKind? PeekAt(GuardMind mind, Vector3d threat) => CoverWhereHeStands(mind, threat)?.Kind;

    private CoverSpot? CoverWhereHeStands(GuardMind mind, Vector3d threat)
    {
        ArgumentNullException.ThrowIfNull(mind);
        if (mind.Agent.SearchGraph is not { } graph)
        {
            return default(CoverSpot);
        }

        Vector3d feet = mind.Agent.Feet;
        int at = graph.Nearest(feet);
        int threatNode = graph.Nearest(threat);
        if (at < 0 || threatNode < 0 || Horizontal(graph.Position(at), feet) > Tuning.CoverReach)
        {
            return default(CoverSpot);
        }

        return CoverAt(graph, at, threat, threatNode, mind.Agent);
    }

    // What a node's cover from the enemy is to a man fighting from it -- whether he can, and how he peeks; null for not yet felt.
    // Cover he sees the enemy over standing is low cover he rises from, or a wall beside the line he fights past; cover he does
    // not is cover he leans out of, his right side first, as a rifle is held.
    private CoverSpot? CoverAt(SearchGraph graph, int node, Vector3d threat, int threatNode, IStealthAgent agent)
    {
        float? cover = CoverOf(graph).From(node, threat, agent, ref _tacticalRaysLeft);
        if (cover is null)
        {
            return null;
        }

        if (cover <= 0f)
        {
            return default(CoverSpot);
        }

        NodeVisibilityCache sight = SightOf(graph);
        bool? standing = sight.Sees(node, threatNode, TacticalEyeHeight, TacticalTargetHeight, agent, ref _tacticalRaysLeft);
        if (standing is null)
        {
            return null;
        }

        if (standing.Value)
        {
            return new CoverSpot(cover < 1f ? PeekKind.Over : PeekKind.None, Fightable: true);
        }

        foreach (bool right in (ReadOnlySpan<bool>)[true, false])
        {
            bool? leaning = sight.SeesLeaning(node, threatNode, right, Tuning.PeekLeanReach, TacticalEyeHeight, TacticalTargetHeight, agent, ref _tacticalRaysLeft);
            if (leaning is null)
            {
                return null;
            }

            if (leaning.Value)
            {
                return new CoverSpot(right ? PeekKind.Right : PeekKind.Left, Fightable: true);
            }
        }

        return default(CoverSpot);
    }

    // A node's cover to a man fighting from it: how he peeks, and whether he can fight from it at all.
    private readonly record struct CoverSpot(PeekKind Kind, bool Fightable);

    private static double Horizontal(Vector3d a, Vector3d b)
    {
        double dx = a.X - b.X, dy = a.Y - b.Y;
        return Math.Sqrt((dx * dx) + (dy * dy));
    }

    private int Choose(GuardMind mind, Vector3d threat, SquadRole role, double radius, CoverNeed? need, out bool felt)
    {
        ArgumentNullException.ThrowIfNull(mind);
        felt = true;
        IStealthAgent agent = mind.Agent;
        if (agent.SearchGraph is not { } graph)
        {
            return -1;
        }

        Vector3d feet = agent.Feet;
        int standing = graph.Nearest(feet);
        int threatNode = graph.Nearest(threat);
        if (standing < 0 || threatNode < 0)
        {
            return -1;
        }

        bool takingCover = need is not null;
        double now = Vector3d.Distance(feet, threat);
        double preferred = role switch
        {
            _ when takingCover => Math.Max(now, 4.0 * StealthTuning.Metre),
            SquadRole.Advance => Tuning.AdvanceRange,
            SquadRole.Retreat => now + Tuning.RetreatDistance,
            _ => Tuning.SuppressRange,
        };

        Weighing weighing = new(mind, graph, threat, threatNode, preferred, role, takingCover ? 2.0 * CoverWeight : CoverWeight);
        ReadOnlySpan<double> walks = PathsOf(graph).DistancesFrom(standing, 2 * radius);
        double stay = Score(weighing, standing, 0);
        int best = -1;
        double bestScore = stay + (role is SquadRole.Advance or SquadRole.Retreat ? MoveMargin / 2.0 : MoveMargin);
        for (int i = 0; i < graph.Count; i++)
        {
            Vector3d node = graph.Position(i);
            double away = Vector3d.Distance(node, feet);
            double range = Vector3d.Distance(node, threat);
            if (i == standing || away > radius || !double.IsFinite(walks[i]) || Math.Abs(node.Z - feet.Z) > 4.0 * StealthTuning.Metre)
            {
                continue;
            }

            // Each part only goes its own way: closer to close in, farther to fall back; cover is not a retreat.
            bool fits = role switch
            {
                _ when takingCover => CoverFits(need!.Value, range, now, away),
                SquadRole.Advance => range < now - (2.0 * StealthTuning.Metre) && range >= 0.6 * Tuning.AdvanceRange,
                SquadRole.Retreat => range > now + (0.5 * Tuning.RetreatDistance),
                _ => range > 4.0 * StealthTuning.Metre,
            };
            if (!fits || Claimed(mind, node))
            {
                continue;
            }

            // Fighting, he takes only cover he can fight from -- over it, round it or past it; a place not yet felt waits for a
            // later tick.
            if (need is CoverNeed.Engaged or CoverNeed.Advancing)
            {
                CoverSpot? spot = CoverAt(graph, i, threat, threatNode, agent);
                if (spot is null)
                {
                    felt = false;
                    continue;
                }

                if (!spot.Value.Fightable)
                {
                    continue;
                }
            }

            double score = Score(weighing, i, Math.Max(away, walks[i]));
            if (score > bestScore)
            {
                (best, bestScore) = (i, score);
            }
        }

        return best;
    }

    // Whether cover lies where a guard may take it: not under the enemy's nose; a long walk off, not much farther from him; and,
    // closing in, nearer him by a fifth and no farther off than he is.
    private bool CoverFits(CoverNeed need, double range, double now, double away)
    {
        if (range <= 4.0 * StealthTuning.Metre)
        {
            return false;
        }

        if (need == CoverNeed.Advancing)
        {
            return range <= Tuning.AdvanceCoverShare * now && away <= now;
        }

        return away <= Tuning.CoverFarWalk || range <= Tuning.CoverFarRangeShare * now;
    }

    // How much cover counts toward a place, against a line of fire's two.
    private const double CoverWeight = 3.0;

    // 3 x cover (6 x for a guard taking cover) + 2 x line of fire + range + spacing - 1.5 x the walk over 25 m (range twice over
    // to close in or fall back): what a place is worth to a guard. What has not been felt or seen yet, past the rays a tick has,
    // is taken to be middling.
    private double Score(in Weighing weighing, int node, double distance)
    {
        (GuardMind mind, SearchGraph graph, Vector3d threat, int threatNode, double preferred, SquadRole role, double coverWeight) = weighing;
        Vector3d at = graph.Position(node);
        float cover = CoverOf(graph).From(node, threat, mind.Agent, ref _tacticalRaysLeft) ?? 0.25f;
        bool? sees = SightOf(graph).Sees(node, threatNode, TacticalEyeHeight, TacticalTargetHeight, mind.Agent, ref _tacticalRaysLeft);
        double line = role == SquadRole.Retreat ? 0.0 : sees switch { true => 1.0, false => 0.0, _ => 0.5 };
        double range = 1.0 - Math.Min(1.0, Math.Abs(Vector3d.Distance(at, threat) - preferred) / preferred);
        double spacing = 1.0;
        foreach (GuardMind other in _minds)
        {
            if (!ReferenceEquals(other, mind) && other.Agent.Alive && other.Tier == StealthTier.Combat)
            {
                spacing = Math.Min(spacing, Vector3d.Distance(other.Agent.Feet, at) / SpacingMetres);
            }
        }

        // Closing in and falling back are moves for the range's sake: it counts double for them.
        double walk = distance / (25.0 * StealthTuning.Metre);
        double rangeWeight = role is SquadRole.Advance or SquadRole.Retreat ? 2.0 : 1.0;
        return (coverWeight * cover) + (2.0 * line) + (rangeWeight * range) + spacing - (1.5 * walk);
    }

    // Whether another guard is going to, or stands at, a place.
    private bool Claimed(GuardMind mind, Vector3d node)
    {
        foreach (GuardMind other in _minds)
        {
            if (ReferenceEquals(other, mind) || !other.Agent.Alive)
            {
                continue;
            }

            if ((other.HasMoveGoal && Vector3d.Distance(other.MoveGoal, node) < 2.0 * StealthTuning.Metre)
                || Vector3d.Distance(other.Agent.Feet, node) < 1.5 * StealthTuning.Metre)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Finds a place round the enemy's side for a flanker: eight to twenty-five metres from him, sixty degrees or more off the line
    /// the rest of the group holds him from, clear of them, with cover from him, and a short way off.
    /// </summary>
    /// <param name="flanker">The guard going round.</param>
    /// <param name="threat">Where the enemy is, in world units.</param>
    /// <param name="members">How many of the group, from its first, hold him.</param>
    /// <param name="concealed">Whether everyone has lost sight of the target.</param>
    /// <param name="watch">The approach to face on arrival if there is no direct shot.</param>
    /// <returns>The node, by index in the flanker's graph; -1 for none.</returns>
    private int FindFlank(GuardMind flanker, Vector3d threat, int members, bool concealed, out Vector3d? watch)
    {
        watch = null;
        if (flanker.Agent.SearchGraph is not { } graph)
        {
            return -1;
        }

        // The way the group holds him from, as one bearing from him.
        double bx = 0.0, by = 0.0;
        for (int i = 0; i < members; i++)
        {
            GuardMind mind = _group[i];
            if (!ReferenceEquals(mind, flanker))
            {
                Vector3d from = mind.Agent.Feet;
                double length = Math.Sqrt(((from.X - threat.X) * (from.X - threat.X)) + ((from.Y - threat.Y) * (from.Y - threat.Y)));
                if (length > 0.0)
                {
                    bx += (from.X - threat.X) / length;
                    by += (from.Y - threat.Y) / length;
                }
            }
        }

        double held = Math.Sqrt((bx * bx) + (by * by));
        if (held <= 0.0)
        {
            return -1;
        }

        (bx, by) = (bx / held, by / held);
        Vector3d feet = flanker.Agent.Feet;
        int standing = graph.Nearest(feet);
        ReadOnlySpan<double> walks = PathsOf(graph).DistancesFrom(standing, 2 * Tuning.FlankFar);
        // Check the shortest viable approaches first so file order cannot spend the
        // entire ray budget on distant nodes. Prefer an exit over a cul-de-sac.
        Span<(int Node, double Cost)> candidates = stackalloc (int, double)[8];
        int count = 0;
        for (int i = 0; i < graph.Count; i++)
        {
            Vector3d node = graph.Position(i);
            double dx = node.X - threat.X, dy = node.Y - threat.Y;
            double range = Math.Sqrt((dx * dx) + (dy * dy));
            if (range < Tuning.FlankNear || range > Tuning.FlankFar || Math.Abs(node.Z - threat.Z) > 4.0 * StealthTuning.Metre)
            {
                continue;
            }

            if (i == standing || !double.IsFinite(walks[i]) || (((dx * bx) + (dy * by)) / range) > Tuning.FlankCosine
                || !ClearOfGroup(node, members, flanker) || Claimed(flanker, node))
            {
                continue;
            }

            double cost = walks[i] + (graph.Neighbours(i).Length < 2 ? SpacingMetres : 0);
            int place = count;
            while (place > 0 && cost < candidates[place - 1].Cost)
            {
                if (place < candidates.Length)
                {
                    candidates[place] = candidates[place - 1];
                }

                place--;
            }

            if (place < candidates.Length)
            {
                candidates[place] = (i, cost);
                count = Math.Min(candidates.Length, count + 1);
            }
        }

        int best = -1;
        double bestScore = double.MinValue;
        foreach ((int i, double cost) in candidates[..count])
        {
            if (!ClearLane(flanker.Agent, graph.Position(i), threat))
            {
                continue;
            }

            float cover = CoverOf(graph).From(i, threat, flanker.Agent, ref _tacticalRaysLeft) ?? 0f;
            double score = (2.0 * cover) - (cost / (25.0 * StealthTuning.Metre));
            if (score > bestScore)
            {
                (best, bestScore) = (i, score);
            }
        }

        if (best < 0 && concealed && count > 0 && _tacticalRaysLeft > 0)
        {
            // A walled-in last sighting may have no direct shot from any side.
            // Watch a connected approach toward it, favouring the shortest combined
            // walk. This uses only the last report and the level's paths.
            ReadOnlySpan<double> escape = PathsOf(graph).DistancesFrom(graph.Nearest(threat), 2 * Tuning.FlankFar);
            double nearest = double.PositiveInfinity;
            foreach ((int i, double cost) in candidates[..count])
            {
                if (cost + escape[i] >= nearest)
                {
                    continue;
                }

                foreach (int next in graph.Neighbours(i))
                {
                    if (escape[next] < escape[i] && ClearLane(flanker.Agent, graph.Position(i), graph.Position(next)))
                    {
                        (best, nearest) = (i, cost + escape[i]);
                        watch = graph.Position(next);
                        break;
                    }
                }
            }
        }

        return best;
    }

    private bool ClearOfGroup(Vector3d node, int members, GuardMind flanker)
    {
        for (int i = 0; i < members; i++)
        {
            if (!ReferenceEquals(_group[i], flanker) && Vector3d.Distance(_group[i].Agent.Feet, node) < FlankApart)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Finds a guard's way to a node of his graph: the shortest, or one kept out of an enemy's sight where it can be, each node he
    /// would see from costed <see cref="StealthTuning.ExposedWeight"/> times over.
    /// </summary>
    /// <param name="mind">The guard.</param>
    /// <param name="goal">The node, by index.</param>
    /// <param name="unseenBy">Where the enemy is, to keep out of his sight; <see langword="null"/> for the shortest way.</param>
    /// <param name="path">Receives the way's node ids, his own first.</param>
    /// <returns>How many nodes the way has; nought for none.</returns>
    public int Route(GuardMind mind, int goal, Vector3d? unseenBy, Span<int> path)
    {
        ArgumentNullException.ThrowIfNull(mind);
        if (mind.Agent.SearchGraph is not { } graph)
        {
            return 0;
        }

        int from = graph.Nearest(mind.Agent.Feet);
        if (from < 0)
        {
            return 0;
        }

        ReadOnlySpan<float> weights = unseenBy is { } enemy ? Exposure(graph, enemy, mind.Agent) : [];
        int count = PathsOf(graph).Find(from, goal, weights, path, out _);
        for (int i = 0; i < count; i++)
        {
            path[i] = graph.IdOf(path[i]);
        }

        return count;
    }

    /// <summary>
    /// Finds a guard's way clear of a live grenade: to the nearest node of his graph, by the way there, farther across the ground
    /// from it than <see cref="StealthTuning.GrenadeBlastRadius"/>.
    /// </summary>
    /// <param name="mind">The guard.</param>
    /// <param name="grenade">Where the grenade lies, in world units.</param>
    /// <param name="path">Receives the way's node ids, his own first.</param>
    /// <returns>How many nodes the way has; nought for none.</returns>
    public int EscapeRoute(GuardMind mind, Vector3d grenade, Span<int> path)
    {
        ArgumentNullException.ThrowIfNull(mind);
        if (mind.Agent.SearchGraph is not { } graph)
        {
            return 0;
        }

        int from = graph.Nearest(mind.Agent.Feet);
        if (from < 0)
        {
            return 0;
        }

        int count = PathsOf(graph).NearestBeyond(from, grenade, Tuning.GrenadeBlastRadius, path);
        for (int i = 0; i < count; i++)
        {
            path[i] = graph.IdOf(path[i]);
        }

        return count;
    }

    // What each node costs a flanker to cross for the enemy seeing it: seen, the full weight; not yet known, half of it.
    private float[] Exposure(SearchGraph graph, Vector3d enemy, IStealthAgent caster)
    {
        if (!_exposure.TryGetValue(graph, out float[]? weights))
        {
            weights = new float[graph.Count];
            _exposure[graph] = weights;
        }

        int seer = graph.Nearest(enemy);
        NodeVisibilityCache sight = SightOf(graph);
        float unknown = 1f + ((Tuning.ExposedWeight - 1f) / 2f);
        for (int i = 0; i < weights.Length; i++)
        {
            if (seer < 0 || Vector3d.Distance(graph.Position(i), enemy) > 2.0 * Tuning.FlankFar)
            {
                weights[i] = 1f;
                continue;
            }

            weights[i] = sight.Sees(seer, i, TacticalTargetHeight, TacticalEyeHeight, caster, ref _tacticalRaysLeft) switch
            {
                true => Tuning.ExposedWeight,
                false => 1f,
                _ => unknown,
            };
        }

        return weights;
    }

    // What a place is weighed against for one guard's choice: who, on what graph, the enemy and his node, the range wanted, the
    // part, where the guard stands, and how much cover counts.
    private readonly record struct Weighing(
        GuardMind Mind, SearchGraph Graph, Vector3d Threat, int ThreatNode, double Preferred, SquadRole Role, double CoverWeight);

    // One enemy fought: who of those closing in moves now, and since when.
    private sealed class Contact
    {
        public GuardMind? Mover { get; set; }

        public int MoverTick { get; set; }

        // The round of dealing that last dealt for him, and the tick the fight on him began.
        public int Round { get; set; } = -1;

        public int Since { get; set; }

        // When a guard's round last hit him, and when a flank was last sent round him.
        public int HitTick { get; set; } = -1_000_000;

        public int FlankTick { get; set; } = -1_000_000;
    }
}
