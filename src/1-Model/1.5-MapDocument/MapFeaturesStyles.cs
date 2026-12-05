// MapFeaturesStyles.cs
//
// WHAT: the custom border styles part of MapFeatures (step 6c): every
// version of every style the user made, how to find one, and how to make
// new features with one more style or one less.
//
// WHY EVERY VERSION IS KEPT: the rule of the built-in styles holds here too
// (design document section 4): a style version never changes. Editing a
// custom style adds a new version; borders drawn with the old version
// still name it in their recipe, so their recipe still means what it did.
//
// Names: "custom-1", "custom-2", ... (never reused within a map); the name
// people see is the style's DisplayName, which the user chooses.

using System;
using System.Collections.Generic;
using FantasyMap.Model.TerrainStyles;

namespace FantasyMap.Model.MapDocument;

/// <summary>The custom border styles of a map (see the file header).</summary>
public sealed partial class MapFeatures
{
    /// <summary>The start of every custom style's name, for example "custom-3".</summary>
    public const string CustomNamePrefix = "custom-";

    private readonly List<WalkStyle> customStyles;

    /// <summary>Every version of every custom style, in file order.</summary>
    public IReadOnlyList<WalkStyle> CustomStyles
    {
        get { return customStyles; }
    }

    /// <summary>The newest version of each custom style, in the order they were first made.</summary>
    /// <returns>A new list (empty when the map has no custom style).</returns>
    public List<WalkStyle> NewestCustomStyles()
    {
        List<WalkStyle> result = new List<WalkStyle>();
        foreach (WalkStyle style in customStyles)
        {
            int index = result.FindIndex(kept => kept.Name == style.Name);
            if (index < 0)
            {
                result.Add(style);
            }
            else if (style.Version > result[index].Version)
            {
                result[index] = style;
            }
        }

        return result;
    }

    /// <summary>Finds one version of a custom style.</summary>
    /// <param name="name">Its name, for example "custom-1".</param>
    /// <param name="version">Its version.</param>
    /// <returns>The style, or null.</returns>
    public WalkStyle? FindCustomStyle(string name, int version)
    {
        foreach (WalkStyle style in customStyles)
        {
            if (style.Name == name && style.Version == version)
            {
                return style;
            }
        }

        return null;
    }

    /// <summary>A name no custom style of this map has used: "custom-" and one more than the highest number.</summary>
    /// <returns>Example: "custom-3" when the map has custom-1 and custom-2.</returns>
    public string NextCustomStyleName()
    {
        int highest = 0;
        foreach (WalkStyle style in customStyles)
        {
            if (int.TryParse(style.Name.Substring(CustomNamePrefix.Length), out int number) && number > highest)
            {
                highest = number;
            }
        }

        return CustomNamePrefix + (highest + 1);
    }

    /// <summary>These features with one more custom style version.</summary>
    /// <param name="style">The new style version (its name and version must not be listed yet).</param>
    /// <returns>New features.</returns>
    /// <exception cref="ArgumentException">When this name and version is already listed.</exception>
    public MapFeatures WithCustomStyle(WalkStyle style)
    {
        ArgumentNullException.ThrowIfNull(style);
        List<WalkStyle> newStyles = new List<WalkStyle>(customStyles) { style };
        return new MapFeatures(rivers, cities, newStyles);
    }

    /// <summary>These features without any version of a custom style.</summary>
    /// <param name="name">The style's name (nothing happens when there is none).</param>
    /// <returns>New features.</returns>
    public MapFeatures WithoutCustomStyle(string name)
    {
        List<WalkStyle> newStyles = new List<WalkStyle>(customStyles);
        newStyles.RemoveAll(style => style.Name == name);
        return new MapFeatures(rivers, cities, newStyles);
    }

    // Each custom style is named "custom-<number>", and each (name, version) is listed once.
    private void CheckCustomStyles()
    {
        HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (WalkStyle style in customStyles)
        {
            if (!style.Name.StartsWith(CustomNamePrefix, StringComparison.Ordinal)
                || !int.TryParse(style.Name.Substring(CustomNamePrefix.Length), out int number) || number < 1)
            {
                throw new ArgumentException("A custom style must be named \"custom-\" and a number, not '" + style.Name + "'.");
            }

            if (!seen.Add(style.Name + " " + style.Version))
            {
                throw new ArgumentException("The custom style " + style.Name + " version " + style.Version + " is listed twice.");
            }
        }
    }
}
