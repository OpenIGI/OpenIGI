using OpenIGI.Core.Numerics;

namespace OpenIGI.Game.CloseCombat;

/// <summary>A body on the ground that is out cold, not dead: one a finisher can kill where it lies.</summary>
public interface IFinishableBody
{
    /// <summary>Gets an id that tells one body from another.</summary>
    int Id { get; }

    /// <summary>Gets where its hips lie, in world units.</summary>
    Vector3d Hips { get; }

    /// <summary>Gets whether it is out cold rather than dead.</summary>
    bool IsOut { get; }

    /// <summary>Kills it where it lies.</summary>
    /// <param name="attacker">Where the finisher stands, in world units.</param>
    void FinishOff(Vector3d attacker);
}

/// <summary>The moments a step of a finish passed.</summary>
[Flags]
public enum CoupDeGraceMoments
{
    /// <summary>None.</summary>
    None = 0,

    /// <summary>The blow landed: the body is dead.</summary>
    Killed = 1 << 0,

    /// <summary>The finish is over and the finisher has their control back.</summary>
    Finished = 1 << 1,
}

/// <summary>Finishing off a body that is out cold: a blow struck down at it, killing it where it lies.</summary>
/// <remarks>
/// A body is offered within <see cref="ReachMetres"/> of the finisher's feet and within <see cref="FacingCosine"/> of the way they
/// face. The take runs <see cref="Seconds"/>; the blow lands <see cref="KillFraction"/> of the way through, and the finisher is
/// held until the take ends.
/// </remarks>
public sealed class CoupDeGrace
{
    /// <summary>How far a body's hips may lie from the finisher's feet, in metres.</summary>
    public const double ReachMetres = 1.4;

    /// <summary>How nearly the finisher must face the body: the cosine of the widest angle off their facing.</summary>
    public const double FacingCosine = 0.95;

    /// <summary>The take the finisher plays.</summary>
    public const string Take = "coup_de_grace";

    /// <summary>How long the take runs, in seconds.</summary>
    public const float Seconds = 1.8f;

    /// <summary>How far through the take the blow lands.</summary>
    public const float KillFraction = 0.31034482f;

    private Vector3d _attacker;

    /// <summary>Gets the body being finished, or <see langword="null"/>.</summary>
    public IFinishableBody? Body { get; private set; }

    /// <summary>Gets how far through the take, 0 to 1.</summary>
    public float Progress { get; private set; }

    /// <summary>Gets whether a finish is under way.</summary>
    public bool Busy => Body is not null;

    /// <summary>Finds the body out cold that the finisher faces most nearly, within reach.</summary>
    /// <param name="finisher">The finisher's feet, in world units.</param>
    /// <param name="facing">Which way they face, in radians, forward <c>(-sin, cos)</c>.</param>
    /// <param name="bodies">The bodies around.</param>
    /// <returns>The body, or <see langword="null"/>.</returns>
    public IFinishableBody? Offer(Vector3d finisher, float facing, IEnumerable<IFinishableBody> bodies)
    {
        ArgumentNullException.ThrowIfNull(bodies);
        if (Busy)
        {
            return null;
        }

        double reach = WorldUnits.FromMetres(ReachMetres);
        double forwardX = -SimMath.Sin(facing);
        double forwardY = SimMath.Cos(facing);
        IFinishableBody? best = null;
        double bestAim = FacingCosine;
        foreach (IFinishableBody body in bodies)
        {
            double dx = body.Hips.X - finisher.X;
            double dy = body.Hips.Y - finisher.Y;
            double length = Math.Sqrt((dx * dx) + (dy * dy));
            if (!body.IsOut || length > reach)
            {
                continue;
            }

            double aim = length > 0.0 ? ((dx * forwardX) + (dy * forwardY)) / length : 1.0;
            if (aim >= bestAim)
            {
                bestAim = aim;
                best = body;
            }
        }

        return best;
    }

    /// <summary>Starts finishing a body off.</summary>
    /// <param name="body">The body.</param>
    /// <param name="finisher">Where the finisher stands, in world units.</param>
    /// <exception cref="InvalidOperationException">A finish is already under way.</exception>
    public void Begin(IFinishableBody body, Vector3d finisher)
    {
        ArgumentNullException.ThrowIfNull(body);
        if (Busy)
        {
            throw new InvalidOperationException("A finish is already under way.");
        }

        Body = body;
        Progress = 0f;
        _attacker = finisher;
    }

    /// <summary>Runs the finish one step.</summary>
    /// <param name="seconds">The step, in seconds.</param>
    /// <returns>The moments it passed.</returns>
    public CoupDeGraceMoments Tick(float seconds)
    {
        if (Body is not { } body)
        {
            return CoupDeGraceMoments.None;
        }

        float from = Progress;
        Progress = Math.Min(1f, from + (Math.Max(seconds, 0f) / Seconds));
        CoupDeGraceMoments moments = CoupDeGraceMoments.None;
        if (from < KillFraction && Progress >= KillFraction)
        {
            if (body.IsOut)
            {
                body.FinishOff(_attacker);
            }

            moments |= CoupDeGraceMoments.Killed;
        }

        if (Progress >= 1f)
        {
            Body = null;
            moments |= CoupDeGraceMoments.Finished;
        }

        return moments;
    }

    /// <summary>Breaks off the finish: a body not yet struck is left out cold.</summary>
    public void BreakOff()
    {
        Body = null;
        Progress = 0f;
    }
}
