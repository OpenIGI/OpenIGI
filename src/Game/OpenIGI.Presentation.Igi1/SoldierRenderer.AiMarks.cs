using OpenIGI.Core.Numerics;
using OpenIGI.Game.Ai;

namespace OpenIGI.Presentation.Igi1;

/// <summary>The AI debug view (<c>ai_debug</c>): what the modern mind's guards think, read from the level's simulation.</summary>
public sealed partial class SoldierRenderer
{
    /// <inheritdoc/>
    public void CollectAiMarks(Vector3d eye, double range, int level, List<AiDebugMark> into) =>
        _sim.Stealth?.CollectDebugMarks(eye, range, level, into);
}
