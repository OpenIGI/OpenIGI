using OpenIGI.Formats.Animation;
using OpenIGI.Game.World;
using OpenIGI.Presentation.Rendering;
using OpenIGI.Rendering;

namespace OpenIGI.Presentation.Igi2.ViewModel;

public sealed partial class Igi2ViewModelRenderer
{
    // A fast-moving body drawn in the pose between its last two skins, turned joint by joint and skinned for the frame (see
    // PoseArc), in place of the straight blend of the two; false where the straight blend draws it. Skinned once a frame however
    // many passes draw it: the frame's pose takes the current stream and the last frame's the previous one, so the picture is
    // the current stream whole and the last frame's vertex the previous stream whole.
    private bool ArcBetween(Part part, long tick, float between)
    {
        if (between >= 1f || part.ArcTicks <= 0 || part.SkinTick != tick || part.PreviousSkinTick != tick - 1
            || part.PreviousSkinnedPose is not { } from || part.SkinnedPose is not { } to || from.BoneCount != to.BoneCount
            || part.Skin is not { } skin || !part.Mesh.IsValid)
        {
            return false;
        }

        if (part.ArcFrame != _worldFrame)
        {
            try
            {
                skin.Skin(BonePose.Blend(from, to, between), (float)(1.0 / WorldScene.UnitsPerMetre), part.Vertices, part.SkinnedMorph);
                _device.UpdateAnimatedMesh(part.Mesh, part.Vertices);
            }
            catch (Exception ex) when (ex is ArgumentException or GraphicsDeviceException)
            {
                part.ArcTicks = 0;
                return false;
            }

            part.ArcFrame = _worldFrame;
        }

        part.LastPoseBlend = 0f;
        part.LastDrawnSkinTick = part.SkinTick;
        _device.SetPoseInterpolation(0f, 1f);
        return true;
    }
}
