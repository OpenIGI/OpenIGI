using OpenIGI.UI.Animation;

namespace OpenIGI.Presentation.Rendering;

/// <summary>
/// A prompt's own wall clock: which offer is on screen, how far it has faded up, and how far its entry pop has run.
/// </summary>
/// <typeparam name="T">What the prompt shows.</typeparam>
/// <param name="identity">Names an offer, so a different one is a new prompt that pops in rather than the same one moved.</param>
/// <remarks>
/// <para>
/// State the renderer must not own, for the reason <c>BinocularOptics</c> does not: the fade is measured in real seconds so it
/// runs at the same rate at any frame rate, and it has to survive the frames when nothing is offered at all, otherwise the
/// prompt vanishes the instant the offer ends instead of falling away.
/// </para>
/// <para>
/// The last offer is kept while it fades out, so the prompt fades where it stood rather than jumping or blinking off.
/// </para>
/// </remarks>
public class PromptAnimation<T>(Func<T, int> identity)
    where T : struct
{
    /// <summary>How long the prompt takes to reach full opacity.</summary>
    public const float FadeInSeconds = 0.11f;

    /// <summary>How long the prompt takes to fade away once nothing is offered.</summary>
    public const float FadeOutSeconds = 0.08f;

    /// <summary>How long the entry pop takes to settle.</summary>
    public const float PopSeconds = 0.22f;

    // The largest step the clock accepts, so a hitch cannot skip the animation.
    private const float MaxStepSeconds = 0.1f;

    private readonly Func<T, int> _identity = identity ?? throw new ArgumentNullException(nameof(identity));
    private T? _target;
    private float _opacity;
    private float _pop;

    /// <summary>Gets the offer being drawn, which outlives the live one by exactly its fade.</summary>
    public T? Visible => _opacity > 0f ? _target : null;

    /// <summary>Gets the fade, in <c>[0,1]</c>.</summary>
    public float Opacity => _opacity;

    /// <summary>Gets the eased entry scale, in <c>[0,1]</c>.</summary>
    public float Pop => Easing.Evaluate(Ease.OutBack, _pop);

    /// <summary>Advances the clock with this frame's real elapsed time.</summary>
    /// <param name="target">What is offered now, or <see langword="null"/> for nothing.</param>
    /// <param name="elapsedSeconds">Real wall-clock seconds since the previous frame.</param>
    public void Update(T? target, float elapsedSeconds)
    {
        float step = Math.Clamp(elapsedSeconds, 0f, MaxStepSeconds);
        if (target is { } offered)
        {
            // A different offer is a new prompt, not the same one moved: restart the pop so it lands on the new thing instead of
            // sliding across the screen to it.
            if (_target is not { } shown || _identity(shown) != _identity(offered))
            {
                _pop = 0f;
            }

            _target = offered;
            _opacity = MathF.Min(1f, _opacity + (step / FadeInSeconds));
            _pop = MathF.Min(1f, _pop + (step / PopSeconds));
            return;
        }

        _opacity = MathF.Max(0f, _opacity - (step / FadeOutSeconds));
        if (_opacity <= 0f)
        {
            _target = null;
            _pop = 0f;
        }
    }

    /// <summary>Drops the prompt outright, for a mission change or a cut that must not fade.</summary>
    public void Reset()
    {
        _target = null;
        _opacity = 0f;
        _pop = 0f;
    }
}
