using OpenIGI.Game.Igi1.Player;
using OpenIGI.Game.Player;
using OpenIGI.Game.Player.Aim;
using OpenIGI.Game.Weapons;
using Xunit;

namespace OpenIGI.Game.Tests;

/// <summary>Checks the Dragunov's modern zoom through sampled player input.</summary>
public sealed class SteppedScopeTests
{
    private readonly SteppedScope _scope = new();
    private readonly PlayerInputState _input = new();
    private static readonly float Minimum = WeaponTaskParameters.HalfAngleTangent(5);
    private static readonly SightZoomFrame Full = DragunovScope.FullZoom(Minimum);

    /// <summary>Each press moves one stop even if held beyond the end of travel.</summary>
    [Fact]
    public void HeldPressMovesOneStopAndClicksOnceIncludingExit()
    {
        SightZoomFrame previous = new(HumanView.DefaultTanX, HumanView.DefaultViewModelTanX);
        float step = MathF.Cbrt(HumanView.DefaultTanX / Full.TanX);
        foreach (int level in new[] { 1, 2, 3, 0 })
        {
            SightZoomFrame start = previous;
            for (int tick = 0; tick < 6; tick++)
            {
                SightZoomFrame frame = Tick(PlayerAction.AlternateFire);
                string sound = level == 0 ? SteppedScope.ZoomOutSound : SteppedScope.ZoomInSound;
                Assert.Equal(tick == 0 ? sound : null, _scope.ClickSound);
                Assert.InRange(frame.TanX, Full.TanX, HumanView.DefaultTanX);
                Assert.Equal(tick < 4 || level > 0, _scope.IsScoped);
                if (tick < 4)
                {
                    Assert.True(level == 0 ? frame.TanX > previous.TanX : frame.TanX < previous.TanX);
                }

                previous = frame;
            }

            Assert.Equal(previous, Tick());
            if (level > 0)
            {
                Assert.Equal(step, start.TanX / previous.TanX, precision: 5);
                Assert.Equal(step, start.ViewModelTanX / previous.ViewModelTanX, precision: 5);
            }
            else
            {
                Assert.Equal(new SightZoomFrame(HumanView.DefaultTanX, HumanView.DefaultViewModelTanX), previous);
            }
        }
    }

    /// <summary>Reversals start at the current projection and forced exits snap home.</summary>
    [Fact]
    public void RapidReversalEasesFromCurrentViewAndResetCancelsTravel()
    {
        float first = Tick(PlayerAction.AlternateFire).TanX;
        float second = Tick().TanX;
        Assert.True(first - second > HumanView.DefaultTanX - first);
        float reversing = Tick(PlayerAction.ZoomOut).TanX;
        Assert.InRange(reversing, second, first);
        Assert.Equal(SteppedScope.ZoomOutSound, _scope.ClickSound);
        _scope.Reset();
        Assert.False(_scope.IsScoped);
        Assert.Null(_scope.ClickSound);
        Assert.Equal(HumanView.DefaultTanX, Tick().TanX);
    }

    /// <summary>Ignored presses leave the scope silent.</summary>
    [Fact]
    public void BusyWeaponAndUpperLimitIgnorePresses()
    {
        Tick(PlayerAction.AlternateFire, ready: false);
        Tick(PlayerAction.AlternateFire);
        Assert.False(_scope.IsScoped);
        Tick();
        Tick(PlayerAction.AlternateFire);
        for (int step = 0; step < 3; step++)
        {
            Tick();
            Tick(PlayerAction.ZoomIn);
            Assert.Equal(step < 2 ? SteppedScope.ZoomInSound : null, _scope.ClickSound);
        }

        for (int i = 0; i < 5; i++)
        {
            Tick();
        }

        Assert.Equal(Full, Tick());
    }

    /// <summary>The third press reaches both projections of a fully held retail scope.</summary>
    [Fact]
    public void ThirdPressMatchesOriginalHeldZoom()
    {
        WeaponType rifle = new()
        {
            WeaponId = 32,
            ScriptId = "WEAPON_ID_DRAGUNOV",
            Category = WeaponCategory.Gun,
            Weapon = new WeaponTaskBinding(DragunovScope.TaskType, 0, [Minimum], string.Empty, 0),
        };
        DragunovScope original = new();
        SightZoomFrame held = new(HumanView.DefaultTanX, HumanView.DefaultViewModelTanX);
        for (int i = 0; i < 120; i++)
        {
            held = original.Tick(rifle, true, i > 0, false, false, held.TanX, held.ViewModelTanX);
        }

        for (int i = 0; i < 3; i++)
        {
            Tick(PlayerAction.AlternateFire);
            for (int j = 0; j < 5; j++)
            {
                Tick();
            }
        }

        Assert.Equal(held, Tick());
    }

    private SightZoomFrame Tick(PlayerAction action = default, bool ready = true)
    {
        _input.Accept(PlayerInputSampler.FromActions(action));
        return _scope.Tick(_input, ready, Full);
    }
}
