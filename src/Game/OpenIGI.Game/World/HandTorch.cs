using OpenIGI.Core.Numerics;

namespace OpenIGI.Game.World;

/// <summary>A torch someone in the level carries lit, for the renderer to light with. <b>Not retail.</b></summary>
/// <param name="Lens">Where its lens is, in metres.</param>
/// <param name="Aim">Which way it points: a unit vector in world space.</param>
public readonly record struct HandTorch(Vector3d Lens, Vector3f Aim);
