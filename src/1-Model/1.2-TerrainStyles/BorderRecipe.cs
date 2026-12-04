// BorderRecipe.cs
//
// WHAT: the "recipe" of a border: the rough line the user drew (the guide),
// the terrain style, its version, the roughness and the random seed. From
// these, step 5 will generate the natural-looking final line.
//
// WHY BOTH RECIPE AND FINAL LINE ARE SAVED (design decision 8b): the final
// line (Border.InnerLine) is what is drawn, so a map looks identical forever
// even if a style is improved later; the recipe is kept so the border can
// still be adjusted (new roughness, new seed, different style).
//
// WHY A STYLE VERSION: a released style recipe never changes; improvements
// become new versions (design document, section 4). The version says which
// one generated this line.
//
// This step only stores recipes; nothing generates lines yet (step 5).

using System;
using System.Collections.Generic;

using FantasyMap.Model.Geometry;

namespace FantasyMap.Model.TerrainStyles;

/// <summary>
/// How a border's final line was (or will be) generated.
/// Example: guide (0,0)-(100,0), style "smooth-coast" version 1, roughness 0.4, seed 1234.
/// </summary>
public sealed class BorderRecipe
{
    /// <summary>The lowest allowed roughness: 0 means "follow the guide exactly".</summary>
    public const double MinimumRoughness = 0.0;

    /// <summary>The highest allowed roughness: 1 means "as rough as the style allows".</summary>
    public const double MaximumRoughness = 1.0;

    /// <summary>Creates a recipe.</summary>
    /// <param name="borderId">ID of the <see cref="Border"/> this recipe belongs to.</param>
    /// <param name="guide">The rough line the user drew, at least 2 positions. Copied.</param>
    /// <param name="styleName">Terrain style name, for example "fjord-coast" or "mountain".</param>
    /// <param name="styleVersion">Which version of that style (1 or more).</param>
    /// <param name="roughness">From 0 (smooth) to 1 (roughest).</param>
    /// <param name="seed">Random seed: the same seed always gives the same line.</param>
    /// <param name="extras">Fields from newer file versions (null means none).</param>
    public BorderRecipe(string borderId, IEnumerable<Position> guide, string styleName, int styleVersion,
        double roughness, int seed, ExtraFields? extras = null)
    {
        ArgumentNullException.ThrowIfNull(borderId);
        ArgumentNullException.ThrowIfNull(guide);
        ArgumentNullException.ThrowIfNull(styleName);
        BorderId = borderId;
        Guide = new List<Position>(guide);
        StyleName = styleName;
        StyleVersion = styleVersion;
        Roughness = roughness;
        Seed = seed;
        Extras = extras ?? ExtraFields.None;
    }

    /// <summary>ID of the border this recipe belongs to.</summary>
    public string BorderId { get; }

    /// <summary>The rough line the user drew, from the border's start to its end.</summary>
    public IReadOnlyList<Position> Guide { get; }

    /// <summary>Terrain style name, for example "smooth-coast".</summary>
    public string StyleName { get; }

    /// <summary>Version of the style's recipe (1 or more).</summary>
    public int StyleVersion { get; }

    /// <summary>From 0 (smooth) to 1 (roughest).</summary>
    public double Roughness { get; }

    /// <summary>Random seed; the same seed always gives the same final line.</summary>
    public int Seed { get; }

    /// <summary>Fields written by a newer version of the app, kept unchanged.</summary>
    public ExtraFields Extras { get; }
}
