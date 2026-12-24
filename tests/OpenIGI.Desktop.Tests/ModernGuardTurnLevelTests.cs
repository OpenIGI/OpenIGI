using OpenIGI.Core.Numerics;
using OpenIGI.Game;
using OpenIGI.Game.Ai;
using OpenIGI.Game.Ai.Stealth;
using OpenIGI.Game.Animation.Ik;
using OpenIGI.Game.Igi1.Ai;
using OpenIGI.Game.Igi1.Ai.Stealth;
using OpenIGI.Game.Igi1.Player;
using OpenIGI.Host;
using OpenIGI.Rendering.Headless;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Desktop.Tests;

/// <summary>Mission one played with the modern mind: how its guards' bodies are drawn turning, setting off and stopping.</summary>
[Collection(AiScenarioSupport.CollectionName)]
public sealed class ModernGuardTurnLevelTests : IDisposable
{
    private const double Metre = 4096.0;
    private const double Degree = Math.PI / 180.0;
    private const double Tick = 1.0 / 30.0;

    private readonly AiScenarioSupport _support = new();
    private readonly AiModel _model = GameplayCVars.AiModel.Value;

    public ModernGuardTurnLevelTests() => GameplayCVars.AiModel.Value = AiModel.Modern;

    public void Dispose()
    {
        GameplayCVars.AiModel.Value = _model;
        _support.Dispose();
    }

    // What is kept of one guard from tick to tick.
    private sealed class Seen
    {
        public Vector3d At;
        public double Hips, Upper, Head;
        public int Still, Going, BigSince = -1, StartedAt = -1, StoppedAt = -1;
        public double BigFrom, StartLean, StopLean;
        public bool Any;
    }

    /// <summary>
    /// A fight and the search after it, every guard's drawn body read each tick. Each turns in the manner his state of mind has.
    /// Standing, his legs stay through a turn of up to thirty degrees and his upper body takes it; past that they come all the
    /// way round, never faster than his manner has them. Setting off he leans in, stopping he is set back. And through all of it
    /// his eye is turned from the way he faces by his mind's look alone.
    /// </summary>
    [RequiresGameDataFact]
    public void Guards_turn_their_upper_bodies_first_bring_their_legs_round_past_thirty_degrees_and_lean_into_their_starts()
    {
        using RecordingGraphicsDevice device = new();
        (GameHost host, SoldierSimulation soldiers, Igi1Stealth stealth) = ModernGuardScenario.StartMissionOne(_support, device, saves: false);
        PlayerCamera player = host.Player() ?? throw new InvalidOperationException("no player");
        StealthTuning tuning = stealth.Director.Tuning;
        (_, Igi1HumanAi guard, GuardMind mind) = ModernGuardScenario.ActiveGuards(soldiers, stealth)[0];
        Vector3d place = ModernGuardScenario.SpotSeenBy(guard, 12.0);
        Vector3d gone = new(place.X, place.Y, place.Z + (1000 * Metre));

        Dictionary<SoldierView, Seen> seen = [];
        int start = soldiers.TickCount, last = start, fought = -1;
        int held = 0, upperOnly = 0, bigTurns = 0, bigDone = 0, slowest = 0, starts = 0, leaned = 0, stops = 0, setBack = 0, eyeTicks = 0;
        double hipsFight = 0, hipsCalm = 0, hipsHeld = 0, upperCalm = 0, mostLean = 0, leastLean = 0, offEye = 0, mostCarry = 0;
        for (int step = 0; step < 60000 && soldiers.TickCount - start < 2400; step++)
        {
            int tick = soldiers.TickCount;
            bool left = fought >= 0 && tick - fought >= 240;
            player.Body.Position = left ? gone : place;
            player.Body.Yaw = (float)Math.Atan2(guard.Position.X - place.X, guard.Position.Y - place.Y);
            player.Body.Health.Reset();
            Assert.True(host.Step());
            if (soldiers.TickCount == last)
            {
                continue;
            }

            last = soldiers.TickCount;
            foreach ((SoldierView view, Igi1HumanAi brain, GuardMind other) in ModernGuardScenario.ActiveGuards(soldiers, stealth))
            {
                fought = fought < 0 && other.Tier == StealthTier.Combat && brain.SeesTarget ? last : fought;
                if (!seen.TryGetValue(view, out Seen? was))
                {
                    seen[view] = was = new Seen();
                }

                // The way the body drawn this tick faces: its own matrix's, which its drawn turn was stepped from.
                Matrix3f o = view.Orientation;
                Vector3d facing = other.Agent.Facing;
                double yaw = Math.Atan2(o.M22, o.M12);
                double hips = yaw + view.DrawnHipsTurn, upper = yaw + view.DrawnTurn, head = upper + view.DrawnHeadCarry;
                double pace = was.Any ? AiScenarioSupport.Horizontal(brain.Position, was.At) / Metre / Tick : 0.0;
                bool fights = other.Tier == StealthTier.Combat;
                if (view.Turn != tuning.TurnOf(other.Tier))
                {
                    Assert.Fail($"guard {brain.RuntimeId} at tick {last}: {other.Tier} {other.Step} ({other.Reason}), hips {view.Turn.HipsSpeed}");
                }

                if (was.Any && pace < 20.0 && !view.IsDead)
                {
                    double hipsStep = Math.Abs(Wrapped(hips - was.Hips)), upperStep = Math.Abs(Wrapped(upper - was.Upper));
                    bool standing = pace < 0.05 && was.Still >= 2;
                    if (standing)
                    {
                        double off = Math.Abs(view.DrawnHipsTurn);
                        hipsFight = fights ? Math.Max(hipsFight, hipsStep) : hipsFight;
                        hipsCalm = fights ? hipsCalm : Math.Max(hipsCalm, hipsStep);
                        upperCalm = fights ? upperCalm : Math.Max(upperCalm, upperStep);

                        // The legs left where they are under a small turn, and the upper body come round over them.
                        if (off >= 5 * Degree && off <= 30 * Degree && was.BigSince < 0 && hipsStep < 0.2 * Degree)
                        {
                            held++;
                            hipsHeld = Math.Max(hipsHeld, hipsStep);
                            upperOnly += Math.Abs(view.DrawnTurn) < 0.5 * Degree ? 1 : 0;
                        }

                        // A turn past thirty degrees: from its first tick to the legs' coming within three.
                        if (was.BigSince < 0 && off > 31 * Degree)
                        {
                            (was.BigSince, was.BigFrom) = (last, off);
                            bigTurns++;
                        }
                        else if (was.BigSince >= 0 && off <= IkTuning.TurnDone + 1e-4)
                        {
                            bigDone++;
                            slowest = Math.Max(slowest, last - was.BigSince);
                            was.BigSince = -1;
                        }
                    }
                    else
                    {
                        was.BigSince = -1;
                    }

                    // A start: still for a third of a second, then going; and a stop the other way about.
                    if (pace > 1.0 && was.Still >= 10)
                    {
                        (was.StartedAt, was.StartLean) = (last, 0.0);
                    }
                    else if (pace < 0.05 && was.Going >= 10)
                    {
                        (was.StoppedAt, was.StopLean) = (last, 0.0);
                        stops++;
                    }

                    if (was.StartedAt >= 0)
                    {
                        was.StartLean = Math.Max(was.StartLean, view.DrawnLean);
                        if (last - was.StartedAt == 8)
                        {
                            // Only one who is still going: a step aside in a fight is no setting off.
                            starts += pace > 1.0 ? 1 : 0;
                            leaned += pace > 1.0 && was.StartLean > 1.5 * Degree ? 1 : 0;
                            was.StartedAt = -1;
                        }
                    }

                    if (was.StoppedAt >= 0)
                    {
                        was.StopLean = Math.Min(was.StopLean, view.DrawnLean);
                        if (last - was.StoppedAt == 8)
                        {
                            setBack += was.StopLean < -0.75 * Degree ? 1 : 0;
                            was.StoppedAt = -1;
                        }
                    }

                    mostLean = Math.Max(mostLean, view.DrawnLean);
                    leastLean = Math.Min(leastLean, view.DrawnLean);
                    mostCarry = Math.Max(mostCarry, Math.Abs(view.DrawnHeadCarry));

                    // His eye, while his drawn body is anywhere but where he faces: turned by his mind's look and nothing else.
                    if (Math.Abs(view.DrawnTurn) > 1 * Degree || view.DrawnHeadCarry != 0f || Math.Abs(view.DrawnLean) > 1 * Degree)
                    {
                        Vector3d eye = other.Agent.Forward;
                        double turned = Math.Atan2((eye.X * facing.Y) - (eye.Y * facing.X), (eye.X * facing.X) + (eye.Y * facing.Y));
                        offEye = Math.Max(offEye, Math.Abs(Wrapped(turned - other.HeadTurn)));
                        eyeTicks++;
                    }
                }

                was.Still = pace < 0.05 ? was.Still + 1 : 0;
                was.Going = pace > 1.0 ? was.Going + 1 : 0;
                (was.At, was.Hips, was.Upper, was.Head, was.Any) = (brain.Position, hips, upper, head, true);
            }
        }

        string told = $"{mind.Tier} {mind.Step} ({mind.Reason}); fought at {fought - start}; {seen.Count} guards; "
            + $"legs held {held} ticks (moved {hipsHeld / Degree:F2} deg), upper body round over them {upperOnly}; big turns {bigTurns}, done {bigDone}, slowest {slowest} ticks; "
            + $"legs a tick: fight {hipsFight / Degree:F1}, calm {hipsCalm / Degree:F1} deg; trunk a tick calm {upperCalm / Degree:F1} deg; head ahead {mostCarry / Degree:F1} deg; "
            + $"starts {starts} leaned {leaned}, stops {stops} set back {setBack}, lean {leastLean / Degree:F1}..{mostLean / Degree:F1} deg; "
            + $"eye off {offEye:F4} rad over {eyeTicks} ticks";
        Assert.True(fought >= 0, $"nobody fought the player: {told}");

        // A small turn standing is the upper body's: the legs do not move at all, and the upper body comes round over them.
        Assert.True(held > 100 && hipsHeld < 0.05 * Degree, $"no legs were left standing under a small turn: {told}");
        Assert.True(upperOnly > 50, $"no upper body came round over legs left standing: {told}");

        // Past thirty degrees the legs come all the way round, within the time a half turn takes, never faster than the manner.
        Assert.True(bigTurns >= 3 && bigDone >= 3, $"no legs came round a large turn: {told}");
        Assert.True(slowest <= 45, $"a turn on the spot took {slowest} ticks: {told}");
        Assert.True(hipsFight <= (tuning.FightTurn.HipsSpeed * Tick) + (0.1 * Degree), $"legs in a fight turned faster than their manner: {told}");
        Assert.True(hipsCalm <= (tuning.CalmTurn.HipsSpeed * Tick) + (0.1 * Degree), $"calm legs turned faster than their manner: {told}");
        Assert.True(upperCalm <= (tuning.CalmTurn.HipsSpeed * Tick) + (0.1 * Degree), $"a calm trunk turned faster than its manner: {told}");

        // Setting off he leans in; stopping he is set back; never further than a body leans.
        Assert.True(starts >= 5 && leaned == starts, $"a guard set off without leaning in: {told}");
        Assert.True(stops >= 5 && setBack == stops, $"a guard stopped without being set back: {told}");
        Assert.True(mostLean <= IkTuning.MostLean + 1e-4 && leastLean >= -(IkTuning.MostLean * IkTuning.StopLeanShare) - 1e-4, $"a lean went too far: {told}");

        // And none of it turns his eye: that is his mind's look from the way he faces.
        Assert.True(eyeTicks > 100, $"no drawn body was ever off its facing: {told}");
        Assert.True(offEye < 0.02, $"an eye was turned {offEye:F4} rad off its mind's look: {told}");
    }

    private static double Wrapped(double angle) => Math.IEEERemainder(angle, Math.Tau);
}
