// PlaceInGroupRules.cs
//
// WHAT: the second part of PlaceInGroupCommand ("partial class": one class
// written in several files): the rules for one province, as numbered in the
// header of PlaceInGroupCommand.cs, and the check made before them.
//
// WHY APART: the command file holds the steps of one placement (find the
// family, check, place every province, build the new book); this file holds
// the decisions for one province, which are the part worth reading slowly.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;

namespace Worldbuilder.Model.MapDocument;

/// <summary>Rules of <see cref="PlaceInGroupCommand"/> for one province (see the file header).</summary>
public sealed partial class PlaceInGroupCommand
{
    // Rules 1 to 3 for one province. Changes go into "groups" (a parent set)
    // or "newValues" (the province's own group). Returns a refusal or null.
    private string? PlaceOne(AttributeDefinition family, List<ProvinceGroup> groups, int level, ProvinceGroup? own,
        string provinceId, Dictionary<string, AttributeValue?> newValues)
    {
        int ownLevel = own == null ? -1 : family.LevelIndex(own.LevelId);
        if (own == null || ownLevel == level)
        {
            // Rule 1.
            newValues[provinceId] = AttributeValue.FromGroup(groupId!);
            return null;
        }

        if (ownLevel > level)
        {
            // Rule 2: the chosen group must lie in the old one.
            if (ownLevel == level + 1)
            {
                SetParentIfNone(groups, groupId!, own.Id);
            }
            else if (AncestorAt(family, groups, groupId!, ownLevel) != own.Id)
            {
                string between = family.Levels[level + 1].Name;
                return "'" + own.Name + "' has no " + Named(between, "group of the level above") + " yet: place the province in one first.";
            }

            newValues[provinceId] = AttributeValue.FromGroup(groupId!);
            return null;
        }

        // Rule 3: move the group just below the chosen level that contains the province.
        ProvinceGroup? below = BelowLevel(family, groups, own, level);
        if (below == null)
        {
            string between = family.Levels[level - 1].Name;
            return "'" + own.Name + "' is in no " + Named(between, "group of the level below") + " yet: place it in one first.";
        }

        MoveGroup(groups, below, groupId);
        return null;
    }

    // "None" for one province: it leaves the chosen level only (file header).
    private string? LeaveOne(AttributeDefinition family, List<ProvinceGroup> groups, int level, ProvinceGroup? own,
        string provinceId, Dictionary<string, AttributeValue?> newValues)
    {
        int ownLevel = own == null ? -1 : family.LevelIndex(own.LevelId);
        if (own == null || ownLevel > level)
        {
            // In no group, or only in larger ones: nothing on this level to leave.
            return null;
        }

        if (ownLevel == level)
        {
            newValues[provinceId] = own.ParentId == null ? null : AttributeValue.FromGroup(own.ParentId);
            return null;
        }

        // Below: its group just below this level leaves its group of this level (if it has one).
        ProvinceGroup? below = BelowLevel(family, groups, own, level);
        if (below != null && below.ParentId != null)
        {
            MoveGroup(groups, below, null);
        }

        return null;
    }

    // Refuses provinces whose own groups (just above the chosen level) differ,
    // when the chosen group has no parent yet (file header, last paragraph).
    private string? CheckOneLargerGroup(AttributeDefinition family, AttributeBook book, int level)
    {
        if (groupId == null || family.FindGroup(groupId)!.ParentId != null || level + 1 >= family.Levels.Count)
        {
            return null;
        }

        HashSet<string> larger = new HashSet<string>(StringComparer.Ordinal);
        foreach (string provinceId in provinceIds)
        {
            AttributeValue? value = book.ValueOf(familyId, provinceId);
            ProvinceGroup? own = value == null ? null : family.FindGroup(value.ChoiceId!);
            if (own != null && family.LevelIndex(own.LevelId) == level + 1)
            {
                larger.Add(own.Id);
            }
        }

        if (larger.Count > 1)
        {
            string name = Named(family.Levels[level + 1].Name, "group of the level above");
            return "The selected provinces are in different groups of the level '" + name + "': place them one " + name + " at a time.";
        }

        return null;
    }

    // The group containing "own" on the level just below "level", or null.
    private static ProvinceGroup? BelowLevel(AttributeDefinition family, List<ProvinceGroup> groups, ProvinceGroup own, int level)
    {
        ProvinceGroup? below = own;
        while (below != null && family.LevelIndex(below.LevelId) < level - 1)
        {
            below = below.ParentId == null ? null : Find(groups, below.ParentId);
        }

        return below;
    }

    // The ID of the group on a level that contains a group (walking up its parents), or null.
    private static string? AncestorAt(AttributeDefinition family, List<ProvinceGroup> groups, string startId, int wantedLevel)
    {
        ProvinceGroup? group = Find(groups, startId);
        while (group != null && family.LevelIndex(group.LevelId) < wantedLevel)
        {
            group = group.ParentId == null ? null : Find(groups, group.ParentId);
        }

        return group != null && family.LevelIndex(group.LevelId) == wantedLevel ? group.Id : null;
    }

    private void MoveGroup(List<ProvinceGroup> groups, ProvinceGroup group, string? parentId)
    {
        if (group.ParentId == parentId)
        {
            return;
        }

        groups[groups.IndexOf(group)] = group.WithParent(parentId);
        string name = group.Name.Length > 0 ? group.Name : "(a group without a name)";
        if (!MovedGroups.Contains(name))
        {
            MovedGroups.Add(name);
        }
    }

    private static void SetParentIfNone(List<ProvinceGroup> groups, string childId, string parentId)
    {
        ProvinceGroup child = Find(groups, childId)!;
        if (child.ParentId == null)
        {
            groups[groups.IndexOf(child)] = child.WithParent(parentId);
        }
    }

    private static string Named(string levelName, string fallback)
    {
        return levelName.Length > 0 ? levelName : fallback;
    }

    private static ProvinceGroup? Find(List<ProvinceGroup> groups, string id)
    {
        foreach (ProvinceGroup group in groups)
        {
            if (group.Id == id)
            {
                return group;
            }
        }

        return null;
    }

    private static List<ProvinceGroup> Added(IReadOnlyList<ProvinceGroup> groups, ProvinceGroup extra)
    {
        List<ProvinceGroup> all = new List<ProvinceGroup>(groups);
        all.Add(extra);
        return all;
    }
}
