using OpenIGI.Core.Numerics;
using OpenIGI.Game.Ai.Stealth;
using OpenIGI.Game.Saves;
using Xunit;

namespace OpenIGI.Game.Tests.Stealth;

/// <summary>The base as a whole: its radio check-ins, its bodies, its alarm and what a save keeps of it.</summary>
public sealed class BaseTests
{
    private const double Metre = StealthTuning.Metre;
    private const int Player = -1;

    /// <summary>A guard killed where nobody saw is missed at the next check-in, and the nearest guard goes to where he last answered from.</summary>
    [Fact]
    public void A_guard_who_does_not_answer_the_radio_is_looked_for_where_he_last_answered()
    {
        StealthDirector director = new(new StealthTuning());
        (GuardMind lost, Post lostGuard) = Enlist(director, 1, At(40, 0));
        (GuardMind near, _) = Enlist(director, 2, At(10, 0));
        (GuardMind far, _) = Enlist(director, 3, At(-80, 0));

        int tick = Run(director, 1, 30);
        lostGuard.Feet = At(42, 3);
        lostGuard.Alive = false;
        int check = director.NextRadioCheck(0);
        Assert.InRange(check, 30 * 30, 60 * 30 + 30);
        tick = Run(director, tick, check + 2);

        Assert.Equal(StealthTier.Suspicious, near.Tier);
        Assert.Equal("no answer on the radio", near.Reason);
        Assert.Equal(At(40, 0), near.Focus);
        Assert.Equal(StealthTier.Unaware, far.Tier);
        Assert.Equal(BaseAlert.Calm, director.Alert);
        Assert.Equal(StealthBodyState.Dead, director.Bodies[1].State);

        // He is followed up once: the next check does not send anyone again.
        near.Think(tick);
        Run(director, tick, director.NextRadioCheck(0) + 2);
        Assert.NotEqual("no answer on the radio", far.Reason);
        Assert.True(lost.AccountedFor);
    }

    /// <summary>Two guards missing at one check put the whole base on alert.</summary>
    [Fact]
    public void Two_guards_missing_put_the_base_on_alert()
    {
        StealthDirector director = new(new StealthTuning());
        (_, Post first) = Enlist(director, 1, At(40, 0));
        (_, Post second) = Enlist(director, 2, At(60, 0));
        Enlist(director, 3, At(0, 0));
        int tick = Run(director, 1, 30);
        first.Alive = false;
        second.Alive = false;
        Run(director, tick, director.NextRadioCheck(0) + 2);

        Assert.Equal(BaseAlert.Alert, director.Alert);
    }

    /// <summary>The radio of each base is its own, and checks in at the same ticks every run.</summary>
    [Fact]
    public void Each_base_checks_in_on_its_own_and_the_same_each_run()
    {
        static int[] Checks()
        {
            StealthDirector director = new(new StealthTuning());
            Enlist(director, 1, At(0, 0), baseId: 7);
            Enlist(director, 2, At(0, 0), baseId: 9);
            Run(director, 1, 3);
            return [director.NextRadioCheck(7), director.NextRadioCheck(9)];
        }

        int[] once = Checks();
        Assert.Equal(once, Checks());
        Assert.NotEqual(once[0], once[1]);
    }

    /// <summary>A body in the open is news once; a hidden one is not found at all until it is brought out again.</summary>
    [Fact]
    public void A_hidden_body_is_not_found_and_a_found_one_is_news_only_once()
    {
        StealthDirector director = new(new StealthTuning());
        (_, Post dead) = Enlist(director, 1, At(5, 0));
        (GuardMind finder, _) = Enlist(director, 2, At(0, 0));
        (GuardMind second, _) = Enlist(director, 3, At(0, 5));
        int tick = Run(director, 1, 5);
        dead.Alive = false;
        tick = Run(director, tick, tick + 2);

        director.BodyHidden(1, hidden: true);
        Assert.False(finder.FoundBody(1, dead.Feet, tick));
        Assert.Equal(StealthTier.Unaware, finder.Tier);

        director.BodyHidden(1, hidden: false);
        director.BodyMoved(1, At(8, 8));
        Assert.True(finder.FoundBody(1, director.Bodies[1].At, tick));
        Assert.Equal(StealthTier.Searching, finder.Tier);
        Assert.Equal(At(8, 8), finder.Focus);
        Assert.Equal(BaseAlert.Alert, director.Alert);

        Assert.False(second.FoundBody(1, director.Bodies[1].At, tick));
        Assert.Equal(StealthTier.Unaware, second.Tier);
    }

    /// <summary>A guard with an alarm of his own who finds a body runs to set it off, and searches once it sounds.</summary>
    [Fact]
    public void A_body_sends_its_finder_to_the_alarm_and_he_searches_once_it_sounds()
    {
        StealthDirector director = new(new StealthTuning());
        (_, Post dead) = Enlist(director, 1, At(5, 0));
        (GuardMind finder, Post runner) = Enlist(director, 2, At(0, 0));
        runner.CanRaiseAlarm = true;
        int tick = Run(director, 1, 5);
        dead.Alive = false;
        tick = Run(director, tick, tick + 2);

        Assert.True(finder.FoundBody(1, dead.Feet, tick));
        Assert.Equal(StealthStep.RaiseAlarm, finder.Step);
        Assert.Same(finder, director.RunnerOf(0));
        tick = Run(director, tick, tick + 10);
        Assert.Equal(1, runner.AlarmsRaised);
        Assert.Equal(StealthStep.RaiseAlarm, finder.Step);

        runner.Raising = false;
        runner.Sounding = true;
        Run(director, tick, tick + 3);
        Assert.Equal(StealthTier.Searching, finder.Tier);
        Assert.NotEqual(StealthStep.RaiseAlarm, finder.Step);
        Assert.Equal("raised the alarm", finder.Reason);
    }

    /// <summary>A fight sends the free guard nearest his alarm to raise it; the one fighting keeps fighting.</summary>
    [Fact]
    public void A_fight_sends_the_free_guard_nearest_his_alarm_to_raise_it()
    {
        StealthDirector director = new(new StealthTuning());
        (GuardMind fighter, Post shooter) = Enlist(director, 1, At(0, 0));
        shooter.CanRaiseAlarm = true;
        (GuardMind farther, Post farGuard) = Enlist(director, 2, At(20, 0));
        farGuard.CanRaiseAlarm = true;
        farGuard.AlarmDistance = 30 * Metre;
        (GuardMind nearer, Post nearGuard) = Enlist(director, 3, At(-20, 0));
        nearGuard.CanRaiseAlarm = true;
        nearGuard.AlarmDistance = 10 * Metre;
        int tick = Run(director, 1, 5);

        fighter.Hear(new StealthStimulus(StealthStimulusKind.Damage, At(0, 10), Player), tick);
        Run(director, tick, tick + 31);

        Assert.Equal(StealthTier.Combat, fighter.Tier);
        Assert.Equal(StealthStep.RaiseAlarm, nearer.Step);
        Assert.Equal(StealthTier.Unaware, farther.Tier);
        Assert.Equal(BaseAlert.Alarm, director.Alert);
    }

    /// <summary>With the siren quiet and nobody fighting for ninety seconds, the base comes down from alarm to alert, never to calm.</summary>
    [Fact]
    public void The_alarm_ends_ninety_seconds_after_the_last_fight_but_the_base_stays_alert()
    {
        StealthDirector director = new(new StealthTuning());
        Enlist(director, 1, At(0, 0));
        int tick = Run(director, 1, 5);
        director.Raise(BaseAlert.Alarm);
        tick = Run(director, tick, tick + (85 * 30));
        Assert.Equal(BaseAlert.Alarm, director.Alert);
        Run(director, tick, tick + (10 * 30));
        Assert.Equal(BaseAlert.Alert, director.Alert);
    }

    /// <summary>A guard seized from behind is heard by a guard close by, not by one across the room.</summary>
    [Fact]
    public void A_struggle_is_heard_only_close_by()
    {
        StealthDirector director = new(new StealthTuning());
        (_, Post grabbed) = Enlist(director, 1, At(0, 0));
        (GuardMind close, _) = Enlist(director, 2, At(2, 0));
        (GuardMind across, _) = Enlist(director, 3, At(6, 0));
        int tick = Run(director, 1, 5);

        director.GuardGrabbed(1, At(0, 0));
        director.GuardSubdued(1, lethal: false, At(0, 0));
        (grabbed.Alive, grabbed.Unconscious) = (false, true);
        Run(director, tick, tick + 2);

        Assert.Equal(StealthTier.Suspicious, close.Tier);
        Assert.Equal(StealthTier.Unaware, across.Tier);
        Assert.Equal(StealthBodyState.Unconscious, director.Bodies[1].State);
    }

    /// <summary>A guard who comes in while the alarm sounds goes straight to where the intruder was last known.</summary>
    [Fact]
    public void A_reinforcement_joins_the_search()
    {
        StealthDirector director = new(new StealthTuning());
        (GuardMind fighter, _) = Enlist(director, 1, At(0, 0));
        int tick = Run(director, 1, 5);
        fighter.Hear(new StealthStimulus(StealthStimulusKind.Damage, At(0, 10), Player), tick);
        tick = Run(director, tick, tick + 5);

        (GuardMind reinforcement, _) = Enlist(director, 2, At(50, 0));
        Run(director, tick, tick + 2);

        Assert.Equal(StealthTier.Searching, reinforcement.Tier);
        Assert.Equal(At(0, 10), reinforcement.Focus);
        Assert.Equal("sent to the search", reinforcement.Reason);
    }

    /// <summary>
    /// A save keeps the base -- how it stands, what it knows, who is down and hidden, each guard's rung -- and reads it back onto a
    /// level whose tick has moved on: a guard saved searching searches again from where he was looking.
    /// </summary>
    [Fact]
    public void A_save_keeps_the_base_and_reads_it_back_onto_a_later_tick()
    {
        StealthDirector played = new(new StealthTuning());
        (GuardMind searcher, _) = Enlist(played, 1, At(0, 0));
        (_, Post dead) = Enlist(played, 2, At(9, 0));
        int tick = Run(played, 1, 5);
        dead.Alive = false;
        tick = Run(played, tick, tick + 2);
        played.BodyHidden(2, hidden: true);
        searcher.Hear(new StealthStimulus(StealthStimulusKind.Gunshot, At(30, 0), Player, Spread: 4 * Metre), tick);
        tick = Run(played, tick, tick + 30);
        Assert.Equal(StealthTier.Searching, searcher.Tier);

        StateWriter writer = new();
        played.Exchange(StateExchange.Writing(writer), tick);
        string saved = writer.Arguments;

        StealthDirector loaded = new(new StealthTuning());
        (GuardMind back, _) = Enlist(loaded, 1, At(0, 0));
        Enlist(loaded, 2, At(9, 0));
        const int Later = 5000;
        loaded.Exchange(StateExchange.Reading(new StateReader(new Arguments(saved), 0)), Later);

        Assert.Equal(BaseAlert.Alert, loaded.Alert);
        Assert.True(loaded.TryLastKnown(Player, out Vector3d known, out int when));
        Assert.True(played.TryLastKnown(Player, out Vector3d wasKnown, out int wasWhen));
        Assert.Equal(wasKnown, known);
        Assert.Equal(Later - (tick - wasWhen), when);
        Assert.Equal(StealthBodyHandling.Hidden, loaded.Bodies[2].Handling);
        Assert.Equal(StealthBodyState.Dead, loaded.Bodies[2].State);

        back.Think(Later + 1);
        Assert.Equal(StealthTier.Searching, back.Tier);
        Assert.Equal(searcher.Focus, back.Focus);

        // And what it reads back writes out the same.
        StateWriter again = new();
        loaded.Exchange(StateExchange.Writing(again), Later);
        Assert.Equal(saved.Split(',').Length, again.Arguments.Split(',').Length);
    }

    private static Vector3d At(double x, double y) => new(x * Metre, y * Metre, 0.0);

    private static (GuardMind Mind, Post Guard) Enlist(StealthDirector director, int id, Vector3d at, int baseId = 0)
    {
        Post guard = new(id, at, baseId);
        return (director.Enlist(guard), guard);
    }

    // Ticks the base and every mind from one tick up to another, and returns the last.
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

    // A save's arguments, as a load reads them from the written text.
    private sealed class Arguments(string written) : ISaveArguments
    {
        private readonly string[] _items = written.Length == 0 ? [] : written.TrimStart(',', ' ').Split(", ");

        public int Count => _items.Length;

        public int GetInt32(int index) => _items[index] switch
        {
            "TRUE" => 1,
            "FALSE" => 0,
            var item => int.Parse(item, System.Globalization.CultureInfo.InvariantCulture),
        };

        public double GetReal(int index) => double.Parse(_items[index], System.Globalization.CultureInfo.InvariantCulture);

        public string GetText(int index) => _items[index].Trim('"');
    }

    // A guard who stands where he is told and records what he is told to do.
    private sealed class Post(int id, Vector3d feet, int baseId) : IStealthAgent
    {
        private int _random = baseId + 1;

        public int Id { get; } = id;

        public Vector3d Feet { get; set; } = feet;

        public bool Alive { get; set; } = true;

        public bool Unconscious { get; set; }

        public int Base => baseId;

        public bool CanRaiseAlarm { get; set; }

        public bool AlarmSounding => Sounding;

        public bool Sounding { get; set; }

        public bool Raising { get; set; }

        public bool RaisingAlarm => Raising;

        public double AlarmDistance { get; set; } = 20 * Metre;

        public int AlarmsRaised { get; private set; }

        public Vector3d Forward => new(0.0, 1.0, 0.0);

        public SearchGraph? SearchGraph => null;

        public bool CanBeTakenOver => true;

        public bool Fighting { get; private set; }

        public bool Arrived => false;

        public bool CanSee(Vector3d eye, Vector3d target) => false;

        public bool RaiseAlarm(bool run)
        {
            AlarmsRaised++;
            Raising = true;
            return true;
        }

        public void TakeOver() => Fighting = false;

        public void HandBack() => Fighting = false;

        public void MoveTo(Vector3d point, bool run)
        {
        }

        public void LookAt(Vector3d point, float seconds)
        {
        }

        public void Engage(int humanId) => Fighting = true;

        public int NextRandom(int bound)
        {
            _random = (_random * 31) + 11;
            return (_random & 0x7FFF) % bound;
        }
    }
}
