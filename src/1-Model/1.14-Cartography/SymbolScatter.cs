// SymbolScatter.cs
//
// WHAT: chooses where to place many symbols at once: under a brush, or all
// over an area. It keeps them evenly but not regularly spaced, and never
// puts one on top of a symbol already there, so brushing twice over the
// same forest does not double it.
//
// HOW: the map is covered by an imaginary grid; each cell offers one place,
// moved at random inside the cell ("jittered grid sampling", R. L. Cook,
// "Stochastic sampling in computer graphics", 1986). A place is used when
// the brush covers it and no other symbol is too near. Rows are closer
// together than columns, and every second row is shifted, because old
// maps let a mountain partly hide the one behind it.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.Cartography;

/// <summary>Places many symbols evenly (see the file header).</summary>
public sealed class SymbolScatter
{
    /// <summary>The most symbols one stroke or one area may add: far more would slow the app for no better picture.</summary>
    public const int MostSymbols = 4000;

    // Rows are this much closer together than columns.
    private const double RowRatio = 0.62;

    private readonly IReadOnlyList<SymbolKind> kinds;
    private readonly double size;
    private readonly double spacing;
    private readonly int seed;
    private readonly SeededRandom random;

    // Places already taken, by cell of a coarse grid, to look only at the neighbours.
    private readonly Dictionary<(long Column, long Row), List<Position>> taken = new Dictionary<(long Column, long Row), List<Position>>();
    private readonly List<DrawnSymbol> placed = new List<DrawnSymbol>();

    /// <summary>Prepares a brush stroke or an area.</summary>
    /// <param name="kinds">The kinds to mix, at least one.</param>
    /// <param name="mountainSize">The usual width of a mountain, in map units; each kind is sized from it.</param>
    /// <param name="density">How crowded: 1 as usual, 2 twice as crowded.</param>
    /// <param name="existing">The drawings already there: symbols are kept off the symbols among them.</param>
    /// <param name="seed">Any number; the same one gives the same places.</param>
    public SymbolScatter(IReadOnlyList<SymbolKind> kinds, double mountainSize, double density, IEnumerable<Drawing> existing, int seed)
    {
        ArgumentNullException.ThrowIfNull(kinds);
        ArgumentNullException.ThrowIfNull(existing);
        if (kinds.Count == 0 || !(mountainSize > 0) || !(density > 0))
        {
            throw new ArgumentException("Placing symbols needs a kind, a size and a density greater than 0.");
        }

        this.kinds = kinds;
        this.seed = seed;
        size = mountainSize;
        random = new SeededRandom(seed, 41);
        double widest = 0;
        foreach (SymbolKind kind in kinds)
        {
            widest = Math.Max(widest, kind.Size * kind.Spacing);
        }

        // Twice as crowded means twice as many per area, so spacing shrinks by the square root.
        spacing = widest * mountainSize / Math.Sqrt(density);
        foreach (Drawing drawing in existing)
        {
            // Ornaments and big ships do not keep a forest away: only symbols of the same order of size.
            if (drawing is DrawnSymbol symbol && !symbol.IsCentred)
            {
                Take(symbol.Place);
            }
        }
    }

    /// <summary>What was placed so far.</summary>
    public IReadOnlyList<DrawnSymbol> Placed
    {
        get { return placed; }
    }

    /// <summary>Places symbols under a round brush.</summary>
    /// <param name="centre">The brush's middle.</param>
    /// <param name="radius">Its radius; one narrower than the spacing draws a single row.</param>
    /// <param name="allowed">Says whether a place may be used, or null for everywhere.</param>
    public void Brush(Position centre, double radius, Func<Position, bool>? allowed)
    {
        if (radius < spacing * 0.6)
        {
            TryPlace(centre, allowed);
            return;
        }

        BoundingBox box = new BoundingBox(centre.X - radius, centre.Y - radius, centre.X + radius, centre.Y + radius);
        Fill(box, place => SegmentMath.Distance(place, centre) <= radius && (allowed == null || allowed(place)));
    }

    /// <summary>Places symbols all over a box, wherever they are allowed.</summary>
    /// <param name="box">The box.</param>
    /// <param name="allowed">Says whether a place may be used, for example "inside this province".</param>
    public void Fill(BoundingBox box, Func<Position, bool> allowed)
    {
        ArgumentNullException.ThrowIfNull(allowed);
        double rowHeight = spacing * RowRatio;
        double columns = (box.MaxX - box.MinX) / spacing;
        double rows = (box.MaxY - box.MinY) / rowHeight;
        if (!(columns * rows < 4.0e6))
        {
            return;  // symbols far too small for this area
        }

        for (long row = (long)Math.Floor(box.MinY / rowHeight); row <= Math.Floor(box.MaxY / rowHeight); row++)
        {
            double shift = row % 2 == 0 ? 0 : 0.5;
            for (long column = (long)Math.Floor(box.MinX / spacing) - 1; column <= Math.Floor(box.MaxX / spacing); column++)
            {
                // The cell's own random numbers: the same cell always offers the same place.
                ulong cell = unchecked(((ulong)column * 0x9E3779B1UL) ^ ((ulong)row * 0x85EBCA77C2B2AE63UL));
                SeededRandom jitter = new SeededRandom(seed, cell);
                Position place = new Position(
                    (column + shift + 0.5 + jitter.NextBetween(-0.22, 0.22)) * spacing,
                    (row + 0.5 + jitter.NextBetween(-0.22, 0.22)) * rowHeight);
                TryPlace(place, allowed);
            }
        }
    }

    // Places one symbol when the place is allowed and free.
    private void TryPlace(Position place, Func<Position, bool>? allowed)
    {
        if (placed.Count >= MostSymbols || !IsFree(place) || (allowed != null && !allowed(place)))
        {
            return;
        }

        SymbolKind kind = kinds[random.NextInt(kinds.Count)];
        double width = kind.Size * size * random.NextBetween(0.86, 1.14);
        placed.Add(new DrawnSymbol(StableIds.NewDrawingId(), kind.Id, place, width, random.NextInt(1000), false, ExtraFields.None));
        Take(place);
    }

    private bool IsFree(Position place)
    {
        (long Column, long Row) cell = CellOf(place);
        for (long column = cell.Column - 1; column <= cell.Column + 1; column++)
        {
            for (long row = cell.Row - 1; row <= cell.Row + 1; row++)
            {
                if (taken.TryGetValue((column, row), out List<Position>? neighbours))
                {
                    foreach (Position neighbour in neighbours)
                    {
                        // An ellipse: symbols may be closer from north to south than from west to east.
                        double dx = (place.X - neighbour.X) / spacing;
                        double dy = (place.Y - neighbour.Y) / (spacing * RowRatio);
                        if ((dx * dx) + (dy * dy) < 0.45)
                        {
                            return false;
                        }
                    }
                }
            }
        }

        return true;
    }

    private void Take(Position place)
    {
        (long Column, long Row) cell = CellOf(place);
        if (!taken.TryGetValue(cell, out List<Position>? places))
        {
            places = new List<Position>();
            taken.Add(cell, places);
        }

        places.Add(place);
    }

    private (long Column, long Row) CellOf(Position place)
    {
        return ((long)Math.Floor(place.X / spacing), (long)Math.Floor(place.Y / spacing));
    }
}
