// FamilyDraft.cs (subset 3.3 Interface)
//
// WHAT: the levels and groups of a group family as typed in the attribute
// window (step 7 part B), and how they become a finished family.
//
// WHAT THE WINDOW ALLOWS, AND WHY: levels can be renamed, removed, added
// at either end (a smaller level below, a larger one on top), or inserted
// between two levels (0.17.1), but not moved: moving a level would break
// every "parent is on the level just above" link (AttributeDefinitionGroups.cs).
//
// INSERTING A LEVEL (the project owner's request, 0.17.1): a group's parent
// would then be two levels up, which the rules forbid. So that every
// province stays in all its groups, each larger group with smaller groups
// inside gets ONE new group on the new level, with its name and colour,
// placed between them (MiddleGroup). The user then renames, splits or
// merges those new groups. No file format change. Groups can be renamed,
// recoloured, added and removed; which group lies in which is set from the
// side panel ("place in group"), where the rules keep groups nested.
//
// REMOVING: when a group (or its whole level) is removed, the groups inside
// it are placed in the nearest larger group left, or in none; its provinces
// move to the nearest larger group left (AttributeBook.WithChangedAttribute).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Presentation.Interface;

/// <summary>One level of a group family being edited (for example "Region").</summary>
public sealed class LevelDraft
{
    /// <summary>The level's ID: an existing one when editing, a new one otherwise.</summary>
    public string Id { get; set; } = StableIds.NewLevelId();

    /// <summary>The name as typed.</summary>
    public string Name { get; set; } = "";
}

/// <summary>One group of a family being edited (for example "Brittany").</summary>
public sealed class GroupDraft
{
    /// <summary>The group's ID: an existing one when editing, a new one otherwise.</summary>
    public string Id { get; set; } = StableIds.NewGroupId();

    /// <summary>The name as typed.</summary>
    public string Name { get; set; } = "";

    /// <summary>The colour as typed, for example "#3a7bd5".</summary>
    public string ColourText { get; set; } = "#3a7bd5";

    /// <summary>The ID of its level.</summary>
    public string LevelId { get; set; } = "";

    /// <summary>True when starred (0.18.0): shown first in the lists.</summary>
    public bool Favourite { get; set; }

    /// <summary>Its tags as typed, separated by commas (format 1.11), for example "draft, coast".</summary>
    public string TagsText { get; set; } = "";

    /// <summary>True when left out of the lists (format 1.11).</summary>
    public bool Hidden { get; set; }

    /// <summary>Its other larger groups, after the main one (overlapping families only, format 1.11).</summary>
    public List<string> OtherParentIds { get; } = new List<string>();
}

/// <summary>Turns typed levels and groups into a family (see the file header).</summary>
internal static class FamilyBuilding
{
    /// <summary>Builds the family.</summary>
    /// <param name="id">The attribute's ID.</param>
    /// <param name="name">The family's name.</param>
    /// <param name="levels">The levels, smallest first.</param>
    /// <param name="groups">The groups.</param>
    /// <param name="previous">The family being changed (its parents and extra fields are kept), or null.</param>
    /// <param name="colourOf">Reads a typed colour.</param>
    /// <param name="overlapping">True when groups may lie in several larger groups (format 1.11).</param>
    /// <returns>The family.</returns>
    public static AttributeDefinition Build(string id, string name, List<LevelDraft> levels, List<GroupDraft> groups,
        AttributeDefinition? previous, Func<string, MapColour> colourOf, bool overlapping = false)
    {
        List<GroupLevel> builtLevels = new List<GroupLevel>();
        Dictionary<string, int> levelIndex = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (LevelDraft level in levels)
        {
            levelIndex[level.Id] = builtLevels.Count;
            ExtraFields? extras = FindLevel(previous, level.Id)?.Extras;
            builtLevels.Add(new GroupLevel(level.Id, level.Name.Trim(), extras));
        }

        // The groups whose level is still there (a removed level's groups are gone).
        HashSet<string> kept = new HashSet<string>(StringComparer.Ordinal);
        foreach (GroupDraft group in groups)
        {
            if (levelIndex.ContainsKey(group.LevelId))
            {
                kept.Add(group.Id);
            }
        }

        // In the user's order (the list), so the file keeps the same order.
        // The new in-between groups come after them (see the file header).
        HashSet<string> newLevels = NewLevelIds(levels, previous);
        MiddleGroups middles = new MiddleGroups(groups, builtLevels, levelIndex, colourOf);
        Dictionary<string, GroupDraft> draftsById = new Dictionary<string, GroupDraft>(StringComparer.Ordinal);
        foreach (GroupDraft group in groups)
        {
            draftsById[group.Id] = group;
        }

        List<ProvinceGroup> builtGroups = new List<ProvinceGroup>();
        foreach (GroupDraft group in groups)
        {
            if (!kept.Contains(group.Id))
            {
                continue;
            }

            ProvinceGroup? old = previous?.FindGroup(group.Id);
            int ownLevel = levelIndex[group.LevelId];
            string? parent = old == null ? null : ParentLeft(previous!, old, ownLevel, kept, levelIndex, builtLevels, newLevels);
            parent = middles.Between(parent, ownLevel);
            List<string> others = overlapping
                ? OthersLeft(group, parent, ownLevel, kept, draftsById, levelIndex) : new List<string>();
            if (parent == null && others.Count > 0)
            {
                // The main larger group was removed: the first other one
                // becomes the main one, so the group keeps a place.
                parent = others[0];
                others.RemoveAt(0);
            }

            builtGroups.Add(new ProvinceGroup(group.Id, group.Name.Trim(), colourOf(group.ColourText), group.LevelId, parent, old?.Extras,
                group.Favourite, old?.LastUsed ?? 0, others, TagList.FromText(group.TagsText), group.Hidden));
        }

        builtGroups.AddRange(middles.Made);
        return AttributeDefinition.MakeGroups(id, name, builtLevels, builtGroups, previous?.Extras, overlapping);
    }

    // The other larger groups a group keeps (format 1.11): those still there,
    // on the level just above, not the main one, each once. A level change
    // or a removed group simply drops the link (Ctrl+Z brings it back).
    // "parent" is null when the group has no main larger group (left).
    private static List<string> OthersLeft(GroupDraft group, string? parent, int ownLevel, HashSet<string> kept,
        Dictionary<string, GroupDraft> draftsById, Dictionary<string, int> levelIndex)
    {
        List<string> others = new List<string>();
        foreach (string otherId in group.OtherParentIds)
        {
            GroupDraft? other = draftsById.GetValueOrDefault(otherId);
            bool fits = other != null && kept.Contains(otherId) && otherId != parent && !others.Contains(otherId)
                && levelIndex.TryGetValue(other.LevelId, out int otherLevel) && otherLevel == ownLevel + 1;
            if (fits)
            {
                others.Add(otherId);
            }
        }

        return others;
    }

    // The levels that did not exist before (added or inserted now).
    private static HashSet<string> NewLevelIds(List<LevelDraft> levels, AttributeDefinition? previous)
    {
        HashSet<string> newLevels = new HashSet<string>(StringComparer.Ordinal);
        foreach (LevelDraft level in levels)
        {
            if (FindLevel(previous, level.Id) == null)
            {
                newLevels.Add(level.Id);
            }
        }

        return newLevels;
    }

    // The group's parent, or (when the parent was removed) the nearest larger
    // group left; null when there is none. It must be on the level just
    // above, or above levels that are all new (inserted now: the caller
    // fills them with middle groups). A removed group in between does not
    // count as an inserted level: then null, as before 0.17.1.
    private static string? ParentLeft(AttributeDefinition previous, ProvinceGroup group, int ownLevel,
        HashSet<string> kept, Dictionary<string, int> levelIndex, List<GroupLevel> builtLevels, HashSet<string> newLevels)
    {
        ProvinceGroup? candidate = group.ParentId == null ? null : previous.FindGroup(group.ParentId);
        while (candidate != null)
        {
            if (kept.Contains(candidate.Id))
            {
                int parentLevel = levelIndex[candidate.LevelId];
                for (int between = ownLevel + 1; between < parentLevel; between++)
                {
                    if (!newLevels.Contains(builtLevels[between].Id))
                    {
                        return null;
                    }
                }

                return parentLevel > ownLevel ? candidate.Id : null;
            }

            candidate = candidate.ParentId == null ? null : previous.FindGroup(candidate.ParentId);
        }

        return null;
    }

    // The middle groups made on inserted levels (see the file header).
    private sealed class MiddleGroups
    {
        private readonly List<GroupDraft> groups;
        private readonly List<GroupLevel> builtLevels;
        private readonly Dictionary<string, int> levelIndex;
        private readonly Func<string, MapColour> colourOf;
        private readonly Dictionary<string, string> middleOf = new Dictionary<string, string>(StringComparer.Ordinal);

        public MiddleGroups(List<GroupDraft> groups, List<GroupLevel> builtLevels, Dictionary<string, int> levelIndex,
            Func<string, MapColour> colourOf)
        {
            this.groups = groups;
            this.builtLevels = builtLevels;
            this.levelIndex = levelIndex;
            this.colourOf = colourOf;
        }

        // The middle groups made so far.
        public List<ProvinceGroup> Made { get; } = new List<ProvinceGroup>();

        // The parent to give a group on level "ownLevel" whose parent found
        // by ParentLeft is "parent": the parent itself when it is on the
        // level just above; otherwise each inserted level in between gets a
        // middle group (largest first), and the smallest of them is returned.
        public string? Between(string? parent, int ownLevel)
        {
            if (parent == null)
            {
                return null;
            }

            int parentLevel = levelIndex[groups.Find(group => group.Id == parent)!.LevelId];
            string current = parent;
            for (int between = parentLevel - 1; between > ownLevel; between--)
            {
                current = MiddleIn(current, builtLevels[between].Id);
            }

            return current;
        }

        // The middle group inside a larger group on one inserted level: made
        // once, with the larger group's name and colour; then the same one
        // for every smaller group of that larger group.
        private string MiddleIn(string parentId, string levelId)
        {
            string key = parentId + " " + levelId;
            if (middleOf.TryGetValue(key, out string? made))
            {
                return made;
            }

            // The parent may itself be a middle group (two levels inserted at once).
            ProvinceGroup? middleParent = Made.Find(group => group.Id == parentId);
            GroupDraft? draftParent = groups.Find(group => group.Id == parentId);
            string parentName = middleParent?.Name ?? draftParent!.Name.Trim();
            MapColour colour = middleParent?.Colour ?? colourOf(draftParent!.ColourText);
            ProvinceGroup middle = new ProvinceGroup(StableIds.NewGroupId(), parentName, colour, levelId, parentId);
            Made.Add(middle);
            middleOf[key] = middle.Id;
            return middle.Id;
        }
    }

    private static GroupLevel? FindLevel(AttributeDefinition? family, string levelId)
    {
        if (family == null)
        {
            return null;
        }

        int index = family.LevelIndex(levelId);
        return index < 0 ? null : family.Levels[index];
    }
}
