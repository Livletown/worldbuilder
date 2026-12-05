// BorderStyleChoice.cs
//
// WHAT: the terrain style, roughness and seed chosen for a line being drawn.
//
// WHY: the pen tool (3.2) passes this to DrawLineCommand, which turns the
// rough stroke into a natural-looking border (design document, section 4).

using System;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.MapDocument;

/// <summary>
/// A style choice for drawing. Example:
/// <c>new BorderStyleChoice(StyleRegistry.FindNewest("river")!, 0.5, 1234)</c>.
/// </summary>
public sealed class BorderStyleChoice
{
    /// <summary>Creates a choice.</summary>
    /// <param name="style">The terrain style (and its version).</param>
    /// <param name="roughness">From 0 (follow the stroke) to 1 (roughest).</param>
    /// <param name="seed">Random seed; the same seed gives the same line.</param>
    /// <exception cref="ArgumentException">When the roughness is outside 0 to 1.</exception>
    public BorderStyleChoice(TerrainStyle style, double roughness, int seed)
    {
        ArgumentNullException.ThrowIfNull(style);
        if (!(roughness >= BorderRecipe.MinimumRoughness && roughness <= BorderRecipe.MaximumRoughness))
        {
            throw new ArgumentException("The roughness must be from 0 to 1.", nameof(roughness));
        }

        Style = style;
        Roughness = roughness;
        Seed = seed;
    }

    /// <summary>The terrain style.</summary>
    public TerrainStyle Style { get; }

    /// <summary>From 0 to 1.</summary>
    public double Roughness { get; }

    /// <summary>The random seed.</summary>
    public int Seed { get; }
}
