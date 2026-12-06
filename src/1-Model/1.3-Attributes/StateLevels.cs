// StateLevels.cs
//
// WHAT: how the map modes of a States attribute (format 1.12) are named
// and told apart: one map mode per level, "top states" first, then "1
// level down", "2 levels down", and so on (the spec's words).
//
// WHY A "LEVEL KEY": the rest of the app tells a group family's map modes
// apart by a level ID (such as "lv-3"). States have no named levels, only
// depths, so each depth gets a key of its own, such as "depth-0" for the
// top states. The key travels where a level ID travels (map mode lists,
// colours, legend, saved looks) without any new field.

using System;
using System.Globalization;

namespace Worldbuilder.Model.Attributes;

/// <summary>Keys and names of a States attribute's map modes (see the file header).</summary>
public static class StateLevels
{
    /// <summary>The start of every level key: "depth-".</summary>
    public const string KeyPrefix = "depth-";

    /// <summary>The key of a level. Example: <c>KeyOf(0)</c> is "depth-0", the top states.</summary>
    /// <param name="level">The level, 0 for the top states.</param>
    /// <returns>The key.</returns>
    public static string KeyOf(int level)
    {
        if (level < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(level), "A level is 0 or more.");
        }

        return KeyPrefix + level.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>Reads the level from a key made by <see cref="KeyOf"/>.</summary>
    /// <param name="key">The key, or null.</param>
    /// <param name="level">The level read, or 0 when the key is not a level key.</param>
    /// <returns>True when the key is a level key.</returns>
    public static bool TryReadLevel(string? key, out int level)
    {
        level = 0;
        if (key == null || !key.StartsWith(KeyPrefix, StringComparison.Ordinal))
        {
            return false;
        }

        return int.TryParse(key.Substring(KeyPrefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out level);
    }

    /// <summary>The name of a level, as the map mode list shows it. Example: "top states", "1 level down".</summary>
    /// <param name="level">The level, 0 for the top states.</param>
    /// <returns>The name.</returns>
    public static string NameOf(int level)
    {
        if (level <= 0)
        {
            return "top states";
        }

        return level == 1 ? "1 level down" : level.ToString(CultureInfo.InvariantCulture) + " levels down";
    }
}
