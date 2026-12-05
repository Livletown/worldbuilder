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
// Names: "custom-" and 12 random characters (StableIds.NewCustomStyleId), so
// a deleted style's name is never given to a new style: recipes that name
// it keep meaning the deleted style. The name people see is the style's
// DisplayName, which the user chooses.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.MapDocument;

/// <summary>The custom border styles of a map (see the file header).</summary>
public sealed partial class MapFeatures
{
    /// <summary>The start of every custom style's name, for example "custom-7k2m9q4x1c0z".</summary>
    public const string CustomNamePrefix = StableIds.CustomStylePrefix;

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
    /// <param name="name">Its name, for example "custom-7k2m9q4x1c0z".</param>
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

    /// <summary>True for a valid custom style name: "custom-" then 1 to 40 small letters or digits.</summary>
    /// <param name="name">The name.</param>
    /// <returns>Example: true for "custom-7k2m9q4x1c0z", false for "custom-" or "fjords".</returns>
    public static bool IsCustomStyleName(string name)
    {
        if (name == null || !name.StartsWith(CustomNamePrefix, StringComparison.Ordinal))
        {
            return false;
        }

        string rest = name.Substring(CustomNamePrefix.Length);
        if (rest.Length < 1 || rest.Length > 40)
        {
            return false;
        }

        foreach (char c in rest)
        {
            if (!((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9')))
            {
                return false;
            }
        }

        return true;
    }

    // Each custom style has a valid name, and each (name, version) is listed once.
    private void CheckCustomStyles()
    {
        HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (WalkStyle style in customStyles)
        {
            if (!IsCustomStyleName(style.Name) || style.Version < 1)
            {
                throw new ArgumentException("A custom style must be named \"custom-\" and small letters or digits, with a version of 1 or more, not '" + style.Name + "'.");
            }

            if (!seen.Add(style.Name + " " + style.Version))
            {
                throw new ArgumentException("The custom style " + style.Name + " version " + style.Version + " is listed twice.");
            }
        }
    }
}
