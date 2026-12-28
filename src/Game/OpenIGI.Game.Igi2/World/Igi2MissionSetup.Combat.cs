using OpenIGI.Game.Igi2.Collision;
using OpenIGI.Game.Igi2.Player;
using OpenIGI.Game.Igi2.Weapons;
using OpenIGI.Game.Physics;

namespace OpenIGI.Game.Igi2.World;

internal sealed partial class Igi2MissionSetup
{
    private void PrepareCombat(Igi2TitlePlayer player, Igi2PlayerWeapons? weapons)
    {
        // The panes of glass the buildings hang, each made as the level's objects are, drawing its threshold from the run stream.
        player.Glass = Interaction.Igi2GlassContainer.Build(world, models, player.Human.Random, explosions: null);
        if (weapons is not null)
        {
            weapons.Effects = new Igi2LevelWeaponEffects(sounds, () => player.Human.View.Position, Igi2Gameplay.LevelAi(request.Services), player.EjectCasing);
            weapons.ImpactEffects = new Igi2LevelImpactEffects(sounds, Igi2Gameplay.LevelAi(request.Services));
        }

        if (!request.Services.TryGet(out Igi2GameMaterials? materials))
        {
            return;
        }

        // A face-to-face fight is had only across a line the level's solid models leave clear, as a pickup is reached.
        player.Human.FrontLineClear = (from, to) => world.LineOfSight(new WorldLineOfSight(from, to, materials), Pickups.Igi2GunPickup.SightGroups);

        if (weapons is not null)
        {
            weapons.World = new Igi2LevelGunShotWorld(world, materials, Igi2Gameplay.LevelAi(request.Services));
            if (request.Services.TryGet(out PhysicsObjectTypes? physicsTypes))
            {
                PrepareGrenades(player, weapons, materials, physicsTypes);
            }
        }

        if (request.Services.TryGet(out Igi2HumanWeapons? armoury))
        {
            player.Human.Pickups = Pickups.Igi2PickupList.Build(request.World.LevelRoot, armoury.Tables, models, world, materials);
            player.Human.Pickups.Collision = world;
            player.Human.Pickups.Dynamic = player.Dynamic;
            player.Human.Pickups.Random = player.Human.Random;
            player.Human.Pickups.PlaySound = (name, at) => sounds.New(name, at);
        }
    }

    private void PrepareGrenades(
        Igi2TitlePlayer player, Igi2PlayerWeapons weapons, Igi2GameMaterials materials, PhysicsObjectTypes physicsTypes)
    {
        Igi2ExplosionWorld explosions = new(player.Human.Random, world, materials, player.Dynamic)
        {
            Effects = new Igi2LevelExplosionEffects(sounds, Igi2Gameplay.LevelAi(request.Services)),
        };
        if (weapons.ImpactEffects is Igi2LevelImpactEffects impacts)
        {
            impacts.Explosions = explosions;
        }

        if (player.StoodFor is null)
        {
            explosions.AddTarget(player.Human);
        }

        foreach (Interaction.Igi2Glass pane in player.Glass!.Panes)
        {
            pane.Explosions = explosions;
            explosions.AddTarget(pane);
        }

        // A thrown object breaks the glass it strikes and goes on through it (Glass_PhysicsObjHitHandler), and goes on
        // through water.
        Interaction.Igi2GlassContainer panes = player.Glass!;
        Physics.Igi2PhysicsWorld flight = new(world, materials, static owner => !Igi2ObjectCollision.PassesThrough(owner))
        {
            Hit = (owner, thrown) =>
            {
                // Water_PhysicsObjHitHandler: water lets a thrown object through.
                if (owner is WaterTask)
                {
                    return true;
                }

                if (owner is Collision.Igi2CollisionOwner { GlassKey: { } key } && panes.Find(key) is { } glass)
                {
                    glass.PhysicsHit(thrown.Position);
                    return true;
                }

                return false;
            },
        };
        Igi2Grenades grenades = new(physicsTypes, models, flight, player.Dynamic)
        {
            Effects = explosions,
            Explosions = explosions,
            MissileSounds = sounds,
        };
        if (request.Services.TryGet(out OpenIGI.Game.Weapons.MissileRandom? missileStream))
        {
            grenades.MissileStream = missileStream.Random;
        }

        weapons.Grenades = grenades;
        player.Grenades = grenades;
        player.Explosions = explosions;
    }
}
