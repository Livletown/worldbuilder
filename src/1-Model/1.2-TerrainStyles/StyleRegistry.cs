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

namespace Worldbuilder.Model.TerrainStyles;

/// <summary>All terrain styles and versions (see the file header).</summary>
public static class StyleRegistry
{
    private static readonly List<TerrainStyle> All = MakeAll();

    // The walk styles (step 6c) first, then version 1 of the older styles
    // (step 5), then the fitted styles (step 6b). The order of first
    // appearance of each name is the order shown to people; retired names
    // (WalkStyles.RetiredNames) are not shown, but old maps still find them.
    private static List<TerrainStyle> MakeAll()
    {
        List<TerrainStyle> all = WalkStyles.All();
        all.AddRange(new List<TerrainStyle>
        {
            new FjordCoastStyle(),
            new SmoothCoastStyle(),
            new MountainStyle(),
            new FragmentedPoliticalStyle(),
            new RiverStyle(),
        });
        all.AddRange(FittedStyles.All());
        return all;
    }

    /// <summary>Every version of every style (old versions too, for old maps).</summary>
    /// <returns>A new list.</returns>
    public static List<TerrainStyle> Every()
    {
        return new List<TerrainStyle>(All);
    }

    /// <summary>The newest version of each style offered for new lines (retired styles left out), in the order shown to people.</summary>
    /// <returns>A new list. Example: the first entry is "smooth".</returns>
    public static List<TerrainStyle> Newest()
    {
        // Each name once, in the order it first appears in the list.
        List<TerrainStyle> result = new List<TerrainStyle>();
        List<string> seen = new List<string>();
        foreach (TerrainStyle style in All)
        {
            if (!seen.Contains(style.Name) && !IsRetired(style.Name))
            {
                seen.Add(style.Name);
                result.Add(FindNewest(style.Name)!);
            }
        }

        return result;
    }

    /// <summary>True for an older style no longer offered for new lines (still found by Find, for old maps).</summary>
    /// <param name="name">The style name.</param>
    /// <returns>True when retired. Example: IsRetired("mountain") is true since step 6c.</returns>
    public static bool IsRetired(string name)
    {
        foreach (string retired in WalkStyles.RetiredNames)
        {
            if (retired == name)
            {
                return true;
            }
        }

        return false;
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
