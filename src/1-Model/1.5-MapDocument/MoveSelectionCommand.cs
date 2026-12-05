// MoveSelectionCommand.cs
//
// WHAT: the command "move everything selected": provinces, lone lines
// (borders with no province on either side), rivers and cities, by the
// same offset, as ONE undo step (after 0.15.0, the project owner's request
// "moving cities, rivers, lone lines"). Order:
//   1. the selected rivers' shape changes (a cut along them, or a water
//      channel) are taken back, so the provinces are moved without them;
//   2. the provinces move exactly as with TransformProvincesCommand (they
//      fill only empty space, recipes follow, values follow);
//   3. the lone lines still lone are erased and drawn again at their new
//      place (a lone line put across provinces cuts them, as any line
//      drawn there would); a styled one keeps its recipe;
//   4. the rivers get their moved line (and recipe) and their effects are
//      made again there;
//   5. the cities move.
//
// WHY A FEATURE COMMAND: rivers and cities are "features" (MapFeatures.cs);
// a feature command may change the map's shapes too, so one command does
// all of it and undo takes everything back together.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.MapDocument;

/// <summary>
/// Moves provinces, lone lines, rivers and cities together. Example:
/// <c>editor.Execute(new MoveSelectionCommand(provinces, lines, rivers, cities, new Position(40, 0), 0, 2, BorderRestyler.For(editor)))</c>.
/// </summary>
public sealed class MoveSelectionCommand : IFeatureCommand, IMakesRecipes, ICopiesValues
{
    private readonly List<string> provinceIds;
    private readonly List<string> loneBorderIds;
    private readonly List<string> riverIds;
    private readonly List<string> cityIds;
    private readonly Position offset;
    private readonly double fitDistance;
    private readonly double snapDistance;
    private readonly BorderRestyler restyler;
    private readonly List<BorderRecipe> madeRecipes = new List<BorderRecipe>();
    private IReadOnlyDictionary<string, string> valuesFrom = new Dictionary<string, string>(StringComparer.Ordinal);

    /// <summary>Prepares the command.</summary>
    /// <param name="provinceIds">Provinces to move (may be empty).</param>
    /// <param name="loneBorderIds">Lone lines to move (may be empty).</param>
    /// <param name="riverIds">Rivers to move (may be empty).</param>
    /// <param name="cityIds">Cities to move (may be empty).</param>
    /// <param name="offset">How far, in map units.</param>
    /// <param name="fitDistance">0 for no fitting; otherwise how far the provinces are fitted to their new neighbours.</param>
    /// <param name="snapDistance">The pen's snap distance in map units, above 0.</param>
    /// <param name="restyler">Gives the recipes (they follow the moved lines).</param>
    /// <exception cref="ArgumentException">Nothing to move, or an unusable distance.</exception>
    public MoveSelectionCommand(IEnumerable<string> provinceIds, IEnumerable<string> loneBorderIds, IEnumerable<string> riverIds,
        IEnumerable<string> cityIds, Position offset, double fitDistance, double snapDistance, BorderRestyler restyler)
    {
        ArgumentNullException.ThrowIfNull(provinceIds);
        ArgumentNullException.ThrowIfNull(loneBorderIds);
        ArgumentNullException.ThrowIfNull(riverIds);
        ArgumentNullException.ThrowIfNull(cityIds);
        ArgumentNullException.ThrowIfNull(restyler);
        RiverCommandRules.CheckSnapDistance(snapDistance);
        this.provinceIds = new List<string>(provinceIds);
        this.loneBorderIds = new List<string>(loneBorderIds);
        this.riverIds = new List<string>(riverIds);
        this.cityIds = new List<string>(cityIds);
        if (this.provinceIds.Count + this.loneBorderIds.Count + this.riverIds.Count + this.cityIds.Count == 0)
        {
            throw new ArgumentException("Give at least one thing to move.");
        }

        if (!double.IsFinite(fitDistance) || fitDistance < 0 || !double.IsFinite(offset.X) || !double.IsFinite(offset.Y))
        {
            throw new ArgumentException("The offset and fit distance must be ordinary numbers (fit 0 or more).");
        }

        this.offset = offset;
        this.fitDistance = fitDistance;
        this.snapDistance = snapDistance;
        this.restyler = restyler;
    }

    /// <inheritdoc/>
    public string Name
    {
        get { return "Move selection"; }
    }

    /// <inheritdoc/>
    public IReadOnlyList<BorderRecipe> MadeRecipes
    {
        get { return madeRecipes; }
    }

    /// <inheritdoc/>
    public IReadOnlyDictionary<string, string> ValuesFrom
    {
        get { return valuesFrom; }
    }

    /// <inheritdoc/>
    public FeatureEdit Apply(MapFeatures features, ProvinceMap map)
    {
        ArgumentNullException.ThrowIfNull(features);
        ArgumentNullException.ThrowIfNull(map);
        madeRecipes.Clear();
        valuesFrom = new Dictionary<string, string>(StringComparer.Ordinal);
        if (offset.X == 0 && offset.Y == 0)
        {
            return FeatureEdit.Refused("Nothing was moved.");
        }

        ShapeTransform move = ShapeTransform.Move(offset);
        string? refusal = UnshapeRivers(features, map);
        refusal ??= MoveProvinces(map, move);
        refusal ??= MoveLoneLines(map, move);
        if (refusal != null)
        {
            return FeatureEdit.Refused(refusal);
        }

        MapFeatures result = features;
        foreach (string riverId in riverIds)
        {
            River? river = features.FindRiver(riverId);
            if (river == null)
            {
                continue;
            }

            River moved = river.WithLine(Moved(river.Line, move), MovedRecipe(river.Recipe, move));
            refusal = RiverShaper.Shape(map, moved, snapDistance, out River shaped);
            if (refusal != null)
            {
                return FeatureEdit.Refused(RiverCommandRules.Capitalised(refusal));
            }

            result = result.WithRiver(shaped);
        }

        foreach (string cityId in cityIds)
        {
            City? city = result.FindCity(cityId);
            if (city != null)
            {
                result = result.WithCity(city.WithPosition(move.Apply(city.Position)));
            }
        }

        return FeatureEdit.Done(result);
    }

    // Step 1 of the file header.
    private string? UnshapeRivers(MapFeatures features, ProvinceMap map)
    {
        foreach (string riverId in riverIds)
        {
            River? river = features.FindRiver(riverId);
            string? refusal = river == null ? null : RiverShaper.Unshape(map, river);
            if (refusal != null)
            {
                return RiverCommandRules.Capitalised(refusal);
            }
        }

        return null;
    }

    // Step 2 of the file header.
    private string? MoveProvinces(ProvinceMap map, ShapeTransform move)
    {
        List<string> existing = provinceIds.FindAll(map.HasProvince);
        if (existing.Count == 0)
        {
            return null;
        }

        TransformProvincesCommand provinces = new TransformProvincesCommand(existing, move, fitDistance, snapDistance, restyler, false);
        string? refusal = provinces.Apply(map);
        madeRecipes.AddRange(provinces.MadeRecipes);
        valuesFrom = provinces.ValuesFrom;
        return refusal;
    }

    // Step 3 of the file header.
    private string? MoveLoneLines(ProvinceMap map, ShapeTransform move)
    {
        HashSet<string> stillLone = new HashSet<string>(map.FindLoneBorderIds(), StringComparer.Ordinal);
        List<string> lines = loneBorderIds.FindAll(stillLone.Contains);
        if (lines.Count == 0)
        {
            return null;
        }

        // Each line's moved positions and, for a styled one, its moved recipe.
        List<List<Position>> movedLines = new List<List<Position>>();
        List<(BorderRecipe Recipe, List<Position> Line)> styled = new List<(BorderRecipe Recipe, List<Position> Line)>();
        foreach (string borderId in lines)
        {
            List<Position> moved = Moved(map.FullLine(map.GetBorder(borderId)), move);
            movedLines.Add(moved);
            (List<Position> Line, BorderRecipe Recipe)? recipe = restyler.NewLine(map, borderId, move, 1, false);
            if (recipe != null)
            {
                styled.Add((recipe.Value.Recipe, moved));
            }
        }

        ProvinceChanges erased = map.EraseBorders(lines);
        if (erased.WasRefused)
        {
            return erased.RefusalReason;
        }

        RecipePieceIndex index = new RecipePieceIndex(styled);
        double fineSnap = FineSnap.From(snapDistance);
        foreach (List<Position> line in movedLines)
        {
            ProvinceChanges added = map.AddLine(line, fineSnap);
            if (added.WasRefused)
            {
                return added.RefusalReason;
            }

            foreach (string borderId in added.Borders.AddedBorderIds)
            {
                BorderRecipe? recipe = index.Find(borderId, map.FullLine(map.GetBorder(borderId)));
                if (recipe != null)
                {
                    madeRecipes.Add(recipe);
                }
            }
        }

        return null;
    }

    private static List<Position> Moved(IEnumerable<Position> line, ShapeTransform move)
    {
        List<Position> moved = new List<Position>();
        foreach (Position p in line)
        {
            moved.Add(move.Apply(p));
        }

        return moved;
    }

    private static BorderRecipe? MovedRecipe(BorderRecipe? recipe, ShapeTransform move)
    {
        return recipe == null
            ? null
            : new BorderRecipe(recipe.BorderId, Moved(recipe.Guide, move), recipe.StyleName, recipe.StyleVersion,
                recipe.Roughness, recipe.Seed, recipe.Extras);
    }
}
