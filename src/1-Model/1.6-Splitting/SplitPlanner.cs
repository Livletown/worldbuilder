// SplitPlanner.cs
//
// WHAT: plans a split from start to end, without changing the map:
//   1. lay a grid over the province (SplitGrid.cs) and make a noise field;
//   2. divide the land: grow from centres or straight cuts;
//   3. make every new province one piece, join the tiny ones to a
//      neighbour (StrayBits.cs), and number the
//      provinces in reading order (top to bottom, then left to right, by
//      their middles), which gives the names "Name 1", "Name 2"...;
//   4. trace the borders (BorderTracer.cs), put coast ends on the outline,
//      put the parts along rivers exactly on them (RiverFollower.cs),
//      simplify the rest into guides (GuideShaper.cs);
//   5. give each border its style, softened on small provinces
//      (SplitStyles.cs), and a seed;
//   6. order the lines so each one is drawn after the lines it meets
//      (DrawOrder.cs).
//
// WHY: the result (SplitPlan) is shown as a preview, then applied by
// SplitProvinceCommand in one undo step (spec 5.2, 5.3).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.Splitting;

/// <summary>Plans a split (see the file header).</summary>
public static class SplitPlanner
{
    /// <summary>Plans the split of one province.</summary>
    /// <param name="map">The map.</param>
    /// <param name="provinceId">The province to split.</param>
    /// <param name="rivers">The map's river lines (they act as borders, spec 4.6).</param>
    /// <param name="settings">The settings.</param>
    /// <returns>The plan.</returns>
    /// <exception cref="ArgumentException">An unknown province, a province without area, or a setting out of range.</exception>
    public static SplitPlan Plan(ProvinceMap map, string provinceId, IReadOnlyList<IReadOnlyList<Position>> rivers, SplitSettings settings)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(provinceId);
        ArgumentNullException.ThrowIfNull(rivers);
        ArgumentNullException.ThrowIfNull(settings);
        settings.Check();
        if (!map.HasProvince(provinceId))
        {
            throw new ArgumentException("This province does not exist.", nameof(provinceId));
        }

        IReadOnlyList<IReadOnlyList<Position>> outlines = map.OutlinesOf(provinceId);
        int count = settings.CountFor(SplitGrid.AreaOf(outlines));
        SplitGrid grid = SplitGrid.Build(outlines, rivers, count);
        if (grid.LandCells.Count < 2 * SplitGrid.CellsPerProvince)
        {
            throw new ArgumentException("This province is too thin or too small to split.", nameof(provinceId));
        }

        count = Math.Min(count, grid.LandCells.Count);
        double provinceWidth = Math.Sqrt((double)grid.LandCells.Count / count);
        SeededRandom random = new SeededRandom(settings.Seed, 30);
        int[] labels;
        int pinned = 0;
        if (settings.Method == SplitMethod.GrowFromCentres)
        {
            double[] noise = ValueNoise.Make(grid, provinceWidth, settings.Seed, 3);
            GrowthCosts costs = new GrowthCosts(grid, noise, settings, provinceWidth);
            labels = GrowthSplitter.Split(grid, settings, count, costs, random, FewestCells(grid, count));
            pinned = settings.Pins.Count;
        }
        else
        {
            double[] noise = ValueNoise.Make(grid, provinceWidth, settings.Seed, 1);
            labels = CutSplitter.Split(grid, settings, count, noise, provinceWidth, random);
        }

        StrayBits.Join(grid, labels);
        StrayBits.JoinTiny(grid, labels, FewestCells(grid, count));
        List<TerrainStyle?> ownStyles = new List<TerrainStyle?>();
        int newCount = Renumber(grid, labels, settings.Pins, pinned, ownStyles);
        List<PlannedLine> lines = MakeLines(grid, labels, newCount, outlines, rivers, settings, ownStyles);
        return new SplitPlan(provinceId, outlines, grid, labels, newCount, lines, settings.Roughness);
    }

    // The fewest cells of a new province: 2 % of the average, and at least 8
    // (inferred: smaller provinces were lost among their neighbours' bends
    // in the test pictures; size variation alone rarely goes below 5 %).
    private static int FewestCells(SplitGrid grid, int count)
    {
        return Math.Max(8, grid.LandCells.Count / count / 50);
    }

    // Numbers the provinces that really have cells 0, 1, 2... in reading
    // order of their middles; fills ownStyles (by new number) from the pins.
    private static int Renumber(SplitGrid grid, int[] labels, IReadOnlyList<PinnedCentre> pins, int pinned, List<TerrainStyle?> ownStyles)
    {
        Dictionary<int, (double SumX, double SumY, int Cells)> middles = new Dictionary<int, (double SumX, double SumY, int Cells)>();
        foreach (int cell in grid.LandCells)
        {
            int label = labels[cell];
            if (label >= 0)
            {
                (double x, double y, int n) = middles.GetValueOrDefault(label);
                middles[label] = (x + (cell % grid.Width), y + (cell / grid.Width), n + 1);
            }
        }

        List<(double Y, double X, int Old)> order = new List<(double Y, double X, int Old)>();
        foreach (KeyValuePair<int, (double SumX, double SumY, int Cells)> entry in middles)
        {
            order.Add((entry.Value.SumY / entry.Value.Cells, entry.Value.SumX / entry.Value.Cells, entry.Key));
        }

        order.Sort();
        Dictionary<int, int> newNumber = new Dictionary<int, int>();
        for (int i = 0; i < order.Count; i++)
        {
            int old = order[i].Old;
            newNumber[old] = i;
            ownStyles.Add(old < pinned && old < pins.Count ? pins[old].OwnStyle : null);
        }

        foreach (int cell in grid.LandCells)
        {
            if (labels[cell] >= 0)
            {
                labels[cell] = newNumber[labels[cell]];
            }
        }

        return order.Count;
    }

    // Steps 4 and 5 of the file header, then step 6.
    private static List<PlannedLine> MakeLines(SplitGrid grid, int[] labels, int count, IReadOnlyList<IReadOnlyList<Position>> outlines,
        IReadOnlyList<IReadOnlyList<Position>> rivers, SplitSettings settings, List<TerrainStyle?> ownStyles)
    {
        double[] areas = new double[count];
        foreach (int cell in grid.LandCells)
        {
            if (labels[cell] >= 0)
            {
                areas[labels[cell]] += grid.CellArea;
            }
        }

        List<TracedBorder> traced = DrawOrder.Sort(BorderTracer.Trace(grid, labels));
        List<PlannedLine> lines = new List<PlannedLine>();
        for (int i = 0; i < traced.Count; i++)
        {
            TracedBorder border = traced[i];
            TerrainStyle? chosen = SplitStyles.Choose(ownStyles[border.First], ownStyles[border.Second], settings.Style);
            double factor = SplitStyles.SofteningOf(chosen, Math.Min(areas[border.First], areas[border.Second]));
            TerrainStyle? style = SplitStyles.Soften(chosen, factor);
            bool keepsRecipe = ReferenceEquals(style, chosen);
            int seed = unchecked((settings.Seed * 7919) + (i * 31));
            foreach (GuidePiece piece in PiecesOf(grid, border, outlines, rivers))
            {
                if (piece.OnRiver)
                {
                    lines.Add(new PlannedLine(piece.Line, null, false, seed, true));
                }
                else
                {
                    lines.Add(new PlannedLine(GuideShaper.Simplify(piece.Line, grid.CellSize), style, keepsRecipe, seed, false, Math.Min(factor, 1)));
                }

                seed = unchecked(seed + 1);
            }
        }

        return lines;
    }

    // The positions of a traced border, with coast ends on the outline, cut into free and river pieces.
    private static List<GuidePiece> PiecesOf(SplitGrid grid, TracedBorder border, IReadOnlyList<IReadOnlyList<Position>> outlines,
        IReadOnlyList<IReadOnlyList<Position>> rivers)
    {
        List<Position> positions = new List<Position>();
        List<bool> maybeNear = new List<bool>();
        foreach (int corner in border.Corners)
        {
            positions.Add(BorderTracer.PositionOf(grid, corner));
            maybeNear.Add(NextToRiverCell(grid, corner));
        }

        // Corners dropped next to a coast end are dropped from the flags too, so both lists stay in step.
        if (border.StartsAtCoast)
        {
            maybeNear.RemoveRange(1, GuideShaper.PutEndOnCoast(positions, true, outlines));
        }

        if (border.EndsAtCoast)
        {
            int dropped = GuideShaper.PutEndOnCoast(positions, false, outlines);
            maybeNear.RemoveRange(maybeNear.Count - 1 - dropped, dropped);
        }

        return RiverFollower.Follow(positions, maybeNear.ToArray(), rivers, grid.CellSize);
    }

    // True when one of the cells within two cells of the corner is a river cell.
    private static bool NextToRiverCell(SplitGrid grid, int corner)
    {
        int column = corner % (grid.Width + 1);
        int row = corner / (grid.Width + 1);
        for (int r = row - 3; r <= row + 2; r++)
        {
            for (int c = column - 3; c <= column + 2; c++)
            {
                if (r >= 0 && c >= 0 && r < grid.Height && c < grid.Width && grid.River[(r * grid.Width) + c])
                {
                    return true;
                }
            }
        }

        return false;
    }
}
