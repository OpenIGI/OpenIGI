namespace OpenIGI.Game.Animation;

/// <summary>What a man does with his body for a moment, of his own accord, over whatever else it is doing.</summary>
public enum GestureKind : byte
{
    /// <summary>Nothing.</summary>
    None,

    /// <summary>A hand up to his ear as he reports in.</summary>
    Radio,

    /// <summary>His head cocked, an ear to something he heard.</summary>
    Listen,

    /// <summary>His weight shifted onto one leg.</summary>
    ShiftWeight,

    /// <summary>A hand up to the back of his neck.</summary>
    RubNeck,

    /// <summary>His back arched as he stretches it.</summary>
    Stretch,
}

/// <summary>A gesture a body is part of the way into (<see cref="GesturePose"/>).</summary>
/// <param name="Kind">Which.</param>
/// <param name="Amount">How far into it he is, nought to one.</param>
/// <param name="Side">The side it is made to, along the body's right: one for the right, minus one for the left.</param>
public readonly record struct BodyGesture(GestureKind Kind, float Amount, float Side)
{
    /// <summary>Gets whether there is anything of it to draw.</summary>
    public bool IsNone => Kind == GestureKind.None || Amount <= 0f;

    /// <summary>
    /// Gets how far his head is cocked about the way he faces, radians, a positive one tipping its top to the left: an ear raised
    /// to the side he listens to.
    /// </summary>
    public float HeadRoll => Kind == GestureKind.Listen ? Amount * Math.Clamp(Side, -1f, 1f) * GesturePose.ListenRoll : 0f;

    /// <summary>Gets how far into a gesture a body is, a time into it: eased into it, held, and eased out of it by its end.</summary>
    /// <param name="kind">Which gesture.</param>
    /// <param name="seconds">How long since it began.</param>
    /// <param name="length">How long it lasts.</param>
    /// <returns>Nought to one; nought before it, after it and for none.</returns>
    public static float AmountAt(GestureKind kind, float seconds, float length)
    {
        (float attack, float release) = TimesOf(kind);
        if (kind == GestureKind.None || seconds <= 0f || seconds >= length)
        {
            return 0f;
        }

        float left = length - seconds;
        return Math.Min(Ease(seconds / attack), Ease(left / release));
    }

    /// <summary>Gets how long a gesture takes to come on and to let go, in seconds.</summary>
    /// <param name="kind">Which gesture.</param>
    /// <returns>The two times.</returns>
    public static (float Attack, float Release) TimesOf(GestureKind kind) => kind switch
    {
        GestureKind.Radio => (0.4f, 0.45f),
        GestureKind.Listen => (0.3f, 0.4f),
        GestureKind.ShiftWeight => (0.9f, 0.9f),
        GestureKind.RubNeck => (0.55f, 0.6f),
        GestureKind.Stretch => (0.8f, 0.7f),
        _ => (1f, 1f),
    };

    // A smoothstep: still at either end, quickest midway.
    private static float Ease(float amount)
    {
        float t = Math.Clamp(amount, 0f, 1f);
        return t * t * (3f - (2f * t));
    }
}
