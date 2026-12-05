// FamilyDraft.cs (subset 3.3 Interface)
//
// WHAT: the levels and groups of a group family as typed in the attribute
// window (step 7 part B), and how they become a finished family.
//
// WHAT THE WINDOW ALLOWS, AND WHY: levels can be renamed, removed, or added
// at either end (a smaller level below, a larger one on top), but not moved
// in between: moving a level would break every "parent is on the level just
// above" link (AttributeDefinitionGroups.cs). Groups can be renamed,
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
    /// <returns>The family.</returns>
    public static AttributeDefinition Build(string id, string name, List<LevelDraft> levels, List<GroupDraft> groups,
        AttributeDefinition? previous, Func<string, MapColour> colourOf)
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
        List<ProvinceGroup> builtGroups = new List<ProvinceGroup>();
        foreach (GroupDraft group in groups)
        {
            if (!kept.Contains(group.Id))
            {
                continue;
            }

            ProvinceGroup? old = previous?.FindGroup(group.Id);
            string? parent = old == null ? null : ParentLeft(previous!, old, levelIndex[group.LevelId], kept, levelIndex);
            builtGroups.Add(new ProvinceGroup(group.Id, group.Name.Trim(), colourOf(group.ColourText), group.LevelId, parent, old?.Extras));
        }

        return AttributeDefinition.MakeGroups(id, name, builtLevels, builtGroups, previous?.Extras);
    }

    // The group's parent, or (when the parent was removed) the nearest larger
    // group left that is on the level just above; null when there is none.
    private static string? ParentLeft(AttributeDefinition previous, ProvinceGroup group, int ownLevel,
        HashSet<string> kept, Dictionary<string, int> levelIndex)
    {
        ProvinceGroup? candidate = group.ParentId == null ? null : previous.FindGroup(group.ParentId);
        while (candidate != null)
        {
            if (kept.Contains(candidate.Id))
            {
                // Always the level just above with today's window (levels are
                // only added at the ends); the check is a safety net.
                return levelIndex[candidate.LevelId] == ownLevel + 1 ? candidate.Id : null;
            }

            candidate = candidate.ParentId == null ? null : previous.FindGroup(candidate.ParentId);
        }

        return null;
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
