// SmoothNoise.cs
//
// WHAT: "smooth noise": a random but smoothly varying number for every
// position, on a line (1D) or on the map (2D). Adding several layers of it,
// each twice as detailed and a bit weaker, gives "fractal" noise: large
// wanders with smaller wiggles on top, like real coastlines.
//
// WHY: design decision 7 (terrain styles over a smooth-noise base). Every
// style builds on this module.
//
// How (value noise, K. Perlin's idea of a random lattice, here with values
// instead of gradients): a random number from -1 to 1 is fixed at every
// whole-number position (the "lattice"), taken from a hash of the position
// and a key, so nothing has to be stored. Between lattice positions the
// values are joined by a Catmull-Rom spline (E. Catmull and R. Rom, 1974),
// which passes through the lattice values with no corners and no flat
// spots. Layers: "fractional Brownian motion" as described by F. K.
// Musgrave in "Texturing and Modeling: A Procedural Approach" (Ebert et al.).
// Only + - * / and exact rounding: identical on every computer.

using System;

namespace Worldbuilder.Model.TerrainStyles;

/// <summary>Repeatable smooth noise in 1D and 2D (see the file header).</summary>
public static class SmoothNoise
{
    /// <summary>
    /// Smooth noise along a line. Neighbouring x give close values; values
    /// change about once per unit of x.
    /// </summary>
    /// <param name="key">Picks an independent noise (for example seed and layer mixed).</param>
    /// <param name="x">Position along the line.</param>
    /// <returns>About -1 to 1 (the spline can overshoot slightly).</returns>
    public static double Line(ulong key, double x)
    {
        double whole = Math.Floor(x);
        double t = x - whole;
        long i = (long)whole;
        return CatmullRom(
            LatticeValue(key, i - 1, 0),
            LatticeValue(key, i, 0),
            LatticeValue(key, i + 1, 0),
            LatticeValue(key, i + 2, 0),
            t);
    }

    /// <summary>Smooth noise over the plane: the 2D version of <see cref="Line"/>.</summary>
    /// <param name="key">Picks an independent noise.</param>
    /// <param name="x">First coordinate.</param>
    /// <param name="y">Second coordinate.</param>
    /// <returns>About -1 to 1.</returns>
    public static double Plane(ulong key, double x, double y)
    {
        double wholeX = Math.Floor(x);
        double wholeY = Math.Floor(y);
        long i = (long)wholeX;
        long j = (long)wholeY;

        // Four splines along x (one per lattice row), then one along y.
        double[] rows = new double[4];
        for (int row = 0; row < 4; row++)
        {
            long jj = j - 1 + row;
            rows[row] = CatmullRom(
                LatticeValue(key, i - 1, jj),
                LatticeValue(key, i, jj),
                LatticeValue(key, i + 1, jj),
                LatticeValue(key, i + 2, jj),
                x - wholeX);
        }

        return CatmullRom(rows[0], rows[1], rows[2], rows[3], y - wholeY);
    }

    /// <summary>
    /// Fractal noise along a line: <paramref name="layers"/> layers of
    /// <see cref="Line"/>, each twice as detailed and <paramref name="persistence"/>
    /// times as strong as the one before, scaled back to about -1 to 1.
    /// </summary>
    /// <param name="key">Picks an independent noise.</param>
    /// <param name="x">Position along the line.</param>
    /// <param name="layers">Number of layers, at least 1.</param>
    /// <param name="persistence">
    /// Strength of each layer compared with the previous one, from 0 to 1.
    /// Low (0.3) gives smooth lines; high (0.7) gives rough, jagged ones.
    /// </param>
    /// <returns>About -1 to 1. Example: FractalLine(5, 0.3, 4, 0.5).</returns>
    public static double FractalLine(ulong key, double x, int layers, double persistence)
    {
        double sum = 0;
        double strength = 1;
        double totalStrength = 0;
        double frequency = 1;
        for (int layer = 0; layer < layers; layer++)
        {
            ulong layerKey = SeededRandom.Mix(key + (ulong)layer);
            // The small offset keeps lattice positions of different layers apart.
            sum += strength * Line(layerKey, (x * frequency) + (0.37 * layer));
            totalStrength += strength;
            strength *= persistence;
            frequency *= 2;
        }

        return sum / totalStrength;
    }

    // Catmull-Rom spline through b (at t = 0) and c (at t = 1), shaped by
    // the neighbours a and d. Standard formula, written out term by term.
    private static double CatmullRom(double a, double b, double c, double d, double t)
    {
        double t2 = t * t;
        double t3 = t2 * t;
        return 0.5 * ((2 * b)
            + ((c - a) * t)
            + (((2 * a) - (5 * b) + (4 * c) - d) * t2)
            + (((3 * b) - a - (3 * c) + d) * t3));
    }

    // The fixed random value at lattice position (i, j), from -1 to 1.
    // Large odd numbers spread i and j over all 64 bits before mixing.
    private static double LatticeValue(ulong key, long i, long j)
    {
        ulong hash;
        unchecked
        {
            hash = SeededRandom.Mix(key ^ ((ulong)i * 0x9E3779B97F4A7C15UL) ^ ((ulong)j * 0xC2B2AE3D27D4EB4FUL));
        }

        return ((hash >> 11) * (2.0 / 9007199254740992.0)) - 1.0;
    }
}
