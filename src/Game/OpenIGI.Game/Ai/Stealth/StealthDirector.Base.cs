using OpenIGI.Core.Numerics;
using OpenIGI.Game.Saves;

namespace OpenIGI.Game.Ai.Stealth;

/// <content>
/// The base as a whole: who is down and what was done with them, the radio check-ins that find a guard missing, and the alarm --
/// who runs to set it off, and when the base, with the siren quiet and nobody fighting, stands down from it. <b>Not retail.</b>
/// </content>
public sealed partial class StealthDirector
{
    // Every guard down, by his id; each base's radio, by the base; who is running to each base's alarm.
    private readonly Dictionary<int, StealthBody> _bodies = [];
    private readonly Dictionary<int, RadioNet> _radio = [];
    private readonly Dictionary<int, GuardMind> _runners = [];
    private readonly List<GuardMind> _missing = [];

    // The last tick the alarm had reason to go on: a fight, its siren, its raising.
    private int _alarmQuietTick;

    /// <summary>Gets every guard who is down, by his id.</summary>
    public IReadOnlyDictionary<int, StealthBody> Bodies => _bodies;

    /// <summary>Gets the guard running to a base's alarm, or <see langword="null"/>.</summary>
    /// <param name="baseId">The base.</param>
    /// <returns>His mind.</returns>
    public GuardMind? RunnerOf(int baseId) => _runners.GetValueOrDefault(baseId);

    /// <summary>Gets when a base next checks in by radio, or -1 for a base not yet heard of.</summary>
    /// <param name="baseId">The base.</param>
    /// <returns>The tick.</returns>
    public int NextRadioCheck(int baseId) => _radio.TryGetValue(baseId, out RadioNet? net) ? net.NextTick : -1;

    /// <inheritdoc/>
    public void BodyMoved(int guardId, Vector3d at) => BodyOf(guardId, at).At = at;

    /// <inheritdoc/>
    public void BodyHidden(int guardId, bool hidden)
    {
        StealthBody body = BodyOf(guardId, null);
        body.Handling = hidden ? body.Handling | StealthBodyHandling.Hidden : body.Handling & ~StealthBodyHandling.Hidden;
    }

    /// <inheritdoc/>
    public void BodyCarried(int guardId, bool carried)
    {
        StealthBody body = BodyOf(guardId, null);
        body.Handling = carried ? body.Handling | StealthBodyHandling.Carried : body.Handling & ~StealthBodyHandling.Carried;
    }

    /// <inheritdoc/>
    public void GuardGrabbed(int guardId, Vector3d at)
    {
        // He is held from now: no friend's cover for anyone, and going down to a friend who covers him and sees it.
        if (MindOf(guardId) is { } held)
        {
            held.HeldTick = Tick;
        }

        foreach (GuardMind mind in _minds)
        {
            IStealthAgent near = mind.Agent;
            if (near.Id != guardId && near.Alive && Vector3d.Distance(near.Feet, at) <= Tuning.GrabNoiseRadius)
            {
                mind.Hear(new StealthStimulus(StealthStimulusKind.Noise, at, LastIntruder), Tick);
            }
        }
    }

    /// <inheritdoc/>
    public void GuardSubdued(int guardId, bool lethal, Vector3d at)
    {
        StealthBody body = BodyOf(guardId, at);
        body.At = at;
        body.State = lethal ? StealthBodyState.Dead : StealthBodyState.Unconscious;
    }

    /// <summary>
    /// Notes that a guard has come on a body: news if nobody had reported it and it lies in the open, which the base then knows.
    /// </summary>
    /// <param name="guardId">Whose body.</param>
    /// <param name="at">Where it was seen, in world units.</param>
    /// <param name="seen">Whether he saw it lying in the open before: hidden away since, it is news all the same.</param>
    /// <returns>Whether it was news: a hidden body nobody saw, or one the base knows of, is not.</returns>
    public bool ReportBody(int guardId, Vector3d at, bool seen = false)
    {
        StealthBody body = BodyOf(guardId, at);
        if ((body.Handling & StealthBodyHandling.Reported) != 0 || (!seen && !body.Findable))
        {
            return false;
        }

        body.Checker = null;
        body.Handling |= StealthBodyHandling.Reported;
        foreach (GuardMind mind in _minds)
        {
            if (mind.Agent.Id == guardId)
            {
                mind.AccountedFor = true;
            }
        }

        return true;
    }

    /// <summary>
    /// Sends a guard to set off his base's alarm, unless it sounds already or someone is on the way: the guard who asks, if he can
    /// and <paramref name="himself"/>, otherwise whichever of the base's guards is free and nearest his alarm.
    /// </summary>
    /// <param name="caller">Who wants it raised.</param>
    /// <param name="at">Where the trouble is, in world units, for the runner to search from after.</param>
    /// <param name="tick">The tick.</param>
    /// <param name="himself">Whether the caller goes himself, if he can, or leaves it to whoever is nearest.</param>
    /// <returns>Whether someone is on the way.</returns>
    public bool CallAlarm(GuardMind caller, Vector3d at, int tick, bool himself)
    {
        ArgumentNullException.ThrowIfNull(caller);
        int baseId = caller.Agent.Base;
        if (Sounding(baseId))
        {
            return false;
        }

        if (_runners.TryGetValue(baseId, out GuardMind? running) && running.Step == StealthStep.RaiseAlarm && running.Agent.Alive)
        {
            return true;
        }

        GuardMind? runner = himself && MayRun(caller, tick) ? caller : null;
        if (runner is null)
        {
            double best = double.MaxValue;
            foreach (GuardMind mind in _minds)
            {
                if (mind.Agent.Base == baseId && MayRun(mind, tick) && mind.Agent.AlarmDistance < best)
                {
                    (runner, best) = (mind, mind.Agent.AlarmDistance);
                }
            }
        }

        if (runner is null)
        {
            return false;
        }

        _runners[baseId] = runner;
        runner.RunToAlarm(at, tick);
        return true;
    }

    // Whether a guard can be spared to run to the alarm: alive, with one to set off, not run lately, one who knows of an intruder
    // -- searching, or fighting -- and not fighting an enemy he sees. A guard who knows nothing is never drafted from his post to
    // run past the trouble to a switch, nor one in a firefight pulled out of it.
    private bool MayRun(GuardMind mind, int tick)
    {
        IStealthAgent agent = mind.Agent;
        if (!agent.Alive || !agent.CanRaiseAlarm || tick - mind.AlarmTriedTick < Tuning.AlarmRunTicks)
        {
            return false;
        }

        return mind.Tier switch
        {
            StealthTier.Searching => true,
            StealthTier.Combat => mind.Find(mind.FocusHuman) is not { SeenNow: true },
            _ => false,
        };
    }

    // Whether any of a base's guards hears its alarm sounding.
    private bool Sounding(int baseId)
    {
        foreach (GuardMind mind in _minds)
        {
            if (mind.Agent.Base == baseId && mind.Agent.AlarmSounding)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Gets whether a body a guard sees is news to him: lying in the open, the base not told, and no guard seeing to it.</summary>
    /// <param name="guardId">Whose body.</param>
    /// <param name="at">Where he sees it, in world units.</param>
    /// <returns>Whether he should make something of it.</returns>
    internal bool BodyIsNews(int guardId, Vector3d at)
    {
        StealthBody body = BodyOf(guardId, at);
        return body.Findable && !SeenTo(body);
    }

    /// <summary>Gets whether the base knows a guard is down, or one of its guards is on his way to tell it.</summary>
    /// <param name="guardId">Whose body.</param>
    /// <returns>Whether nobody need go and look for him.</returns>
    internal bool BodyKnown(int guardId) =>
        _bodies.TryGetValue(guardId, out StealthBody? body) && ((body.Handling & StealthBodyHandling.Reported) != 0 || SeenTo(body));

    /// <summary>Notes that a guard has seen a body and is seeing to it: nobody else need, while he lives and keeps at it.</summary>
    /// <param name="guardId">Whose body.</param>
    /// <param name="checker">The guard seeing to it.</param>
    internal void ClaimBody(int guardId, GuardMind checker) => BodyOf(guardId, null).Checker = checker;

    // Whether a guard is on his way to a body, or by it: he lives, and has not been taken off it.
    private static bool SeenTo(StealthBody body) => body.Checker is { Agent.Alive: true } checker && checker.Checking == body.Id;

    // Once a tick: who has fallen, or come to; who checks in; whether the alarm is still wanted, and whether it needs a runner.
    private void WatchBase(int tick)
    {
        bool fighting = false;
        bool sounding = false;
        foreach (GuardMind mind in _minds)
        {
            IStealthAgent agent = mind.Agent;
            if (agent.Alive)
            {
                if (!mind.CheckedIn)
                {
                    mind.CheckInAt = agent.Feet;
                    mind.CheckedIn = true;
                }

                if (_bodies.TryGetValue(agent.Id, out StealthBody? fallen) && fallen.State == StealthBodyState.Unconscious)
                {
                    // He came to, and answers again.
                    _bodies.Remove(agent.Id);
                    mind.AccountedFor = false;
                }

                fighting |= mind.Tier == StealthTier.Combat;
                sounding |= agent.AlarmSounding;
                if (!_radio.ContainsKey(agent.Base))
                {
                    _radio[agent.Base] = new RadioNet { NextTick = tick + RadioPeriod(agent.Base, 0) };
                }
            }
            else if (!_bodies.TryGetValue(agent.Id, out StealthBody? body))
            {
                _bodies[agent.Id] = new StealthBody(agent.Id, agent.Feet, agent.Unconscious ? StealthBodyState.Unconscious : StealthBodyState.Dead);
            }
            else if (!agent.Unconscious)
            {
                body.State = StealthBodyState.Dead;
            }
        }

        if (Alert == BaseAlert.Alarm)
        {
            if (fighting || sounding)
            {
                _alarmQuietTick = tick;
            }
            else if (tick - _alarmQuietTick > Tuning.AlarmCalmTicks)
            {
                StandDownAlarm();
            }
        }

        foreach (KeyValuePair<int, RadioNet> net in _radio)
        {
            if (tick >= net.Value.NextTick)
            {
                CheckIn(net.Key, net.Value, tick);
            }
        }

        // An alarm a fight raised and nobody went to: whoever of those who know of it has been freed since goes, once a second.
        if (Alert == BaseAlert.Alarm && !sounding && tick % StealthTuning.TicksPerSecond == 0)
        {
            foreach (GuardMind mind in _minds)
            {
                if (mind.Tier == StealthTier.Combat && mind.Agent.Alive && !_runners.ContainsKey(mind.Agent.Base))
                {
                    CallAlarm(mind, mind.Focus, tick, himself: false);
                    break;
                }
            }
        }

        foreach (KeyValuePair<int, GuardMind> runner in _runners)
        {
            if (runner.Value.Step != StealthStep.RaiseAlarm || !runner.Value.Agent.Alive)
            {
                _runners.Remove(runner.Key);
                break;
            }
        }
    }

    // A base's radio check: every guard who answers is heard from where he stands; one who does not, and whom nobody has found,
    // is missing -- the nearest free guard goes to where he was last heard from, and two missing put the base on alert. A base
    // in alarm talks of nothing else, and checks again later.
    private void CheckIn(int baseId, RadioNet net, int tick)
    {
        net.Round++;
        net.NextTick = tick + RadioPeriod(baseId, net.Round);
        if (Alert == BaseAlert.Alarm)
        {
            return;
        }

        _missing.Clear();
        foreach (GuardMind mind in _minds)
        {
            IStealthAgent agent = mind.Agent;
            if (agent.Base != baseId)
            {
                continue;
            }

            if (agent.Alive)
            {
                mind.CheckInAt = agent.Feet;
            }
            else if (!mind.AccountedFor)
            {
                _missing.Add(mind);
            }
        }

        if (_missing.Count >= Tuning.MissingForAlert)
        {
            Raise(BaseAlert.Alert);
        }

        foreach (GuardMind lost in _missing)
        {
            lost.AccountedFor = true;
            GuardMind? nearest = null;
            double best = double.MaxValue;
            foreach (GuardMind mind in _minds)
            {
                IStealthAgent agent = mind.Agent;
                double distance = Vector3d.Distance(agent.Feet, lost.CheckInAt);
                if (agent.Base == baseId && agent.Alive && mind.Tier == StealthTier.Unaware && agent.CanBeTakenOver && distance < best)
                {
                    (nearest, best) = (mind, distance);
                }
            }

            nearest?.CheckOn(lost.CheckInAt, tick, "no answer on the radio");
        }
    }

    // How long a base waits for its next check: the period, give or take a share of the jitter that is the same each time a
    // round of a base comes, so a replay checks in when the game did.
    private int RadioPeriod(int baseId, int round)
    {
        uint mixed = unchecked(((uint)baseId * 2654435761u) ^ ((uint)round * 2246822519u));
        mixed ^= mixed >> 15;
        int span = (2 * Tuning.RadioJitterTicks) + 1;
        return Tuning.RadioPeriodTicks - Tuning.RadioJitterTicks + (int)(mixed % (uint)span);
    }

    private StealthBody BodyOf(int guardId, Vector3d? at)
    {
        if (!_bodies.TryGetValue(guardId, out StealthBody? body))
        {
            Vector3d where = at ?? default;
            StealthBodyState state = StealthBodyState.Dead;
            foreach (GuardMind mind in _minds)
            {
                if (mind.Agent.Id == guardId)
                {
                    where = at ?? mind.Agent.Feet;
                    state = mind.Agent.Alive ? StealthBodyState.Alive : mind.Agent.Unconscious ? StealthBodyState.Unconscious : StealthBodyState.Dead;
                }
            }

            body = new StealthBody(guardId, where, state);
            _bodies[guardId] = body;
        }

        return body;
    }

    /// <summary>
    /// Forgets everything of the level played on, for a save to be read onto it: its guards are made afresh, and enlist again.
    /// </summary>
    public void Reset()
    {
        _minds.Clear();
        _lastKnown.Clear();
        _maps.Clear();
        _accurate.Clear();
        _bodies.Clear();
        _radio.Clear();
        _runners.Clear();
        _contacts.Clear();
        ForgetNeighbours();
        Barks.Reset();
        _grenadeTick = -1_000_000;
        Alert = BaseAlert.Calm;
        LastIntruder = NoIntruder;
        Tick = 0;
        _alarmQuietTick = 0;
    }

    /// <summary>
    /// Keeps the base's state in a save game, or reads it back: how it stands, what it knows of each intruder, who is down and
    /// what was done with them, when each base checks in, and each guard's mind. Every tick is kept as an age, so it reads back
    /// onto whatever tick the level is on. What a search believes is not kept: it is laid afresh from what is known.
    /// </summary>
    /// <param name="exchange">The save being written or read.</param>
    /// <param name="now">The level's tick.</param>
    public void Exchange(StateExchange exchange, int now)
    {
        ArgumentNullException.ThrowIfNull(exchange);
        Alert = (BaseAlert)exchange.Int((int)Alert);
        LastIntruder = exchange.Int(LastIntruder);
        _alarmQuietTick = now - exchange.Int(now - _alarmQuietTick);

        int known = exchange.Int(_lastKnown.Count);
        if (exchange.IsReading)
        {
            _lastKnown.Clear();
            for (int i = 0; i < known; i++)
            {
                int id = exchange.Int(0);
                Vector3d at = exchange.Position(default);
                int age = exchange.Int(0);
                _lastKnown[id] = new Knowledge(at, now - age, exchange.Real64(0.0));
            }
        }
        else
        {
            foreach ((int id, Knowledge knowledge) in _lastKnown)
            {
                exchange.Int(id);
                exchange.Position(knowledge.At);
                exchange.Int(now - knowledge.Tick);
                exchange.Real64(knowledge.Spread);
            }
        }

        int bodies = exchange.Int(_bodies.Count);
        if (exchange.IsReading)
        {
            _bodies.Clear();
            for (int i = 0; i < bodies; i++)
            {
                int id = exchange.Int(0);
                StealthBody body = new(id, exchange.Position(default), (StealthBodyState)exchange.Int(0));
                body.Handling = (StealthBodyHandling)exchange.Int(0);
                _bodies[id] = body;
            }
        }
        else
        {
            foreach (StealthBody body in _bodies.Values)
            {
                exchange.Int(body.Id);
                exchange.Position(body.At);
                exchange.Int((int)body.State);
                exchange.Int((int)body.Handling);
            }
        }

        int nets = exchange.Int(_radio.Count);
        if (exchange.IsReading)
        {
            _radio.Clear();
            for (int i = 0; i < nets; i++)
            {
                int baseId = exchange.Int(0);
                _radio[baseId] = new RadioNet { NextTick = now + exchange.Int(0), Round = exchange.Int(0) };
            }
        }
        else
        {
            foreach ((int baseId, RadioNet net) in _radio)
            {
                exchange.Int(baseId);
                exchange.Int(net.NextTick - now);
                exchange.Int(net.Round);
            }
        }

        int minds = exchange.Int(_minds.Count);
        if (exchange.IsReading)
        {
            for (int i = 0; i < minds; i++)
            {
                int id = exchange.Int(0);
                GuardMind.Exchange(exchange, MindOf(id), now);
            }
        }
        else
        {
            foreach (GuardMind mind in _minds)
            {
                exchange.Int(mind.Agent.Id);
                GuardMind.Exchange(exchange, mind, now);
            }
        }
    }

    /// <summary>Gets the mind of a guard by his id, or <see langword="null"/> for one the base does not have.</summary>
    /// <param name="id">His id.</param>
    /// <returns>His mind.</returns>
    internal GuardMind? MindOf(int id)
    {
        foreach (GuardMind mind in _minds)
        {
            if (mind.Agent.Id == id)
            {
                return mind;
            }
        }

        return null;
    }

    // One base's radio: when it next checks in, and how many times it has.
    private sealed class RadioNet
    {
        public int NextTick { get; set; }

        public int Round { get; set; }
    }
}
