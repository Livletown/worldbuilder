// StyleRegistry.cs
//
// WHAT: the list of all terrain styles, every version ever released, and
// the lookup "which code made style X, version N?".
//
// WHY: design document section 4: a released style never changes; an
// improved style is a new version and the old one stays here, so a recipe
// saved years ago still rebuilds exactly the same line.
//
// To add a version: write the new class (same Name, Version + 1), add it to
// the list below, and keep the old one.

using System;
using System.Collections.Generic;

namespace FantasyMap.Model.TerrainStyles;

/// <summary>All terrain styles and versions (see the file header).</summary>
public static class StyleRegistry
{
    private static readonly List<TerrainStyle> All = new List<TerrainStyle>
    {
        new FjordCoastStyle(),
        new SmoothCoastStyle(),
        new MountainStyle(),
        new FragmentedPoliticalStyle(),
        new RiverStyle(),
    };

    /// <summary>The newest version of each style, in the order shown to people.</summary>
    /// <returns>A new list. Example: the first entry is the fjord coast.</returns>
    public static List<TerrainStyle> Newest()
    {
        List<TerrainStyle> result = new List<TerrainStyle>();
        foreach (TerrainStyle style in All)
        {
            TerrainStyle? newest = FindNewest(style.Name);
            if (newest == style)
            {
                result.Add(style);
            }
        }

        return result;
    }

    /// <summary>Finds one version of a style.</summary>
    /// <param name="name">The style name, for example "river".</param>
    /// <param name="version">The version, 1 or more.</param>
    /// <returns>The style, or null if this app does not know it (for example a file from a newer app).</returns>
    public static TerrainStyle? Find(string name, int version)
    {
        ArgumentNullException.ThrowIfNull(name);
        foreach (TerrainStyle style in All)
        {
            if (style.Name == name && style.Version == version)
            {
                return style;
            }
        }

        return null;
    }

    /// <summary>Finds the newest version of a style.</summary>
    /// <param name="name">The style name.</param>
    /// <returns>The style, or null if no style has this name.</returns>
    public static TerrainStyle? FindNewest(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        TerrainStyle? best = null;
        foreach (TerrainStyle style in All)
        {
            if (style.Name == name && (best == null || style.Version > best.Version))
            {
                best = style;
            }
        }

        return best;
    }
}
