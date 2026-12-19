namespace OpenIGI.Game.Animation;

/// <summary>Where a body looks, off the way it faces: what <see cref="Ik.LookChain"/> lays on its trunk, neck and head.</summary>
/// <param name="Turn">
/// How far the look is turned aside from the facing, radians, positive to the body's right: the whole of it, trunk and head together.
/// </param>
/// <param name="Trunk">How much of <paramref name="Turn"/> the trunk carries, radians, the same way; the neck and head carry the rest.</param>
/// <param name="Nod">How far the head is tipped, radians, positive up.</param>
public readonly record struct BodyLook(float Turn, float Trunk, float Nod)
{
    /// <summary>Gets a value indicating whether it is no look at all: straight along the facing.</summary>
    public bool IsNone => Turn == 0f && Trunk == 0f && Nod == 0f;

    /// <summary>The look let go a step: each part brought back toward straight by no more than the step.</summary>
    /// <param name="step">The most each part gives back, radians.</param>
    /// <returns>The look, nearer straight.</returns>
    public BodyLook Straightened(float step) =>
        new(LookLayers.Toward(Turn, 0f, step), LookLayers.Toward(Trunk, 0f, step), LookLayers.Toward(Nod, 0f, step));
}

/// <summary>How a body looks about in one frame of mind: how fast each layer of it turns, how far, and how long it holds a glance.</summary>
/// <param name="Across">How far to either side of the facing a glance of its own goes, radians; nought for none.</param>
/// <param name="Down">How far down a glance of its own goes, radians (nought or less).</param>
/// <param name="Up">How far up a glance of its own goes, radians.</param>
/// <param name="HeadSpeed">How fast the head turns, radians a second.</param>
/// <param name="TrunkSpeed">How fast the trunk turns, radians a second.</param>
/// <param name="TrunkDead">How far off what he looks at the trunk may stay, radians: it turns only for what lies beyond that.</param>
/// <param name="LeastHold">The least a glance of its own is held, in ticks.</param>
/// <param name="MostHold">The most a glance of its own is held, in ticks.</param>
public readonly record struct LookMode(
    float Across,
    float Down,
    float Up,
    float HeadSpeed,
    float TrunkSpeed,
    float TrunkDead,
    int LeastHold,
    int MostHold);

/// <summary>
/// A look turned layer by layer: the head goes straight to what he looks at, and the trunk comes after it, slower, and only as far
/// as brings what he looks at within its reach.
/// </summary>
/// <remarks><b>Not retail</b>: the original never turns a head apart from its body.</remarks>
public sealed class LookLayers
{
    /// <summary>Gets how far the look is turned aside, radians, positive to the right.</summary>
    public float Turn { get; private set; }

    /// <summary>Gets how much of the turn the trunk carries, radians.</summary>
    public float Trunk { get; private set; }

    /// <summary>Gets how far the head is tipped, radians, positive up.</summary>
    public float Nod { get; private set; }

    /// <summary>Gets the look as it stands.</summary>
    public BodyLook Look => new(Turn, Trunk, Nod);

    /// <summary>Steps the look toward what he looks at.</summary>
    /// <param name="turn">How far aside it lies, radians.</param>
    /// <param name="nod">How far up it lies, radians.</param>
    /// <param name="mode">How he looks about now.</param>
    /// <param name="mostTrunk">The farthest a trunk turns for a look, radians.</param>
    /// <param name="seconds">How long the step is.</param>
    public void Step(float turn, float nod, in LookMode mode, float mostTrunk, float seconds)
    {
        Turn = Toward(Turn, turn, mode.HeadSpeed * seconds);
        Nod = Toward(Nod, nod, mode.HeadSpeed * seconds);

        // Where it is, if that is within its reach of what he looks at; else the nearest place that is.
        float settled = Math.Clamp(Trunk, turn - mode.TrunkDead, turn + mode.TrunkDead);
        Trunk = Toward(Trunk, Math.Clamp(settled, -mostTrunk, mostTrunk), mode.TrunkSpeed * seconds);
    }

    /// <summary>Steps the look back to straight ahead, every layer of it.</summary>
    /// <param name="mode">How he looks about now: its speeds.</param>
    /// <param name="seconds">How long the step is.</param>
    public void Straighten(in LookMode mode, float seconds)
    {
        Turn = Toward(Turn, 0f, mode.HeadSpeed * seconds);
        Nod = Toward(Nod, 0f, mode.HeadSpeed * seconds);
        Trunk = Toward(Trunk, 0f, mode.TrunkSpeed * seconds);
    }

    /// <summary>
    /// Takes out of the look what the body has turned toward it: he goes on looking where he was while his body comes round under
    /// his head, and never past it.
    /// </summary>
    /// <param name="round">How far the body has turned, radians, positive to its right.</param>
    public void Carry(float round)
    {
        Turn = Carried(Turn, round);
        Trunk = Carried(Trunk, round);
    }

    /// <summary>A value moved toward another by no more than a step.</summary>
    /// <param name="from">The value.</param>
    /// <param name="to">Where it is going.</param>
    /// <param name="step">The most it moves; nought or less for not at all.</param>
    /// <returns>The value moved.</returns>
    public static float Toward(float from, float to, float step) => step <= 0f ? from : from + Math.Clamp(to - from, -step, step);

    private static float Carried(float turned, float round) =>
        turned == 0f || round == 0f || MathF.Sign(turned) != MathF.Sign(round)
            ? turned
            : MathF.CopySign(Math.Max(0f, MathF.Abs(turned) - MathF.Abs(round)), turned);
}
