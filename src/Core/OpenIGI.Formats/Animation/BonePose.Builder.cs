using OpenIGI.Core.Numerics;

namespace OpenIGI.Formats.Animation;

public sealed partial class BonePose
{
    /// <summary>Starts a sequence of edits that needs to read intermediate joint positions.</summary>
    /// <returns>A builder that leaves this pose and every published pose unchanged.</returns>
    public Builder Edit() => new(this);

    /// <summary>
    /// Applies dependent joint adjustments in one private copy of a pose. A pose in tick history or held by a view
    /// stays immutable even if a caller continues editing after publishing a result.
    /// </summary>
    public sealed class Builder
    {
        private BonePose _pose;
        private bool _writable;

        internal Builder(BonePose source) => _pose = source;

        /// <summary>Gets the rotations after the edits so far.</summary>
        public ReadOnlySpan<Matrix3f> Rotations => _pose.Rotations;

        /// <summary>Gets the positions after the edits so far.</summary>
        public ReadOnlySpan<Vector3f> Positions => _pose.Positions;

        /// <summary>Moves the whole body in the pose's frame.</summary>
        /// <param name="offset">The displacement of each bone.</param>
        public void Shift(Vector3f offset)
        {
            if (offset == Vector3f.Zero)
            {
                return;
            }

            Vector3f[] positions = Writable()._positions;
            for (int i = 0; i < positions.Length; i++)
            {
                positions[i] += offset;
            }
        }

        /// <summary>Rotates a joint and its descendants about the joint's current position.</summary>
        /// <param name="bone">The root of the subtree.</param>
        /// <param name="axis">The unit axis in the pose's frame.</param>
        /// <param name="angle">The rotation in radians.</param>
        public void TurnSubtree(int bone, Vector3f axis, float angle)
        {
            if (angle != 0f && (uint)bone < (uint)_pose.BoneCount)
            {
                Writable().TurnInPlace(bone, axis, angle);
            }
        }

        /// <summary>Publishes the current pose. Any later change starts a fresh copy.</summary>
        /// <returns>The edited pose, or the source when nothing changed.</returns>
        public BonePose Build()
        {
            _writable = false;
            return _pose;
        }

        private BonePose Writable()
        {
            if (!_writable)
            {
                _pose = _pose.CopyForEditing();
                _writable = true;
            }

            return _pose;
        }
    }
}
