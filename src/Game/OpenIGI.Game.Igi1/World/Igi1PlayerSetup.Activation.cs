using OpenIGI.Core.Diagnostics;
using OpenIGI.Core.Numerics;
using OpenIGI.Game.Hosting;
using OpenIGI.Game.Player;
using OpenIGI.Game.World;

namespace OpenIGI.Game.Igi1.World;

public sealed partial class Igi1PlayerSetup
{
    internal MissionRig Prepare(MissionLevelBuild build, MissionLaunch launch)
    {
        ObjectCollisionIndex solids = build.Solids ?? throw new InvalidOperationException("Player placement requires scene collision.");
        Begin(build.Loaded, build.LevelRoot, solids,
            build.MissionText ?? throw new InvalidOperationException("Player setup requires mission strings."));
        mission.ArmSoldiers(build.Loaded, Weapons);
        ArmVehicles(build.Loaded, build.LevelRoot);
        Configure();

        bool usesViewRig = UseViewRig();
        bool hasLoadout = CarryDeclaredLoadout(build.LevelRoot, out bool carried);
        if (hasLoadout)
        {
            ConnectSoldiers(sounds.PlayRicochet);
        }

        WorldScene scene = build.Scene ?? throw new InvalidOperationException("Player placement requires a prepared scene.");
        Vector3d opening = launch.Opening ?? SceneOpening.Position(scene, launch.OpeningHeight);
        bool stood = Stand(build.LevelRoot, mission.Ground, solids, opening, launch.OpeningYaw, out PlayerSpawnPoint spawn);
        bool hasBody = stood && BodyAnimations is { } clips && !string.IsNullOrEmpty(spawn.Model)
            && mission.LoadPlayerBody(build.Loaded, spawn.Model, clips, spawn.Position, spawn.Gamma,
                launch.BorrowLevel, launch.PlayerLook);
        if (!stood)
        {
            build.Logger.Warning("Player", "Nothing to stand on at the level's spawn.");
        }

        return new MissionRig(Weapons, usesViewRig, hasLoadout, carried, stood, hasBody);
    }
}
