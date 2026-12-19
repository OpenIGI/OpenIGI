namespace OpenIGI.Game.Animation.Ik;

/// <summary>
/// The manner a body is drawn turning and setting off in (<see cref="BodyTurn"/>, <see cref="BodyLean"/>): how fast its legs, its
/// trunk and its head come round after its facing, how far its facing may turn before its legs move at all, and how much it leans
/// into a start and back from a stop.
/// </summary>
/// <param name="HipsSpeed">How fast its hips turn on the spot at most, radians a second. Nought or less: <see cref="Plain"/>.</param>
/// <param name="TrunkSpeed">How fast its trunk turns toward its facing, radians a second.</param>
/// <param name="HeadSpeed">How fast its head turns to where it looks, ahead of its trunk, radians a second.</param>
/// <param name="Stays">
/// How far its facing may turn from its hips while it stands before its legs turn at all, radians: up to here the turn is its upper
/// body's alone.
/// </param>
/// <param name="Lean">How far it leans for each metre a second its speed has just changed by, radians.</param>
public readonly record struct TurnManner(float HipsSpeed, float TrunkSpeed, float HeadSpeed, float Stays, float Lean)
{
    /// <summary>
    /// Gets the plain manner: the legs after every turn at once, never faster than <see cref="IkTuning.MostTurnSpeed"/>, the trunk
    /// straight to where it leads them, the head as the trunk carries it, and no lean.
    /// </summary>
    public static TurnManner Plain { get; } = new(IkTuning.MostTurnSpeed, float.PositiveInfinity, 0f, 0f, 0f);

    /// <summary>Gets a value indicating whether this is no manner of its own: the body turns in the <see cref="Plain"/> one.</summary>
    public bool IsPlain => HipsSpeed <= 0f;

    /// <summary>Gets this manner, or the <see cref="Plain"/> one when it is none of its own.</summary>
    public TurnManner OrPlain => IsPlain ? Plain : this;
}
