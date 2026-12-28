using OpenIGI.Core.Numerics;
using OpenIGI.Game.Igi2.Ai;
using OpenIGI.Game.Igi2.Ai.Runtime;
using OpenIGI.Game.Igi2.Collision;
using OpenIGI.Game.Igi2.Detection;
using OpenIGI.Game.Igi2.Player;
using OpenIGI.Game.Igi2.Soldiers;
using OpenIGI.Game.Igi2.World;
using OpenIGI.Game.Physics;
using Xunit;

namespace OpenIGI.Game.Igi2.Tests;

/// <summary>Serializes the optional body-search setting.</summary>
[CollectionDefinition(nameof(BodyDiscoverySettings), DisableParallelization = true)]
public sealed class BodyDiscoverySettings;

/// <summary>The sequel supplies its own eye, team filter, collision exclusions and memory of discovered bodies.</summary>
[Collection(nameof(BodyDiscoverySettings))]
public sealed class Igi2BodyDiscoveryTests
{
    [Fact]
    public void A_guard_retries_an_obstructed_friend_but_ignores_enemies_and_bodies_already_seen()
    {
        var (_, animation, surroundings) = Igi2PlayerFakes.OnFloor();
        Igi2HumanSoldier guard = new(new Igi2NoWeaponControl(), animation, surroundings) { Team = 1 };
        Igi2HumanSoldier body = new(new Igi2NoWeaponControl(), animation, surroundings)
        {
            Team = 2,
            Position = new Vector3d(0, 4096, 500),
        };
        body.SetDeadLatch(true);
        SightQuery query = new();
        int tick = 10;
        Igi2AiWorld world = new()
        {
            LevelTick = () => tick,
            Humans = [guard, body],
            Detection = new Igi2DetectionWorld(query, new Igi2GameMaterials()),
        };
        Igi2HumanAi mind = new(world, new Igi2HumanAiTask(), guard);
        mind.UpdateInternalData();
        GameplayCVars.BodyDiscovery.Override(true);
        try
        {
            mind.Run(guard);
            Assert.Empty(query.Lines);
            body.Team = guard.Team;
            tick = 19;
            mind.Run(guard);
            Assert.Empty(query.Lines);
            tick = 20;
            mind.Run(guard);
            WorldLineOfSight sight = Assert.Single(query.Lines);
            Assert.Equal(guard.OriginalViewPosition, sight.Start);
            Assert.Equal(new Vector3d(0, 4096, 1728.8), sight.End);
            Assert.False(sight.Includes!(guard));
            Assert.False(sight.Includes!(body));
            Assert.True(sight.Includes!(new object()));

            query.Clear = true;
            tick = 30;
            mind.Run(guard);
            Assert.Equal(2, query.Lines.Count);
            tick = 40;
            mind.Run(guard);
            Assert.Equal(2, query.Lines.Count);
        }
        finally
        {
            GameplayCVars.BodyDiscovery.ClearOverride();
        }
    }

    private sealed class SightQuery : IIgi2SightQuery
    {
        public List<WorldLineOfSight> Lines { get; } = [];
        public bool Clear { get; set; }

        public bool LineOfSight(WorldLineOfSight sight, uint groups)
        {
            Lines.Add(sight);
            return Clear;
        }
    }
}
