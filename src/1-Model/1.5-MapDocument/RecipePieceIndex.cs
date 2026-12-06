// RecipePieceIndex.cs
//
// WHAT: finds, among many styled lines, the one a border is a piece of,
// and makes the piece's recipe (RecipePieces.cs). Every position of every
// styled line is put in a look-up table, so a border is compared only with
// the one or two lines that hold its second position.
//
// WHY: a big command (moving 1,000 provinces, the split tool) touches
// thousands of borders. Comparing each of them with each old styled line
// would take seconds; with the table it stays proportional to the number
// of borders (found by the independent review of this fix).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.MapDocument;

/// <summary>
/// Styled lines to find pieces of. Example:
/// <c>new RecipePieceIndex(lines).Find("bd-7", line)</c> gives the recipe of border bd-7 if it is a piece of one of the lines.
/// </summary>
public sealed partial class RecipePieceIndex
{
    private readonly List<(BorderRecipe Recipe, List<Position> Line)> wholes;
    private readonly Dictionary<Position, List<int>> linesAt = new Dictionary<Position, List<int>>();
    private readonly List<HashSet<Position>> positionsOf = new List<HashSet<Position>>();
    // The two ends of every styled line (old junctions), for RecipePieceIndexJoins.cs.
    private readonly HashSet<Position> lineEnds = new HashSet<Position>();
    private readonly double tolerance;

    /// <summary>Builds the look-up table.</summary>
    /// <param name="styledLines">Each styled line with its recipe; the line runs from its start to its end.</param>
    public RecipePieceIndex(IEnumerable<(BorderRecipe Recipe, List<Position> Line)> styledLines)
        : this(styledLines, RecipePieces.EndTolerance)
    {
    }

    /// <summary>Builds the look-up table, with a chosen tolerance (see <see cref="RecipePieces.PieceOf(BorderRecipe, IReadOnlyList{Position}, string, IReadOnlyList{Position}, double)"/>).</summary>
    /// <param name="styledLines">Each styled line with its recipe; the line runs from its start to its end.</param>
    /// <param name="tolerance">How far, in map units, a position of a piece may be from its whole line.
    /// Example: the fit distance after a resize with "Fit to neighbours".</param>
    public RecipePieceIndex(IEnumerable<(BorderRecipe Recipe, List<Position> Line)> styledLines, double tolerance)
    {
        ArgumentNullException.ThrowIfNull(styledLines);
        this.tolerance = tolerance;
        wholes = new List<(BorderRecipe Recipe, List<Position> Line)>(styledLines);
        for (int i = 0; i < wholes.Count; i++)
        {
            positionsOf.Add(new HashSet<Position>(wholes[i].Line));
            lineEnds.Add(wholes[i].Line[0]);
            lineEnds.Add(wholes[i].Line[wholes[i].Line.Count - 1]);
            foreach (Position p in wholes[i].Line)
            {
                if (!linesAt.TryGetValue(p, out List<int>? list))
                {
                    list = new List<int>();
                    linesAt[p] = list;
                }

                if (list.Count == 0 || list[list.Count - 1] != i)
                {
                    list.Add(i);
                }
            }
        }
    }

    /// <summary>True when there is no styled line at all (nothing can be found).</summary>
    public bool IsEmpty
    {
        get { return wholes.Count == 0; }
    }

    /// <summary>The recipe of a border that is a piece of one of the lines, in the same direction, or null.</summary>
    /// <param name="borderId">The border, for the new recipe.</param>
    /// <param name="line">The border's line, from its start to its end.</param>
    /// <returns>The recipe, or null.</returns>
    public BorderRecipe? Find(string borderId, IReadOnlyList<Position> line)
    {
        ArgumentNullException.ThrowIfNull(borderId);
        ArgumentNullException.ThrowIfNull(line);
        // A piece needs an inner position that is one of the whole line's
        // own (RecipePieces, step 1). Those positions tell which lines to
        // try. Every inner position is looked up, not only the second one:
        // fitting to neighbours can add positions on the line's segments,
        // or pull one exactly onto another styled line (0.17.1 fix).
        if (line.Count < 3)
        {
            return null;
        }

        List<int> candidates = new List<int>();
        for (int k = 1; k < line.Count - 1; k++)
        {
            if (linesAt.TryGetValue(line[k], out List<int>? here))
            {
                foreach (int i in here)
                {
                    if (!candidates.Contains(i))
                    {
                        candidates.Add(i);
                    }
                }
            }
        }

        foreach (int i in candidates)
        {
            BorderRecipe? recipe = RecipePieces.PieceOf(wholes[i].Recipe, wholes[i].Line, positionsOf[i], borderId, line, tolerance);
            if (recipe != null)
            {
                return recipe;
            }
        }

        return null;
    }
}
