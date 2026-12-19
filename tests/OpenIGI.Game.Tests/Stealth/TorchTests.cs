using OpenIGI.Core.Numerics;
using OpenIGI.Game.Ai.Stealth;
using Xunit;

namespace OpenIGI.Game.Tests.Stealth;

/// <summary>
/// A guard's torch: what its beam catches, when he lights it and puts it out, the light it is on whoever stands in it, and how it
/// is told to a co-op client.
/// </summary>
public sealed class TorchTests
{
    private const double Metre = StealthTuning.Metre;
    private const int Player = -1;
    private static readonly StealthTuning Tuning = new();

    /// <summary>The beam reaches fifteen metres, fifteen degrees to either side, and a body's middle a little above or below it.</summary>
    /// <param name="x">Metres to the side of the torch.</param>
    /// <param name="y">Metres ahead of it.</param>
    /// <param name="z">Metres above it.</param>
    /// <param name="lit">Whether the beam catches a point there.</param>
    [Theory]
    [InlineData(0, 10, 0, true)]
    [InlineData(0, 14.9, 0, true)]
    [InlineData(0, 15.5, 0, false)]
    [InlineData(2.4, 10, 0, true)]
    [InlineData(3.0, 10, 0, false)]
    [InlineData(-2.4, 10, 0, true)]
    [InlineData(0, -5, 0, false)]
    [InlineData(0, 2, -0.7, true)]
    [InlineData(0, 2, -1.6, false)]
    [InlineData(0, 10, 3.2, true)]
    [InlineData(0, 10, 3.8, false)]
    public void TheBeamCatchesWhatIsAheadWithinItsReachAndWidth(double x, double y, double z, bool lit) =>
        Assert.Equal(lit, TorchBeam.Lights(At(0, 0, 1.3), new Vector3d(0, 1, 0), At(x, y, 1.3 + z), Tuning));

    /// <summary>
    /// At ease his torch is out, dark as it may be; searching in the dark he lights it within half a second, keeps it lit in a
    /// little more light, and puts it out in a lamp's. In the light he never lights it.
    /// </summary>
    [Fact]
    public void HeLightsItToSearchInTheDarkAndPutsItOutInTheLight()
    {
        StealthDirector director = new(Tuning);
        Post dark = new(1, At(0, 0, 0)) { Light = 0.1f };
        Post bright = new(2, At(50, 0, 0)) { Light = 0.6f };
        GuardMind inTheDark = director.Enlist(dark);
        GuardMind inTheLight = director.Enlist(bright);
        int tick = Run(director, 1, 60);
        Assert.False(inTheDark.TorchOn);

        StealthStimulus steps = new(StealthStimulusKind.Noise, At(0, 30, 0), Player, What: HeardEvent.FootstepClose);
        inTheDark.Hear(steps, tick);
        inTheLight.Hear(steps, tick);
        Assert.Equal((StealthTier.Searching, StealthTier.Searching), (inTheDark.Tier, inTheLight.Tier));
        tick = Run(director, tick, tick + Tuning.TorchCheckTicks + 1);
        Assert.True(inTheDark.TorchOn);
        Assert.False(inTheLight.TorchOn);

        // A little more light than he lit it in leaves it lit; a lamp's puts it out.
        dark.Light = 0.4f;
        tick = Run(director, tick, tick + Tuning.TorchCheckTicks + 1);
        Assert.True(inTheDark.TorchOn);
        dark.Light = 0.6f;
        Run(director, tick, tick + Tuning.TorchCheckTicks + 1);
        Assert.False(inTheDark.TorchOn);
    }

    /// <summary>Whoever stands in a lit torch's beam with nothing between is in its light; behind a wall, behind him or with it out, not.</summary>
    [Fact]
    public void WhoeverStandsInALitBeamIsInItsLight()
    {
        StealthDirector director = new(Tuning);
        Post guard = new(1, At(0, 0, 0)) { Light = 0.1f, Sees = true };
        GuardMind mind = director.Enlist(guard);
        Vector3d ahead = At(0, 8, 1), behind = At(0, -8, 1);
        int tick = Run(director, 1, 5);
        Assert.False(director.InATorchBeam(ahead));

        mind.Hear(new StealthStimulus(StealthStimulusKind.Noise, At(0, 30, 0), Player, What: HeardEvent.FootstepClose), tick);
        Run(director, tick, tick + Tuning.TorchCheckTicks + 1);
        Assert.True(mind.TorchOn);
        Assert.True(director.InATorchBeam(ahead));
        Assert.False(director.InATorchBeam(behind));

        guard.Sees = false;
        Assert.False(director.InATorchBeam(ahead));
        guard.Sees = true;
        guard.Alive = false;
        Assert.False(director.InATorchBeam(ahead));
    }

    /// <summary>A lit torch reads back beside the tier and the gun, and takes nothing from either.</summary>
    [Fact]
    public void ALitTorchReadsBackBesideTheTierAndTheGun()
    {
        StealthReadout sent = new() { Alert = BaseAlert.Alert };
        sent.Add(new StealthGuardReadout(3, StealthTier.Searching, 0f, 0f, GunUp: true, Torch: true));
        sent.Add(new StealthGuardReadout(9, StealthTier.Combat, 1f, 0f, Torch: true));
        sent.Add(new StealthGuardReadout(12, StealthTier.Searching, 0f, 0f, GunUp: true));
        sent.Seal();

        StealthReadout read = new();
        Assert.True(read.Read(sent.Write()));
        Assert.True(read.TryGet(3, out StealthGuardReadout three));
        Assert.True(read.TryGet(9, out StealthGuardReadout nine));
        Assert.True(read.TryGet(12, out StealthGuardReadout twelve));
        Assert.Equal((StealthTier.Searching, true, true), (three.Tier, three.GunUp, three.Torch));
        Assert.Equal((StealthTier.Combat, false, true), (nine.Tier, nine.GunUp, nine.Torch));
        Assert.Equal((StealthTier.Searching, true, false), (twelve.Tier, twelve.GunUp, twelve.Torch));
    }

    private static int Run(StealthDirector director, int from, int to)
    {
        int tick = from;
        for (; tick < to; tick++)
        {
            director.BeginTick(tick);
            foreach (GuardMind mind in director.Minds)
            {
                if (mind.Agent.Alive)
                {
                    mind.Think(tick);
                }
            }
        }

        return tick;
    }

    private static Vector3d At(double x, double y, double z) => new(x * Metre, y * Metre, z * Metre);

    // A guard on his post, in whatever light he is given.
    private sealed class Post(int id, Vector3d feet) : IStealthAgent
    {
        private int _random = id;

        public int Id { get; } = id;

        public Vector3d Feet { get; } = feet;

        public bool Alive { get; set; } = true;

        public bool Sees { get; set; }

        public float Light { get; set; }

        public float LightHere => Light;

        public Vector3d Forward => new(0.0, 1.0, 0.0);

        public SearchGraph? SearchGraph => null;

        public bool CanBeTakenOver => true;

        public bool Fighting { get; private set; }

        public bool Arrived => false;

        public bool CanSee(Vector3d eye, Vector3d target) => Sees;

        public void TakeOver() => Fighting = false;

        public void HandBack() => Fighting = false;

        public void MoveTo(Vector3d point, bool run)
        {
        }

        public void LookAt(Vector3d point, float seconds)
        {
        }

        public void Engage(int humanId) => Fighting = true;

        public int NextRandom(int bound)
        {
            _random = (_random * 31) + 11;
            return (_random & 0x7FFF) % bound;
        }
    }
}
