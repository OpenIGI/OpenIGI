using OpenIGI.Core.Numerics;
using OpenIGI.Game;
using OpenIGI.Game.Ai.Stealth;
using OpenIGI.Game.Igi1.Ai;
using OpenIGI.Game.Igi1.Ai.Stealth;
using OpenIGI.Game.Igi1.Player;
using OpenIGI.Game.World;
using OpenIGI.Host;
using OpenIGI.Input;
using OpenIGI.Platform.Headless;
using OpenIGI.Presentation.Igi1;
using OpenIGI.Rendering.Headless;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Desktop.Tests;

/// <summary>What the tests that play mission one with the modern mind share: bringing it up, its guards, and where they see.</summary>
internal static class ModernGuardScenario
{
    private const double Metre = 4096.0;

    /// <summary>Brings mission 1 up under the modern mind and plays its first second.</summary>
    public static (GameHost Host, SoldierSimulation Soldiers, Igi1Stealth Stealth) StartMissionOne(AiScenarioSupport support, RecordingGraphicsDevice device, bool saves) =>
        StartMission(support, device, 1, saves);

    /// <summary>Brings a mission up under the modern mind and plays its first second.</summary>
    public static (GameHost Host, SoldierSimulation Soldiers, Igi1Stealth Stealth) StartMission(AiScenarioSupport support, RecordingGraphicsDevice device, int mission, bool saves, string? difficulty = null)
    {
        string number = mission.ToString(System.Globalization.CultureInfo.InvariantCulture);
        string[] arguments = saves
            ? ["-mission", number, "-skipcutscene", "-lockstep", "-frames", "1000000"]
            : ["-mission", number, "-skipcutscene", "-lockstep", "-nosave", "-frames", "1000000"];
        if (difficulty is not null)
        {
            arguments = [.. arguments, "-difficulty", difficulty];
        }

        GameHost host = support.Host(device, new HeadlessGameWindow(), arguments);
        host.Start();
        host.ScriptedViewInput = new InputState();
        SoldierRenderer? renderer = null;
        for (int i = 0; i < 20_000 && (renderer is null || host.Player() is null); i++)
        {
            Assert.True(host.Step());
            renderer = host.Soldiers();
        }

        Assert.NotNull(renderer);
        SoldierSimulation soldiers = renderer.Simulation;
        for (int i = 0; i < 100_000 && soldiers.TickCount < 30; i++)
        {
            Assert.True(host.Step());
        }

        return (host, soldiers, soldiers.Stealth ?? throw new InvalidOperationException("g_ai_model modern attached no modern mind"));
    }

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
            double away = AiScenarioSupport.Horizontal(node, from);
            if (away >= 40 * Metre && away <= 200 * Metre && Math.Abs(node.Z - from.Z) < 3 * Metre
                && guards.TrueForAll(g => !g.Mind.Agent.CanSee(g.Brain.EyePosition(), mark)))
            {
                return node;
            }
        }

        throw new InvalidOperationException("no place out of every guard's sight");
    }
}
