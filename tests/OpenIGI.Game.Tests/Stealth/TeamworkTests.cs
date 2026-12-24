using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Ai;
using OpenIGI.Game.Ai.Stealth;
using OpenIGI.Game.Animation;
using Xunit;

namespace OpenIGI.Game.Tests.Stealth;

/// <summary>
/// Guards working together: a friend's fight joined where the intruder was, never at the friend; the guard nearest a thing going
/// to look and the next nearest helping him; one guard sent to check where a lost enemy was while the rest hold; cover taken
/// when hit on the move, and fought from -- over it or round it; and a guard pinned down covered by a friend.
/// </summary>
public sealed class TeamworkTests
{
    private const double Metre = StealthTuning.Metre;
    private const int Player = -1;

    /// <summary>A friend opening fire brings a guard to where the base knows the intruder to be -- not to the friend.</summary>
    [Fact]
    public void A_friend_opening_fire_brings_others_to_where_the_intruder_was_not_to_him()
    {
        StealthDirector director = new(new StealthTuning());
        (GuardMind fighter, _) = Enlist(director, 1, At(0, 0));
        (GuardMind listener, _) = Enlist(director, 2, At(30, 0));
        int tick = Run(director, 1, 5);
        fighter.Hear(new StealthStimulus(StealthStimulusKind.Damage, At(0, 20), Player), tick);

        // The fighter has called it, and the base knows where.
        tick = Run(director, tick, tick + director.Tuning.DetectionPassTicks + director.Tuning.CallHeardTicks + 3);

        listener.Hear(new StealthStimulus(StealthStimulusKind.FriendFiring, At(0, 0), fighter.Agent.Id), tick);

        Assert.Equal(StealthTier.Searching, listener.Tier);
        Assert.Equal(At(0, 20), listener.Focus);
        Assert.Equal(Player, listener.SearchSubject);
        Assert.Equal(Player, director.LastIntruder);
        Assert.True(director.TryLastKnown(Player, out Vector3d known, out _));
        Assert.Equal(At(0, 20), known);
    }

    /// <summary>Fire from a friend who fights nobody -- the level's own shooting -- is nothing to a guard, and no intruder to the base.</summary>
    [Fact]
    public void Fire_from_a_friend_who_is_not_fighting_is_nothing()
    {
        StealthDirector director = new(new StealthTuning());
        (GuardMind shooter, _) = Enlist(director, 1, At(0, 0));
        (GuardMind listener, _) = Enlist(director, 2, At(30, 0));
        int tick = Run(director, 1, 5);

        listener.Hear(new StealthStimulus(StealthStimulusKind.FriendFiring, At(0, 0), shooter.Agent.Id), tick);

        Assert.Equal(StealthTier.Unaware, listener.Tier);
        Assert.Equal(StealthDirector.NoIntruder, director.LastIntruder);
        Assert.False(director.TryLastKnown(shooter.Agent.Id, out _, out _));
    }

    /// <summary>A call for help sends a guard to where the intruder was, and leaves what the base knows of him where it was.</summary>
    [Fact]
    public void A_call_for_help_does_not_move_where_the_intruder_was_known()
    {
        StealthDirector director = new(new StealthTuning());
        (GuardMind fighter, _) = Enlist(director, 1, At(0, 0));
        (GuardMind called, _) = Enlist(director, 2, At(40, 0));
        int tick = Run(director, 1, 5);
        fighter.Hear(new StealthStimulus(StealthStimulusKind.Damage, At(0, 20), Player), tick);

        // Before the fighter has called it there is no call to hear; after, the base knows where.
        called.Hear(new StealthStimulus(StealthStimulusKind.Alert, At(0, 0), fighter.Agent.Id), tick);
        Assert.Equal(StealthTier.Unaware, called.Tier);
        tick = Run(director, tick, tick + director.Tuning.DetectionPassTicks + director.Tuning.CallHeardTicks + 3);

        // The call comes from the caller, where he stands.
        called.Hear(new StealthStimulus(StealthStimulusKind.Alert, At(0, 0), fighter.Agent.Id), tick);

        Assert.Equal(StealthTier.Searching, called.Tier);
        Assert.Equal(At(0, 20), called.Focus);
        Assert.True(director.TryLastKnown(Player, out Vector3d known, out _));
        Assert.Equal(At(0, 20), known);
    }

    /// <summary>
    /// A noise heard by a guard twenty metres off sends the guard nearest it to look, and calls the next nearest to help him; the
    /// guard who heard it carries on.
    /// </summary>
    [Fact]
    public void The_guard_nearest_a_noise_goes_and_the_next_nearest_is_called_to_help()
    {
        StealthDirector director = new(new StealthTuning());
        (GuardMind heard, _) = Enlist(director, 1, At(0, 0));
        (GuardMind nearest, _) = Enlist(director, 2, At(3, 18));
        (GuardMind next, Mate helper) = Enlist(director, 3, At(8, 12));
        (GuardMind far, _) = Enlist(director, 4, At(60, 0));
        int tick = Run(director, 1, 5);

        heard.Hear(new StealthStimulus(StealthStimulusKind.Noise, At(0, 20), Player), tick);

        Assert.Equal(StealthTier.Unaware, heard.Tier);
        Assert.Equal(StealthTier.Suspicious, nearest.Tier);
        Assert.Equal("sent to look", nearest.Reason);
        Assert.Equal(StealthStep.Assist, next.Step);
        Assert.Same(nearest, next.Assisting);
        Assert.Equal(StealthTier.Unaware, far.Tier);

        // Over seven metres from his friend, he walks over to him first.
        Run(director, tick, tick + 1);
        Assert.Equal(1, helper.Moves);
    }

    /// <summary>A noise already being looked into is left to the guard looking: nobody else goes, nor is called.</summary>
    [Fact]
    public void A_noise_already_looked_into_is_left_to_the_one_looking()
    {
        StealthDirector director = new(new StealthTuning());
        (GuardMind first, _) = Enlist(director, 1, At(0, 0));
        (GuardMind second, _) = Enlist(director, 2, At(40, 0));
        int tick = Run(director, 1, 5);
        first.Hear(new StealthStimulus(StealthStimulusKind.Noise, At(0, 10), Player), tick);

        second.Hear(new StealthStimulus(StealthStimulusKind.Noise, At(1, 11), Player), tick + 1);

        Assert.Equal(StealthTier.Suspicious, first.Tier);
        Assert.Equal(StealthTier.Unaware, second.Tier);
    }

    /// <summary>Nobody near enough a noise to send, the guard who heard it goes himself.</summary>
    [Fact]
    public void A_noise_with_nobody_near_it_is_seen_to_by_the_guard_who_heard_it()
    {
        StealthDirector director = new(new StealthTuning());
        (GuardMind heard, _) = Enlist(director, 1, At(0, 0));
        int tick = Run(director, 1, 5);

        heard.Hear(new StealthStimulus(StealthStimulusKind.Noise, At(0, 45), Player), tick);

        Assert.Equal(StealthTier.Suspicious, heard.Tier);
    }

    /// <summary>The friend he helps finds nothing and gives up: so does he.</summary>
    [Fact]
    public void A_helper_gives_up_when_his_friend_does()
    {
        StealthDirector director = new(new StealthTuning());
        (GuardMind looking, _) = Enlist(director, 1, At(0, 0));
        (GuardMind helping, _) = Enlist(director, 2, At(8, 0));
        int tick = Run(director, 1, 5);
        looking.Hear(new StealthStimulus(StealthStimulusKind.Noise, At(0, 10), Player), tick);
        Assert.Same(looking, helping.Assisting);

        for (int end = tick + 900; tick < end && looking.Tier != StealthTier.Unaware;)
        {
            tick = Run(director, tick, tick + 1);
        }

        Run(director, tick, tick + 2);
        Assert.Equal(StealthTier.Unaware, looking.Tier);
        Assert.Equal(StealthTier.Unaware, helping.Tier);
        Assert.Equal("his friend found nothing", helping.Reason);
    }

    /// <summary>The friend he helps goes quiet: he waits five seconds, then goes looking where the friend went.</summary>
    [Fact]
    public void A_helper_whose_friend_goes_quiet_waits_then_goes_to_look()
    {
        StealthDirector director = new(new StealthTuning());
        (GuardMind looking, Mate looker) = Enlist(director, 1, At(0, 0));
        (GuardMind helping, _) = Enlist(director, 2, At(8, 0));
        int tick = Run(director, 1, 5);
        looking.Hear(new StealthStimulus(StealthStimulusKind.Noise, At(0, 10), Player), tick);
        tick = Run(director, tick, tick + 10);

        looker.Alive = false;
        tick = Run(director, tick, tick + director.Tuning.ReportInTicks - 2);
        Assert.Equal(StealthStep.Assist, helping.Step);

        Run(director, tick, tick + 4);
        Assert.Equal(StealthTier.Searching, helping.Tier);
        Assert.Equal("his friend did not answer", helping.Reason);
        Assert.Equal(At(0, 10), helping.Focus);
    }

    /// <summary>
    /// A fight loses its enemy: the leader -- the guard nearest where the enemy was -- holds and watches the place, the guard
    /// nearest the leader goes to check it, and the rest hold too; once he has been and looked, the others search.
    /// </summary>
    [Fact]
    public void Losing_the_enemy_sends_the_one_nearest_the_leader_to_check_while_the_rest_hold()
    {
        StealthDirector director = new(new StealthTuning());
        (GuardMind leader, _) = Enlist(director, 1, At(0, 20));
        (GuardMind sent, _) = Enlist(director, 2, At(5, 18));
        (GuardMind third, _) = Enlist(director, 3, At(-15, 10));
        int tick = Run(director, 1, 3);
        foreach (GuardMind mind in director.Minds)
        {
            mind.Hear(new StealthStimulus(StealthStimulusKind.Damage, At(0, 30), Player), tick);
        }

        for (int end = tick + director.Tuning.LostContactTicks + 30; tick < end && sent.Tier == StealthTier.Combat;)
        {
            tick = Run(director, tick, tick + 1);
        }

        Assert.Equal(StealthStep.Hold, leader.Step);
        Assert.Equal(StealthStep.Hold, third.Step);
        Assert.True(sent.Rallying, $"{sent.Tier} {sent.Step} {sent.Reason}");
        Assert.Equal(At(0, 30), sent.Focus);

        // He has been and looked about: the rest are released to search.
        for (int end = tick + 300; tick < end && leader.Step == StealthStep.Hold;)
        {
            tick = Run(director, tick, tick + 1);
        }

        Assert.False(sent.Rallying);
        Assert.NotEqual(StealthStep.Hold, leader.Step);
        Assert.Equal(StealthTier.Searching, leader.Tier);
    }

    /// <summary>A late squad order takes effect on the recipient's own tick unless he has regained sight.</summary>
    /// <param name="regained">Whether he sees his opponent again before he can act on the order.</param>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ALateSearchOrderWaitsForTheGuardsOwnTurn(bool regained)
    {
        StealthDirector director = new(new StealthTuning());
        (GuardMind mind, Mate guard) = Enlist(director, 1, At(0, 0));
        Vector3d enemy = At(0, 15);
        mind.Hear(new StealthStimulus(StealthStimulusKind.Damage, enemy, Player), 1);
        Run(director, 1, 3);

        mind.SendToCheck(Player, enemy, 2);
        Assert.True(guard.Fighting);
        Assert.Equal(StealthTier.Combat, mind.Tier);

        director.BeginTick(3);
        if (regained)
        {
            mind.Observe(new StealthSighting(Player, enemy, 15 * Metre, SightZone.Primary, 40 * Metre, 1f, Alive: true), 3);
        }

        mind.Think(3);
        Assert.Equal(regained, guard.Fighting);
        Assert.Equal(!regained, mind.Charging);
    }

    /// <summary>Hit on the move, a guard makes for the cover near him: the low wall between him and whoever shot him.</summary>
    [Fact]
    public void Hit_on_the_move_he_makes_for_cover()
    {
        (StealthDirector director, GuardMind mind, Mate guard) = Walled();
        int tick = Run(director, 1, 3);
        mind.Hear(new StealthStimulus(StealthStimulusKind.Damage, At(0, 15), Player), tick);
        guard.Moving = true;
        mind.Hear(new StealthStimulus(StealthStimulusKind.Damage, At(0, 15), Player), tick + 1);
        guard.Moving = false;

        Run(director, tick + 1, tick + 3);

        Assert.True(mind.HasMoveGoal, mind.Reason);
        Assert.Equal(At(10, 0), mind.MoveGoal);
        Assert.Equal("taking cover", mind.Reason);
    }

    /// <summary>Hit standing still, he stays and fights from where he is.</summary>
    [Fact]
    public void Hit_standing_still_he_does_not_run_for_cover()
    {
        (StealthDirector director, GuardMind mind, _) = Walled();
        int tick = Run(director, 1, 3);
        mind.Hear(new StealthStimulus(StealthStimulusKind.Damage, At(0, 15), Player), tick);
        mind.Hear(new StealthStimulus(StealthStimulusKind.Damage, At(0, 15), Player), tick + 1);

        Run(director, tick + 1, tick + 3);

        Assert.NotEqual("taking cover", mind.Reason);
    }

    /// <summary>Under fire with a clear shot, he finishes his opening burst before breaking for the wall.</summary>
    [Fact]
    public void ReturnFirePrecedesAnOptionalCoverRun()
    {
        (StealthDirector director, GuardMind mind, Mate guard) = Covered(At(0, 0), Wall(8, 12, 1, 1.2));
        guard.BetweenBursts = false;
        Engage(director, mind, At(0, 15), ticks: 40);
        Assert.False(mind.HasMoveGoal);
        Assert.Empty(guard.Path);

        guard.BetweenBursts = true;
        Run(director, 43, 44);
        Assert.True(mind.HasMoveGoal);
        Assert.Equal(At(10, 0), mind.MoveGoal);
    }

    /// <summary>A teammate crossing his sights gets time to pass. If blocked he takes one step to a clear line and stops as soon as it clears.</summary>
    [Fact]
    public void ABlockedShooterLooksForAClearLineAndStopsWhenItOpens()
    {
        (StealthDirector director, GuardMind mind, Mate guard) = Covered(At(0, 0), static (_, _) => true);
        (_, Mate friend) = Enlist(director, 2, At(0, 5));
        guard.FireBlocked = true;
        guard.BetweenBursts = false;
        Engage(director, mind, At(0, 15), director.Tuning.BlockedShotTicks);
        Assert.False(guard.Moving);

        int tick = 3 + director.Tuning.BlockedShotTicks;
        Run(director, tick, tick + 1);
        Assert.True(mind.HasMoveGoal);
        Assert.Equal(At(5, 0), mind.MoveGoal);

        friend.Feet = At(10, 5);
        guard.FireBlocked = false;
        Run(director, tick + 1, tick + 2);
        Assert.False(guard.Moving);
        Assert.False(mind.HasMoveGoal);
        Assert.True(guard.Fighting);
    }

    /// <summary>A blocked route cannot keep a lost enemy in combat forever.</summary>
    [Fact]
    public void AStalledCombatRouteGivesWayToSearch()
    {
        (StealthDirector director, GuardMind mind, Mate guard) = Covered(At(0, 0), Wall(8, 12, 1, 1.2));
        Engage(director, mind, At(0, 15), ticks: 4);
        Assert.True(guard.Moving);
        int tick = Run(director, 7, 7 + director.Tuning.RouteStallTicks);
        Assert.False(guard.Moving);
        Assert.False(mind.HasMoveGoal);
        Run(director, tick, tick + director.Tuning.LostContactTicks + director.Tuning.RouteStallTicks + 10);
        Assert.Equal(StealthTier.Searching, mind.Tier);
    }

    /// <summary>After taking fire in the open, a guard can take the low wall ten metres east and shoot over it.</summary>
    [Fact]
    public void Fighting_in_the_open_he_goes_to_cover_he_can_fire_from()
    {
        (StealthDirector director, GuardMind mind, _) = Covered(At(0, 0), Wall(8, 12, 1, 1.2));

        Engage(director, mind, At(0, 15), ticks: 4);

        Assert.Equal(StealthTier.Combat, mind.Tier);
        Assert.True(mind.HasMoveGoal, mind.Reason);
        Assert.Equal(At(10, 0), mind.MoveGoal);
        Assert.Equal("taking cover", mind.Reason);
    }

    /// <summary>Fighting from cover already, he stays where he is.</summary>
    [Fact]
    public void Fighting_from_cover_he_stays()
    {
        (StealthDirector director, GuardMind mind, _) = Covered(At(10, 0), Wall(8, 12, 1, 1.2));

        Engage(director, mind, At(0, 15), ticks: 30);

        Assert.False(mind.HasMoveGoal, mind.Reason);
        Assert.NotEqual("taking cover", mind.Reason);
    }

    /// <summary>
    /// With only a wall near him he could not fire over, he does not hide behind it: he stays and fights from where he is, and
    /// weighs his spot once, not every tick.
    /// </summary>
    [Fact]
    public void Fighting_with_no_cover_to_fire_from_he_stays_and_fights()
    {
        (StealthDirector director, GuardMind mind, Mate guard) = Covered(At(0, 0), Wall(8, 12, 1, 2.0));

        Engage(director, mind, At(0, 15), ticks: 60);

        Assert.False(mind.HasMoveGoal, mind.Reason);
        Assert.Empty(guard.Path);
        Assert.Equal(StealthTier.Combat, mind.Tier);
    }

    /// <summary>Closing in, a guard takes only cover nearer the enemy, by a fifth, than he is, and no farther off than the enemy.</summary>
    [Fact]
    public void Closing_in_he_takes_only_cover_nearer_the_enemy()
    {
        Func<Vector3d, Vector3d, bool> both = Wall(8, 12, 1, 1.2);
        Func<Vector3d, Vector3d, bool> near = Wall(3, 7, 6, 1.2);
        (StealthDirector director, GuardMind mind, _) = Covered(At(0, 0), (a, b) => both(a, b) && near(a, b));
        (StealthDirector farOnly, GuardMind alone, _) = Covered(At(0, 0), both);
        SearchGraph graph = mind.Agent.SearchGraph!;
        director.BeginTick(1);
        farOnly.BeginTick(1);

        int closer = director.ChooseCover(mind, At(0, 15), CoverNeed.Advancing, out bool felt);
        int none = farOnly.ChooseCover(alone, At(0, 15), CoverNeed.Advancing, out bool feltToo);

        Assert.True(felt && feltToo);
        Assert.Equal(At(5, 5), graph.Position(closer));
        Assert.Equal(-1, none);
        Assert.Equal(At(10, 0), graph.Position(farOnly.ChooseCover(alone, At(0, 15), CoverNeed.Engaged, out _)));
    }

    /// <summary>Behind low cover he can see the enemy over standing, he fights from it crouched, and rises to look over it.</summary>
    [Fact]
    public void Behind_low_cover_he_fights_crouched_over_it()
    {
        (StealthDirector director, GuardMind mind, _) = Covered(At(10, 0), Wall(8, 12, 1, 1.2));

        Engage(director, mind, At(0, 15), ticks: 4);

        Assert.False(mind.HasMoveGoal, mind.Reason);
        Assert.Equal(PeekKind.Over, mind.Peek.Kind);
        Assert.Equal(PeekStance.In, mind.Peek.Stance);
    }

    /// <summary>
    /// Behind low cover, with the enemy strafing to and fro a few metres off its edge, he keeps to it: he does not stand up out
    /// of it each time the enemy crosses one of the ways round his spot it is felt in, and get down behind it again the next tick.
    /// </summary>
    [Fact]
    public void Behind_low_cover_he_keeps_to_it_as_the_enemy_strafes_about()
    {
        // A wall a metre north of him, ending short of his north-east: felt from his spot as cover that way, and none the next.
        (StealthDirector director, GuardMind mind, _) = Covered(At(10, 0), Wall(9, 10.8, 1, 1.2));
        int tick = Run(director, 1, 3);
        mind.Hear(new StealthStimulus(StealthStimulusKind.Damage, At(15, 15), Player), tick);

        int downs = 0, stood = 0, since = -1;
        System.Text.StringBuilder log = new();
        for (int i = 0; i < 300; i++, tick++)
        {
            // Two metres to and fro, a second each way, across the line between his north and his north-east.
            double phase = (i % 60) / 30.0;
            Vector3d enemy = At(15.0 + (phase <= 1.0 ? phase : 2.0 - phase) * 2.0, 15);
            director.BeginTick(tick);
            mind.Observe(new StealthSighting(Player, enemy, Vector3d.Distance(mind.Agent.Feet, enemy), SightZone.Primary, 40 * Metre, 1f, Alive: true), tick);
            mind.Think(tick);

            if (mind.Peek.Kind == PeekKind.None)
            {
                stood++;
            }

            if (mind.Peek.Kind != PeekKind.None && mind.Peek.Stance == PeekStance.In && mind.Peek.StanceTick != since)
            {
                downs++;
                log.Append(System.Globalization.CultureInfo.InvariantCulture, $" t{tick}");
            }

            since = mind.Peek.StanceTick;
        }

        Assert.True(downs <= 1, $"he got down behind his cover {downs} times, at{log}; out of it {stood} ticks");
        Assert.Equal(0, stood);
    }

    /// <summary>Behind a wall he cannot see past standing, he fights from it leaning out round the edge he can see past.</summary>
    [Fact]
    public void Behind_a_wall_he_leans_out_round_its_edge()
    {
        (StealthDirector director, GuardMind mind, _) = Covered(At(10, 0), EdgeWall);

        Engage(director, mind, At(10, 15), ticks: 4);

        Assert.False(mind.HasMoveGoal, mind.Reason);
        Assert.Equal(PeekKind.Left, mind.Peek.Kind);
    }

    /// <summary>Fighting in the open, a wall he can lean out of counts as cover he can fight from: he goes to it.</summary>
    [Fact]
    public void Fighting_in_the_open_he_takes_cover_he_can_lean_out_of()
    {
        (StealthDirector director, GuardMind mind, _) = Covered(At(0, 0), EdgeWall);

        Engage(director, mind, At(10, 15), ticks: 4);

        Assert.True(mind.HasMoveGoal, mind.Reason);
        Assert.Equal(At(10, 0), mind.MoveGoal);
        Assert.Equal(PeekKind.None, mind.Peek.Kind);
    }

    /// <summary>
    /// Hit in cover, a guard is pinned down: he stays behind it while the friend nearest him, fighting from cover too, looks out
    /// for three seconds to draw the fire; then he looks out for a second and a half; then both get back behind cover.
    /// </summary>
    [Fact]
    public void Pinned_down_in_cover_a_friend_draws_the_fire_then_he_fires_back()
    {
        Func<Vector3d, Vector3d, bool> west = Wall(8, 12, 1, 1.2), east = Wall(18, 22, 1, 1.2);
        StealthDirector director = new(new StealthTuning { TacticalRaysPerTick = 1000 });
        SearchGraph field = Field(5, 5.0);
        (GuardMind down, _) = Enlist(director, 1, At(10, 0), field, (a, b) => west(a, b) && east(a, b));
        (GuardMind friend, _) = Enlist(director, 2, At(20, 0), field, (a, b) => west(a, b) && east(a, b));
        Vector3d enemy = At(15, 15);
        int tick = Fight(director, enemy, 200, down, friend);
        Assert.True(down.Peek.InCover && friend.Peek.InCover);

        down.Hear(new StealthStimulus(StealthStimulusKind.Damage, enemy, Player), tick);
        int start = tick + 1;
        director.BeginTick(start);

        Assert.Equal((PeekStance.In, true, "pinned down"), (down.Peek.Stance, down.Peek.Held(start), down.Reason));
        Assert.Equal((PeekStance.Out, true, "drawing his fire"), (friend.Peek.Stance, friend.Peek.Held(start), friend.Reason));

        int answer = start + director.Tuning.CoveringFireTicks;
        Fight(director, enemy, answer - start, down, friend, from: start);
        director.BeginTick(answer);
        Assert.Equal((PeekStance.Out, true), (down.Peek.Stance, down.Peek.Held(answer)));

        int end = answer + director.Tuning.PinnedFireTicks;
        Fight(director, enemy, end - answer, down, friend, from: answer);
        director.BeginTick(end);
        Assert.Equal((PeekStance.In, false), (down.Peek.Stance, down.Peek.Held(end)));
        Assert.Equal((PeekStance.In, false), (friend.Peek.Stance, friend.Peek.Held(end)));
    }

    /// <summary>Put down by fire in cover, with no round in him, he is pinned down all the same, and his friend draws the fire.</summary>
    [Fact]
    public void Kept_down_by_fire_in_cover_he_is_pinned_down_with_no_hit()
    {
        Func<Vector3d, Vector3d, bool> west = Wall(8, 12, 1, 1.2), east = Wall(18, 22, 1, 1.2);
        StealthDirector director = new(new StealthTuning { TacticalRaysPerTick = 1000 });
        SearchGraph field = Field(5, 5.0);
        (GuardMind down, _) = Enlist(director, 1, At(10, 0), field, (a, b) => west(a, b) && east(a, b));
        (GuardMind friend, _) = Enlist(director, 2, At(20, 0), field, (a, b) => west(a, b) && east(a, b));
        Vector3d enemy = At(15, 15);
        int tick = Fight(director, enemy, 200, down, friend);
        int hit = down.LastHitTick;

        for (int round = 0; round < director.Tuning.SuppressedByRounds; round++)
        {
            down.Hear(new StealthStimulus(StealthStimulusKind.NearMiss, enemy, Player, What: HeardEvent.RoundPast), tick + round);
        }

        int start = tick + director.Tuning.SuppressedByRounds;
        director.BeginTick(start);

        Assert.Equal(hit, down.LastHitTick);
        Assert.True(down.SuppressedAt(start));
        Assert.Equal((PeekStance.In, true, "pinned down"), (down.Peek.Stance, down.Peek.Held(start), down.Reason));
        Assert.Equal((PeekStance.Out, true, "drawing his fire"), (friend.Peek.Stance, friend.Peek.Held(start), friend.Reason));
    }

    /// <summary>Hit in cover with no friend fighting from cover near him, he fights on as he was: nothing holds him in.</summary>
    [Fact]
    public void Pinned_down_alone_he_fights_on()
    {
        (StealthDirector director, GuardMind mind, _) = Covered(At(10, 0), Wall(8, 12, 1, 1.2));

        Engage(director, mind, At(0, 15), ticks: 4);
        director.BeginTick(7);

        Assert.True(mind.Peek.InCover);
        Assert.False(mind.Peek.Held(7));
    }

    // A wall two metres high a metre north of the node ten metres east, whose west edge stands just east of that node's line north:
    // from the node a man sees north past it leaning out to his left, and not standing or leaning right.
    private static Func<Vector3d, Vector3d, bool> EdgeWall => Wall(9.8, 14, 1, 2.0);

    // Shot at by the enemy, guards see him, each tick for a while from a tick on; returns the tick after the last.
    private static int Fight(StealthDirector director, Vector3d enemy, int ticks, GuardMind first, GuardMind second, int from = -1)
    {
        int tick = from;
        if (from < 0)
        {
            tick = Run(director, 1, 3);
            first.Hear(new StealthStimulus(StealthStimulusKind.Damage, enemy, Player), tick);
            second.Hear(new StealthStimulus(StealthStimulusKind.Damage, enemy, Player), tick);
        }

        for (int end = tick + ticks; tick < end; tick++)
        {
            director.BeginTick(tick);
            foreach (GuardMind mind in (ReadOnlySpan<GuardMind>)[first, second])
            {
                double distance = Vector3d.Distance(mind.Agent.Feet, enemy);
                mind.Observe(new StealthSighting(Player, enemy, distance, SightZone.Primary, 40 * Metre, 1f, Alive: true), tick);
                mind.Think(tick);
            }
        }

        return tick;
    }

    // A guard on the open square of nodes, at a spot, with what blocks sight.
    private static (StealthDirector Director, GuardMind Mind, Mate Guard) Covered(Vector3d at, Func<Vector3d, Vector3d, bool> sight)
    {
        StealthDirector director = new(new StealthTuning { TacticalRaysPerTick = 1000 });
        (GuardMind mind, Mate guard) = Enlist(director, 1, at, Field(5, 5.0), sight);
        return (director, mind, guard);
    }

    // Shot at by the enemy, a guard sees him, each tick for a while: a fight in which he has him in sight.
    private static void Engage(StealthDirector director, GuardMind mind, Vector3d enemy, int ticks)
    {
        int tick = Run(director, 1, 3);
        mind.Hear(new StealthStimulus(StealthStimulusKind.Damage, enemy, Player), tick);
        for (int end = tick + ticks; tick < end; tick++)
        {
            director.BeginTick(tick);
            double distance = Vector3d.Distance(mind.Agent.Feet, enemy);
            mind.Observe(new StealthSighting(Player, enemy, distance, SightZone.Primary, 40 * Metre, 1f, Alive: true), tick);
            mind.Think(tick);
        }
    }

    // A wall along a line of constant y from one x to another, standing to a height, in metres: what crosses it lower is blocked.
    private static Func<Vector3d, Vector3d, bool> Wall(double fromX, double toX, double y, double height) => (a, b) =>
    {
        double wallY = y * Metre;
        if ((a.Y - wallY) * (b.Y - wallY) >= 0.0)
        {
            return true;
        }

        double t = (wallY - a.Y) / (b.Y - a.Y);
        double x = a.X + ((b.X - a.X) * t);
        double z = a.Z + ((b.Z - a.Z) * t);
        return x < fromX * Metre || x > toX * Metre || z > height * Metre;
    };

    // A guard on an open square of nodes, with a wall two metres high a metre north of the node ten metres east of him.
    private static (StealthDirector Director, GuardMind Mind, Mate Guard) Walled() => Covered(At(0, 0), Wall(8, 12, 1, 2.0));

    private static (GuardMind Mind, Mate Guard) Enlist(
        StealthDirector director, int id, Vector3d at, SearchGraph? graph = null, Func<Vector3d, Vector3d, bool>? sight = null)
    {
        Mate guard = new(id, at, graph, sight);
        return (director.Enlist(guard), guard);
    }

    // Ticks the base and every living mind from one tick up to another, and returns the last.
    private static int Run(StealthDirector director, int from, int to)
    {
        int tick = from;
        for (; tick < to; tick++)
        {
            director.BeginTick(tick);
            foreach (GuardMind mind in director.Minds)
            {
                if (mind.Agent.Alive)
                {
                    mind.Think(tick);
                }
            }
        }

        return tick;
    }

    private static Vector3d At(double x, double y) => new(x * Metre, y * Metre, 0.0);

    // An open square of nodes, side by side and linked to their neighbours.
    private static SearchGraph Field(int side, double spacing)
    {
        List<GraphNode> nodes = [];
        List<GraphLink> links = [];
        for (int x = 0; x < side; x++)
        {
            for (int y = 0; y < side; y++)
            {
                nodes.Add(new GraphNode((x * side) + y, At(x * spacing, y * spacing), 0f, 1f, -1, string.Empty, GraphNodeCriteria.None));
                if (y + 1 < side)
                {
                    links.Add(new GraphLink((x * side) + y, (x * side) + y + 1, 0));
                }

                if (x + 1 < side)
                {
                    links.Add(new GraphLink((x * side) + y, ((x + 1) * side) + y, 0));
                }
            }
        }

        return new SearchGraph(nodes, links);
    }

    // A guard who stays where he is put, and records what he is told: where he is sent, where he looks, the way he is given.
    private sealed class Mate(int id, Vector3d feet, SearchGraph? graph, Func<Vector3d, Vector3d, bool>? sight) : IStealthAgent
    {
        private int _random = id + 3;

        public int Id { get; } = id;

        public Vector3d Feet { get; set; } = feet;

        public bool Alive { get; set; } = true;

        public Vector3d Forward => new(0.0, 1.0, 0.0);

        public SearchGraph? SearchGraph => graph;

        public bool CanBeTakenOver => true;

        public bool Fighting { get; private set; }

        public bool Arrived => true;

        public int Moves { get; private set; }

        public Vector3d LookedAt { get; private set; }

        public int[] Path { get; private set; } = [];

        public bool Moving { get; set; }

        public bool BetweenBursts { get; set; } = true;

        public bool FireBlocked { get; set; }

        public void StopPath() => Moving = false;

        public bool CanSee(Vector3d eye, Vector3d target) => sight?.Invoke(eye, target) ?? true;

        public bool FollowPath(ReadOnlySpan<int> nodeIds)
        {
            Path = nodeIds.ToArray();
            Moving = true;
            return true;
        }

        public void TakeOver() => Fighting = false;

        public void HandBack() => Fighting = false;

        public void MoveTo(Vector3d point, bool run) => Moves++;

        public void LookAt(Vector3d point, float seconds) => LookedAt = point;

        public void Engage(int humanId) => Fighting = true;

        public int NextRandom(int bound)
        {
            _random = (_random * 31) + 11;
            return (_random & 0x7FFF) % bound;
        }
    }
}
