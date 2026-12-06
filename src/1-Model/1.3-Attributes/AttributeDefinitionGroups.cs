// AttributeDefinitionGroups.cs
//
// WHAT: the part of AttributeDefinition ("partial class": one class written
// in several files) for group families (step 7 part B): the levels and
// groups (GroupFamily.cs), the checks that keep them cleanly nested, and
// the question "which group of this level is a province in?".
//
// THE CHECKS (made when a family is built, so a broken family cannot exist):
//   - level IDs differ, group IDs differ;
//   - each group's level exists;
//   - a group's parent exists and lies on the level just above its own.
// The last rule is what makes groups nest: a province is in at most one
// group per level, and the larger groups follow from the parents.
//
// Overlapping families (format 1.11): AttributeDefinitionOverlap.cs.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Attributes;

/// <summary>Group family parts of an attribute (see the file header).</summary>
public sealed partial class AttributeDefinition
{
    // The groups by ID, filled once by the constructor: the map asks
    // "which group is this?" for every province at every redraw, and a
    // dictionary answers at once, however many groups there are.
    private readonly Dictionary<string, ProvinceGroup> groupsById;

    /// <summary>For a group family: its levels, smallest first (for example Area, then Region); otherwise empty.</summary>
    public IReadOnlyList<GroupLevel> Levels { get; }

    /// <summary>For a group family: its groups, in the user's order; otherwise empty.</summary>
    public IReadOnlyList<ProvinceGroup> Groups { get; }

    /// <summary>For a group family: true when a group may lie in several groups of the level above (format 1.11).</summary>
    public bool GroupsMayOverlap { get; }

    /// <summary>Makes a group family.</summary>
    /// <param name="id">Its ID.</param>
    /// <param name="name">Its name, for example "Geography".</param>
    /// <param name="levels">Its levels, smallest first (at least one).</param>
    /// <param name="groups">Its groups (may be empty).</param>
    /// <param name="extras">Fields from newer versions, or null.</param>
    /// <param name="overlapping">True when groups may have several parents (format 1.11).</param>
    /// <returns>The family.</returns>
    /// <exception cref="ArgumentException">When the levels and groups break a rule of the file header.</exception>
    public static AttributeDefinition MakeGroups(string id, string name, IEnumerable<GroupLevel> levels,
        IEnumerable<ProvinceGroup> groups, ExtraFields? extras = null, bool overlapping = false)
    {
        Family family = new Family(new List<GroupLevel>(levels), new List<ProvinceGroup>(groups), overlapping);
        if (family.Levels.Count == 0)
        {
            throw new ArgumentException("A group family needs at least one level.", nameof(levels));
        }

        return new AttributeDefinition(id, name, AttributeKind.Groups, new CategoryChoice[0], null, DefaultYes, DefaultNo, null, extras, family);
    }

    /// <summary>A copy of a group family with other levels and groups.</summary>
    /// <param name="levels">The new levels, smallest first.</param>
    /// <param name="groups">The new groups.</param>
    /// <returns>The copy.</returns>
    /// <exception cref="InvalidOperationException">When this is not a group family.</exception>
    public AttributeDefinition WithFamily(IEnumerable<GroupLevel> levels, IEnumerable<ProvinceGroup> groups)
    {
        RequireKind(AttributeKind.Groups);
        return CarryLabelsTo(MakeGroups(Id, Name, levels, groups, Extras, GroupsMayOverlap));
    }

    /// <summary>Finds a group by ID.</summary>
    /// <param name="groupId">The group's ID.</param>
    /// <returns>The group, or null.</returns>
    public ProvinceGroup? FindGroup(string groupId)
    {
        groupsById.TryGetValue(groupId, out ProvinceGroup? group);
        return group;
    }

    /// <summary>
    /// The "last used" counter to give a group used now: one more than the
    /// largest in the family (0.18.0). Example: 1 when no group was used yet.
    /// </summary>
    /// <returns>The counter.</returns>
    public int NextLastUsed()
    {
        int largest = 0;
        foreach (ProvinceGroup group in Groups)
        {
            largest = Math.Max(largest, group.LastUsed);
        }

        // A hand-edited file could hold the largest whole number: stay there.
        return largest == int.MaxValue ? int.MaxValue : largest + 1;
    }

    /// <summary>The position of a level, 0 for the smallest.</summary>
    /// <param name="levelId">The level's ID.</param>
    /// <returns>Its position, or -1 when this family has no such level.</returns>
    public int LevelIndex(string levelId)
    {
        for (int i = 0; i < Levels.Count; i++)
        {
            if (Levels[i].Id == levelId)
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>
    /// The group of a given level that contains a group: the group itself,
    /// or its parent, or its parent's parent... Example: for the area
    /// "Léon" and the level "Region", the region "Brittany".
    /// </summary>
    /// <param name="groupId">A province's own group.</param>
    /// <param name="levelId">The level wanted.</param>
    /// <returns>The group, or null when there is none on that level (no parent there, or the level is below).</returns>
    public ProvinceGroup? GroupAtLevel(string groupId, string levelId)
    {
        ProvinceGroup? group = FindGroup(groupId);

        // At most one step per level, so the walk always ends.
        for (int steps = 0; group != null && steps <= Levels.Count; steps++)
        {
            if (group.LevelId == levelId)
            {
                return group;
            }

            group = group.ParentId == null ? null : FindGroup(group.ParentId);
        }

        return null;
    }

    private bool SameFamilyAs(AttributeDefinition other)
    {
        if (Levels.Count != other.Levels.Count || Groups.Count != other.Groups.Count || GroupsMayOverlap != other.GroupsMayOverlap)
        {
            return false;
        }

        for (int i = 0; i < Levels.Count; i++)
        {
            if (Levels[i].Id != other.Levels[i].Id || Levels[i].Name != other.Levels[i].Name
                || !ReferenceEquals(Levels[i].Extras, other.Levels[i].Extras))
            {
                return false;
            }
        }

        for (int i = 0; i < Groups.Count; i++)
        {
            if (!Groups[i].SameAs(other.Groups[i]))
            {
                return false;
            }
        }

        return true;
    }

    // The rules of the file header; throws when one is broken.
    private static void CheckFamily(Family family)
    {
        Dictionary<string, int> levelIndex = new Dictionary<string, int>(StringComparer.Ordinal);
        for (int i = 0; i < family.Levels.Count; i++)
        {
            if (!levelIndex.TryAdd(family.Levels[i].Id, i))
            {
                throw new ArgumentException("Two levels share the ID '" + family.Levels[i].Id + "'.");
            }
        }

        Dictionary<string, ProvinceGroup> groups = new Dictionary<string, ProvinceGroup>(StringComparer.Ordinal);
        foreach (ProvinceGroup group in family.Groups)
        {
            if (!levelIndex.ContainsKey(group.LevelId))
            {
                throw new ArgumentException("The group '" + group.Name + "' is on a level that does not exist.");
            }

            if (!groups.TryAdd(group.Id, group))
            {
                throw new ArgumentException("Two groups share the ID '" + group.Id + "'.");
            }
        }

        foreach (ProvinceGroup group in family.Groups)
        {
            if (group.ParentId == null)
            {
                continue;
            }

            bool parentFits = groups.TryGetValue(group.ParentId, out ProvinceGroup? parent)
                && levelIndex[parent.LevelId] == levelIndex[group.LevelId] + 1;
            if (!parentFits)
            {
                throw new ArgumentException("The group '" + group.Name + "' must lie in a group of the level just above its own.");
            }
        }

        CheckOtherParents(family, levelIndex, groups);
        CheckParentChanges(family, levelIndex, groups);
    }

    // The levels and groups together, as handed to the constructor.
    private sealed record Family(IReadOnlyList<GroupLevel> Levels, IReadOnlyList<ProvinceGroup> Groups, bool Overlapping = false)
    {
        public static readonly Family None = new Family(new GroupLevel[0], new ProvinceGroup[0]);
    }

    // This definition's levels, groups and overlap switch, for a copy.
    private Family SameFamily()
    {
        return new Family(Levels, Groups, GroupsMayOverlap);
    }
}
