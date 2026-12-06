// AttributeDefinitionOverlap.cs
//
// WHAT: the part of AttributeDefinition ("partial class") for OVERLAPPING
// group families (format 1.10, GroupFamily.cs explains why): the switch,
// the question "which groups of this level hold this group?", and the
// checks.
//
// THE CHECKS: when GroupsMayOverlap is on, a group may also have other
// parents, each on the level just above, none repeated and none equal to
// the main parent, and only beside a main parent. With the switch off,
// other parents are refused. A province is then in SEVERAL groups of a
// larger level (GroupsAtLevel), the main line first.
//
// WHY A SEPARATE FILE: AttributeDefinitionGroups.cs stays under the
// 300-line limit.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Attributes;

/// <summary>Overlapping group families (see the file header).</summary>
public sealed partial class AttributeDefinition
{
    /// <summary>A copy of a group family with the overlap switch on or off (format 1.10).</summary>
    /// <param name="overlapping">True to let groups lie in several larger groups.</param>
    /// <param name="groups">The groups (switching off needs groups without other parents).</param>
    /// <returns>The copy.</returns>
    /// <exception cref="ArgumentException">When switched off while a group still has other parents.</exception>
    public AttributeDefinition WithOverlap(bool overlapping, IEnumerable<ProvinceGroup> groups)
    {
        RequireKind(AttributeKind.Groups);
        return CarryLabelsTo(MakeGroups(Id, Name, Levels, groups, Extras, overlapping));
    }

    /// <summary>
    /// Every group of a level that contains a group, through all its parents
    /// (format 1.10). Without overlaps, the same single group as
    /// <see cref="GroupAtLevel"/>. The main line comes first, so the first
    /// group is always the one an older app would show.
    /// </summary>
    /// <param name="groupId">A province's own group.</param>
    /// <param name="levelId">The level wanted.</param>
    /// <returns>A new list, empty when there is none on that level.</returns>
    public List<ProvinceGroup> GroupsAtLevel(string groupId, string levelId)
    {
        List<ProvinceGroup> found = new List<ProvinceGroup>();
        ProvinceGroup? start = FindGroup(groupId);
        if (start == null)
        {
            return found;
        }

        // Level by level upwards: "current" holds the groups of one level.
        HashSet<string> taken = new HashSet<string>(StringComparer.Ordinal);
        List<ProvinceGroup> current = new List<ProvinceGroup> { start };
        for (int steps = 0; current.Count > 0 && steps <= Levels.Count; steps++)
        {
            if (current[0].LevelId == levelId)
            {
                return current;
            }

            List<ProvinceGroup> above = new List<ProvinceGroup>();
            foreach (ProvinceGroup group in current)
            {
                foreach (string parentId in group.AllParentIds())
                {
                    ProvinceGroup? parent = FindGroup(parentId);
                    if (parent != null && taken.Add(parent.Id))
                    {
                        above.Add(parent);
                    }
                }
            }

            current = above;
        }

        return found;
    }

    // The overlap rules of the file header (format 1.10).
    private static void CheckOtherParents(Family family, Dictionary<string, int> levelIndex, Dictionary<string, ProvinceGroup> groups)
    {
        foreach (ProvinceGroup group in family.Groups)
        {
            if (group.OtherParentIds.Count == 0)
            {
                continue;
            }

            if (!family.Overlapping)
            {
                throw new ArgumentException("The group '" + group.Name + "' lies in several larger groups, but this family does not allow overlaps.");
            }

            if (group.ParentId == null)
            {
                throw new ArgumentException("The group '" + group.Name + "' has other larger groups but no main one.");
            }

            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal) { group.ParentId };
            foreach (string otherId in group.OtherParentIds)
            {
                bool fits = seen.Add(otherId) && groups.TryGetValue(otherId, out ProvinceGroup? other)
                    && levelIndex[other.LevelId] == levelIndex[group.LevelId] + 1;
                if (!fits)
                {
                    throw new ArgumentException("The group '" + group.Name + "': each larger group must be on the level just above, and named once.");
                }
            }
        }
    }
}
