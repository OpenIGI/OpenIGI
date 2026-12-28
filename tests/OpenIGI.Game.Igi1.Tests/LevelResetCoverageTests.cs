using System.Reflection;
using OpenIGI.Game.Igi1.World;
using OpenIGI.Game.World;
using Xunit;

namespace OpenIGI.Game.Igi1.Tests;

/// <summary>
/// Everything the played mission holds is either put back by a match's new round (<see cref="ILevelReset"/>) or named here,
/// with why it needs nothing: a part added later fails this until it is one or the other, so it cannot be forgotten.
/// </summary>
public sealed class LevelResetCoverageTests
{
    // The parts a round puts back: each must take ILevelReset (MissionState.LevelParts / MissionWorld.LevelParts list them).
    private static readonly HashSet<string> Reset =
    [
        nameof(MissionWorld.Doors),
        nameof(MissionWorld.Elevators),
        nameof(MissionWorld.Interactions),
        nameof(MissionWorld.GunPickups),
        nameof(MissionWorld.GenericPickups),
        nameof(MissionWorld.AlarmSpeakers),
        nameof(MissionWorld.Destructibles),
        nameof(MissionWorld.LampDamage),
        nameof(MissionWorld.SecurityCameras),
        nameof(MissionWorld.RotatingObjects),
        nameof(MissionWorld.Objectives),
    ];

    // The rest, and why a round needs nothing of them.
    private static readonly Dictionary<string, string> Exempt = new()
    {
        // Data the level was loaded with: play reads it and never changes it.
        [nameof(MissionState.AmmoTypes)] = "data",
        [nameof(MissionState.WeaponTypes)] = "data",
        [nameof(MissionState.Materials)] = "data",
        [nameof(MissionState.MagicObjects)] = "data",
        [nameof(MissionState.VehiclePhysics)] = "data",
        [nameof(MissionState.Terrain)] = "data",
        [nameof(MissionState.Ground)] = "data",
        [nameof(MissionState.Geometry)] = "model and material lookup shared for the lifetime of the level",
        [nameof(MissionState.SectorCull)] = "data: the level's buildings and rooms, decided afresh for every view",
        [nameof(MissionState.LevelRoot)] = "data: an arena keeps every task (pickups keep theirs when taken)",
        [nameof(MissionWorld.MapLogic)] = "reset through MissionWorld.MapLogicReset in the round reset list",
        [nameof(MissionWorld.MapWorld)] = "adapter for MapLogic, whose reset restarts the tasks that restore removed objects",
        [nameof(MissionWorld.AiConfig)] = "data",
        [nameof(MissionWorld.AnimationTriggers)] = "data",
        [nameof(MissionWorld.MineFieldExpressions)] = "reads the variables, holds none",
        [nameof(MissionState.Spins)] = "IGI 2's",
        [nameof(MissionState.Solids)] = "moved by the parts that own its entries, as they go back",
        [nameof(MissionState.Bodies)] = "wiring: who can be shot",
        [nameof(MissionState.Joined)] = "wiring: who can be seen and blasted",
        [nameof(MissionWorld.GuardRounds)] = "resolves a guard's shot as it is fired; nothing in flight",
        [nameof(MissionState.Collision)] = "a view of Solids and the terrain",
        [nameof(MissionState.CutsceneFrameShown)] = "a view of Cutscenes",
        [nameof(MissionState.Scenes)] = "a view of Cutscenes",
        [nameof(MissionState.PlayerMissiles)] = "a view of Player: its rockets, cleared by the title",
        [nameof(MissionWorld.LevelExpressions)] = "a view of Cutscenes: holds compiled expressions, no state",
        [nameof(MissionWorld.Expressions)] = "the same view, as the host reads it",
        [nameof(MissionState.Progress)] = "a view of Objectives",
        [nameof(MissionState.Placements)] = "a view of the registries",
        [nameof(MissionState.PlacementVariants)] = "a view of Interactions",
        [nameof(MissionState.LyingGuns)] = "a view of GunPickups",
        [nameof(MissionState.StatusCameras)] = "a view of SecurityCameras",
        [nameof(MissionState.VehicleRoundOwner)] = "set and cleared around one cast",
        [nameof(MissionWorld.PlayerStandIn)] = "a view of PlayerTask",
        [nameof(MissionWorld.Partners)] = "a view of NetworkPlayers / ShownPartners",

        // Put back by the title's reset itself (Igi1Gameplay.ResetToLevelStart, MissionWorld.LevelParts).
        [nameof(MissionWorld.RetailWorld)] = "MissionWorld.LevelParts: its panes of glass",
        [nameof(MissionWorld.MineFields)] = "MissionWorld.LevelParts: their waits",
        [nameof(MissionWorld.ShownProjectiles)] = "cleared by Igi1Gameplay.ResetToLevelStart",
        [nameof(MissionWorld.VehicleMissiles)] = "cleared by Igi1Gameplay.ResetToLevelStart",
        [nameof(MissionWorld.ViewTakeover)] = "cleared by Igi1Gameplay.ResetToLevelStart, with each player's ControlTaken",
        [nameof(MissionWorld.OfferedPrompt)] = "asked for again on every tick the player updates",
        [nameof(MissionWorld.SceneClock)] = "a single-player mission's time, put back when its level starts (Igi1MissionSystems); a round scores none",

        // Held still in an arena, so a round finds them as the last did.
        [nameof(MissionWorld.Cutscenes)] = "held in an arena (CutsceneRuntime.Held)",
        [nameof(MissionWorld.Soldiers)] = "an arena has none (ArenaLevel.RemoveSoldiers)",

        // The players: the match puts each back at a spawn, restocked.
        [nameof(MissionWorld.PlayerLife)] = "the match's respawn; its washes are the local screen's, over in a moment",
        [nameof(MissionWorld.Player)] = "the match's respawn; its grenades, rockets and marks cleared by the title",
        [nameof(MissionWorld.PlayerTask)] = "the match's respawn",
        [nameof(MissionWorld.PlayerEvents)] = "wiring",
        [nameof(MissionWorld.NetworkPlayers)] = "the match's respawn; their projectiles and marks cleared by the title",
        [nameof(MissionWorld.ShownPartners)] = "the snapshots' to show",

        // Running on whatever the round is: sounds and effects that follow the level's state, the streams of chance.
        [nameof(MissionWorld.Ambience)] = "follows where the listener stands",
        [nameof(MissionWorld.SmokePlumes)] = "level emitters that follow their expressions",
        [nameof(MissionWorld.Computer)] = "the map screen, closed by the respawn",
        [nameof(MissionWorld.MissileStream)] = "a stream of chance",
        [nameof(MissionState.ShotRandom)] = "a stream of chance",
        [nameof(MissionState.SoundRandom)] = "a stream of chance",
    };

    [Fact]
    public void Every_part_of_the_played_mission_is_reset_by_a_round_or_named_as_needing_nothing()
    {
        string[] unlisted = [.. Parts().Where(p => !Reset.Contains(p.Name) && !Exempt.ContainsKey(p.Name)).Select(p => p.Name).Order()];
        Assert.True(unlisted.Length == 0, $"Not reset by a round, nor named as needing nothing: {string.Join(", ", unlisted)}.");

        string[] gone = [.. Reset.Concat(Exempt.Keys).Where(name => Parts().All(p => p.Name != name)).Order()];
        Assert.True(gone.Length == 0, $"Named here but no longer held: {string.Join(", ", gone)}.");
    }

    [Fact]
    public void Each_part_a_round_resets_takes_the_reset()
    {
        foreach (PropertyInfo part in Parts().Where(p => Reset.Contains(p.Name)))
        {
            Assert.True(typeof(ILevelReset).IsAssignableFrom(part.PropertyType), $"{part.Name} ({part.PropertyType.Name}) does not take ILevelReset.");
        }
    }

    // Every object the mission holds: values (flags, counters, positions) and callbacks are the parts' own business.
    private static IEnumerable<PropertyInfo> Parts() =>
        typeof(MissionWorld).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(static p => !p.PropertyType.IsValueType
                && p.PropertyType != typeof(string)
                && !typeof(Delegate).IsAssignableFrom(p.PropertyType)
                && !IsCallbackList(p.PropertyType));

    private static bool IsCallbackList(Type type) => type.IsGenericType && type.GetGenericArguments().Any(static a => typeof(Delegate).IsAssignableFrom(a));
}
