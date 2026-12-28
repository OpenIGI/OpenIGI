using OpenIGI.Core.Numerics;
using OpenIGI.Game;
using OpenIGI.Game.Ai;
using OpenIGI.Game.Ai.Stealth;
using OpenIGI.Game.Hosting;
using OpenIGI.Game.Igi1.Ai;
using OpenIGI.Game.Igi1.Ai.Stealth;
using OpenIGI.Game.Igi1.Player;
using OpenIGI.Game.Igi1.World;
using OpenIGI.Game.Player;
using OpenIGI.Game.World;
using OpenIGI.Simulation.Composition;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Simulation.Tests;

/// <summary>A real mission with modern guards. All observations are taken on simulation ticks.</summary>
internal sealed class ModernGuardScenario : IDisposable
{
    private const double Metre = 4096.0;
    private readonly AiModel _previousModel = GameplayCVars.AiModel.Value;
    private readonly float _previousHour = GameplayCVars.TimeOfDay.Value;
    private readonly SimulationSession _session;

    public ModernGuardScenario(int mission = 1, AiDifficulty difficulty = AiDifficulty.Normal, float? hour = null)
    {
        _session = new SimulationSession(SimulationCatalog.Igi1, GameDataSource.Igi1.RequireRoot(), new SimulationSettings { Difficulty = difficulty });
        try
        {
            GameplayCVars.AiModel.Value = AiModel.Modern;
            if (hour is { } time)
            {
                GameplayCVars.TimeOfDay.Value = time;
            }

            _session.StartMission(mission);
            World = Assert.IsType<MissionWorld>(_session.World);
            Player = Assert.IsType<PlayerCamera>(World.Player);
            Soldiers = Assert.IsType<SoldierSimulation>(World.Soldiers);
            for (int tick = 0; tick < 30; tick++)
            {
                Step();
            }

            Stealth = Assert.IsType<Igi1Stealth>(Soldiers.Stealth);
            Assert.Equal(0, _session.Loop.Clock.FrameCount);
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    public MissionWorld World { get; }

    public PlayerCamera Player { get; }

    public SoldierSimulation Soldiers { get; }

    public Igi1Stealth Stealth { get; }

    public void Step()
    {
        int previous = Soldiers.TickCount;
        _session.Step();
        Assert.Equal(previous + 1, Soldiers.TickCount);
    }

    public void Dispose()
    {
        try
        {
            _session.Dispose();
        }
        finally
        {
            GameplayCVars.AiModel.Value = _previousModel;
            GameplayCVars.TimeOfDay.Value = _previousHour;
        }
    }

    public static double Horizontal(Vector3d p, Vector3d q) =>
        Math.Sqrt(((p.X - q.X) * (p.X - q.X)) + ((p.Y - q.Y) * (p.Y - q.Y)));

    /// <summary>Gets the level's awake guards the modern mind runs.</summary>
    public static List<(SoldierView View, Igi1HumanAi Brain, GuardMind Mind)> ActiveGuards(SoldierSimulation soldiers, Igi1Stealth stealth) =>
        [.. soldiers.BrainPairsForTesting
            .Where(pair => !pair.Key.IsDead && ConditionalContainerGate.IsTaskActive(pair.Key.Soldier) && stealth.MindOf(pair.Value) is not null)
            .Select(pair => (pair.Key, pair.Value, stealth.MindOf(pair.Value)!))];

    /// <summary>Finds a spot in front of the guard, level with his feet, inside his cone with a clear line of sight.</summary>
    public static Vector3d SpotSeenBy(Igi1HumanAi guard, double first = 8.0)
    {
        if (SpotInSightOf(guard, first) is { } seen)
        {
            return seen;
        }

        Vector3d forward = guard.Orientation.Transposed().Transform(new Vector3d(0.0, 1.0, 0.0));
        return new Vector3d(guard.Position.X + (forward.X * 8 * Metre), guard.Position.Y + (forward.Y * 8 * Metre), guard.Position.Z);
    }

    /// <summary>
    /// Finds a spot in front of the guard as he stands, level with his feet, inside his cone with a clear line of sight, or
    /// <see langword="null"/> where he looks at nothing but a wall.
    /// </summary>
    public static Vector3d? SpotInSightOf(Igi1HumanAi guard, double first = 8.0)
    {
        foreach (double metres in new[] { first, 8.0, 12.0, 6.0, 15.0, 4.0 })
        {
            foreach (double degrees in new[] { 0.0, 15.0, -15.0, 30.0, -30.0 })
            {
                double yaw = degrees * Math.PI / 180.0;
                Vector3d direction = guard.Orientation.Transposed().Transform(new Vector3d(Math.Sin(yaw), Math.Cos(yaw), 0.0));
                Vector3d candidate = new(guard.Position.X + (direction.X * metres * Metre), guard.Position.Y + (direction.Y * metres * Metre), guard.Position.Z);
                Vector3d mark = candidate + new Vector3d(0.0, 0.0, Igi1HumanAi.DetectionMarkAboveFeet(crouching: false));
                (_, bool inCone, bool clear, _, _) = guard.ProbeDetection(mark);
                if (inCone && clear)
                {
                    return candidate;
                }
            }
        }

        return null;
    }

    // A place on the guards' own paths, forty metres and more from where the player stood and near its height, that none of
    // them can see from where he stands now.
    public static Vector3d SpotNobodySees(List<(SoldierView View, Igi1HumanAi Brain, GuardMind Mind)> guards, Vector3d from)
    {
        SearchGraph graph = guards[0].Mind.Agent.SearchGraph ?? throw new InvalidOperationException("the guards have no paths");
        for (int i = 0; i < graph.Count; i++)
        {
            Vector3d node = graph.Position(i);
            Vector3d mark = node + new Vector3d(0.0, 0.0, Igi1HumanAi.DetectionMarkAboveFeet(crouching: false));
            double away = Horizontal(node, from);
            if (away >= 40 * Metre && away <= 200 * Metre && Math.Abs(node.Z - from.Z) < 3 * Metre
                && guards.TrueForAll(g => !g.Mind.Agent.CanSee(g.Brain.EyePosition(), mark)))
            {
                return node;
            }
        }

        throw new InvalidOperationException("no place out of every guard's sight");
    }
}
