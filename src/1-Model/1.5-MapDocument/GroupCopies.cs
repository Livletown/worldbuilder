// GroupCopies.cs
//
// WHAT: step 1 of MoveGroupToFamilyCommand (its file header explains the
// whole move): finds a group and every group inside it, and makes their
// copies for another family, level by level.
//
// WHICH GROUPS ARE "INSIDE": every group whose main larger group is the
// moved group or a group inside it, in the family AS IT IS AT THE DATE of
// the move (dated moves worked out). A group that lies there only as one
// of the other larger groups of an overlapping family stays where it is
// (its main line is elsewhere); a group that left the moved group before
// the date is not taken along.
//
// LEVELS: the moved group lands on the level chosen; a group N levels
// below it in the old family lands N levels below in the new one. When
// the new family has no level there, the group is not copied, and its
// provinces go to its nearest copied larger group.
//
// WHY A SEPARATE FILE: the command file stays short, and the copying can
// be read (and tested) on its own.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.MapDocument;

/// <summary>The copies of a group and the groups inside it, for another family (see the file header).</summary>
internal sealed class GroupCopies
{
    private readonly Dictionary<string, string> copyOf = new Dictionary<string, string>(StringComparer.Ordinal);
    private readonly HashSet<string> copyIds = new HashSet<string>(StringComparer.Ordinal);

    private GroupCopies()
    {
    }

    /// <summary>Each moved group's ID to the ID of the group its provinces go to in the new family.</summary>
    public IReadOnlyDictionary<string, string> CopyOf
    {
        get { return copyOf; }
    }

    /// <summary>The new groups, larger ones first.</summary>
    public List<ProvinceGroup> Made { get; } = new List<ProvinceGroup>();

    /// <summary>True when a group ID is one of the copies.</summary>
    /// <param name="groupId">A group ID, or null.</param>
    /// <returns>True for a copy.</returns>
    public bool IsCopy(string? groupId)
    {
        return groupId != null && copyIds.Contains(groupId);
    }

    /// <summary>Makes the copies.</summary>
    /// <param name="source">The family the group is in, as it is at the date of the move.</param>
    /// <param name="groupId">The moved group.</param>
    /// <param name="target">The new family.</param>
    /// <param name="targetLevelId">The level of the new family the group lands on.</param>
    /// <param name="targetParentId">Its larger group there, or null.</param>
    /// <returns>The copies.</returns>
    public static GroupCopies Make(AttributeDefinition source, string groupId, AttributeDefinition target,
        string targetLevelId, string? targetParentId)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(target);
        GroupCopies copies = new GroupCopies();
        List<ProvinceGroup> inside = Inside(source, groupId);

        // Larger groups first, so a group's larger group is always copied before it.
        inside.Sort((first, second) => source.LevelIndex(second.LevelId).CompareTo(source.LevelIndex(first.LevelId)));
        int ownLevel = source.LevelIndex(source.FindGroup(groupId)!.LevelId);
        int landing = target.LevelIndex(targetLevelId);
        foreach (ProvinceGroup group in inside)
        {
            int level = landing - (ownLevel - source.LevelIndex(group.LevelId));
            string? parentCopy = group.Id == groupId ? targetParentId : copies.ParentCopy(group);
            if (level < 0)
            {
                copies.copyOf[group.Id] = parentCopy!;  // no level left: its provinces go to the nearest copy
                continue;
            }

            List<string> others = target.GroupsMayOverlap && group.Id != groupId ? copies.OtherCopies(group, parentCopy) : new List<string>();
            ProvinceGroup copy = new ProvinceGroup(StableIds.NewGroupId(), group.Name, group.Colour, target.Levels[level].Id,
                parentCopy, null, group.Favourite, 0, others, group.Tags, group.Hidden);
            copies.copyOf[group.Id] = copy.Id;
            copies.copyIds.Add(copy.Id);
            copies.Made.Add(copy);
        }

        return copies;
    }

    // The group and every group inside it (see the file header).
    private static List<ProvinceGroup> Inside(AttributeDefinition source, string groupId)
    {
        HashSet<string> found = new HashSet<string>(StringComparer.Ordinal) { groupId };
        bool grew = true;
        while (grew)
        {
            grew = false;
            foreach (ProvinceGroup group in source.Groups)
            {
                if (!found.Contains(group.Id) && LinksTo(group, found))
                {
                    found.Add(group.Id);
                    grew = true;
                }
            }
        }

        List<ProvinceGroup> inside = new List<ProvinceGroup>();
        foreach (ProvinceGroup group in source.Groups)
        {
            if (found.Contains(group.Id))
            {
                inside.Add(group);
            }
        }

        return inside;
    }

    // True when the group's main larger group is in "found".
    private static bool LinksTo(ProvinceGroup group, HashSet<string> found)
    {
        return group.ParentId != null && found.Contains(group.ParentId);
    }

    // The copy of the group's main larger group.
    private string? ParentCopy(ProvinceGroup group)
    {
        return group.ParentId != null && copyOf.TryGetValue(group.ParentId, out string? copy) ? copy : null;
    }

    // The copies of the group's other larger groups that were copied (overlapping target only).
    private List<string> OtherCopies(ProvinceGroup group, string? parentCopy)
    {
        List<string> others = new List<string>();
        foreach (string otherId in group.OtherParentIds)
        {
            if (copyOf.TryGetValue(otherId, out string? copy) && copyIds.Contains(copy) && copy != parentCopy && !others.Contains(copy))
            {
                others.Add(copy);
            }
        }

        return parentCopy == null ? new List<string>() : others;
    }
}
