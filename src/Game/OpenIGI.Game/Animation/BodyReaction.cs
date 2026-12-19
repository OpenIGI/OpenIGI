namespace OpenIGI.Game.Animation;

/// <summary>How hard something takes a man aback.</summary>
public enum ReactionKind : byte
{
    /// <summary>Nothing has.</summary>
    None,

    /// <summary>He takes notice: he draws himself up and leans to it.</summary>
    Small,

    /// <summary>He starts: his knees give and his shoulders duck.</summary>
    Big,

    /// <summary>He is caught off his guard: he recoils from it.</summary>
    Surprise,

    /// <summary>A round goes past him: his shoulders duck from it and are back.</summary>
    Flinch,

    /// <summary>Fire puts him down: he folds over his gun, away from it.</summary>
    Cower,
}

/// <summary>How far into a start a man is, and which side it came from: what <see cref="ReactionPose"/> poses.</summary>
/// <param name="Kind">How hard he is taken aback.</param>
/// <param name="Amount">How far into the pose he is, nought (none of it) to one (all of it).</param>
/// <param name="Side">Which side it came from, minus one (his left) to one (his right); nought for dead ahead or behind.</param>
public readonly record struct BodyReaction(ReactionKind Kind, float Amount, float Side)
{
    /// <summary>
    /// Gets how far into its pose a start is, so long after it began: quick in, eased back to what it holds at, and let go at the end.
    /// </summary>
    /// <param name="kind">How hard he is taken aback.</param>
    /// <param name="seconds">How long ago it began.</param>
    /// <param name="length">How long it lasts, in seconds.</param>
    /// <returns>Nought to one; nought before it began and once it is over.</returns>
    public static float AmountAt(ReactionKind kind, float seconds, float length)
    {
        (float attack, float settle, float held, float release) = kind switch
        {
            ReactionKind.Small => (0.2f, 0f, 1f, 0.3f),
            ReactionKind.Big => (0.1f, 0.35f, 0.45f, 0.4f),
            ReactionKind.Surprise => (0.12f, 0.4f, 0.6f, 0.35f),
            ReactionKind.Flinch => (0.1f, 0.1f, 0.5f, 0.15f),
            ReactionKind.Cower => (0.1f, 0.3f, 0.55f, 0.35f),
            _ => (0f, 0f, 0f, 0f),
        };
        if (kind == ReactionKind.None || seconds <= 0f || seconds >= length)
        {
            return 0f;
        }

        float amount = seconds < attack
            ? Ease(seconds / attack)
            : settle <= 0f ? held : 1f + ((held - 1f) * Ease((seconds - attack) / settle));
        float left = length - seconds;
        return left < release ? amount * Ease(left / release) : amount;
    }

    // A smoothstep: still at either end, quickest midway.
    private static float Ease(float amount)
    {
        float t = Math.Clamp(amount, 0f, 1f);
        return t * t * (3f - (2f * t));
    }
}
