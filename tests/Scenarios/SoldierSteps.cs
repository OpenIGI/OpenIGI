using OpenIGI.Core.Numerics;
using OpenIGI.Game.Igi1.Ai;

namespace OpenIGI.TestSupport.Scenarios;

/// <summary>Runs a complete actor tick when a test supplies its own level tasks.</summary>
internal static class SoldierSteps
{
    internal static void Step(this SoldierSimulation simulation, Vector3d enemy = default, bool enemyAlive = true)
    {
        simulation.TickStandalone(new SoldierEnemy(enemy, enemyAlive, null, false));
        simulation.EndTick();
    }
}
