// SplitPlan.cs
//
// WHAT: the result of planning a split (SplitPlanner.cs), before anything
// changes on the map: the new borders to draw (each a guide with its
// style and random seed), in the order to draw them, and where each new
// province lies.
//
// WHY: the window shows the plan as a preview; "Apply" gives the same plan
// to SplitProvinceCommand, so the map gets exactly what was shown (unless
// a styled line has to be calmed to stay clear of other borders, as with
// the pen). The plan remembers the province's outlines, so the command can
// refuse when the province changed in between.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.Splitting;

/// <summary>One new border (or a piece of one) to draw.</summary>
public sealed class PlannedLine
{
    /// <summary>Creates a planned line.</summary>
    /// <param name="guide">The guide, at least 2 positions.</param>
    /// <param name="style">The style (possibly softened), or null to draw the guide exactly.</param>
    /// <param name="keepsRecipe">True when the style is a registered one, unsoftened, so the border can keep a recipe.</param>
    /// <param name="seed">The random seed for the style.</param>
    /// <param name="onRiver">True when the line is a part of a river, kept exactly.</param>
    /// <param name="softening">How much the style was softened (SplitStyles.SofteningOf): 1 for not softened.</param>
    public PlannedLine(List<Position> guide, TerrainStyle? style, bool keepsRecipe, int seed, bool onRiver, double softening = 1)
    {
        Softening = softening;
        Guide = guide;
        Style = style;
        KeepsRecipe = keepsRecipe;
        Seed = seed;
        OnRiver = onRiver;
    }

    /// <summary>The guide, in map units.</summary>
    public IReadOnlyList<Position> Guide { get; }

    /// <summary>The style, or null to draw the guide exactly (straight borders, or along a river).</summary>
    public TerrainStyle? Style { get; }

    /// <summary>True when the border may keep a recipe (a registered style, not softened).</summary>
    public bool KeepsRecipe { get; }

    /// <summary>The random seed for the style.</summary>
    public int Seed { get; }

    /// <summary>
    /// How much the style was softened, from 0.1 to 1 (1: not softened).
    /// A softened border's recipe gets its roughness multiplied by this
    /// (0.17.2): roughness also multiplies the sideways distances, so the
    /// border keeps its style, nearly as flat, when it is made again.
    /// </summary>
    public double Softening { get; }

    /// <summary>True when the line is a part of a river.</summary>
    public bool OnRiver { get; }

    /// <summary>The line as it will look (the style applied to the guide), for the preview.</summary>
    /// <param name="roughness">The roughness, from 0 to 1.</param>
    /// <returns>A new list of positions.</returns>
    public List<Position> Generate(double roughness)
    {
        return Style == null ? new List<Position>(Guide) : Style.Generate(Guide, roughness, Seed);
    }
}

/// <summary>A planned split (see the file header).</summary>
public sealed class SplitPlan
{
    private readonly SplitGrid grid;
    private readonly int[] labels;

    /// <summary>Creates a plan. Only SplitPlanner makes plans.</summary>
    /// <param name="provinceId">The province to split.</param>
    /// <param name="outlines">Its outlines when the plan was made.</param>
    /// <param name="grid">The grid.</param>
    /// <param name="labels">For each cell: its new province (0 to count - 1), or -1.</param>
    /// <param name="count">The number of new provinces.</param>
    /// <param name="lines">The lines to draw, in order.</param>
    /// <param name="roughness">The styles' roughness.</param>
    internal SplitPlan(string provinceId, IReadOnlyList<IReadOnlyList<Position>> outlines, SplitGrid grid, int[] labels,
        int count, List<PlannedLine> lines, double roughness)
    {
        ProvinceId = provinceId;
        Outlines = outlines;
        this.grid = grid;
        this.labels = labels;
        ProvinceCount = count;
        Lines = lines;
        Roughness = roughness;
        double[] areas = new double[count];
        foreach (int cell in grid.LandCells)
        {
            if (labels[cell] >= 0)
            {
                areas[labels[cell]] += grid.CellArea;
            }
        }

        Areas = areas;
    }

    /// <summary>The province to split.</summary>
    public string ProvinceId { get; }

    /// <summary>Its outlines when the plan was made (outer edge, then holes).</summary>
    public IReadOnlyList<IReadOnlyList<Position>> Outlines { get; }

    /// <summary>The number of new provinces (the split province counts as one of them).</summary>
    public int ProvinceCount { get; }

    /// <summary>The lines to draw, in the order to draw them.</summary>
    public IReadOnlyList<PlannedLine> Lines { get; }

    /// <summary>The styles' roughness, from 0 to 1.</summary>
    public double Roughness { get; }

    /// <summary>The area of each new province, in square map units, by province number.</summary>
    public IReadOnlyList<double> Areas { get; }

    /// <summary>The snap distance for drawing the lines: a third of a cell, in map units.</summary>
    public double SnapDistance
    {
        get { return grid.CellSize / 3; }
    }

    /// <summary>Counts the planned numbers at the middles of the grid cells inside an area.</summary>
    /// <param name="outlines">The area (outer edge, then holes).</param>
    /// <returns>For each planned number found: how many cell middles have it.</returns>
    public Dictionary<int, int> CountNumbersInside(IReadOnlyList<IReadOnlyList<Position>> outlines)
    {
        ArgumentNullException.ThrowIfNull(outlines);
        Dictionary<int, int> counts = new Dictionary<int, int>();
        BoundingBox box = BoundingBox.Around(outlines[0]);
        int firstColumn = Math.Max(0, (int)Math.Floor((box.MinX - grid.Origin.X) / grid.CellSize));
        int lastColumn = Math.Min(grid.Width - 1, (int)Math.Floor((box.MaxX - grid.Origin.X) / grid.CellSize));
        int firstRow = Math.Max(0, (int)Math.Floor((box.MinY - grid.Origin.Y) / grid.CellSize));
        int lastRow = Math.Min(grid.Height - 1, (int)Math.Floor((box.MaxY - grid.Origin.Y) / grid.CellSize));
        for (int row = firstRow; row <= lastRow; row++)
        {
            for (int column = firstColumn; column <= lastColumn; column++)
            {
                int cell = (row * grid.Width) + column;
                if (grid.Land[cell] && labels[cell] >= 0 && PolygonMath.Contains(outlines, grid.CentreOf(cell)))
                {
                    counts[labels[cell]] = counts.GetValueOrDefault(labels[cell]) + 1;
                }
            }
        }

        return counts;
    }

    /// <summary>The new province at a position.</summary>
    /// <param name="where">A position in map units.</param>
    /// <returns>Its number (0 to ProvinceCount - 1), or -1 outside the split province.</returns>
    public int ProvinceAt(Position where)
    {
        int cell = grid.CellAt(where);
        return cell >= 0 && grid.Land[cell] ? labels[cell] : -1;
    }
}
