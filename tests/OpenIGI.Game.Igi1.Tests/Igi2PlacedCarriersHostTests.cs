using OpenIGI.Engine.Tasks;
using OpenIGI.Formats;
using OpenIGI.Game.Igi2.Collision;
using OpenIGI.Game.World;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Game.Igi1.Tests;

/// <summary>
/// I.G.I. 2's solids of a Project I.G.I. level, as a mod that walks I.G.I. 2's player and soldiers through it keeps them: each
/// out of the level while Project I.G.I.'s collision lets bodies through it, and a lift shaft's volumes out of their movement.
/// </summary>
/// <remarks>
/// Followed by pose alone, they were invisible walls (reported 2026-12-05): an open gate or lift door where it hung shut, the
/// shaft volumes at every lift's doorway, a hidden or destroyed object where it had stood.
/// </remarks>
public sealed class Igi2PlacedCarriersHostTests
{
    // The collision mesh level a human moves by, I.G.I. 2's footing's iMesh.
    private const int HumanMesh = 1;

    [RequiresGameDataFact]
    public void Igi2s_solids_leave_the_level_as_project_igis_collision_lets_bodies_through()
    {
        WorldScene scene = RetailIgi1RenderGroupTests.SceneFor(3);
        ObjectCollisionIndex host = ObjectCollisionIndex.Build(scene.Placements);
        Dictionary<WorldPlacement, Igi2RigidObject> solids = new(ReferenceEqualityComparer.Instance);
        Igi2PlacedCollision.Build(scene.Placements, AssetFormatProfile.Igi1.Collision, null, null, static m => m, solids);
        Igi2PlacedCarriers carriers = new(solids, host);

        // The lift shafts' volumes do not stop a body boarding the car, as Project I.G.I.'s human trace leaves them out.
        (WorldPlacement Placement, Igi2RigidObject Solid)[] shafts = [.. solids
            .Where(static s => s.Key.Instance.Name.StartsWith("colbox", StringComparison.OrdinalIgnoreCase))
            .Select(static s => (s.Key, s.Value))];
        Assert.NotEmpty(shafts);
        Assert.All(shafts, static s => Assert.Null(s.Solid.Mesh(HumanMesh)));

        // A door standing open lets bodies through; shut, it stops them again.
        (WorldPlacement door, Igi2RigidObject leaf) = solids.First(static s => s.Key.Owner is DeclaredTask { Type.Name: "Door" });
        carriers.Follow();
        Assert.True(leaf.IsInWorld);
        host.SetPassable(door.Owner, true);
        carriers.Follow();
        Assert.False(leaf.IsInWorld);
        host.SetPassable(door.Owner, false);
        carriers.Follow();
        Assert.True(leaf.IsInWorld);

        // An object taken out of the world (a cutscene's, hidden) is out of I.G.I. 2's too, until it is put back.
        (WorldPlacement prop, Igi2RigidObject solid) = solids.First(s => s.Key.Owner is not DeclaredTask { Type.Name: "Door" } && host.TryGetPose(s.Key, out _, out _));
        Assert.True(host.SetAway(prop, true));
        carriers.Follow();
        Assert.False(solid.IsInWorld);
        host.SetAway(prop, false);
        carriers.Follow();
        Assert.True(solid.IsInWorld);
    }
}
