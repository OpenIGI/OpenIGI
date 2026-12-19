using OpenIGI.Core.Numerics;

namespace OpenIGI.Game.Ai;

/// <summary>One thing the AI debug view (<c>ai_debug</c>) draws, in world metres. <b>Not retail.</b></summary>
/// <param name="From">Where a line starts, and where its label sits.</param>
/// <param name="To">Where the line ends: <paramref name="From"/> for a label alone.</param>
/// <param name="Color">Its colour, as <c>0xRRGGBBAA</c>.</param>
/// <param name="Label">What it says, or <see langword="null"/> for a bare line.</param>
public readonly record struct AiDebugMark(Vector3d From, Vector3d To, uint Color, string? Label);
