// ValueNoise.cs
//
// WHAT: a smooth random field over the grid: one number per land cell,
// roughly from 0 to 1, that changes gently from cell to cell. The growth
// (GrowthSplitter.cs) is slower where the field is high, which bends the
// borders ("Irregular borders", spec 3.2); straight cuts use it to make
// their cut lines wavy (CutSplitter.cs).
//
// HOW ("value noise", a classic of computer graphics, see K. Perlin's and
// others' noise tutorials): random numbers are put on a coarse lattice;
// between lattice points the value is blended smoothly (smooth step
// 3t² - 2t³ in both directions). Three lattices of different spacing
// ("octaves") are added: large waves, medium bends, small wiggles. The
// weights 0.5, 0.3, 0.2 come from the owner-approved prototype.
//
// Straight cuts use only the large waves: small wiggles would make a cut
// zigzag back and forth and leave stray bits of land (seen in the tests:
// a split into 8 gave 6 provinces).
//
// SPACING: relative to the typical size of a new province (inferred:
// the prototype used fixed spacings for provinces of about 80 km; making
// them relative gives the same look whether 3 or 300 provinces are made).

using System;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.Splitting;

/// <summary>A smooth random field over a grid (see the file header).</summary>
public static class ValueNoise
{
    // Spacing of each octave, as a share of a typical province's width, and its weight.
    private static readonly double[] Spacings = { 0.4, 0.15, 0.06 };
    private static readonly double[] Weights = { 0.5, 0.3, 0.2 };

    /// <summary>Makes the field.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="provinceWidth">A typical new province's width, in cells.</param>
    /// <param name="seed">The random draw.</param>
    /// <param name="octaves">How many octaves, from 1 (only the large waves, with weight 1) to 3 (all).</param>
    /// <returns>One value per cell (0 outside the land), each roughly from 0 to 1.</returns>
    public static double[] Make(SplitGrid grid, double provinceWidth, int seed, int octaves)
    {
        ArgumentNullException.ThrowIfNull(grid);
        double[] field = new double[grid.Width * grid.Height];
        int used = Math.Clamp(octaves, 1, Spacings.Length);
        for (int octave = 0; octave < used; octave++)
        {
            // Never finer than 1.5 cells: finer noise would only be grid speckle.
            double spacing = Math.Max(1.5, Spacings[octave] * provinceWidth);
            double weight = used == 1 ? 1 : Weights[octave];
            AddOctave(grid, field, spacing, weight, new SeededRandom(seed, (ulong)(40 + octave)));
        }

        return field;
    }

    private static void AddOctave(SplitGrid grid, double[] field, double spacing, double weight, SeededRandom random)
    {
        int latticeWidth = (int)Math.Ceiling(grid.Width / spacing) + 2;
        int latticeHeight = (int)Math.Ceiling(grid.Height / spacing) + 2;
        double[] lattice = new double[latticeWidth * latticeHeight];
        for (int i = 0; i < lattice.Length; i++)
        {
            lattice[i] = random.NextDouble();
        }

        foreach (int cell in grid.LandCells)
        {
            double x = (cell % grid.Width) / spacing;
            double y = (cell / grid.Width) / spacing;
            int ix = (int)Math.Floor(x);
            int iy = (int)Math.Floor(y);
            double fx = PlainMath.SmoothStep(0, 1, x - ix);
            double fy = PlainMath.SmoothStep(0, 1, y - iy);
            double topLeft = lattice[(iy * latticeWidth) + ix];
            double topRight = lattice[(iy * latticeWidth) + ix + 1];
            double bottomLeft = lattice[((iy + 1) * latticeWidth) + ix];
            double bottomRight = lattice[((iy + 1) * latticeWidth) + ix + 1];
            double top = topLeft + ((topRight - topLeft) * fx);
            double bottom = bottomLeft + ((bottomRight - bottomLeft) * fx);
            field[cell] += weight * (top + ((bottom - top) * fy));
        }
    }
}
