using OpenIGI.Core.Numerics;
using OpenIGI.Formats.Animation;
using OpenIGI.Game;
using OpenIGI.Game.Ai;
using OpenIGI.Game.Ai.Stealth;
using OpenIGI.Game.Animation;
using OpenIGI.Game.Igi1.Ai;
using OpenIGI.Game.Igi1.Ai.Stealth;
using OpenIGI.Game.Igi1.Player;
using OpenIGI.Game.Player;
using OpenIGI.Host;
using OpenIGI.Rendering.Headless;
using OpenIGI.TestSupport;
using Xunit;

namespace OpenIGI.Desktop.Tests;

/// <summary>
/// Mission 1 under the modern mind, for how its guards carry themselves: on a quiet post they fidget now and again with their guns
/// low; one who hears a footstep cocks his head to it; one who hears a shot puts his hand to his ear, runs to it and brings his
/// gun up to his shoulder as he nears the place -- and none of it turns his eye from where his mind has him look.
/// </summary>
[Collection(AiScenarioSupport.CollectionName)]
public sealed class ModernGuardPostureLevelTests : IDisposable
{
    private const double Metre = 4096.0;
    private const int QuietTicks = 1800;
    private const int ListenTicks = 120;
    private const int SearchTicks = 1200;

    private readonly AiScenarioSupport _support = new();
    private readonly AiModel _model = GameplayCVars.AiModel.Value;

    /// <summary>Initializes a new instance of the <see cref="ModernGuardPostureLevelTests"/> class, on the modern mind.</summary>
    public ModernGuardPostureLevelTests() => GameplayCVars.AiModel.Value = AiModel.Modern;

    /// <inheritdoc/>
    public void Dispose()
    {
        GameplayCVars.AiModel.Value = _model;
        _support.Dispose();
    }

    /// <summary>
    /// A quiet minute, a footstep by one guard and a shot heard by another: the fidgets, the cocked head, the hand at the ear and
    /// the gun up near the place are all drawn on the bodies as their minds have them, over legs and eyes left as they were.
    /// </summary>
    [RequiresGameDataFact]
    public void Guards_fidget_on_a_quiet_post_cock_their_heads_to_a_noise_report_a_shot_and_bring_their_guns_up_near_the_place()
    {
        using RecordingGraphicsDevice device = new();
        (GameHost host, SoldierSimulation soldiers, Igi1Stealth stealth) = ModernGuardScenario.StartMissionOne(_support, device, saves: false);
        PlayerCamera player = host.Player() ?? throw new InvalidOperationException("no player");
        StealthTuning tuning = stealth.Director.Tuning;
        Vector3d start = player.Body.Position;
        Vector3d gone = new(start.X, start.Y, start.Z + (1000 * Metre));

        int begin = soldiers.TickCount, last = begin;
        Dictionary<GestureKind, int> made = [];
        Dictionary<SoldierView, GestureKind> making = [];
        Dictionary<SoldierView, int> upFor = [];
        Dictionary<SoldierView, float> looked = [];
        Dictionary<SoldierView, int> steady = [];
        int broughtUp = 0, eyeUpTicks = 0, unshown = 0, quietGunUp = 0, shifts = 0, eyeTicks = 0, listenTicks = 0, radioTicks = 0, gunUpTicks = 0, gunLowTicks = 0, lagging = 0, farUp = 0, firingMix = 0;
        double leastShift = double.MaxValue, mostShift = 0, offEye = 0, offEyeUp = 0, eyeTilt = 0, handToHead = double.MaxValue, handUp = 0, handLow = 0, mostRoll = 0, nearestUp = double.MaxValue, farthestUp = 0;
        (SoldierView View, Igi1HumanAi Brain, GuardMind Mind)? listener = null, hearer = null;
        Vector3d shotAt = default;
        bool searched = false;
        for (int step = 0; step < 200000 && soldiers.TickCount - begin < QuietTicks + ListenTicks + SearchTicks; step++)
        {
            player.Body.Position = gone;
            player.Body.Health.Reset();
            Assert.True(host.Step());
            if (soldiers.TickCount == last)
            {
                continue;
            }

            last = soldiers.TickCount;
            int since = last - begin;
            List<(SoldierView View, Igi1HumanAi Brain, GuardMind Mind)> guards = ModernGuardScenario.ActiveGuards(soldiers, stealth);
            if (since == QuietTicks)
            {
                // A footstep six metres to the right of a guard standing at ease.
                listener = guards.First(static g => g.Mind.Tier == StealthTier.Unaware && g.Mind.Agent.StandsAtEase && g.Mind.Agent.CanBeTakenOver);
                Vector3d ahead = listener.Value.Mind.Agent.Forward;
                Vector3d feet = listener.Value.Brain.Position;
                Vector3d right = new(feet.X + (ahead.Y * 6 * Metre), feet.Y - (ahead.X * 6 * Metre), feet.Z);
                Assert.True(listener.Value.Mind.Hear(new StealthStimulus(StealthStimulusKind.Noise, right, AiDetectionCandidate.PlayerId, What: HeardEvent.Footstep), last));
            }

            if (since == QuietTicks + ListenTicks)
            {
                // A shot some way in front of another, in his sight.
                foreach ((SoldierView View, Igi1HumanAi Brain, GuardMind Mind) g in guards)
                {
                    if (g.Mind.Tier == StealthTier.Unaware && g.Mind.Agent.CanBeTakenOver && g.View != listener!.Value.View
                        && ModernGuardScenario.SpotInSightOf(g.Brain, 20.0) is { } spot)
                    {
                        (hearer, shotAt) = (g, spot);
                        break;
                    }
                }

                Assert.True(hearer is not null, "no guard had twenty clear metres in front of him");
                Assert.Equal(BaseAlert.Calm, stealth.Director.Alert);
                Assert.True(hearer!.Value.Mind.Hear(new StealthStimulus(StealthStimulusKind.Gunshot, shotAt, AiDetectionCandidate.PlayerId), last));
            }

            searched |= hearer is { } heard && heard.Mind.Tier == StealthTier.Searching;
            foreach ((SoldierView view, Igi1HumanAi brain, GuardMind mind) in guards)
            {
                BodyGesture gesture = mind.GestureAt(stealth.Director.Tick);
                GestureKind before = making.GetValueOrDefault(view);
                if (gesture.Kind != GestureKind.None && before != gesture.Kind)
                {
                    made[gesture.Kind] = made.GetValueOrDefault(gesture.Kind) + 1;
                }

                making[view] = gesture.Kind;
                unshown += view.Gesture.Kind == gesture.Kind || gesture.Amount < 0.05f || view.Gesture.Amount < 0.05f ? 0 : 1;
                if (since < QuietTicks && (mind.GunUp || view.GunUp > 0f))
                {
                    quietGunUp++;
                }

                if (view.Rig() is not { } rig || view.IsDead)
                {
                    continue;
                }

                BonePose pose = view.UnrotatedPose();
                BonePose clip = view.ClipPose();
                bool turning = view.DrawnTurn != 0f || view.DrawnHipsTurn != 0f;
                if (view.Gesture is { Kind: GestureKind.ShiftWeight, Amount: >= 0.999f })
                {
                    // The hips over to one side of where the clip has them, however far the ground under the feet moved them up
                    // and whichever way the drawn body is turned about them.
                    Vector3f moved = pose.Positions[rig.Pelvis] - clip.Positions[rig.Pelvis];
                    double across = Math.Sqrt((moved.X * moved.X) + (moved.Y * moved.Y)) / Metre;
                    (leastShift, mostShift) = (Math.Min(leastShift, across), Math.Max(mostShift, across));
                    shifts++;
                }

                if (view.Gesture is { Kind: GestureKind.Radio, Amount: >= 0.999f })
                {
                    handToHead = Math.Min(handToHead, (pose.Positions[rig.LeftArm.End] - pose.Positions[rig.Head]).Length / Metre);
                    radioTicks++;
                }

                // His eye against the way he truly faces: off it by his mind's look and nothing else, standing still.
                Matrix3f eye = brain.CurrentEyeOrientation;
                Matrix3f body = brain.Orientation;
                double eyeYaw = Math.Atan2(eye.M22, eye.M12), bodyYaw = Math.Atan2(body.M22, body.M12);
                double off = Math.Abs(Math.Abs(Wrapped(eyeYaw - bodyYaw)) - Math.Abs(mind.HeadTurn));
                bool settled = Math.Abs(mind.HeadTurn - looked.GetValueOrDefault(view, float.NaN)) < 1e-5f;
                looked[view] = mind.HeadTurn;
                steady[view] = settled && !turning ? steady.GetValueOrDefault(view) + 1 : 0;
                bool still = !brain.WalksForward && steady[view] >= 3 && brain.CombatState == HumanSoldierStates.StandState;
                if (still && view.GunUp == 0f)
                {
                    offEye = Math.Max(offEye, off);
                    eyeTicks++;
                }
                else if (still && view.GunUp >= 0.999f)
                {
                    offEyeUp = Math.Max(offEyeUp, off);
                    eyeUpTicks++;
                }

                if (view.Gesture is { Kind: GestureKind.Listen, Amount: >= 0.999f })
                {
                    // His head is cocked; his eye's side stays level.
                    mostRoll = Math.Max(mostRoll, Math.Abs(view.Gesture.HeadRoll));
                    eyeTilt = Math.Max(eyeTilt, Math.Abs(eye.M31));
                    listenTicks++;
                }

                bool plain = brain.CombatState is HumanSoldierStates.StandState or HumanSoldierStates.WalkState or HumanSoldierStates.ForwardState
                    or HumanSoldierStates.FastForwardState or HumanSoldierStates.RunState;
                double hand = (pose.Positions[rig.RightArm.End].Z - pose.Positions[rig.Neck].Z) / Metre;
                int held = mind.GunUp ? upFor.GetValueOrDefault(view) + 1 : 0;
                upFor[view] = held;
                if (held == 1 && mind.Tier is StealthTier.Searching or StealthTier.Suspicious)
                {
                    double from = AiScenarioSupport.Horizontal(brain.Position, mind.HasSearchGoal ? mind.SearchGoal : mind.Focus) / Metre;
                    broughtUp++;
                    (nearestUp, farthestUp) = (Math.Min(nearestUp, from), Math.Max(farthestUp, from));
                    farUp += from > (tuning.GunDownDistance / Metre) + 0.5 ? 1 : 0;
                }

                if (plain && view.GunUp >= 0.999f)
                {
                    handUp += hand;
                    gunUpTicks++;
                }
                else if (plain && view.GunUp == 0f && !mind.GunUp)
                {
                    handLow += hand;
                    gunLowTicks++;
                }

                lagging += plain && held > 20 && view.GunUp < 0.999f ? 1 : 0;
                firingMix += brain.CombatState is HumanSoldierStates.FiringState or HumanSoldierStates.ReadyState && view.GunUp >= 0.999f && held > 30 ? 1 : 0;
            }
        }

        string told = $"gestures {string.Join(", ", made.OrderBy(static m => m.Key).Select(static m => $"{m.Key} {m.Value}"))}; unshown {unshown}; gun up in the quiet {quietGunUp}; "
            + $"shifts {shifts} ticks, hips over {leastShift:F3}..{mostShift:F3} m; listening {listenTicks} ticks, roll {mostRoll:F3} rad, eye tilt {eyeTilt:F4}; "
            + $"hand at ear {radioTicks} ticks, nearest {handToHead:F3} m from his head; gun up {gunUpTicks} ticks, hand {(gunUpTicks > 0 ? handUp / gunUpTicks : 0):F3} m to his neck; "
            + $"low {gunLowTicks} ticks, hand {(gunLowTicks > 0 ? handLow / gunLowTicks : 0):F3} m; brought up {broughtUp} times {nearestUp:F1}..{farthestUp:F1} m from the place ({farUp} too far); lagging {lagging}; mixed while firing {firingMix}; "
            + $"eye off {offEye:F4} rad over {eyeTicks} ticks, gun up {offEyeUp:F4} rad over {eyeUpTicks}";
        int fidgets = made.GetValueOrDefault(GestureKind.ShiftWeight) + made.GetValueOrDefault(GestureKind.RubNeck) + made.GetValueOrDefault(GestureKind.Stretch);

        // A quiet post: some guards break their stance, a shift of weight among it, and nobody's gun is up.
        Assert.True(fidgets >= 6 && made.GetValueOrDefault(GestureKind.ShiftWeight) >= 3, $"hardly a guard fidgeted in a quiet minute: {told}");
        Assert.True(quietGunUp == 0, $"a gun was up with nothing amiss: {told}");
        Assert.True(unshown == 0, $"a body did not show its mind's gesture: {told}");
        Assert.True(shifts > 100 && leastShift > 0.045 && mostShift < 0.065, $"a shift of weight did not put the hips over one leg: {told}");

        // The footstep: his head cocked to it, and his eye left level.
        Assert.True(made.GetValueOrDefault(GestureKind.Listen) >= 1 && listenTicks >= 15, $"nobody cocked his head to the footstep: {told}");
        Assert.True(mostRoll > 0.2 && eyeTilt < 0.03, $"a cocked head tilted its eye: {told}");

        // The shot: the one guard who heard it with his base calm calls it in, his hand up by his ear, and the base is alerted.
        Assert.Equal(1, made.GetValueOrDefault(GestureKind.Radio));
        Assert.True(radioTicks >= 20 && handToHead < 0.16, $"no hand came up to an ear: {told}");
        Assert.NotEqual(BaseAlert.Calm, stealth.Director.Alert);
        Assert.True(searched, $"the guard who heard the shot never searched for who fired it: {told}");

        // Braced, a gun comes up within eight metres of the place and is drawn there: the hand well above where it hangs.
        Assert.True(broughtUp >= 1 && farUp == 0 && nearestUp <= tuning.GunUpDistance / Metre, $"no gun came up near the place, or one too far from it: {told}");
        Assert.True(gunUpTicks > 100 && gunLowTicks > 1000, $"no gun was drawn up: {told}");
        Assert.True((handUp / gunUpTicks) - (handLow / gunLowTicks) > 0.15, $"a gun carried up is drawn no higher than one carried low: {told}");
        Assert.True(lagging == 0, $"a gun his mind had up was not drawn up: {told}");

        // And none of it turns his eye: standing with his look settled it is off his facing by his look and what the stance's own
        // clip turns his head, with the gun up as with it low.
        Assert.True(eyeTicks > 100 && offEye < 0.11, $"an eye was turned off its mind's look: {told}");
        Assert.True(eyeUpTicks > 0 && offEyeUp < offEye + 0.02, $"a gun carried up turned an eye: {told}");
    }

    private static double Wrapped(double angle) => Math.IEEERemainder(angle, Math.Tau);
}
