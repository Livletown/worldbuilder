// TransformProvincesCommand.cs
//
// WHAT: the command "move, resize or turn provinces" (step 10c): every
// selected province is moved, resized and/or turned together, as one undo
// step. With a transform that changes nothing and a fit distance, it is
// "fit provinces": the whole selection is fitted to its neighbours in place. They keep their IDs, names and values. Like a single move, they
// never take land from other provinces: they fill only empty space.
//
// WHY: the merged Select tool moves a whole selection, and the Scale and
// rotate tool resizes and turns it. Doing every province in ONE placing
// (ProvinceMap.PlaceShapes, 1.1) keeps neighbours inside the selection
// together: moved one by one, the first would land on the second.
//
// "Regenerate border styles" (the project owner's request): when resizing,
// borders that still have their recipe are generated again at the new
// size (BorderRestyler.cs), instead of having their details resized too.
//
// Recipes follow the provinces (fix after 0.15.0, "the noise stretches
// when scaling, sometimes"): the placed borders get the transformed (or
// regenerated) recipe of the border they come from. Before, every move or
// resize dropped the recipes, so the NEXT resize could only stretch the
// details. A placed border that is only a piece of an old one (fitting cut
// it) gets the matching piece of the recipe (RecipePieces.cs).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.MapDocument;

/// <summary>
/// Moves, resizes or turns provinces together. Example:
/// <c>editor.Execute(new TransformProvincesCommand(new[] { "pv-a", "pv-b" }, ShapeTransform.Move(new Position(50, 0)), 0, 0.5))</c>.
/// </summary>
public sealed class TransformProvincesCommand : IMapCommand, ICopiesValues, IMakesRecipes
{
    private readonly List<string> provinceIds;
    private readonly ShapeTransform transform;
    private readonly double fitDistance;
    private readonly double snapDistance;
    private readonly BorderRestyler? restyler;
    private readonly bool regenerateStyles;
    private readonly List<BorderRecipe> madeRecipes = new List<BorderRecipe>();
    private Dictionary<string, string> valuesFrom = new Dictionary<string, string>(StringComparer.Ordinal);

    /// <summary>Prepares the command.</summary>
    /// <param name="provinceIds">The provinces, at least one.</param>
    /// <param name="transform">The move, resize and turn.</param>
    /// <param name="fitDistance">0 for no fitting; otherwise the widest gap or overlap to close, in map units.</param>
    /// <param name="snapDistance">The snap distance, in map units, above 0 (as for the pen). The outlines are drawn with the smaller FineSnap.From(snapDistance).</param>
    /// <param name="restyler">Null: borders are only resized and lose their recipes. Otherwise the recipes go
    /// with the borders, and (see <paramref name="regenerateStyles"/>) styled borders are generated again.</param>
    /// <param name="regenerateStyles">With a restyler: true generates borders with a recipe again at the new size
    /// when the size changes; false only resizes them (their recipes still follow).</param>
    /// <exception cref="ArgumentException">No province, or a distance that is not a usable number.</exception>
    public TransformProvincesCommand(IEnumerable<string> provinceIds, ShapeTransform transform, double fitDistance,
        double snapDistance, BorderRestyler? restyler = null, bool regenerateStyles = true)
    {
        ArgumentNullException.ThrowIfNull(provinceIds);
        ArgumentNullException.ThrowIfNull(transform);
        this.provinceIds = new List<string>(provinceIds);
        if (this.provinceIds.Count == 0)
        {
            throw new ArgumentException("Give at least one province.", nameof(provinceIds));
        }

        if (!double.IsFinite(fitDistance) || fitDistance < 0)
        {
            throw new ArgumentException("The fit distance must be 0 or more.", nameof(fitDistance));
        }

        if (!double.IsFinite(snapDistance) || snapDistance <= 0)
        {
            throw new ArgumentException("The snap distance must be above 0.", nameof(snapDistance));
        }

        this.transform = transform;
        this.fitDistance = fitDistance;
        this.snapDistance = snapDistance;
        this.restyler = restyler;
        this.regenerateStyles = regenerateStyles;
    }

    /// <inheritdoc/>
    public IReadOnlyList<BorderRecipe> MadeRecipes
    {
        get { return madeRecipes; }
    }

    /// <inheritdoc/>
    public string Name
    {
        get
        {
            string what = provinceIds.Count == 1 ? "province" : "provinces";
            if (transform.ChangesNothing)
            {
                return "Fit " + what;
            }

            if (transform.Scale != 1)
            {
                return "Resize " + what;
            }

            return transform.AngleDegrees != 0 ? "Rotate " + what : "Move " + what;
        }
    }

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
        // A transform that changes nothing is "fit in place": allowed only
        // with fitting, and refused when no border is near enough to fit to.
        bool fitInPlace = transform.ChangesNothing;
        if (fitInPlace && fitDistance <= 0)
        {
            return "The provinces were not moved.";
        }

        // Each styled border's new line and recipe (filled while the
        // outlines are read just below).
        madeRecipes.Clear();
        Dictionary<string, (List<Position> Line, BorderRecipe Recipe)> styled =
            new Dictionary<string, (List<Position> Line, BorderRecipe Recipe)>(StringComparer.Ordinal);
        Func<string, List<Position>?>? newLineOf = restyler == null ? null : NewLineFinder(map, styled);
        List<ShapeToPlace> shapes = new List<ShapeToPlace>();
        foreach (string provinceId in provinceIds)
        {
            if (!map.HasProvince(provinceId))
            {
                return "A selected province no longer exists.";
            }

            List<Position>? outline = map.TransformedOutline(provinceId, transform.Apply, newLineOf);
            if (outline == null)
            {
                return "Provinces with a hole (a lake or a province inside) cannot be moved yet.";
            }

            shapes.Add(new ShapeToPlace(provinceId, outline, string.Empty));
        }

        // The outlines are always drawn with the fine snap distance
        // (FineSnap.cs), as a styled pen line is. Bug found with a map of
        // the project owner: a moved outline used to be drawn with the
        // pen's snap distance (8 screen pixels). A styled border ("fjords")
        // comes closer than that to itself, so its close parts were glued
        // together: the moved province fell into a big province, tiny loop
        // provinces and stray lines. The outline's details already exist
        // (they were drawn, or regenerated just above), so nothing needs
        // the pen's coarse snap. Fitting, if on, still pulls the outlines
        // onto the neighbours' borders before they are drawn.
        double drawSnap = FineSnap.From(snapDistance);
        ProvinceChanges changes = map.PlaceShapes(shapes, fitDistance, drawSnap, out Dictionary<string, string> pieces, fitInPlace);
        valuesFrom = pieces;
        if (changes.WasRefused)
        {
            return changes.RefusalReason;
        }

        GiveRecipes(map, styled.Values, pieces.Keys);
        return null;
    }

    // A border ID -> its new line (or null to transform its present line),
    // remembering each styled border's new line and recipe in "styled".
    // Styles are generated again only when the size changes (a move or a
    // turn alone keeps the details at their size).
    private Func<string, List<Position>?> NewLineFinder(ProvinceMap map,
        Dictionary<string, (List<Position> Line, BorderRecipe Recipe)> styled)
    {
        bool regenerate = regenerateStyles && transform.Scale != 1;
        double gap = 2 * FineSnap.From(snapDistance);
        return borderId =>
        {
            if (!styled.TryGetValue(borderId, out (List<Position> Line, BorderRecipe Recipe) made))
            {
                (List<Position> Line, BorderRecipe Recipe)? found = restyler!.NewLine(map, borderId, transform, gap, regenerate);
                if (found == null)
                {
                    return null;
                }

                made = found.Value;
                styled[borderId] = made;
            }

            return made.Line;
        };
    }

    // Gives each placed border the recipe of the styled line it comes from
    // (whole, or a piece of it). A border running the other way round than
    // its line (the outline is drawn round the province, whatever way the
    // old border ran) gets the guide turned round too. Known limit: a style
    // that puts land on one side (fjords) then puts its bays on the other
    // side when it is generated again; still far better than stretching.
    private void GiveRecipes(ProvinceMap map, IEnumerable<(List<Position> Line, BorderRecipe Recipe)> styledLines,
        IEnumerable<string> newPieces)
    {
        List<(BorderRecipe Recipe, List<Position> Line)> wholes = new List<(BorderRecipe Recipe, List<Position> Line)>();
        foreach ((List<Position> Line, BorderRecipe Recipe) entry in styledLines)
        {
            wholes.Add((entry.Recipe, entry.Line));
        }

        // Fitting to neighbours may pull a position of a placed border onto
        // a neighbour's border, by at most the fit distance, and drawing may
        // move it a little more (fine snap), so a piece may be that far from
        // its styled line (0.17.1 fix, RecipePieces.cs).
        RecipePieceIndex index = new RecipePieceIndex(wholes, fitDistance + RecipePieces.EndTolerance);
        if (index.IsEmpty)
        {
            return;
        }

        HashSet<string> placed = new HashSet<string>(provinceIds, StringComparer.Ordinal);
        placed.UnionWith(newPieces);
        HashSet<string> done = new HashSet<string>(StringComparer.Ordinal);
        foreach (string provinceId in placed)
        {
            if (!map.HasProvince(provinceId))
            {
                continue;
            }

            foreach (ProvinceRing ring in map.GetProvince(provinceId).Rings)
            {
                foreach (BorderStep step in ring.Steps)
                {
                    BorderRecipe? recipe = done.Add(step.BorderId)
                        ? RecipeFor(map.FullLine(map.GetBorder(step.BorderId)), step.BorderId, index)
                        : null;
                    if (recipe != null)
                    {
                        madeRecipes.Add(recipe);
                    }
                }
            }
        }
    }

    // The recipe of a placed border from the styled line it is (a piece
    // of), in either direction, or null.
    private static BorderRecipe? RecipeFor(List<Position> line, string borderId, RecipePieceIndex index)
    {
        BorderRecipe? forward = index.Find(borderId, line);
        if (forward != null)
        {
            return forward;
        }

        List<Position> backwards = new List<Position>(line);
        backwards.Reverse();
        BorderRecipe? turned = index.Find(borderId, backwards);
        if (turned == null)
        {
            return null;
        }

        List<Position> guide = new List<Position>(turned.Guide);
        guide.Reverse();
        return new BorderRecipe(borderId, guide, turned.StyleName, turned.StyleVersion, turned.Roughness, turned.Seed,
            turned.Extras);
    }
}
