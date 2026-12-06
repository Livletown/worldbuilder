// RestyleBordersCommand.cs
//
// WHAT: the command "give these borders a style" (0.17.2): each border
// gets a new route (guide) made from its present line, simplified, and the
// chosen style makes a new line along it. The border keeps its ID, both
// provinces on its sides change with it, and it gets a recipe, so the
// Scale tool and the Edit shape tool's route mode can make it again later.
//
// WHY: a border that lost its recipe (the bug fixed in 0.17.1, or a map
// made with an older version) could only be stretched when resized. The
// project owner's island had lost its style this way: this gives it back.
// It can also simply restyle borders in another style.
//
// THE ROUTE: the present line simplified as large as the style's own big
// wiggles (StyleRoutes.cs): the old details are smoothed away, the general
// shape stays. Known limit: when one new line would touch another border,
// the whole command is refused (the map cannot be put back border by
// border inside a command); trying again gives other random patterns.
// A border whose new line would come too close to itself with six seeds
// keeps its present line, but still gets the recipe (inferred: keeping the
// style is what matters; the next resize makes it again).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.MapDocument;

/// <summary>
/// Gives borders a style again (see the file header). Example:
/// <c>editor.Execute(new RestyleBordersCommand(new[] { "bd-1" }, new BorderStyleChoice(style, 0.5, 7), 0.01))</c>.
/// </summary>
public sealed class RestyleBordersCommand : IMapCommand, IMakesRecipes
{
    private readonly List<string> borderIds;
    private readonly BorderStyleChoice style;
    private readonly double roughness;
    private readonly double touchDistance;
    private readonly List<BorderRecipe> madeRecipes = new List<BorderRecipe>();

    /// <summary>Prepares the command.</summary>
    /// <param name="borderIds">The borders, at least one.</param>
    /// <param name="style">The style, roughness and first seed (each border gets the next seed).</param>
    /// <param name="touchDistance">Closer than this (map units) counts as touching: the fine snap distance. Above 0.</param>
    /// <exception cref="ArgumentException">No border, or a touch distance that is not above 0.</exception>
    public RestyleBordersCommand(IEnumerable<string> borderIds, BorderStyleChoice style, double touchDistance)
    {
        ArgumentNullException.ThrowIfNull(borderIds);
        ArgumentNullException.ThrowIfNull(style);
        this.borderIds = new List<string>(borderIds);
        if (this.borderIds.Count == 0)
        {
            throw new ArgumentException("Give at least one border.", nameof(borderIds));
        }

        if (!double.IsFinite(touchDistance) || touchDistance <= 0)
        {
            throw new ArgumentException("The touch distance must be above 0.", nameof(touchDistance));
        }

        this.style = style;
        // Clamped once, so the line, the route and the recipe use the same value.
        roughness = Math.Clamp(style.Roughness, BorderRecipe.MinimumRoughness, BorderRecipe.MaximumRoughness);
        this.touchDistance = touchDistance;
    }

    /// <inheritdoc/>
    public string Name
    {
        get { return borderIds.Count == 1 ? "Give the border a style" : "Give the borders a style"; }
    }

    /// <inheritdoc/>
    public IReadOnlyList<BorderRecipe> MadeRecipes
    {
        get { return madeRecipes; }
    }

    /// <summary>After Apply: how many borders kept their present line (the style touched itself), with the recipe.</summary>
    public int KeptLines { get; private set; }

    /// <inheritdoc/>
    public string? Apply(ProvinceMap map)
    {
        ArgumentNullException.ThrowIfNull(map);
        madeRecipes.Clear();
        KeptLines = 0;
        BorderReshape reshape = new BorderReshape();
        int seed = style.Seed;
        foreach (string borderId in borderIds)
        {
            if (!map.HasBorder(borderId))
            {
                return "A border no longer exists (the map changed meanwhile).";
            }

            List<Position> line = map.FullLine(map.GetBorder(borderId));
            List<Position> guide = StyleRoutes.FromLine(line, StyleRoutes.Tolerance(style.Style, roughness, line, touchDistance));
            List<Position>? made = Generate(guide, ref seed);
            if (made == null || made.Count < 2)
            {
                KeptLines++;
            }
            else
            {
                reshape.SetInnerLine(borderId, made.GetRange(1, made.Count - 2));
            }

            madeRecipes.Add(new BorderRecipe(borderId, guide, style.Style.Name, style.Style.Version, roughness, seed));
            seed = unchecked(seed + 1);
        }

        ProvinceChanges changes = map.ReshapeBorders(reshape, touchDistance);
        if (changes.WasRefused)
        {
            madeRecipes.Clear();
            return changes.RefusalReason + " (a new border would touch another one: try again for another random "
                + "pattern, or select fewer provinces)";
        }

        return null;
    }

    // The style's line along the guide, trying up to six seeds (as the pen
    // does) so it does not touch itself; the seed used is left in "seed".
    // Null when every seed fails.
    private List<Position>? Generate(List<Position> guide, ref int seed)
    {
        for (int attempt = 0; attempt < 6; attempt++)
        {
            int tried = unchecked(seed + attempt);
            List<Position> line = style.Style.Generate(guide, roughness, tried);
            if (CrossingFinder.FindSelfCrossings(line, 2 * touchDistance).Count == 0)
            {
                seed = tried;
                return line;
            }
        }

        return null;
    }
}
