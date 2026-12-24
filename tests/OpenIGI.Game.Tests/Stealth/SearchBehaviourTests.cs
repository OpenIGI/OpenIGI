using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Ai;
using OpenIGI.Game.Ai.Stealth;
using OpenIGI.Game.Weapons;
using Xunit;

namespace OpenIGI.Game.Tests.Stealth;

/// <summary>
/// How a search is carried: laid in a ring about where a fight lost its enemy, never onto the enemy himself; begun by the leader,
/// then the one he sends, then the rest, and by one told of it after a while of his own; walked with looks thrown behind; and,
/// by a guard who has fought, turned back into a fight with a burst let fly.
/// </summary>
public sealed class SearchBehaviourTests
{
    private const double Metre = StealthTuning.Metre;
    private const int Player = -1;
    private static readonly StealthTuning Tuning = new();
    private static readonly Vector3d Where = new(0, 20 * Metre, 0);

    [Fact]
    public void SearchChoosesTheShortWalkOverADetourOrAnIsolatedNode()
    {
        Vector3d[] places = [At(0, 0), At(1, 0), At(2, 0), At(6, 0), At(0, 30)];
        SearchGraph graph = new(places.Select((p, i) => new GraphNode(i, p, 0f, 1f, -1, string.Empty, GraphNodeCriteria.None)).ToArray(),
            [new GraphLink(0, 4, 0), new GraphLink(4, 2, 0), new GraphLink(0, 3, 0)]);
        OccupancyMap map = new(graph, Player);
        map.SeedAfterFight(places[0], Metre, 10 * Metre, Metre, 1, Tuning.ExhaustedBelief);
        Man guard = new(1, places[0]) { Graph = graph };
        StealthDirector director = new(Tuning);
        Assert.Equal(3, director.NextGoal(guard, map));
        map.Clear(3);
        Assert.Equal(2, director.NextGoal(guard, map));
        map.Clear(2);
        Assert.Equal(-1, director.NextGoal(guard, map));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void OnlyRecentMotionBiasesTheSearch(bool recent)
    {
        SearchGraph graph = Field();
        StealthDirector director = new(Tuning);
        Man guard = new(1, At(20, 0)) { Graph = graph };
        GuardMind mind = director.Enlist(guard);
        int tick = Run(director, [(guard, mind)], 1, 300, At(18, 20));
        int last = tick + (recent ? 10 : 60);
        director.ReportSighting(Player, At(20, 20), last);
        director.ReportSighting(Player, At(20, 20), last);
        tick = Run(director, [(guard, mind)], last, last + Tuning.LostContactTicks + 5, seenAt: null);
        OccupancyMap map = Assert.IsType<OccupancyMap>(director.MapFor(Player, graph, tick));
        Assert.True(map.AfterFight);
        float ahead = map[graph.Nearest(At(30, 20))], behind = map[graph.Nearest(At(10, 20))];
        Assert.True(behind > 0);
        Assert.Equal(recent, ahead > behind);
    }

    /// <summary>After a fight the belief lies evenly in the ring, ten to fifteen metres from where he was lost, and nowhere else.</summary>
    [Fact]
    public void AfterAFightTheBeliefIsLaidInARingAboutWhereHeWasLost()
    {
        SearchGraph graph = Field();
        OccupancyMap map = new(graph, Player);
        Vector3d lost = At(20, 20);
        map.SeedAfterFight(lost, 10 * Metre, 15 * Metre, 4 * Metre, tick: 5, Tuning.ExhaustedBelief);

        Assert.True(map.AfterFight);
        Assert.Equal(5, map.SeedTick);
        Assert.Equal(1f, map.Remaining, 4);
        int inRing = 0;
        float each = 0f;
        for (int i = 0; i < graph.Count; i++)
        {
            double distance = SearchGraph.Spread(graph.Position(i), lost);
            if (distance < 10 * Metre || distance > 15 * Metre)
            {
                Assert.Equal(0f, map[i]);
                continue;
            }

            inRing++;
            each = each == 0f ? map[i] : each;
            Assert.Equal(each, map[i], 6);
        }

        Assert.True(inRing > 8, $"only {inRing} nodes in the ring");

        // Laid about a place again, it is no longer a search after a fight.
        map.Seed(lost, 6 * Metre, tick: 9, Tuning.ExhaustedBelief);
        Assert.False(map.AfterFight);
        Assert.True(map[graph.Nearest(lost)] > 0f);
    }

    /// <summary>With no node in the ring the belief is laid about the place itself, and still counts as laid after a fight.</summary>
    [Fact]
    public void WithNoNodeInTheRingTheBeliefIsLaidAboutThePlace()
    {
        SearchGraph graph = Field();
        OccupancyMap map = new(graph, Player);
        Vector3d lost = At(20, 20);
        map.SeedAfterFight(lost, 500 * Metre, 505 * Metre, 6 * Metre, tick: 5, Tuning.ExhaustedBelief);

        Assert.True(map.AfterFight);
        Assert.Equal(1f, map.Remaining, 4);
        Assert.True(map[graph.Nearest(lost)] > 0f);
    }

    /// <summary>The place a searcher would be sent to is passed over when the enemy himself stands within five metres of it.</summary>
    [Fact]
    public void NoPlaceWithinFiveMetresOfWhomTheyHuntIsChosen()
    {
        SearchGraph graph = Field();
        OccupancyMap map = new(graph, Player);
        Vector3d lost = At(20, 20);
        map.SeedAfterFight(lost, 10 * Metre, 15 * Metre, 4 * Metre, tick: 0, Tuning.ExhaustedBelief);
        Vector3d from = At(0, 20);

        int open = map.BestGoal(from, Tuning.SearchGoalHalfCost, [], Tuning.SearchClaimRadius, Tuning.SearchLeastGoalShare);
        Assert.True(open >= 0);
        Vector3d hiding = graph.Position(open);

        int kept = map.BestGoal(from, Tuning.SearchGoalHalfCost, [], Tuning.SearchClaimRadius, Tuning.SearchLeastGoalShare, hiding, Tuning.SearchKeepOffIntruder);
        Assert.True(kept >= 0);
        Assert.NotEqual(open, kept);
        Assert.True(SearchGraph.Spread(graph.Position(kept), hiding) >= Tuning.SearchKeepOffIntruder);
    }

    /// <summary>
    /// A fight that loses its enemy lays the search for him in the ring, and sends no searcher to stand by where he truly is; a
    /// fresh sighting lays it about him again.
    /// </summary>
    [Fact]
    public void AFightThatLosesHimSearchesTheRingAndASightingLaysItAboutHimAgain()
    {
        SearchGraph graph = Field();
        StealthDirector director = new(Tuning);
        Man guard = new(1, At(20, 0)) { Graph = graph };
        GuardMind mind = director.Enlist(guard);
        Vector3d lost = At(20, 20);

        int tick = Run(director, [(guard, mind)], 1, 300, lost);
        Assert.Equal(StealthTier.Combat, mind.Tier);
        tick = Run(director, [(guard, mind)], tick, tick + Tuning.LostContactTicks + 5, seenAt: null);
        Assert.Equal(StealthTier.Searching, mind.Tier);

        OccupancyMap? map = director.MapFor(Player, graph, tick);
        Assert.NotNull(map);
        Assert.True(map.AfterFight);
        for (int i = 0; i < graph.Count; i++)
        {
            if (SearchGraph.Spread(graph.Position(i), lost) < 4 * Metre)
            {
                Assert.Equal(0f, map[i]);
            }
        }

        int open = director.NextGoal(guard, map);
        Assert.True(open >= 0);
        guard.Hidden = graph.Position(open);
        int kept = director.NextGoal(guard, map);
        Assert.NotEqual(open, kept);
        Assert.True(kept < 0 || SearchGraph.Spread(graph.Position(kept), graph.Position(open)) >= Tuning.SearchKeepOffIntruder);

        director.ReportSighting(Player, At(5, 35), tick + 1);
        map = director.MapFor(Player, graph, tick + 1);
        Assert.NotNull(map);
        Assert.False(map.AfterFight);
        Assert.True(map[graph.Nearest(At(5, 35))] > 0f);
    }

    /// <summary>
    /// A fight that loses its enemy: the guard nearest the place leads and acts within half a second, the one he sends sets off a
    /// second on, and the rest take three. The place checked, those who held stand a while longer, each his own, before they join.
    /// </summary>
    [Fact]
    public void TheLeaderActsFirstTheOneHeSendsNextAndTheRestLast()
    {
        StealthDirector director = new(Tuning);
        Man near = new(11, new Vector3d(0, 10 * Metre, 0));
        Man beside = new(12, new Vector3d(2 * Metre, 8 * Metre, 0));
        Man far = new(13, new Vector3d(0, -10 * Metre, 0));
        (Man Man, GuardMind Mind)[] all = [(near, director.Enlist(near)), (beside, director.Enlist(beside)), (far, director.Enlist(far))];
        GuardMind leader = all[0].Mind, sent = all[1].Mind, other = all[2].Mind;

        int tick = Run(director, all, 1, 400, Where);
        Assert.All(all, each => Assert.Equal(StealthTier.Combat, each.Mind.Tier));

        // Run on, unseen, to the tick the fight gives him up.
        int lost = -1;
        for (int end = tick + Tuning.LostContactTicks + 10; tick < end && lost < 0; tick++)
        {
            Run(director, all, tick, tick + 1, seenAt: null);
            lost = leader.Tier == StealthTier.Searching ? tick : -1;
        }

        Assert.True(lost >= 0, "the fight never gave him up");
        Assert.All(all, each => Assert.Equal(StealthTier.Searching, each.Mind.Tier));
        Assert.Equal(StealthStep.Hold, leader.Step);
        Assert.True(sent.Charging);
        Assert.Equal(StealthStep.Hold, other.Step);

        Assert.False(leader.WaitsToStartAt(lost + Tuning.SearchLeaderStartMostTicks + 1));
        Assert.True(sent.WaitsToStartAt(lost + Tuning.SearchSecondStartTicks - 1));
        Assert.False(sent.WaitsToStartAt(lost + Tuning.SearchSecondStartTicks));
        Assert.True(other.WaitsToStartAt(lost + Tuning.SearchOthersStartTicks - 1));
        Assert.False(other.WaitsToStartAt(lost + Tuning.SearchOthersStartTicks));

        // The one sent stands his second, and only then runs for the place.
        beside.Moves.Clear();
        tick = Run(director, all, tick, lost + Tuning.SearchSecondStartTicks - 1, seenAt: null);
        Assert.Empty(beside.Moves);
        tick = Run(director, all, tick, lost + Tuning.SearchSecondStartTicks + 3, seenAt: null);
        Assert.Equal((Where, true), Assert.Single(beside.Moves));

        // He gets there: the place is checked, and the two who held are told.
        tick = Run(director, all, tick, lost + Tuning.SearchOthersStartTicks + 5, seenAt: null);
        Assert.Equal(StealthStep.Hold, leader.Step);
        Assert.Equal(StealthStep.Hold, other.Step);
        beside.Feet = Where;
        beside.Arrived = true;
        int told = tick + 1;
        tick = Run(director, all, tick, told + 1, seenAt: null);
        Assert.False(sent.Charging);
        Assert.True(leader.WaitsToStartAt(told + Tuning.SearchToldLeastTicks - 1));
        Assert.True(other.WaitsToStartAt(told + Tuning.SearchToldLeastTicks - 1));
        Assert.False(leader.WaitsToStartAt(told + Tuning.SearchToldMostTicks + 1));
        Assert.False(other.WaitsToStartAt(told + Tuning.SearchToldMostTicks + 1));

        int leaderJoins = -1, otherJoins = -1;
        for (int end = told + Tuning.SearchToldMostTicks + 5; tick < end; tick++)
        {
            Run(director, all, tick, tick + 1, seenAt: null);
            leaderJoins = leaderJoins < 0 && leader.Step != StealthStep.Hold ? tick : leaderJoins;
            otherJoins = otherJoins < 0 && other.Step != StealthStep.Hold ? tick : otherJoins;
        }

        Assert.InRange(leaderJoins - told, Tuning.SearchToldLeastTicks, Tuning.SearchToldMostTicks + 2);
        Assert.InRange(otherJoins - told, Tuning.SearchToldLeastTicks, Tuning.SearchToldMostTicks + 2);
        Assert.NotEqual(leaderJoins, otherJoins);
    }

    /// <summary>Called to a fight by a friend he stands one to five seconds before he sets off; hearing a round himself, he does not.</summary>
    [Fact]
    public void CalledByAFriendHeStandsAWhileBeforeHeSetsOff()
    {
        StealthDirector director = new(Tuning);
        Man guard = new(21, default);
        GuardMind mind = director.Enlist(guard);
        director.BeginTick(1);
        mind.Hear(new StealthStimulus(StealthStimulusKind.Alert, Where, 99), 1);
        Assert.Equal(StealthTier.Searching, mind.Tier);
        Assert.True(mind.WaitsToStartAt(1 + Tuning.SearchToldLeastTicks - 1));
        Assert.False(mind.WaitsToStartAt(1 + Tuning.SearchToldMostTicks + 1));

        int first = -1;
        for (int tick = 2; tick < 2 + Tuning.SearchToldMostTicks + 60 && first < 0; tick++)
        {
            director.BeginTick(tick);
            mind.Think(tick);
            first = guard.Moves.Count > 0 ? tick : -1;
        }

        Assert.InRange(first - 1, Tuning.SearchToldLeastTicks, Tuning.SearchToldMostTicks + 1);

        Man alone = new(22, default);
        GuardMind own = new StealthDirector(Tuning).Enlist(alone);
        own.Hear(new StealthStimulus(StealthStimulusKind.NearMiss, Where, Player), 1);
        Assert.Equal(StealthTier.Searching, own.Tier);
        Assert.False(own.WaitsToStartAt(2));
    }

    /// <summary>
    /// Walking thirty metres to where a round came from, about three guards in ten look back on the first stretch of it: over
    /// one shoulder or the other, 110 degrees round, for two to four seconds, never within three metres of where the stretch began
    /// nor with less than five to go, and never near the place itself.
    /// </summary>
    [Fact]
    public void WalkingHisSearchHeLooksBackOverAShoulder()
    {
        const int Guards = 400;
        Vector3d to = new(0, 30 * Metre, 0);
        int onFirstStretch = 0, looks = 0, right = 0, left = 0;
        for (int id = 1; id <= Guards; id++)
        {
            StealthDirector director = new(Tuning);
            Man guard = new(id, default) { Walks = true };
            GuardMind mind = director.Enlist(guard);
            director.BeginTick(1);
            mind.Hear(new StealthStimulus(StealthStimulusKind.NearMiss, to, Player), 1);
            Assert.Equal(StealthTier.Searching, mind.Tier);

            bool was = false, first = true;
            int began = 0;
            float most = 0f;
            for (int tick = 2; tick < 800 && mind.Step == StealthStep.Approach; tick++)
            {
                director.BeginTick(tick);
                guard.Step();
                mind.Think(tick);
                double gone = guard.Feet.Y, toGo = to.Y - guard.Feet.Y;
                bool now = mind.LooksBackAt(tick);
                if (now && !was)
                {
                    looks++;
                    began = tick;
                    most = 0f;
                    Assert.True(toGo >= Tuning.SearchLookBackLeastLeft - (0.1 * Metre), $"#{id} looked back with {toGo / Metre:F1} m to go");
                    Assert.True(gone > Tuning.SearchLookBackFromEnd, $"#{id} looked back {gone / Metre:F1} m out");
                    onFirstStretch += first && gone < Tuning.SearchLookBackStretch ? 1 : 0;
                    first = false;
                }
                else if (!now && was)
                {
                    // Held two to four seconds, unless he came near the place first; and his look got all the way round.
                    bool cut = toGo <= Tuning.SearchLookBackFromEnd + (0.1 * Metre);
                    Assert.True(tick - began <= Tuning.SearchLookBackMostTicks, $"#{id} held it {tick - began} ticks");
                    Assert.True(cut || tick - began >= Tuning.SearchLookBackLeastTicks, $"#{id} held it only {tick - began} ticks");
                    Assert.True(cut || MathF.Abs(MathF.Abs(most) - Tuning.SearchLookBackTurn) < 0.01f, $"#{id} turned only {most}");
                    right += most > 0f ? 1 : 0;
                    left += most < 0f ? 1 : 0;
                }

                if (now)
                {
                    most = MathF.Abs(mind.HeadTurn) > MathF.Abs(most) ? mind.HeadTurn : most;
                    Assert.True(MathF.Abs(mind.Look.Trunk) <= Tuning.TrunkLookLimit + 0.001f);
                }

                Assert.False(now && toGo <= Tuning.SearchLookBackFromEnd - (0.1 * Metre), $"#{id} looks back {toGo / Metre:F1} m from the place");
                was = now;
            }

            // The look never has him told his way again.
            Assert.Single(guard.Moves);
            Assert.Equal((to, false), guard.Moves[0]);
        }

        Assert.InRange(onFirstStretch, (int)(Guards * 0.22), (int)(Guards * 0.38));
        Assert.True(looks > onFirstStretch, "nobody looked back on a later stretch");
        Assert.True(right > looks / 4 && left > looks / 4, $"{right} over the right shoulder, {left} over the left");
    }

    /// <summary>A guard who has fought and finds his enemy again in his search lets fly for a second; one who never fought does not.</summary>
    [Fact]
    public void OneWhoHasFoughtLetsFlyWhenHeFindsHisEnemyAgain()
    {
        StealthDirector director = new(Tuning);
        Man guard = new(31, default);
        GuardMind mind = director.Enlist(guard);
        (Man, GuardMind)[] all = [(guard, mind)];
        int tick = Run(director, all, 1, 300, Where);
        Assert.Equal(StealthTier.Combat, mind.Tier);
        Assert.Empty(guard.Sprays);

        tick = Run(director, all, tick, tick + Tuning.LostContactTicks + 5, seenAt: null);
        Assert.Equal(StealthTier.Searching, mind.Tier);
        Run(director, all, tick, tick + 300, Where);
        Assert.Equal(StealthTier.Combat, mind.Tier);
        Assert.Equal("spotted while searching", mind.Reason);
        Assert.Equal(Tuning.SprayTicks, Assert.Single(guard.Sprays));

        // One who heard a round and searches, having never fought: he finds his enemy and fights as ever.
        StealthDirector calm = new(Tuning);
        Man fresh = new(32, default);
        GuardMind other = calm.Enlist(fresh);
        calm.BeginTick(1);
        other.Hear(new StealthStimulus(StealthStimulusKind.NearMiss, new Vector3d(0, 60 * Metre, 0), Player), 1);
        Assert.Equal(StealthTier.Searching, other.Tier);
        Run(calm, [(fresh, other)], 2, 400, Where);
        Assert.Equal(StealthTier.Combat, other.Tier);
        Assert.Empty(fresh.Sprays);
    }

    /// <summary>
    /// Wild fire leaves on the first tick, every round of it wide and the trigger never let go, facing his target only roughly,
    /// for a second from its first round; once it is over he fires as ever. With no round out in two seconds it is let go. A
    /// pistol is not fired so.
    /// </summary>
    [Fact]
    public void WildFireLeavesAtOnceAndGoesWide()
    {
        Gun rifle = new(60, WeaponCategory.Gun);
        FireController fire = new(Tuning, rifle, bound => bound / 2);
        fire.Spray(Tuning.SprayTicks);
        Assert.True(fire.Spraying(0));

        // His first round is out on the first tick; the second it lasts is counted from the tick it is seen gone.
        int over = 10 + 1 + Tuning.SprayTicks;
        for (int tick = 10; tick < over; tick++)
        {
            FireOrder order = fire.Update(rifle.Seen(tick));
            Assert.Equal(FireAction.Fire, order.Action);
            Assert.Equal(0f, order.HitProbability);
            Assert.True(order.YawTolerance >= Tuning.SprayYawTolerance);
            Assert.True(fire.Spraying(tick));
            rifle.Spend(order);
        }

        Assert.Equal(60 - Tuning.SprayTicks - 1, rifle.Ammo);
        Assert.False(fire.Spraying(over));
        FireOrder after = fire.Update(rifle.Seen(over));
        Assert.True(after.YawTolerance < Tuning.SprayYawTolerance);

        // A friend in his line the whole while: no round leaves, and after two seconds he no longer means to let fly.
        Gun blocked = new(60, WeaponCategory.Gun);
        FireController waits = new(Tuning, blocked, bound => bound / 2);
        waits.Spray(Tuning.SprayTicks);
        for (int tick = 10; tick <= 10 + Tuning.SprayWaitTicks + 1; tick++)
        {
            Assert.Equal(FireAction.Aim, waits.Update(blocked.Seen(tick) with { FriendInLine = true }).Action);
        }

        Assert.False(waits.Spraying(10 + Tuning.SprayWaitTicks + 2));

        Gun pistol = new(12, WeaponCategory.Pistol);
        FireController aimed = new(Tuning, pistol, bound => bound / 2);
        aimed.Spray(Tuning.SprayTicks);
        FireOrder held = aimed.Update(pistol.Seen(10));
        Assert.Equal(FireAction.Aim, held.Action);
        Assert.Equal(FireHold.Reacting, held.Why);
    }

    /// <summary>
    /// Three guards hear the same shot: the nearest runs to the very place, and the other two run to places of their own, clear
    /// of it and of each other. At no time do two of them stand at the place together.
    /// </summary>
    [Fact]
    public void TheNearestToAShotGoesToThePlaceAndTheRestTakePlacesOfTheirOwn()
    {
        StealthDirector director = new(Tuning);
        SearchGraph field = Field();
        Vector3d shot = At(20, 20);
        Man near = new(11, At(20, 10)) { Graph = field, Walks = true };
        Man mid = new(12, At(5, 20)) { Graph = field, Walks = true };
        Man far = new(13, At(40, 40)) { Graph = field, Walks = true };
        (Man Man, GuardMind Mind)[] all = [(far, director.Enlist(far)), (mid, director.Enlist(mid)), (near, director.Enlist(near))];

        director.BeginTick(1);
        Assert.All(all, each => Assert.True(each.Mind.Hear(new StealthStimulus(StealthStimulusKind.Gunshot, shot, Player), 1)));
        int most = Walk(director, all, 2, 900, shot);

        Assert.All(all, static each => Assert.NotEmpty(each.Man.Moves));
        Assert.Equal((shot, true), near.Moves[0]);
        Vector3d his = mid.Moves[0].Point, theirs = far.Moves[0].Point;
        Assert.True(Vector3d.Distance(his, shot) >= Tuning.SearchClaimRadius, "the second guard was sent to the place too");
        Assert.True(Vector3d.Distance(theirs, shot) >= Tuning.SearchClaimRadius, "the third guard was sent to the place too");
        Assert.True(Vector3d.Distance(his, theirs) >= Tuning.SearchClaimRadius, "two guards were sent to one place of the search");
        Assert.True(mid.Moves[0].Run && far.Moves[0].Run, "those who spread out did not hurry as the one who went did");
        Assert.True(most <= 1, $"{most} guards stood at the place together");
    }

    /// <summary>
    /// A guard already on his way to a shot is not called off when a nearer guard hears the next: he goes on, and the nearer one
    /// is not sent there after him.
    /// </summary>
    [Fact]
    public void OneOnHisWayToAPlaceGoesOnWhenANearerGuardIsSentThereToo()
    {
        StealthDirector director = new(Tuning);
        SearchGraph field = Field();
        Vector3d shot = At(20, 20);
        Man first = new(11, At(20, 0)) { Graph = field, Walks = true };
        Man nearer = new(12, At(20, 12)) { Graph = field, Walks = true };
        (Man Man, GuardMind Mind)[] all = [(first, director.Enlist(first)), (nearer, director.Enlist(nearer))];

        director.BeginTick(1);
        Assert.True(all[0].Mind.Hear(new StealthStimulus(StealthStimulusKind.Gunshot, shot, Player), 1));
        Walk(director, all, 2, 90, shot);
        Assert.Equal((shot, true), first.Moves[0]);
        Assert.True(Vector3d.Distance(first.Feet, shot) > Vector3d.Distance(nearer.Feet, shot), "the first was to be the farther still");

        director.BeginTick(90);
        Assert.True(all[1].Mind.Hear(new StealthStimulus(StealthStimulusKind.Gunshot, shot, Player), 90));
        int most = Walk(director, all, 91, 240, shot);

        Assert.All(first.Moves, move => Assert.Equal(shot, move.Point));
        Assert.Equal(StealthTier.Searching, all[1].Mind.Tier);
        Assert.DoesNotContain(nearer.Moves, move => Vector3d.Distance(move.Point, shot) < Tuning.SearchClaimRadius);
        Assert.True(most <= 1, $"{most} guards stood at the place together");
    }

    /// <summary>With no ground of his own to search, a guard who leaves the place to a nearer one stays where he stands.</summary>
    [Fact]
    public void WithNowhereOfHisOwnToLookHeWatchesFromWhereHeStands()
    {
        StealthDirector director = new(Tuning);
        Vector3d shot = At(20, 20);
        Man near = new(11, At(20, 10)) { Walks = true };
        Man far = new(12, At(0, 0)) { Walks = true };
        (Man Man, GuardMind Mind)[] all = [(far, director.Enlist(far)), (near, director.Enlist(near))];

        director.BeginTick(1);
        Assert.All(all, each => Assert.True(each.Mind.Hear(new StealthStimulus(StealthStimulusKind.Gunshot, shot, Player), 1)));
        Walk(director, all, 2, 120, shot);

        Assert.Equal((shot, true), near.Moves[0]);
        Assert.Empty(far.Moves);
        Assert.Equal(At(0, 0), far.Feet);
        Assert.Equal(StealthTier.Searching, all[0].Mind.Tier);
        Assert.Equal(StealthStep.LookAround, all[0].Mind.Step);
    }

    private static Vector3d At(double x, double y) => new(x * Metre, y * Metre, 0.0);

    // Runs the guards, nobody in sight, each walking where he is sent: the most of them within reach of a place at one time.
    private static int Walk(StealthDirector director, (Man Man, GuardMind Mind)[] guards, int from, int to, Vector3d place)
    {
        int most = 0;
        for (int tick = from; tick < to; tick++)
        {
            Run(director, guards, tick, tick + 1, seenAt: null);
            int there = 0;
            foreach ((Man man, GuardMind _) in guards)
            {
                man.Step();
                there += Vector3d.Distance(man.Feet, place) <= Tuning.RallyTakenRadius ? 1 : 0;
            }

            most = Math.Max(most, there);
        }

        return most;
    }

    // An open field of nodes five metres apart, forty metres square, each linked to its neighbours.
    private static SearchGraph Field()
    {
        List<GraphNode> nodes = [];
        List<GraphLink> links = [];
        for (int x = 0; x <= 8; x++)
        {
            for (int y = 0; y <= 8; y++)
            {
                nodes.Add(new GraphNode((x * 9) + y, At(x * 5, y * 5), 0f, 1f, -1, string.Empty, GraphNodeCriteria.None));
                if (y < 8)
                {
                    links.Add(new GraphLink((x * 9) + y, (x * 9) + y + 1, 0));
                }

                if (x < 8)
                {
                    links.Add(new GraphLink((x * 9) + y, ((x + 1) * 9) + y, 0));
                }
            }
        }

        return new SearchGraph(nodes, links);
    }

    // Runs the guards, each seeing the player at a place or not at all: the tick after.
    private static int Run(StealthDirector director, (Man Man, GuardMind Mind)[] guards, int from, int to, Vector3d? seenAt)
    {
        int tick = from;
        for (; tick < to; tick++)
        {
            director.BeginTick(tick);
            foreach ((Man man, GuardMind mind) in guards)
            {
                Vector3d at = seenAt ?? Where;
                double distance = Vector3d.Distance(man.Feet, at);
                mind.Observe(new StealthSighting(Player, at, distance, seenAt is null ? SightZone.None : SightZone.Primary, 60 * Metre, 1f, Alive: true), tick);
                mind.Think(tick);
            }
        }

        return tick;
    }

    // A guard who stands where he is put, or walks straight to where he is sent, and records what he is told.
    private sealed class Man(int id, Vector3d feet) : IStealthAgent
    {
        private const double WalkPerTick = 1.5 * Metre / StealthTuning.TicksPerSecond;
        private int _random = id * 97;
        private Vector3d? _goal;

        public int Id { get; } = id;

        public Vector3d Feet { get; set; } = feet;

        public SearchGraph? Graph { get; init; }

        public bool Walks { get; init; }

        public bool Arrived { get; set; }

        public Vector3d? Hidden { get; set; }

        public List<(Vector3d Point, bool Run)> Moves { get; } = [];

        public List<int> Sprays { get; } = [];

        public Vector3d Forward => new(0.0, 1.0, 0.0);

        public bool Alive => true;

        public SearchGraph? SearchGraph => Graph;

        public bool CanBeTakenOver => true;

        public bool Fighting { get; private set; }

        public bool CanSee(Vector3d eye, Vector3d target) => true;

        public void TakeOver() => Fighting = false;

        public void HandBack() => Fighting = false;

        public void MoveTo(Vector3d point, bool run)
        {
            Moves.Add((point, run));
            if (Walks)
            {
                (_goal, Arrived) = (point, false);
            }
        }

        public void LookAt(Vector3d point, float seconds)
        {
        }

        public void Engage(int humanId) => Fighting = true;

        public void Spray(int ticks) => Sprays.Add(ticks);

        public Vector3d? WhereIs(int humanId) => Hidden;

        public int NextRandom(int bound)
        {
            _random = (_random * 1103515245) + 12345;
            return ((_random >> 8) & 0x7FFF) % bound;
        }

        public void Step()
        {
            if (_goal is not { } to)
            {
                return;
            }

            double left = Vector3d.Distance(Feet, to);
            if (left <= WalkPerTick)
            {
                (Feet, _goal, Arrived) = (to, null, true);
                return;
            }

            Feet += (to - Feet) * (WalkPerTick / left);
        }
    }

    // A gun that drains a round on every tick the trigger is pulled.
    private sealed class Gun(int clip, WeaponCategory category) : IFireBursts
    {
        private readonly int _clip = clip;

        public int Ammo { get; private set; } = clip;

        public FireBurst Begin(in FireWeapon weapon, double distance) => new(6, 0.6f);

        public FireSituation Seen(int tick) => new(
            tick,
            TargetSeen: true,
            new Vector3d(0, 10 * Metre, 1.5 * Metre),
            10 * Metre,
            Peripheral: false,
            tick,
            new FireWeapon(Ammo, _clip, BurstSize: _clip, category),
            FriendInLine: false,
            AccurateSlot: true,
            AccuracyScale: 1f);

        public void Spend(in FireOrder order) => Ammo -= order.Action == FireAction.Fire && Ammo > 0 ? 1 : 0;
    }
}
