// PasteAndDeleteCommands.cs
//
// WHAT: two commands of the selection shortcuts (step 10c):
//   - PasteProvincesCommand (Ctrl+V): copied provinces become NEW
//     provinces at another place, with the same names and a copy of their
//     values (with their history). Like a move, they fill only empty
//     space and never take land from existing provinces. Their styled
//     borders keep their recipes, moved with them (0.17.2, PlacedRecipes.cs);
//   - DeleteProvincesCommand (Delete key, and the second half of Ctrl+X):
//     provinces are removed; their area becomes empty space and the
//     borders only they used are erased.
//
// WHY: the project owner asked for the usual shortcuts (Ctrl+A, Ctrl+C,
// Ctrl+V...). Each is one undo step, like every change of the map.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.MapDocument;

/// <summary>
/// Pastes copied provinces, shifted by an offset. Example:
/// <c>editor.Execute(new PasteProvincesCommand(copies, new Position(100, 0), 0, 0.5))</c>.
/// </summary>
public sealed class PasteProvincesCommand : IMapCommand, ICopiesValues, IMakesRecipes
{
    private readonly List<BorderRecipe> madeRecipes = new List<BorderRecipe>();
    private readonly List<CopiedProvince> copies;
    private readonly Position offset;
    private readonly double fitDistance;
    private readonly double snapDistance;
    private Dictionary<string, string> valuesFrom = new Dictionary<string, string>(StringComparer.Ordinal);

    /// <summary>Prepares the command.</summary>
    /// <param name="copies">The copied provinces, at least one.</param>
    /// <param name="offset">How far from where they were copied, in map units.</param>
    /// <param name="fitDistance">0 for no fitting; otherwise the widest gap or overlap to close, in map units.</param>
    /// <param name="snapDistance">The snap distance, in map units, above 0. The outlines are drawn with the smaller FineSnap.From(snapDistance).</param>
    /// <exception cref="ArgumentException">No copy, or a distance that is not a usable number.</exception>
    public PasteProvincesCommand(IEnumerable<CopiedProvince> copies, Position offset, double fitDistance, double snapDistance)
    {
        ArgumentNullException.ThrowIfNull(copies);
        this.copies = new List<CopiedProvince>(copies);
        if (this.copies.Count == 0)
        {
            throw new ArgumentException("Nothing to paste.", nameof(copies));
        }

        if (!double.IsFinite(fitDistance) || fitDistance < 0 || !double.IsFinite(snapDistance) || snapDistance <= 0
            || !double.IsFinite(offset.X) || !double.IsFinite(offset.Y))
        {
            throw new ArgumentException("The offset and distances must be usable numbers (snap above 0).");
        }

        this.offset = offset;
        this.fitDistance = fitDistance;
        this.snapDistance = snapDistance;
    }

    /// <inheritdoc/>
    public string Name
    {
        get { return copies.Count == 1 ? "Paste province" : "Paste provinces"; }
    }

    /// <inheritdoc/>
    public IReadOnlyList<BorderRecipe> MadeRecipes
    {
        get { return madeRecipes; }
    }

    /// <summary>After Apply: the IDs of the new provinces, in the order of the copies.</summary>
    public IReadOnlyList<string> PastedIds { get; private set; } = new List<string>();

    /// <inheritdoc/>
    public IReadOnlyDictionary<string, string> ValuesFrom
    {
        get { return valuesFrom; }
    }

    /// <inheritdoc/>
    public string? Apply(ProvinceMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        valuesFrom = new Dictionary<string, string>(StringComparer.Ordinal);
        List<ShapeToPlace> shapes = new List<ShapeToPlace>();
        List<string> pasted = new List<string>();
        foreach (CopiedProvince copy in copies)
        {
            List<Position> outline = Shifted(copy.Outline);
            List<List<Position>> holes = new List<List<Position>>();
            foreach (IReadOnlyList<Position> hole in copy.Holes)
            {
                holes.Add(Shifted(hole));
            }

            // A fresh ID for every paste: pasting twice makes two provinces.
            string newId = StableIds.NewProvinceId();
            shapes.Add(new ShapeToPlace(newId, outline, copy.Name, copy.Extras, holes));
            pasted.Add(newId);
            valuesFrom[newId] = copy.SourceId;
        }

        // Drawn with the fine snap distance, as a moved outline is
        // (TransformProvincesCommand.cs explains why: the pen's snap would
        // glue the close details of a styled border to each other).
        ProvinceChanges changes = map.PlaceShapes(shapes, fitDistance, FineSnap.From(snapDistance), out Dictionary<string, string> pieces);
        if (changes.WasRefused)
        {
            valuesFrom.Clear();
            return changes.RefusalReason == null ? null : "Paste over empty space (sea or blank map): " + changes.RefusalReason;
        }

        // A copy that landed in two separate places is two provinces: both get the values.
        foreach (KeyValuePair<string, string> piece in pieces)
        {
            valuesFrom[piece.Key] = valuesFrom[piece.Value];
        }

        PastedIds = pasted;
        GiveRecipes(map, pieces.Keys);
        return null;
    }

    // The pasted borders get the recipes of the copied styled borders,
    // moved by the offset (PlacedRecipes.cs; fitting may pull a position
    // by up to the fit distance).
    private void GiveRecipes(ProvinceMap map, IEnumerable<string> pieceIds)
    {
        madeRecipes.Clear();
        List<(BorderRecipe Recipe, List<Position> Line)> styled = new List<(BorderRecipe Recipe, List<Position> Line)>();
        foreach (CopiedProvince copy in copies)
        {
            foreach ((BorderRecipe Recipe, List<Position> Line) entry in copy.StyledLines)
            {
                styled.Add((Shifted(entry.Recipe), Shifted(entry.Line)));
            }
        }

        List<string> placed = new List<string>(PastedIds);
        placed.AddRange(pieceIds);
        madeRecipes.AddRange(PlacedRecipes.For(map, placed, styled, fitDistance + RecipePieces.EndTolerance));
    }

    private List<Position> Shifted(IReadOnlyList<Position> line)
    {
        List<Position> moved = new List<Position>();
        foreach (Position p in line)
        {
            moved.Add(new Position(p.X + offset.X, p.Y + offset.Y));
        }

        return moved;
    }

    private BorderRecipe Shifted(BorderRecipe recipe)
    {
        return new BorderRecipe(recipe.BorderId, Shifted(recipe.Guide), recipe.StyleName, recipe.StyleVersion,
            recipe.Roughness, recipe.Seed, recipe.Extras);
    }
}

/// <summary>
/// Deletes provinces (their area becomes empty space). Example:
/// <c>editor.Execute(new DeleteProvincesCommand(new[] { "pv-a" }))</c>.
/// </summary>
public sealed class DeleteProvincesCommand : IMapCommand
{
    private readonly List<string> provinceIds;

    /// <summary>Prepares the command.</summary>
    /// <param name="provinceIds">The provinces, at least one.</param>
    /// <exception cref="ArgumentException">When no province is given.</exception>
    public DeleteProvincesCommand(IEnumerable<string> provinceIds)
    {
        ArgumentNullException.ThrowIfNull(provinceIds);
        this.provinceIds = new List<string>(provinceIds);
        if (this.provinceIds.Count == 0)
        {
            throw new ArgumentException("Give at least one province.", nameof(provinceIds));
        }
    }

    /// <inheritdoc/>
    public string Name
    {
        get { return provinceIds.Count == 1 ? "Delete province" : "Delete provinces"; }
    }

    /// <inheritdoc/>
    public string? Apply(ProvinceMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        return map.DeleteProvinces(provinceIds).RefusalReason;
    }
}
