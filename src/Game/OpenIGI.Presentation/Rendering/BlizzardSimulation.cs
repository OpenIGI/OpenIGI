using OpenIGI.Core.Numerics;
using OpenIGI.Game.World;
using OpenIGI.Rendering;

namespace OpenIGI.Presentation.Rendering;

/// <summary>
/// The blizzard's particle state and how it moves: the gale, the eddies, every flake's flight, and the
/// sheets of blown snow streaming past.
/// </summary>
/// <remarks>
/// <para>
/// <b>Snow is carried, rain falls.</b> A raindrop is heavy enough to go where gravity sends it and lean
/// a little in the wind; a flake is all drag and goes wherever the air goes. Each flake's velocity relaxes
/// towards the air's own -- the wandering gale, plus the eddies of a curl field -- less its own settling
/// speed, along an exponential, which is the closed form of a linear drag and so the same at any step.
/// </para>
/// <para>
/// <b>Two fixed populations in boxes that travel with the eye.</b> The close flakes fill a short column
/// round the eye densely; the far flakes fill a much wider box sparsely. A flake carried out of one side of
/// its box comes back in at the other, and one that reaches the ground comes back in at the top. So the
/// density is the same in a calm and in a gale -- a column flakes were born into and died out of emptied in
/// a gale, because the wind carried them out faster than any spawn rate refilled it -- and every flake keeps
/// its slot for life, which is what lets the renderer give each one its own motion vector.
/// </para>
/// <para>
/// <b>Stepped on the fixed tick and drawn between ticks</b>, from its own seeded stream: presentation
/// only, and nothing in it reaches the game.
/// </para>
/// </remarks>
internal sealed class BlizzardSimulation
{
    private const float TicksPerSecond = 30f;

    // The close column sits a little below the eye, so it reaches the ground under a standing player's feet
    // and is not wasted above his head.
    internal const float NearCentreBelowEye = 0.2f;

    // The size range of single crystals, as shares of the volume's flake diameter: most are small.
    private const float SmallestFlake = 0.5f;

    // The smallest flake settles at this share of the fall speed, the largest at all of it.
    private const float SlowestFallShare = 0.5f;

    // How far either side of the tuned drag one flake's drag is spread: a gust takes them unevenly.
    private const float DragSpread = 0.25f;

    // How many frames a flake put somewhere it did not fly to is drawn collapsed.
    private const byte CollapsedFrames = 2;

    // How far above the ground a sheet of blown snow is centred, as a share of its size: its lower edge then
    // sits in the ground, where its texture has faded to nothing, so it never shows a hard line along the floor.
    private const float DriftLift = 0.32f;

    private readonly Random _random = new(0x5B11A2D);
    private readonly PrecipitationWind _wind = new();
    private readonly SurfaceHeights _surface = new();

    // The air over each box, read on a lattice a little finer than an eddy: under a metre apart in the close
    // column, a couple of metres in the far box, where a flake is a few pixels and a smoother swirl is not seen.
    private readonly BlizzardAirLattice _nearAir = new(8, 8, 6);
    private readonly BlizzardAirLattice _farAir = new(22, 22, 8);

    private readonly BlizzardFlake[] _near = new BlizzardFlake[BlizzardRenderer.MaximumNearFlakes];
    private readonly BlizzardFlake[] _far = new BlizzardFlake[BlizzardRenderer.MaximumFarFlakes];
    private readonly BlizzardDrift[] _drifts = new BlizzardDrift[BlizzardRenderer.MaximumDrifts];

    private int _nearActive;
    private int _farActive;
    private int _driftsActive;
    private float _seconds;
    private bool _placed;
    private (float X, float Y, float Z) _windNow;

    private ShelterHeightField _shelter = ShelterHeightField.Empty;

    /// <summary>Gets the close flakes; the first <see cref="NearActive"/> are in the air.</summary>
    internal BlizzardFlake[] Near => _near;

    /// <summary>Gets how many close flakes are in the air.</summary>
    internal int NearActive => _nearActive;

    /// <summary>Gets the far flakes; the first <see cref="FarActive"/> are in the air.</summary>
    internal BlizzardFlake[] Far => _far;

    /// <summary>Gets how many far flakes are in the air.</summary>
    internal int FarActive => _farActive;

    /// <summary>Gets the sheets of blown snow; the first <see cref="DriftsActive"/> are streaming.</summary>
    internal BlizzardDrift[] Drifts => _drifts;

    /// <summary>Gets how many sheets of blown snow are streaming.</summary>
    internal int DriftsActive => _driftsActive;

    /// <summary>Gets the wind the gale is blowing at now, in metres per second.</summary>
    internal (float X, float Y, float Z) Wind => _windNow;

    /// <summary>Gets the simulation's own clock, in seconds.</summary>
    internal float Seconds => _seconds;

    /// <summary>Supplies the roofs a flake is considered sheltered underneath.</summary>
    /// <param name="shelter">The level's top-down map of what the solid world stands over.</param>
    internal void SetShelter(ShelterHeightField shelter) => _shelter = shelter ?? ShelterHeightField.Empty;

    /// <summary>Takes every flake out of the air, as a blizzard that is switched off does.</summary>
    internal void Halt()
    {
        _nearActive = 0;
        _farActive = 0;
        _driftsActive = 0;
    }

    /// <summary>Takes everything out of the air and forgets the wind and the ground, as changing level does.</summary>
    internal void Clear()
    {
        Halt();
        _wind.Reset();
        _surface.Clear();
        _seconds = 0f;
        _placed = false;
    }

    /// <summary>Reports whether a roof stands between a point and the sky.</summary>
    internal bool IsSheltered(double x, double y, double z, float searchMetres) =>
        _shelter.IsSheltered(x, y, z, ShelterHeightField.SurfaceHeadroomMetres, searchMetres);

    /// <summary>Advances the blizzard by one simulation tick.</summary>
    /// <param name="eye">Where the eye is now, in world metres; the boxes follow it.</param>
    /// <param name="s">The blizzard's tuning.</param>
    /// <param name="ground">The flat plane snow settles on where nothing better is known, in metres.</param>
    /// <param name="groundCast">The world trace the landing surfaces are found with, if any.</param>
    /// <param name="unitsPerMetre">How many world units make a metre, for <paramref name="groundCast"/>.</param>
    internal void Tick(Vector3d eye, BlizzardSettings s, double ground, WorldRayCast? groundCast, double unitsPerMetre)
    {
        const float Step = 1f / TicksPerSecond;
        _seconds += Step;

        (_, float gale, _, _) = BlizzardSettings.Curve(s.Intensity);
        _windNow = _wind.Step(_random, Step, s.WindNow());

        if (groundCast is { } trace)
        {
            _surface.Tick(eye, trace, unitsPerMetre, ground);
        }

        Air air = new(
            _windNow,
            MathF.Max(0f, s.TurbulenceMetresPerSecond) * MathF.Max(0f, s.TurbulenceScale) * (0.35f + (0.65f * gale)),
            1f / MathF.Max(0.1f, s.TurbulenceSizeMetres),
            _seconds * s.TurbulenceRate,
            MathF.Max(0f, s.FallSpeedScale));

        Box near = NearBox(eye, s);
        Box far = FarBox(eye, s);

        int nearWanted = Math.Clamp(s.NearFlakeCount(), 0, _near.Length);
        int farWanted = Math.Clamp(s.FarFlakeCount(), 0, _far.Length);

        // The first tick after a clear places every slot, so a slot brought into the air later already has a
        // place and a flight; bringing it in is then only a matter of counting it.
        if (!_placed)
        {
            for (int i = 0; i < _near.Length; i++)
            {
                Place(ref _near[i], near, s, air, NearSizes);
            }

            for (int i = 0; i < _far.Length; i++)
            {
                Place(ref _far[i], far, s, air, FarSizes);
            }

            _placed = true;
        }

        Activate(_near, _nearActive, nearWanted);
        Activate(_far, _farActive, farWanted);
        _nearActive = nearWanted;
        _farActive = farWanted;

        float shelter = MathF.Max(0f, s.ShelterHeightMetres);
        if (_nearActive > 0)
        {
            _nearAir.Fill(near, air.Wind, air.Turbulence, air.EddyScale, air.EddyTime);
            StepFlakes(_near, _nearActive, Step, near, ground, air, _nearAir, shelter);
        }

        if (_farActive > 0)
        {
            _farAir.Fill(far, air.Wind, air.Turbulence, air.EddyScale, air.EddyTime);
            StepFlakes(_far, _farActive, Step, far, ground, air, _farAir, shelter);
        }

        StepDrifts(Step, eye, s, ground);
    }

    /// <summary>The air's velocity at a point: the gale plus the eddies.</summary>
    /// <param name="wind">The gale now.</param>
    /// <param name="at">Where, in world metres.</param>
    /// <param name="turbulence">The eddies' speed.</param>
    /// <param name="eddyScale">One over an eddy's size.</param>
    /// <param name="eddyTime">How far the eddy field has evolved.</param>
    /// <returns>The air velocity in metres per second.</returns>
    /// <remarks>
    /// The eddies are read in a frame that travels with the gale, so a swirl is carried downwind as a
    /// whole rather than standing still while the snow blows through it — standing eddies read as the
    /// flakes being stirred by something fixed in the yard.
    /// </remarks>
    internal static Vector3f AirAt(
        (float X, float Y, float Z) wind,
        Vector3d at,
        float turbulence,
        float eddyScale,
        float eddyTime)
    {
        if (!(turbulence > 0f))
        {
            return new Vector3f(wind.X, wind.Y, wind.Z);
        }

        // Taken modulo a large period before the narrowing to float: the levels sit tens of kilometres
        // from the origin, where a float of the absolute coordinate has no fraction left to interpolate.
        const double Period = 4096.0;
        float x = (float)(((at.X - (wind.X * eddyTime / eddyScale)) * eddyScale) % Period);
        float y = (float)(((at.Y - (wind.Y * eddyTime / eddyScale)) * eddyScale) % Period);
        float z = (float)((at.Z * eddyScale) % Period);

        (float cx, float cy, float cz) = PrecipitationNoise.Curl(x, y, z + eddyTime);
        return new Vector3f(
            wind.X + (cx * turbulence),
            wind.Y + (cy * turbulence),
            wind.Z + (cz * turbulence));
    }

    /// <summary>The close column's box.</summary>
    /// <param name="eye">The eye.</param>
    /// <param name="s">The tuning.</param>
    /// <returns>The box the close flakes wrap in.</returns>
    internal static Box NearBox(Vector3d eye, BlizzardSettings s)
    {
        float radius = MathF.Max(0.5f, s.NearRadiusMetres);
        float height = MathF.Max(0.5f, s.NearHeightMetres);
        double bottom = eye.Z - NearCentreBelowEye - (height * 0.5);
        return new Box(eye.X, eye.Y, radius, bottom, height, s.NearFlakeSizeMetres);
    }

    /// <summary>The far box.</summary>
    /// <param name="eye">The eye.</param>
    /// <param name="s">The tuning.</param>
    /// <returns>The box the far flakes wrap in.</returns>
    internal static Box FarBox(Vector3d eye, BlizzardSettings s) => new(
        eye.X,
        eye.Y,
        MathF.Max(2f, s.FarHalfWidthMetres),
        eye.Z - MathF.Max(0f, s.FarBelowEyeMetres),
        MathF.Max(1f, s.FarHeightMetres),
        s.FarFlakeSizeMetres);

    /// <summary>The height of what snow settles on at a point, or the flat plane if nothing is known.</summary>
    internal double SurfaceUnder(double x, double y, double fallback)
    {
        double sampled = _surface.At(x, y);
        return double.IsFinite(sampled) ? sampled : fallback;
    }

    // Where a coordinate lands once wrapped into [centre - half, centre + half).
    private static double Wrap(double value, double centre, double half)
    {
        double span = 2.0 * half;
        double offset = value - centre + half;
        return centre - half + (offset - (span * Math.Floor(offset / span)));
    }

    private static void Activate(BlizzardFlake[] flakes, int had, int wanted)
    {
        // A slot coming into the air was last drawn somewhere else, or not at all.
        for (int i = had; i < wanted; i++)
        {
            flakes[i].Collapsed = CollapsedFrames;
            flakes[i].Previous = flakes[i].Position;
        }
    }

    private void StepFlakes(
        BlizzardFlake[] flakes,
        int active,
        float step,
        in Box box,
        double ground,
        in Air air,
        BlizzardAirLattice lattice,
        float shelter)
    {
        for (int i = 0; i < active; i++)
        {
            ref BlizzardFlake flake = ref flakes[i];

            Vector3f wind = lattice.At(flake.Position);
            Vector3f target = new(wind.X, wind.Y, wind.Z - (flake.Terminal * air.FallScale));
            float take = 1f - MathF.Exp(-flake.Drag * step);
            flake.Velocity += (target - flake.Velocity) * take;
            flake.Spin += flake.SpinRate * step;

            flake.Previous = flake.Position;
            Vector3d moved = new(
                flake.Position.X + (flake.Velocity.X * step),
                flake.Position.Y + (flake.Velocity.Y * step),
                flake.Position.Z + (flake.Velocity.Z * step));

            Vector3d wrapped = new(
                Wrap(moved.X, box.CentreX, box.HalfWidth),
                Wrap(moved.Y, box.CentreY, box.HalfWidth),
                Wrap(moved.Z, box.Bottom + (box.Height * 0.5), box.Height * 0.5));

            // Reaching the ground is leaving through the floor of the box, which the wrap above has not seen;
            // the flake comes back in at the top over the same spot.
            double surface = SurfaceUnder(wrapped.X, wrapped.Y, ground);
            if (double.IsFinite(surface) && wrapped.Z < surface)
            {
                double above = box.Bottom + box.Height - (_random.NextDouble() * 0.3);
                wrapped = new Vector3d(wrapped.X, wrapped.Y, Math.Max(above, surface + 0.05));
            }

            flake.Position = wrapped;
            if (wrapped != moved)
            {
                // Not a flight: put somewhere it did not fly to.
                flake.Previous = wrapped;
                flake.Collapsed = CollapsedFrames;
            }

            bool hidden = shelter > 0f && IsSheltered(wrapped.X, wrapped.Y, wrapped.Z, shelter);
            if (flake.Hidden && !hidden)
            {
                flake.Collapsed = CollapsedFrames;
            }

            flake.Hidden = hidden;
        }
    }

    private void Place(ref BlizzardFlake flake, in Box box, BlizzardSettings s, in Air air, (float Smallest, float Clump) sizes)
    {
        flake.Position = new Vector3d(
            box.CentreX + ((_random.NextDouble() * 2.0) - 1.0) * box.HalfWidth,
            box.CentreY + ((_random.NextDouble() * 2.0) - 1.0) * box.HalfWidth,
            box.Bottom + (_random.NextDouble() * box.Height));
        flake.Previous = flake.Position;

        bool clump = _random.NextDouble() < s.ClumpFraction;
        float size = clump
            ? MathF.Max(1f, s.ClumpScale) * (0.8f + ((float)_random.NextDouble() * 0.4f)) * sizes.Clump
            : sizes.Smallest + ((float)_random.NextDouble() * (1f - sizes.Smallest));
        flake.Scale = size;

        // Bigger settles faster, but a clump's surface grows with it, so it does not plummet.
        float share = SlowestFallShare + ((1f - SlowestFallShare) * Math.Clamp((size - SmallestFlake) / (1f - SmallestFlake), 0f, 1f));
        flake.Terminal = MathF.Max(0.2f, s.FallSpeedMetresPerSecond) * (clump ? 1.1f : share);
        float spread = 1f + ((((float)_random.NextDouble() * 2f) - 1f) * DragSpread);
        flake.Drag = MathF.Max(0.5f, s.DragPerSecond) * spread * (clump ? 0.6f : 1f);

        // Born already moving with the air, or the first half-second of every flake is a lurch.
        Vector3f wind = AirAt(air.Wind, flake.Position, air.Turbulence, air.EddyScale, air.EddyTime);
        flake.Velocity = new Vector3f(wind.X, wind.Y, wind.Z - (flake.Terminal * air.FallScale));

        flake.Seed = (float)_random.NextDouble();
        flake.Cell = _random.Next(BlizzardSprites.FlakeCells);
        flake.SpinAxis = RandomAxis();
        flake.Spin = (float)_random.NextDouble() * MathF.Tau;
        float tumble = MathF.Max(0f, s.TumbleRadiansPerSecond);
        flake.SpinRate = (((float)_random.NextDouble() * 2f) - 1f) * tumble * (clump ? 0.4f : 1f);
        flake.Hidden = false;
        flake.Collapsed = CollapsedFrames;
    }

    private Vector3f RandomAxis()
    {
        float z = ((float)_random.NextDouble() * 2f) - 1f;
        float bearing = (float)_random.NextDouble() * MathF.Tau;
        float across = MathF.Sqrt(MathF.Max(0f, 1f - (z * z)));
        return new Vector3f(MathF.Cos(bearing) * across, MathF.Sin(bearing) * across, z);
    }

    private void StepDrifts(float step, Vector3d eye, BlizzardSettings s, double ground)
    {
        int wanted = Math.Clamp(s.DriftCountNow(), 0, _drifts.Length);
        float reach = MathF.Max(8f, s.DriftReachMetres);

        for (int i = 0; i < wanted; i++)
        {
            ref BlizzardDrift drift = ref _drifts[i];
            if (i >= _driftsActive)
            {
                PlaceDrift(ref drift, eye, s, ground, reach, upwind: false);
                continue;
            }

            drift.Previous = drift.Position;
            drift.Age += step;
            double x = drift.Position.X + (_windNow.X * drift.Carry * step);
            double y = drift.Position.Y + (_windNow.Y * drift.Carry * step);
            double surface = SurfaceUnder(x, y, ground);
            double z = double.IsFinite(surface) ? surface + (drift.Size * DriftLift) : drift.Position.Z;

            // Riding the ground, but eased onto it, so a kerb is a slope under the sheet and not a step.
            z = drift.Position.Z + ((z - drift.Position.Z) * (1.0 - Math.Exp(-step * 3.0)));
            drift.Position = new Vector3d(x, y, z);

            double dx = x - eye.X;
            double dy = y - eye.Y;
            if (drift.Age >= drift.Life || (dx * dx) + (dy * dy) > reach * reach * 1.3)
            {
                PlaceDrift(ref drift, eye, s, ground, reach, upwind: true);
            }
        }

        _driftsActive = wanted;
    }

    private void PlaceDrift(ref BlizzardDrift drift, Vector3d eye, BlizzardSettings s, double ground, float reach, bool upwind)
    {
        float angle = (float)_random.NextDouble() * MathF.Tau;

        // A recycled sheet comes back in on the upwind side, so blown snow is seen arriving rather than
        // appearing; the first ones are scattered all round.
        if (upwind && (_windNow.X != 0f || _windNow.Y != 0f))
        {
            float heading = MathF.Atan2(-_windNow.Y, -_windNow.X);
            angle = heading + ((((float)_random.NextDouble() * 2f) - 1f) * 1.2f);
        }

        float radius = reach * (0.2f + ((float)_random.NextDouble() * 0.75f));
        double x = eye.X + (MathF.Cos(angle) * radius);
        double y = eye.Y + (MathF.Sin(angle) * radius);
        float lo = MathF.Max(0.5f, s.DriftSizeMinimumMetres);
        float hi = MathF.Max(lo, s.DriftSizeMaximumMetres);
        float size = lo + ((hi - lo) * MathF.Pow((float)_random.NextDouble(), 1.6f));
        double surface = SurfaceUnder(x, y, ground);
        double z = (double.IsFinite(surface) ? surface : eye.Z - 1.6) + (size * DriftLift);

        drift.Position = new Vector3d(x, y, z);
        drift.Previous = drift.Position;
        drift.Size = size;
        drift.Age = 0f;
        drift.Life = MathF.Max(1f, s.DriftLifeSeconds) * (0.7f + ((float)_random.NextDouble() * 0.6f));
        drift.Seed = (float)_random.NextDouble();
        drift.Carry = 0.5f + ((float)_random.NextDouble() * 0.5f);
    }

    private static readonly (float Smallest, float Clump) NearSizes = (SmallestFlake, 1f);
    private static readonly (float Smallest, float Clump) FarSizes = (0.6f, 0.7f);

    /// <summary>A volume of snow that travels with the eye: square across, with a floor and a height.</summary>
    internal readonly record struct Box(
        double CentreX,
        double CentreY,
        float HalfWidth,
        double Bottom,
        float Height,
        float FlakeSizeMetres);

    // The air as one tick reads it.
    private readonly record struct Air(
        (float X, float Y, float Z) Wind,
        float Turbulence,
        float EddyScale,
        float EddyTime,
        float FallScale);
}
