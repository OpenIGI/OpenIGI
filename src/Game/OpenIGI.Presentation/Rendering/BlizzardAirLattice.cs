using OpenIGI.Core.Numerics;

namespace OpenIGI.Presentation.Rendering;

/// <summary>
/// The air over one of the blizzard's boxes, read once a tick at the corners of a coarse lattice and blended
/// between them for each flake.
/// </summary>
/// <remarks>
/// The eddies are a smooth field a couple of metres across, so reading them at every one of thousands of flakes
/// spent most of the blizzard's time recomputing the same few values. A lattice finer than an eddy carries the
/// field faithfully, and blending its corners keeps the flow as smooth as the field it samples.
/// </remarks>
internal sealed class BlizzardAirLattice
{
    private readonly int _nx;
    private readonly int _ny;
    private readonly int _nz;
    private readonly Vector3f[] _air;
    private double _originX;
    private double _originY;
    private double _originZ;
    private double _stepX;
    private double _stepY;
    private double _stepZ;

    /// <summary>Creates a lattice of the given number of points along each axis.</summary>
    /// <param name="nx">Points across.</param>
    /// <param name="ny">Points along.</param>
    /// <param name="nz">Points up.</param>
    internal BlizzardAirLattice(int nx, int ny, int nz)
    {
        _nx = Math.Max(2, nx);
        _ny = Math.Max(2, ny);
        _nz = Math.Max(2, nz);
        _air = new Vector3f[_nx * _ny * _nz];
    }

    /// <summary>Reads the air at every lattice point over a box.</summary>
    /// <param name="box">The box the lattice spans.</param>
    /// <param name="wind">The gale now.</param>
    /// <param name="turbulence">The eddies' speed.</param>
    /// <param name="eddyScale">One over an eddy's size.</param>
    /// <param name="eddyTime">How far the eddy field has evolved.</param>
    /// <param name="travel">Integrated displacement of the eddies in world metres.</param>
    internal void Fill(in BlizzardSimulation.Box box, (float X, float Y, float Z) wind, float turbulence, float eddyScale, float eddyTime, Vector3d travel)
    {
        _originX = box.CentreX - box.HalfWidth;
        _originY = box.CentreY - box.HalfWidth;
        _originZ = box.Bottom;
        _stepX = (2.0 * box.HalfWidth) / (_nx - 1);
        _stepY = (2.0 * box.HalfWidth) / (_ny - 1);
        _stepZ = box.Height / (_nz - 1);

        int i = 0;
        for (int z = 0; z < _nz; z++)
        {
            for (int y = 0; y < _ny; y++)
            {
                for (int x = 0; x < _nx; x++)
                {
                    Vector3d at = new(_originX + (x * _stepX), _originY + (y * _stepY), _originZ + (z * _stepZ));
                    _air[i++] = BlizzardSimulation.AirAt(wind, at, turbulence, eddyScale, eddyTime, travel);
                }
            }
        }
    }

    /// <summary>The air at a point, blended from the eight lattice points round it.</summary>
    /// <param name="at">Where, in world metres; clamped into the lattice.</param>
    /// <returns>The air velocity in metres per second.</returns>
    internal Vector3f At(Vector3d at)
    {
        (int x0, float fx) = Cell((at.X - _originX) / _stepX, _nx);
        (int y0, float fy) = Cell((at.Y - _originY) / _stepY, _ny);
        (int z0, float fz) = Cell((at.Z - _originZ) / _stepZ, _nz);

        int row = _nx;
        int layer = _nx * _ny;
        int i = x0 + (y0 * row) + (z0 * layer);

        Vector3f a = Lerp(_air[i], _air[i + 1], fx);
        Vector3f b = Lerp(_air[i + row], _air[i + row + 1], fx);
        Vector3f c = Lerp(_air[i + layer], _air[i + layer + 1], fx);
        Vector3f d = Lerp(_air[i + layer + row], _air[i + layer + row + 1], fx);
        return Lerp(Lerp(a, b, fy), Lerp(c, d, fy), fz);

        static Vector3f Lerp(Vector3f p, Vector3f q, float t) => p + ((q - p) * t);
    }

    // The lower lattice index along an axis and how far past it the point is, kept inside the lattice.
    private static (int Index, float Fraction) Cell(double position, int points)
    {
        double clamped = Math.Clamp(position, 0.0, points - 1.000001);
        int index = (int)clamped;
        return (index, (float)(clamped - index));
    }
}
