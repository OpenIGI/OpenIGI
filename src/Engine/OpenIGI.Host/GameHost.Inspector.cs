using OpenIGI.Core.Graphics;
using OpenIGI.Game.Ai;
using OpenIGI.Game.Player;
using OpenIGI.Game.World;
using OpenIGI.Host.DevTools;
using OpenIGI.Presentation;
using OpenIGI.Presentation.Cameras;

namespace OpenIGI.Host;

public sealed partial class GameHost
{
    // The eye and the lens the last frame was drawn with, which the inspector projects a selection through.
    private Camera3D _inspectorEye = Camera3D.Default;
    private float _inspectorTangent = 1f;
    private float _inspectorAspect = 16f / 9f;

    /// <summary>What the console's inspector reads of the host.</summary>
    /// <param name="host">The host.</param>
    private sealed class InspectedWorld(GameHost host) : IInspectedWorld
    {
        public ITitlePlayer? Player => host.TitlePlayer;

        public bool PlayerViewOrbits => host.Viewpoint?.OrbitsBody == true;

        public bool PlayerMode => host._playerMode;

        public bool PlayerDead => host._mission.IsPlayerDead;

        public FreeCamera? Camera => host._camera;

        public WorldScene? Scene => host._scene;

        public IWorldPresenter? World => host._world;

        public ITerrainPresenter? Terrain => host._terrain;

        public IGroundHeightField? Ground => host._mission.Ground;

        public ISoldierBodies? Soldiers => host._soldiers;
        public ISoldierRoster? Roster => host.ActorRoster;

        public IInspectableMission? Mission => host._mission as IInspectableMission;

        public Camera3D InspectorEye => host._inspectorEye;

        public float InspectorAspect => host._inspectorAspect;

        public float InspectorTangent => host._inspectorTangent;

        public int WindowWidth => host._window.Width;

        public int WindowHeight => host._window.Height;
    }
}
