// GrowthCosts.cs
//
// WHAT: the cost of one growth step from a cell to its neighbour (used by
// GrowthSplitter.cs). Cheap steps let a province reach far; expensive ones
// stop it, so a border forms there.
//
// THE COST of a step, part by part (as in the owner-approved prototype):
//   - its length (1 for a side step, 1.41 for a diagonal one), measured in
//     a stretched frame: along the stretch direction, steps are cheaper
//     (divided by 1 + 2 x stretch), across it dearer (multiplied by it),
//     so provinces come out long in that direction;
//   - times exp(5 x irregular x (noise - 0.5)): the smooth noise field makes
//     some places slow and others fast, which bends the borders;
//   - plus a large fixed cost when the step crosses a river line
//     (SplitGrid.StepCrossesRiver), so provinces stop at rivers (spec 4.6): about twice a typical
//     province's width, so a river is crossed only when the land beyond
//     would otherwise have no province near.

using System;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.Splitting;

/// <summary>Step costs of the growth (see the file header).</summary>
public sealed class GrowthCosts
{
    private readonly SplitGrid grid;
    private readonly double[] noiseFactor;
    private readonly double stretch;
    private readonly double cosine;
    private readonly double sine;
    private readonly double riverCost;

    /// <summary>Prepares the costs.</summary>
    /// <param name="grid">The grid.</param>
    /// <param name="noise">The noise field (ValueNoise.cs), one value per cell.</param>
    /// <param name="settings">The settings (irregular borders, stretch and its direction).</param>
    /// <param name="provinceWidth">A typical new province's width, in cells (for the river cost).</param>
    public GrowthCosts(SplitGrid grid, double[] noise, SplitSettings settings, double provinceWidth)
    {
        ArgumentNullException.ThrowIfNull(grid);
        ArgumentNullException.ThrowIfNull(noise);
        ArgumentNullException.ThrowIfNull(settings);
        this.grid = grid;
        noiseFactor = new double[noise.Length];
        foreach (int cell in grid.LandCells)
        {
            noiseFactor[cell] = SplitMath.Exp(5 * settings.Irregular * (noise[cell] - 0.5));
        }

        stretch = 1 + (2 * settings.Stretch);
        double angle = settings.StretchDirection * PlainMath.Pi / 180;
        cosine = PlainMath.Cosine(angle);
        sine = PlainMath.Sine(angle);
        riverCost = 2 * provinceWidth;
    }

    /// <summary>The cost of a step from one cell to a neighbour.</summary>
    /// <param name="from">The cell the step starts from.</param>
    /// <param name="to">The neighbouring cell.</param>
    /// <param name="stepX">The column step: -1, 0 or 1.</param>
    /// <param name="stepY">The row step: -1, 0 or 1.</param>
    /// <returns>A cost above 0.</returns>
    public double StepCost(int from, int to, int stepX, int stepY)
    {
        // The step in a frame turned to the stretch direction: "along" and "across".
        double along = (stepX * cosine) + (stepY * sine);
        double across = (-stepX * sine) + (stepY * cosine);
        double length = Math.Sqrt(((along / stretch) * (along / stretch)) + ((across * stretch) * (across * stretch)));
        double cost = length * noiseFactor[to];
        if (grid.StepCrossesRiver(from, to))
        {
            cost += riverCost;
        }

        return cost;
    }
}
