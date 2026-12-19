namespace OpenIGI.Game.Animation;

/// <summary>How a man in cover looks out from it.</summary>
public enum PeekKind : byte
{
    /// <summary>He is not peeking: no cover, or cover he stands in the open of.</summary>
    None,

    /// <summary>Over low cover: crouched down behind it, risen to see over it.</summary>
    Over,

    /// <summary>Round the left side of a wall: upright behind it, leaned out past its edge.</summary>
    Left,

    /// <summary>Round the right side of a wall.</summary>
    Right,
}

/// <summary>How far out of his cover a man is, and which way he looks out of it: what <see cref="PeekPose"/> poses.</summary>
/// <param name="Kind">The way he peeks.</param>
/// <param name="Amount">How far out, nought (hidden) to one (looking out).</param>
public readonly record struct BodyPeek(PeekKind Kind, float Amount)
{
    /// <summary>Gets how far down he is crouched, nought to one: all the way while hidden behind low cover.</summary>
    public float Duck => Kind == PeekKind.Over ? 1f - Math.Clamp(Amount, 0f, 1f) : 0f;

    /// <summary>Gets how far he leans out, minus one (all the way left) to one (all the way right).</summary>
    public float Lean => Kind switch
    {
        PeekKind.Left => -Math.Clamp(Amount, 0f, 1f),
        PeekKind.Right => Math.Clamp(Amount, 0f, 1f),
        _ => 0f,
    };
}
