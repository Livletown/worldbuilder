// CopiedProvince.cs
//
// WHAT: one province as it was when the user copied it (Ctrl+C or Ctrl+X,
// step 10c): its ID (to copy its values from), its name and its outline,
// with its holes (a lake, or the edge of an island inside it; since the
// fix after 0.41.0, before which such a province could not be copied).
//
// WHY A SNAPSHOT OF THE OUTLINE: after copying, the user may change or
// delete the province (that is what "cut" does) before pasting; the paste
// must still give the shape that was copied. The values are copied from
// the ID at paste time: the editor keeps the values of deleted provinces
// (for undo), so they are still there.
//
// STYLES (0.17.2): the copy also keeps the styled borders of the outline
// with their recipes, so the pasted borders keep their style (the project
// owner's rule: a border never loses its style).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.MapDocument;

/// <summary>A copied province (see the file header).</summary>
public sealed class CopiedProvince
{
    /// <summary>Takes a copy of a province of a map.</summary>
    /// <param name="map">The map.</param>
    /// <param name="provinceId">An existing province.</param>
    /// <param name="recipeOf">A border ID -> its recipe or null (MapEditor.FindRecipe); null: no styles are kept.</param>
    /// <returns>The copy, or null when the province does not exist.</returns>
    public static CopiedProvince? From(ProvinceMap map, string provinceId, Func<string, BorderRecipe?>? recipeOf = null)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(provinceId);
        if (!map.HasProvince(provinceId))
        {
            return null;
        }

        // Ring 0 is the outline; any others are holes.
        List<List<Position>> rings = map.TransformedRings(provinceId, p => p, null);
        List<Position> outline = rings[0];
        List<IReadOnlyList<Position>> holes = new List<IReadOnlyList<Position>>(rings.GetRange(1, rings.Count - 1));

        Province province = map.GetProvince(provinceId);
        List<(BorderRecipe Recipe, List<Position> Line)> styled = new List<(BorderRecipe Recipe, List<Position> Line)>();
        if (recipeOf != null)
        {
            foreach (ProvinceRing ring in province.Rings)
            {
                foreach (BorderStep step in ring.Steps)
                {
                    BorderRecipe? recipe = recipeOf(step.BorderId);
                    if (recipe != null)
                    {
                        styled.Add((recipe, map.FullLine(map.GetBorder(step.BorderId))));
                    }
                }
            }
        }

        return new CopiedProvince(provinceId, province.Name, outline, holes, province.Extras, styled);
    }

    private CopiedProvince(string sourceId, string name, List<Position> outline, List<IReadOnlyList<Position>> holes, ExtraFields extras,
        List<(BorderRecipe Recipe, List<Position> Line)> styledLines)
    {
        Holes = holes;
        StyledLines = styledLines;
        SourceId = sourceId;
        Name = name;
        Outline = outline;
        Extras = extras;
    }

    /// <summary>The ID of the province copied (its values are copied from it).</summary>
    public string SourceId { get; }

    /// <summary>Its name when copied.</summary>
    public string Name { get; }

    /// <summary>Its outer outline when copied, each junction once.</summary>
    public IReadOnlyList<Position> Outline { get; }

    /// <summary>Its holes when copied (each like <see cref="Outline"/>); empty for none.</summary>
    public IReadOnlyList<IReadOnlyList<Position>> Holes { get; }

    /// <summary>Its styled borders when copied, each with its recipe (empty when copied without recipes).</summary>
    public IReadOnlyList<(BorderRecipe Recipe, List<Position> Line)> StyledLines { get; }

    /// <summary>Its extra fields (from newer app versions) when copied.</summary>
    public ExtraFields Extras { get; }
}
