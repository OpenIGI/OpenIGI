using OpenIGI.Game.CloseCombat.Animation;

namespace OpenIGI.Game.CloseCombat.Front;

/// <summary>
/// How fast a face-to-face fight runs the world's clock: slowed through a window, so the answer has time to be given, and back at
/// speed the moment it is given, missed or the take moves on.
/// </summary>
/// <remarks>
/// <para>
/// <b>A chain going in.</b> From where the blow commits, inside the window that follows it, the clock is slowed so the rest of
/// the window lasts <see cref="GameplayCVars.CloseCombatWindowSeconds"/> of real time: a window a quarter of a second long is
/// stretched about seven times.
/// </para>
/// <para>
/// <b>A blow coming in.</b> Its window, open from the take's start, is stretched the same way, but never sped up: a window
/// already longer than the stretch plays at speed.
/// </para>
/// <para>
/// <b>An authored slow span.</b> A take may mark a stretch to be slowed outright, to a fifth.
/// </para>
/// <para>
/// A plain reading of the fight's state, so a save, a co-op snapshot or a replay put back mid-window slows exactly as the
/// original did. Only how fast the ticks come is changed, never what they do; where the clock is shared it is not slowed at all
/// (the host's concern).
/// </para>
/// </remarks>
public static class FrontSlowMotion
{
    /// <summary>The clock through an authored slow span.</summary>
    public const float SpanScale = 0.2f;

    /// <summary>Gets the clock a fight runs the world at now.</summary>
    /// <param name="fight">The fight, or <see langword="null"/> where none is under way.</param>
    /// <param name="windowSeconds">How long a window is stretched to, in real seconds; nought or less for no slowing.</param>
    /// <returns>The scale, from just above nought to one.</returns>
    public static float Scale(FrontFight? fight, float windowSeconds)
    {
        if (fight is null || fight.Node == FrontNode.Done || windowSeconds <= 0f || fight.Take.Seconds <= 0f)
        {
            return 1f;
        }

        float scale = 1f;
        foreach (MotionEvent mark in fight.Take.Marks)
        {
            if (mark.Kind == MotionEventKind.Slow && mark.Spans(fight.Progress))
            {
                scale = MathF.Min(scale, SpanScale);
            }
        }

        // An answer given, a wrong key or a missed window: Wanted is none, and the clock is back at speed.
        if (fight.Wanted == FrontKey.None || Window(fight) is not { } window)
        {
            return scale;
        }

        float from = fight.Node == FrontNode.Counter ? window.At : CommitIn(fight, window);
        if (fight.Progress < from)
        {
            return scale;
        }

        float stretched = (window.End - from) * fight.Take.Seconds / windowSeconds;
        return MathF.Min(scale, Math.Clamp(stretched, 0.01f, 1f));
    }

    // The window open now.
    private static MotionEvent? Window(FrontFight fight)
    {
        foreach (MotionEvent mark in fight.Take.Marks)
        {
            if (mark.Kind == MotionEventKind.Window && mark.Spans(fight.Progress))
            {
                return mark;
            }
        }

        return null;
    }

    // Where a chain's blow commits within its window: the window's start where the commit falls before it or there is none.
    private static float CommitIn(FrontFight fight, MotionEvent window)
    {
        foreach (MotionEvent mark in fight.Take.Marks)
        {
            if (mark.Kind == MotionEventKind.Commit && mark.At >= window.At && mark.At <= window.End)
            {
                return mark.At;
            }
        }

        return window.At;
    }
}
