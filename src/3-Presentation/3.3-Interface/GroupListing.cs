// GroupListing.cs (subset 3.3 Interface)
//
// WHAT: the groups of one level of a group family as the lists show them
// (0.18.0): which rows match a search, in which order, and the short list
// offered in the side panel and the Paint row. No window here: the windows
// (GroupListWindow.cs, GroupChooserWindow.cs) only show
// what this file decides, so the rules can be tested without a screen.
//
// THE RULES:
//   - favourites (starred groups) always come first, then the others; each
//     part in the order chosen: name A to Z, name Z to A, last used first,
//     the order they were made in, or by larger group (then by name);
//   - a search keeps the groups whose name, larger group's name or tags
//     contain the typed text, ignoring capitals and accents ("leon" finds
//     "Léon"; "brittany" finds every area of Brittany; "draft" finds the
//     groups tagged "draft", format 1.11);
//   - hidden groups (format 1.11) are left out of the short lists and the
//     "Find..." window, unless "Show hidden" is ticked in the View menu
//     (WithoutHidden); the list in the attribute window shows them all;
//   - the SHORT LIST (side panel, Paint row) holds "(none)", the favourites,
//     the most recently used groups and the current one; a level with only
//     a few groups (ShortLevel or fewer) shows all of them instead. The full
//     list opens in a window ("Find...").
//
// WHY: the project owner plans as many groups as the counties of a grand
// strategy game (thousands). A drop-down list of thousands of names is
// unusable; a short list plus a searchable window is not.

using System;
using System.Collections.Generic;
using System.Globalization;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Presentation.ObjectLists;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The orders a list of groups can be shown in (favourites always first).</summary>
public enum GroupOrder
{
    /// <summary>By name, A to Z.</summary>
    NameAToZ,

    /// <summary>By name, Z to A.</summary>
    NameZToA,

    /// <summary>The groups used most recently first; never used ones last, by name.</summary>
    LastUsed,

    /// <summary>The order the groups were made in (the file's order).</summary>
    Made,

    /// <summary>By the name of the larger group they are in, then by name.</summary>
    LargerGroup,
}

/// <summary>
/// One group as a list shows it. Example: <c>new GroupRow("gr-1", "Léon", "#c62828", "Brittany", true, 12, 0)</c>.
/// </summary>
/// <param name="Id">The group's ID.</param>
/// <param name="Name">Its name ("" when it has none).</param>
/// <param name="ColourText">Its colour, "#rrggbb".</param>
/// <param name="LargerName">The name of the larger group it lies in, or "" for none.</param>
/// <param name="Favourite">True when starred.</param>
/// <param name="LastUsed">When it was last used (bigger is more recent, 0 = never).</param>
/// <param name="Made">Its place in the family's list (the order it was made in).</param>
/// <param name="TagsText">Its tags, separated by commas (format 1.11), "" for none.</param>
/// <param name="Hidden">True when hidden from the lists (format 1.11).</param>
public sealed record GroupRow(string Id, string Name, string ColourText, string LargerName, bool Favourite, int LastUsed, int Made,
    string TagsText = "", bool Hidden = false)
{
    /// <summary>The name to show: the name, or "(a group without a name)"; "(hidden)" after a hidden group's.</summary>
    public string ShownName
    {
        get
        {
            string name = Name.Length > 0 ? Name : "(a group without a name)";
            return Hidden ? name + " (hidden)" : name;
        }
    }
}

/// <summary>Searching and sorting groups for the lists (see the file header).</summary>
public static class GroupListing
{
    /// <summary>A level with this many groups or fewer shows them all in the short lists.</summary>
    public const int ShortLevel = 25;

    /// <summary>How many recently used groups the short lists offer.</summary>
    public const int RecentCount = 8;

    /// <summary>The names of the orders, as the "Sort by" lists show them (same order as <see cref="GroupOrder"/>).</summary>
    public static readonly IReadOnlyList<string> OrderNames = new[]
    {
        "Name (A to Z)", "Name (Z to A)", "Last used", "Order made", "Larger group",
    };

    /// <summary>The rows of one level of a family, in the family's order.</summary>
    /// <param name="family">A group family.</param>
    /// <param name="levelId">The level.</param>
    /// <returns>One row per group of that level.</returns>
    public static List<GroupRow> RowsOf(AttributeDefinition family, string levelId)
    {
        ArgumentNullException.ThrowIfNull(family);
        List<GroupRow> rows = new List<GroupRow>();
        for (int i = 0; i < family.Groups.Count; i++)
        {
            ProvinceGroup group = family.Groups[i];
            if (group.LevelId == levelId)
            {
                // Every larger group, the main one first (several in an
                // overlapping family, format 1.11): "Brittany + Normandy".
                List<string> larger = new List<string>();
                foreach (string parentId in group.AllParentIds())
                {
                    larger.Add(family.FindGroup(parentId)?.Name ?? "");
                }

                rows.Add(new GroupRow(group.Id, group.Name, group.Colour.ToHex(), string.Join(" + ", larger), group.Favourite, group.LastUsed, i,
                    TagList.ToText(group.Tags), group.Hidden));
            }
        }

        return rows;
    }

    /// <summary>The rows that match a search, in the order chosen, favourites first.</summary>
    /// <param name="rows">All rows.</param>
    /// <param name="search">The typed text (empty: every row).</param>
    /// <param name="order">The order.</param>
    /// <returns>A new list.</returns>
    public static List<GroupRow> Arrange(IEnumerable<GroupRow> rows, string search, GroupOrder order)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(search);
        string wanted = search.Trim();
        List<GroupRow> kept = new List<GroupRow>();
        foreach (GroupRow row in rows)
        {
            if (wanted.Length == 0 || Contains(row.Name, wanted) || Contains(row.LargerName, wanted) || Contains(row.TagsText, wanted))
            {
                kept.Add(row);
            }
        }

        kept.Sort((a, b) => Compare(a, b, order));
        return kept;
    }

    /// <summary>The rows without the hidden groups, except the current one (format 1.11).</summary>
    /// <param name="rows">The rows.</param>
    /// <param name="currentId">A group kept even when hidden (the one shown or painted), or null.</param>
    /// <returns>A new list.</returns>
    public static List<GroupRow> WithoutHidden(IEnumerable<GroupRow> rows, string? currentId)
    {
        ArgumentNullException.ThrowIfNull(rows);
        List<GroupRow> kept = new List<GroupRow>();
        foreach (GroupRow row in rows)
        {
            if (!row.Hidden || row.Id == currentId)
            {
                kept.Add(row);
            }
        }

        return kept;
    }

    /// <summary>
    /// The short list of a level (see the file header): favourites, then
    /// the recently used groups, then the current one; or every group of a
    /// small level. "(none)" is not in it: the caller puts it first.
    /// </summary>
    /// <param name="family">A group family.</param>
    /// <param name="levelId">The level.</param>
    /// <param name="currentId">The group shown now (always in the list), or null.</param>
    /// <returns>The rows, each once.</returns>
    public static List<GroupRow> ShortList(AttributeDefinition family, string levelId, string? currentId)
    {
        // Hidden groups never appear here (unless current): "Find..." with
        // "Show hidden" reaches them.
        return ShortListOf(WithoutHidden(RowsOf(family, levelId), currentId), currentId);
    }

    /// <summary>
    /// The short list made from any rows (groups of a level, or the states
    /// of a States attribute, format 1.12): all of them by name when there
    /// are only a few, else the favourites, the recently used and the current one.
    /// </summary>
    /// <param name="all">The rows to choose from (hidden ones already left out).</param>
    /// <param name="currentId">The current row's ID, or null.</param>
    /// <returns>The rows, in the order shown.</returns>
    public static List<GroupRow> ShortListOf(List<GroupRow> all, string? currentId)
    {
        ArgumentNullException.ThrowIfNull(all);
        if (all.Count <= ShortLevel)
        {
            return Arrange(all, "", GroupOrder.NameAToZ);
        }

        List<GroupRow> result = new List<GroupRow>();
        HashSet<string> taken = new HashSet<string>(StringComparer.Ordinal);
        // The favourites by name: picked out first, so only those few are sorted
        // (this runs at every click in the side panel, with thousands of groups).
        foreach (GroupRow row in Arrange(all.FindAll(candidate => candidate.Favourite), "", GroupOrder.NameAToZ))
        {
            taken.Add(row.Id);
            result.Add(row);
        }

        // The used groups, most recent first (favourites are already in).
        List<GroupRow> used = all.FindAll(row => row.LastUsed > 0 && !row.Favourite);
        used.Sort((a, b) => b.LastUsed.CompareTo(a.LastUsed));
        for (int i = 0; i < used.Count && i < RecentCount; i++)
        {
            taken.Add(used[i].Id);
            result.Add(used[i]);
        }

        GroupRow? current = all.Find(row => row.Id == currentId);
        if (current != null && taken.Add(current.Id))
        {
            result.Add(current);
        }

        return result;
    }

    /// <summary>
    /// How many provinces each group of a level holds, directly or through
    /// smaller groups inside it. One pass over the family's values, so it
    /// stays quick with thousands of groups and provinces.
    /// </summary>
    /// <param name="family">A group family.</param>
    /// <param name="values">The family's values (province or city ID to its own group).</param>
    /// <param name="levelId">The level.</param>
    /// <param name="counted">Which IDs to count (for example: provinces only, not cities).</param>
    /// <returns>Group ID to number of provinces; a group with none is left out.</returns>
    public static Dictionary<string, int> CountMembers(AttributeDefinition family, IReadOnlyDictionary<string, AttributeValue> values,
        string levelId, Func<string, bool> counted)
    {
        ArgumentNullException.ThrowIfNull(family);
        ArgumentNullException.ThrowIfNull(values);
        ArgumentNullException.ThrowIfNull(counted);
        Dictionary<string, int> counts = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (KeyValuePair<string, AttributeValue> entry in values)
        {
            if (entry.Value.ChoiceId == null || !counted(entry.Key))
            {
                continue;
            }

            // Every group of the level holding it (several in an overlapping family, format 1.11).
            foreach (ProvinceGroup group in family.GroupsAtLevel(entry.Value.ChoiceId, levelId))
            {
                counts.TryGetValue(group.Id, out int count);
                counts[group.Id] = count + 1;
            }
        }

        return counts;
    }

    /// <summary>A group's (or state's) row in the shape every full list uses (0.58.0).</summary>
    /// <param name="row">The row.</param>
    /// <param name="provinces">How many provinces it holds, or null not to tell.</param>
    /// <returns>The same object as an <see cref="ObjectRow"/>.</returns>
    public static ObjectRow ToObjectRow(GroupRow row, int? provinces)
    {
        ArgumentNullException.ThrowIfNull(row);
        string name = row.Name.Length > 0 ? row.Name : "(no name)";
        return new ObjectRow(row.Id, name, "", provinces == null ? "" : provinces + " prov.", "")
        {
            ColourText = row.ColourText,
            LargerName = row.LargerName,
            Favourite = row.Favourite,
            LastUsed = row.LastUsed,
            Hidden = row.Hidden,
            Tags = TagList.FromText(row.TagsText),
        };
    }

    /// <summary>The label of a row in a short list: a star before a favourite.</summary>
    /// <param name="row">The row.</param>
    /// <returns>For example "★ Léon".</returns>
    public static string ShortLabel(GroupRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        return row.Favourite ? "★ " + row.ShownName : row.ShownName;
    }

    // True when "text" contains "wanted", ignoring capitals and accents.
    private static bool Contains(string text, string wanted)
    {
        CompareOptions options = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;
        return CultureInfo.InvariantCulture.CompareInfo.IndexOf(text, wanted, options) >= 0;
    }

    // Favourites first, then the chosen order; ties by the order made, so
    // the list never shuffles between two refreshes.
    private static int Compare(GroupRow a, GroupRow b, GroupOrder order)
    {
        if (a.Favourite != b.Favourite)
        {
            return a.Favourite ? -1 : 1;
        }

        int result = order switch
        {
            GroupOrder.NameAToZ => CompareNames(a.Name, b.Name),
            GroupOrder.NameZToA => CompareNames(b.Name, a.Name),
            GroupOrder.LastUsed => LastUsedFirst(a, b),
            GroupOrder.LargerGroup => LargerThenName(a, b),
            GroupOrder.Made => 0,  // the order made decides, just below
            _ => 0,
        };
        return result != 0 ? result : a.Made.CompareTo(b.Made);
    }

    private static int LastUsedFirst(GroupRow a, GroupRow b)
    {
        int result = b.LastUsed.CompareTo(a.LastUsed);
        return result != 0 ? result : CompareNames(a.Name, b.Name);
    }

    private static int LargerThenName(GroupRow a, GroupRow b)
    {
        int result = CompareNames(a.LargerName, b.LargerName);
        return result != 0 ? result : CompareNames(a.Name, b.Name);
    }

    // Names as a reader sorts them: capitals and accents do not change the
    // order much, and numbers inside names go by value ("County 2" before
    // "County 10"; NumericOrdering, new in .NET 10).
    private static int CompareNames(string a, string b)
    {
        return string.Compare(a, b, CultureInfo.InvariantCulture, CompareOptions.IgnoreCase | CompareOptions.NumericOrdering);
    }
}
