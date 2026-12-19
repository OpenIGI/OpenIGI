using OpenIGI.Core.Numerics;
using OpenIGI.Game.Ai.Stealth;
using Xunit;

namespace OpenIGI.Game.Tests.Stealth;

/// <summary>
/// What gets about among guards: an enemy one of them makes out is his alone until he has called it, a friend hit by a round is
/// searched for by those who see it, and one who goes down is gone to by those who hear him fall.
/// </summary>
public sealed class WitnessTests
{
    private const double Metre = StealthTuning.Metre;
    private const int Player = -1;
    private static readonly StealthTuning Tuning = new();

    /// <summary>
    /// A guard who makes out an enemy fights at once, but the base has no alarm and knows of nobody; a second and a half on he
    /// calls it, and half a second after that the alarm is up, the base knows where, and a friend who sees him from twenty metres
    /// comes -- one who does not see him, and one of another base, stay as they were.
    /// </summary>
    [Fact]
    public void WhatHeMakesOutIsHisAloneUntilHeHasCalledItAndThoseWhoSeeHimCome()
    {
        StealthDirector director = new(Tuning);
        Post finder = new(1, At(0, 0));
        Post sees = new(2, At(20, 0)) { Sees = true };
        Post blind = new(3, At(-20, 0));
        Post stranger = new(4, At(0, -20)) { Sees = true, Base = 9 };
        GuardMind mind = director.Enlist(finder);
        GuardMind friend = director.Enlist(sees);
        GuardMind behindAWall = director.Enlist(blind);
        GuardMind another = director.Enlist(stranger);

        int found = Detect(director, mind);
        Assert.True(mind.KeepsItToHimself);
        Assert.Equal(BaseAlert.Calm, director.Alert);
        Assert.False(director.TryLastKnown(Player, out _, out _));
        Assert.Empty(finder.Said);

        // His call, a second and a half on: nobody knows yet.
        int tick = Watch(director, mind, found + 1, found + Tuning.DetectionPassTicks + 2);
        Assert.Equal([Bark.Detected], finder.Said);
        Assert.True(mind.KeepsItToHimself);
        Assert.Equal(BaseAlert.Calm, director.Alert);
        Assert.Equal(StealthTier.Unaware, friend.Tier);

        // Heard, half a second after.
        Watch(director, mind, tick, found + Tuning.DetectionPassTicks + Tuning.CallHeardTicks + 2);
        Assert.False(mind.KeepsItToHimself);
        Assert.Equal(BaseAlert.Alarm, director.Alert);
        Assert.True(director.TryLastKnown(Player, out _, out _));
        Assert.Equal(StealthTier.Searching, friend.Tier);
        Assert.Equal(StealthTier.Unaware, behindAWall.Tier);
        Assert.Equal(StealthTier.Unaware, another.Tier);
    }

    /// <summary>Put down before he has called, he told nobody: the base stays calm and knows of no one.</summary>
    [Fact]
    public void PutDownBeforeHeCallsHeHasToldNobody()
    {
        StealthDirector director = new(Tuning);
        Post finder = new(1, At(0, 0));
        Post far = new(2, At(60, 0)) { Sees = true };
        GuardMind mind = director.Enlist(finder);
        GuardMind friend = director.Enlist(far);

        int found = Detect(director, mind);
        int tick = Watch(director, mind, found + 1, found + 20);
        finder.Alive = false;
        Watch(director, mind, tick, found + 300);

        Assert.Empty(finder.Said);
        Assert.Equal(BaseAlert.Calm, director.Alert);
        Assert.False(director.TryLastKnown(Player, out _, out _));
        Assert.Equal(StealthTier.Unaware, friend.Tier);
    }

    /// <summary>With the alarm up already there is nothing to keep back: the base knows where at once.</summary>
    [Fact]
    public void WithTheAlarmUpTheBaseKnowsAtOnce()
    {
        StealthDirector director = new(Tuning);
        GuardMind mind = director.Enlist(new Post(1, At(0, 0)));
        director.BeginTick(0);
        director.Raise(BaseAlert.Alarm);

        Detect(director, mind);

        Assert.False(mind.KeepsItToHimself);
        Assert.True(director.TryLastKnown(Player, out _, out _));
    }

    /// <summary>
    /// A round hits a guard: a friend six metres off who can see him searches toward where it came from, whichever way he faces
    /// short of his back; one fifteen metres off does so only looking that way; one who cannot see him does nothing of it.
    /// </summary>
    [Fact]
    public void AFriendHitBeforeTheirEyesSendsThoseWhoSeeItSearchingTowardTheShot()
    {
        StealthDirector director = new(Tuning);
        Post hit = new(1, At(0, 0));
        Post beside = new(2, At(6, -1)) { Sees = true, Forward = new Vector3d(-1, 0, 0) };
        Post back = new(3, At(0, -6)) { Sees = true, Forward = new Vector3d(0, -1, 0) };
        Post looking = new(4, At(0, -15)) { Sees = true };
        Post aside = new(5, At(15, 0)) { Sees = true };
        Post walled = new(6, At(-5, 0)) { Forward = new Vector3d(1, 0, 0) };
        GuardMind victim = director.Enlist(hit);
        GuardMind[] minds = [.. new[] { beside, back, looking, aside, walled }.Select(director.Enlist)];
        director.BeginTick(1);

        victim.Hear(new StealthStimulus(StealthStimulusKind.Damage, At(0, 40), Player), 1);

        Assert.Equal(StealthTier.Searching, minds[0].Tier);
        Assert.Equal(StealthTier.Unaware, minds[1].Tier);
        Assert.Equal(StealthTier.Searching, minds[2].Tier);
        Assert.Equal(StealthTier.Unaware, minds[3].Tier);
        Assert.Equal(StealthTier.Unaware, minds[4].Tier);
        Assert.Equal(BaseAlert.Alert, director.Alert);

        // They search some of the way to the shot, not at the shooter and not at their friend.
        Assert.Equal(Player, minds[0].SearchSubject);
        Assert.Equal(20 * Metre, minds[0].Focus.Y, 1.0);
        Assert.Equal("saw a friend shot", minds[2].Reason);
    }

    /// <summary>
    /// A guard shot dead out of a friend's sight, right by him: the friend hears him fall and goes to look, unless a shot has
    /// just filled his ears; one farther off hears nothing.
    /// </summary>
    [Fact]
    public void AFriendShotDeadRightByHimIsHeardToFall()
    {
        StealthDirector director = new(Tuning);
        Post shot = new(1, At(0, 0));
        Post near = new(2, At(4, 0));
        Post deafened = new(3, At(-4, 0));
        Post far = new(4, At(0, 8));
        GuardMind victim = director.Enlist(shot);
        GuardMind hears = director.Enlist(near);
        GuardMind deaf = director.Enlist(deafened);
        GuardMind tooFar = director.Enlist(far);
        int tick = Run(director, 1, 5);

        deaf.Hear(new StealthStimulus(StealthStimulusKind.Noise, At(0, 300), Player, What: HeardEvent.RoundStrike, Far: 1f), tick);
        StealthTier deafWas = deaf.Tier;
        string? deafWhy = deaf.Reason;
        victim.Hear(new StealthStimulus(StealthStimulusKind.Damage, At(0, 40), Player), tick);
        shot.Alive = false;
        Run(director, tick, tick + 2);

        Assert.Equal(StealthTier.Suspicious, hears.Tier);
        Assert.Equal("heard someone fall", hears.Reason);
        Assert.Equal((deafWas, deafWhy), (deaf.Tier, deaf.Reason));
        Assert.NotEqual("heard someone fall", tooFar.Reason);
    }

    /// <summary>
    /// A guard put down without a shot: a friend who looks on is left to find him as he finds any body; one at ease right by him
    /// who does not see it hears nothing, and one already searching does.
    /// </summary>
    [Fact]
    public void AFriendPutDownQuietlyIsHeardOnlyByOneSearching()
    {
        StealthDirector director = new(Tuning);
        Post down = new(1, At(0, 0));
        Post watcher = new(2, At(0, -10)) { Sees = true };
        Post atEase = new(3, At(3, 0));
        Post searcher = new(4, At(-3, 0));
        director.Enlist(down);
        GuardMind saw = director.Enlist(watcher);
        GuardMind easy = director.Enlist(atEase);
        GuardMind hunting = director.Enlist(searcher);
        int tick = Run(director, 1, 5);
        hunting.Hear(new StealthStimulus(StealthStimulusKind.Noise, At(-30, 0), Player, What: HeardEvent.FootstepClose), tick);
        Assert.Equal(StealthTier.Searching, hunting.Tier);
        tick = Run(director, tick, tick + 60);

        down.Alive = false;
        Run(director, tick, tick + 2);

        Assert.Equal(StealthTier.Unaware, saw.Tier);
        Assert.Equal(StealthTier.Unaware, easy.Tier);
        Assert.Equal("heard someone fall", hunting.Reason);
    }

    /// <summary>One who saw the round hit his friend tells the base of the body when the friend goes down: nobody need find it.</summary>
    [Fact]
    public void OneWhoSawTheRoundHitTellsTheBaseOfTheBody()
    {
        StealthDirector director = new(Tuning);
        Post shot = new(1, At(0, 0));
        Post watcher = new(2, At(0, -6)) { Sees = true };
        GuardMind victim = director.Enlist(shot);
        GuardMind saw = director.Enlist(watcher);
        int tick = Run(director, 1, 5);

        victim.Hear(new StealthStimulus(StealthStimulusKind.Damage, At(0, 40), Player), tick);
        shot.Alive = false;
        Run(director, tick, tick + 2);

        Assert.Equal("saw a friend shot", saw.Reason);
        Assert.Equal(BaseAlert.Alert, director.Alert);
        Assert.False(saw.FoundBody(1, shot.Feet, tick + 2));
    }

    // Has a guard see the player plain, five metres off, until he fights; the tick he took them on.
    private static int Detect(StealthDirector director, GuardMind mind)
    {
        for (int tick = 1; tick <= 300; tick++)
        {
            director.BeginTick(tick);
            mind.Observe(Seen(), tick);
            mind.Think(tick);
            if (mind.Tier == StealthTier.Combat)
            {
                return tick;
            }
        }

        throw new InvalidOperationException("he never made them out");
    }

    // Runs the base on, the guard still seeing the player.
    private static int Watch(StealthDirector director, GuardMind watcher, int from, int to)
    {
        int tick = from;
        for (; tick < to; tick++)
        {
            director.BeginTick(tick);
            foreach (GuardMind mind in director.Minds)
            {
                if (!mind.Agent.Alive)
                {
                    continue;
                }

                if (ReferenceEquals(mind, watcher))
                {
                    mind.Observe(Seen(), tick);
                }

                mind.Think(tick);
            }
        }

        return tick;
    }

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

    private static StealthSighting Seen() =>
        new(Player, new Vector3d(0, 5 * Metre, 0), 5 * Metre, SightZone.Primary, 26 * Metre, 1f, Alive: true);

    private static Vector3d At(double x, double y) => new(x * Metre, y * Metre, 0.0);

    // A guard on his post, who goes nowhere: what he is told to do is noted.
    private sealed class Post(int id, Vector3d feet) : IStealthAgent
    {
        private int _random = id;

        public int Id { get; } = id;

        public Vector3d Feet { get; set; } = feet;

        public bool Alive { get; set; } = true;

        public bool Sees { get; init; }

        public int Base { get; init; }

        public List<Bark> Said { get; } = [];

        public Vector3d Forward { get; init; } = new(0.0, 1.0, 0.0);

        public SearchGraph? SearchGraph => null;

        public bool CanBeTakenOver => true;

        public bool Fighting { get; private set; }

        public bool Arrived => false;

        public bool CanSee(Vector3d eye, Vector3d target) => Sees;

        public void TakeOver() => Fighting = false;

        public void HandBack() => Fighting = false;

        public void MoveTo(Vector3d point, bool run)
        {
        }

        public void LookAt(Vector3d point, float seconds)
        {
        }

        public void Engage(int humanId) => Fighting = true;

        public void Say(Bark bark) => Said.Add(bark);

        public int NextRandom(int bound)
        {
            _random = (_random * 31) + 11;
            return (_random & 0x7FFF) % bound;
        }
    }
}
