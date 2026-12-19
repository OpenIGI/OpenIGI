using OpenIGI.Game.CloseCombat.Animation;

namespace OpenIGI.Game.CloseCombat.Front;

/// <summary>What a face-to-face fight is playing.</summary>
public enum FrontNode
{
    /// <summary>A chain going in, its window at its end.</summary>
    Attack,

    /// <summary>An answered chain's finish: the foe goes down.</summary>
    Finish,

    /// <summary>A missed chain: the foe hits or shoves back.</summary>
    Fail,

    /// <summary>A blow coming in, its window at its start.</summary>
    Counter,

    /// <summary>A blow that came in unanswered.</summary>
    Punched,

    /// <summary>Over.</summary>
    Done,
}

/// <summary>The keys pressed into a fight in one step: four of them, one to a side of the same cross.</summary>
/// <remarks>
/// A fight takes the attacker's four movement keys for its own while it holds them, each with its own work. A window wants one key;
/// the other answer keys pressed in it fail it, so a window is not won by pressing everything.
/// </remarks>
[Flags]
public enum FrontKey
{
    /// <summary>None.</summary>
    None = 0,

    /// <summary>The attack key, on the left: it starts the next chain once the attacker has control back. It answers no window.</summary>
    Attack = 1 << 0,

    /// <summary>The strike key, on top: it answers a chain's window.</summary>
    Strike = 1 << 1,

    /// <summary>The counter key, on the right: it answers a blow coming in.</summary>
    Counter = 1 << 2,

    /// <summary>The bottom key: it answers nothing, and pressed in a window it fails it.</summary>
    Wrong = 1 << 3,
}

/// <summary>The keys a fight reads from the attacker's movement keys.</summary>
public static class FrontKeys
{
    /// <summary>The keys that answer a window or fail it: every one but <see cref="FrontKey.Attack"/>.</summary>
    public const FrontKey Answers = FrontKey.Strike | FrontKey.Counter | FrontKey.Wrong;

    /// <summary>Gets the fight's keys among the movement keys pressed this step.</summary>
    /// <param name="forward">Whether forward was pressed: strike.</param>
    /// <param name="right">Whether right was pressed: counter.</param>
    /// <param name="back">Whether back was pressed: the key that answers nothing.</param>
    /// <param name="left">Whether left was pressed: attack.</param>
    /// <returns>The keys.</returns>
    public static FrontKey FromMoves(bool forward, bool right, bool back, bool left) =>
        (forward ? FrontKey.Strike : FrontKey.None)
        | (right ? FrontKey.Counter : FrontKey.None)
        | (back ? FrontKey.Wrong : FrontKey.None)
        | (left ? FrontKey.Attack : FrontKey.None);
}

/// <summary>The moments a step of a fight passed.</summary>
[Flags]
public enum FrontMoments
{
    /// <summary>None.</summary>
    None = 0,

    /// <summary>A blow landed, on either body.</summary>
    Hit = 1 << 0,

    /// <summary>The foe is beaten: out cold, or dead for a lethal fight.</summary>
    Landed = 1 << 1,

    /// <summary>A window was answered.</summary>
    Answered = 1 << 2,

    /// <summary>A window went unanswered, or was answered with the wrong key.</summary>
    Missed = 1 << 3,

    /// <summary>The attacker took a blow.</summary>
    AttackerHurt = 1 << 4,

    /// <summary>The attacker has their own control back.</summary>
    Control = 1 << 5,

    /// <summary>A new take began.</summary>
    Chained = 1 << 6,

    /// <summary>The fight is over.</summary>
    Finished = 1 << 7,
}

/// <summary>
/// A face-to-face fight between the attacker and one foe: a chain of takes, each driven by its marks.
/// </summary>
/// <remarks>
/// <para>
/// <b>Attacking.</b> A chain goes in, and its window opens where its blow lands. The strike key pressed in the window carries the
/// chain on to its finish, which puts the foe down. Missed, or answered with another of the answer keys, the chain fails: the foe
/// hits back, or a hardened foe shoves the attacker off and swings at them. Once control is back after a fail or a counter, the
/// attack key starts the next chain.
/// </para>
/// <para>
/// <b>Defending.</b> A blow coming in opens its window at once. The counter key in it turns the blow aside; another answer key, or
/// none, and the blow lands.
/// </para>
/// <para>
/// The fight is plain state for a save or a co-op snapshot: <see cref="Node"/>, <see cref="Take"/> and <see cref="Progress"/>, put
/// back with <see cref="Restore"/>.
/// </para>
/// </remarks>
public sealed class FrontFight
{
    private bool _answered;
    private bool _wrong;
    private bool _landed;

    private FrontFight(FrontFoe foe, bool lethal, FrontNode node, FrontTake take, bool low, int round, FrontSide side)
    {
        Foe = foe;
        Lethal = lethal;
        Node = node;
        Take = take;
        Low = low;
        Round = round;
        Side = side;
    }

    /// <summary>Gets the foe's kind.</summary>
    public FrontFoe Foe { get; }

    /// <summary>Gets whether the fight's finish kills rather than knocks out.</summary>
    public bool Lethal { get; }

    /// <summary>Gets what the fight is playing.</summary>
    public FrontNode Node { get; private set; }

    /// <summary>Gets the take playing.</summary>
    public FrontTake Take { get; private set; }

    /// <summary>Gets how far through the take, 0 to 1.</summary>
    public float Progress { get; private set; }

    /// <summary>Gets whether the chain goes in low.</summary>
    public bool Low { get; private set; }

    /// <summary>Gets which chain of the fight this is.</summary>
    public int Round { get; private set; }

    /// <summary>Gets the side a blow came in from.</summary>
    public FrontSide Side { get; }

    /// <summary>Gets whether the attacker has their own control back.</summary>
    public bool AttackerControls { get; private set; }

    /// <summary>Gets the outcome the fight puts its foe in.</summary>
    public CloseCombatOutcome Outcome => Lethal ? CloseCombatOutcome.Dead : CloseCombatOutcome.Unconscious;

    /// <summary>Gets the key the window open now wants, or <see cref="FrontKey.None"/> outside a window.</summary>
    public FrontKey Wanted
    {
        get
        {
            foreach (MotionEvent mark in Take.Marks)
            {
                if (mark.Kind == MotionEventKind.Window && mark.Spans(Progress) && !_answered && !_wrong)
                {
                    return mark.Side == MotionWindowSide.Counter ? FrontKey.Counter : FrontKey.Strike;
                }
            }

            return FrontKey.None;
        }
    }

    /// <summary>Starts a chain against a foe.</summary>
    /// <param name="foe">The foe.</param>
    /// <param name="low">Whether it goes in low.</param>
    /// <param name="lethal">Whether its finish kills.</param>
    /// <param name="round">Which chain of the fight it is.</param>
    /// <returns>The fight.</returns>
    public static FrontFight Attack(FrontFoe foe, bool low, bool lethal, int round = 0) =>
        new(foe, lethal, FrontNode.Attack, FrontTakes.Get(FrontTakes.Attack(foe, low, round)), low, round, FrontSide.Front);

    /// <summary>Starts the defence against a blow coming in.</summary>
    /// <param name="foe">The foe throwing it.</param>
    /// <param name="side">The side it comes in from.</param>
    /// <param name="lethal">Whether a chain the attacker answers with afterwards kills.</param>
    /// <returns>The fight.</returns>
    public static FrontFight Incoming(FrontFoe foe, FrontSide side, bool lethal = false) =>
        new(foe, lethal, FrontNode.Counter, FrontTakes.Get(FrontTakes.Counter(side)), low: false, round: 0, side);

    /// <summary>Puts a saved or replicated fight back, without the moments it is already past.</summary>
    /// <param name="foe">The foe.</param>
    /// <param name="lethal">Whether its finish kills.</param>
    /// <param name="node">What it was playing.</param>
    /// <param name="take">The take's name.</param>
    /// <param name="progress">How far through it.</param>
    /// <param name="low">Whether the chain went in low.</param>
    /// <param name="round">Which chain it was.</param>
    /// <param name="side">The side a blow came in from.</param>
    /// <returns>The fight.</returns>
    public static FrontFight Restore(FrontFoe foe, bool lethal, FrontNode node, string take, float progress, bool low, int round, FrontSide side)
    {
        FrontFight fight = new(foe, lethal, node, FrontTakes.Get(take), low, round, side) { Progress = Math.Clamp(progress, 0f, 1f) };
        fight._answered = node == FrontNode.Attack && fight.PassedKind(MotionEventKind.Commit) && fight.Wanted == FrontKey.None;
        fight.AttackerControls = fight.PassedKind(MotionEventKind.Control);
        return fight;
    }

    /// <summary>Runs the fight one step.</summary>
    /// <param name="seconds">The step, in seconds.</param>
    /// <param name="pressed">The key pressed this step, if any.</param>
    /// <returns>The moments the step passed.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="seconds"/> is negative or not finite.</exception>
    public FrontMoments Tick(float seconds, FrontKey pressed)
    {
        if (!float.IsFinite(seconds) || seconds < 0f)
        {
            throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "A step is a finite, non-negative time.");
        }

        if (Node == FrontNode.Done)
        {
            return FrontMoments.None;
        }

        FrontMoments moments = Press(pressed);
        if (moments.HasFlag(FrontMoments.Chained))
        {
            return moments;
        }

        float from = Progress;
        float to = Take.Seconds > 0f ? Math.Min(1f, from + (seconds / Take.Seconds)) : 1f;
        Progress = to;
        foreach (MotionEvent mark in Take.Marks)
        {
            bool crossed = mark.At > from ? mark.At <= to : from == 0f && mark.At == 0f && to > 0f;
            bool closed = mark.Kind == MotionEventKind.Window && mark.End > from && mark.End <= to;
            if (closed && Node == FrontNode.Counter && !_answered)
            {
                return moments | Unanswered() | Play(FrontNode.Punched, FrontTakes.Punched(Side));
            }

            if (!crossed)
            {
                continue;
            }

            FrontMoments step = Cross(mark);
            moments |= step;
            if (step.HasFlag(FrontMoments.Chained) || Node == FrontNode.Done)
            {
                return moments;
            }
        }

        return to >= 1f ? moments | Ended() : moments;
    }

    // The keys pressed: an answer in a window, or the next chain once control is back. In a window the key it wants answers it,
    // and any other answer key pressed with nothing right fails it; outside one the answer keys do nothing.
    private FrontMoments Press(FrontKey pressed)
    {
        if (pressed == FrontKey.None)
        {
            return FrontMoments.None;
        }

        FrontKey wanted = Wanted;
        if (wanted != FrontKey.None)
        {
            if (pressed.HasFlag(wanted))
            {
                _answered = true;
                return FrontMoments.Answered;
            }

            if ((pressed & FrontKeys.Answers) != FrontKey.None)
            {
                _wrong = true;
                return FrontMoments.Missed;
            }

            return FrontMoments.None;
        }

        if (pressed.HasFlag(FrontKey.Attack) && AttackerControls && Node is FrontNode.Fail or FrontNode.Counter)
        {
            Round++;
            Low = !Low;
            return Play(FrontNode.Attack, FrontTakes.Attack(Foe, Low, Round));
        }

        return FrontMoments.None;
    }

    private FrontMoments Cross(MotionEvent mark)
    {
        switch (mark.Kind)
        {
            case MotionEventKind.Hit:
                FrontMoments hit = FrontMoments.Hit;
                if (Node is FrontNode.Fail or FrontNode.Punched)
                {
                    hit |= FrontMoments.AttackerHurt;
                }
                else if (Beats() && !_landed && mark.At >= LastHit())
                {
                    _landed = true;
                    hit |= FrontMoments.Landed;
                }

                return hit;

            case MotionEventKind.Control:
                AttackerControls = true;
                return FrontMoments.Control;

            case MotionEventKind.Fail when Node == FrontNode.Attack && !_answered:
                return Unanswered() | Play(FrontNode.Fail, FrontTakes.Fail(Foe, Low));

            case MotionEventKind.End when Node == FrontNode.Attack && _answered && FrontTakes.Finish(Foe, Low, Lethal) is { } finish:
                return Play(FrontNode.Finish, finish);

            case MotionEventKind.End when Node == FrontNode.Fail && Foe == FrontFoe.Heavy:
                // A hardened foe shoves the attacker off and swings straight after.
                return Play(FrontNode.Counter, FrontTakes.Counter(FrontSide.Front));

            default:
                return FrontMoments.None;
        }
    }

    // The take ran out.
    private FrontMoments Ended()
    {
        if (Node == FrontNode.Attack && _answered && FrontTakes.Finish(Foe, Low, Lethal) is { } finish)
        {
            return Play(FrontNode.Finish, finish);
        }

        if (Node == FrontNode.Attack && !_answered && Foe != FrontFoe.Civilian)
        {
            return Unanswered() | Play(FrontNode.Fail, FrontTakes.Fail(Foe, Low));
        }

        if (Node == FrontNode.Fail && Foe == FrontFoe.Heavy)
        {
            return Play(FrontNode.Counter, FrontTakes.Counter(FrontSide.Front));
        }

        Node = FrontNode.Done;
        FrontMoments done = FrontMoments.Finished;
        if (!AttackerControls)
        {
            AttackerControls = true;
            done |= FrontMoments.Control;
        }

        return done;
    }

    // A window gone by unanswered: a miss, unless a wrong key already failed it and said so.
    private FrontMoments Unanswered() => _wrong ? FrontMoments.None : FrontMoments.Missed;

    // Whether the take playing now is the one that puts the foe down.
    private bool Beats() => Node switch
    {
        FrontNode.Finish => true,
        FrontNode.Attack => Foe == FrontFoe.Civilian || (Foe == FrontFoe.Heavy && _answered),
        _ => false,
    };

    private float LastHit()
    {
        float last = 0f;
        foreach (MotionEvent mark in Take.Marks)
        {
            if (mark.Kind == MotionEventKind.Hit)
            {
                last = Math.Max(last, mark.At);
            }
        }

        return last;
    }

    private bool PassedKind(MotionEventKind kind)
    {
        foreach (MotionEvent mark in Take.Marks)
        {
            if (mark.Kind == kind && mark.At <= Progress)
            {
                return true;
            }
        }

        return false;
    }

    private FrontMoments Play(FrontNode node, string take)
    {
        Node = node;
        Take = FrontTakes.Get(take);
        Progress = 0f;
        _answered = false;
        _wrong = false;
        _landed = false;
        AttackerControls = false;
        return FrontMoments.Chained;
    }
}
