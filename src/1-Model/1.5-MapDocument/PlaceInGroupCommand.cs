// PlaceInGroupCommand.cs
//
// WHAT: the command "put these provinces in this group" (step 7 part B),
// for one level of a group family, for example: put the selected provinces
// in the region "Brittany". It can also create the group first ("New group"),
// in the same undo step.
//
// THE RULE, for each province (levels counted from the smallest):
//   1. The province has no group yet, or its own group is on the chosen
//      level or above: the chosen group becomes its own group (none: it
//      leaves the family). If its old group was on the level just above
//      and the chosen group has no parent yet, the chosen group goes into
//      the old one, so the province stays in its larger group.
//   2. Its own group is BELOW the chosen level (it is in the area "Léon"
//      and a region is chosen): then it is "Léon" (or the group that
//      contains it just below the chosen level) that goes into the chosen
//      group, with all its provinces. Groups nest, so one province cannot
//      be in another region than the rest of its area.
//   3. If that in-between group does not exist (Léon is in no group on the
//      level between), the command refuses and says what to do first.
// This keeps the family's rule: each group in at most one group above.

using System;
using System.Collections.Generic;
using FantasyMap.Model.Attributes;
using FantasyMap.Model.Geometry;

namespace FantasyMap.Model.MapDocument;

/// <summary>
/// Puts provinces in a group of one level (see the file header).
/// Example: <c>new PlaceInGroupCommand(family.Id, selected, regionLevel.Id, brittany.Id)</c>.
/// </summary>
public sealed class PlaceInGroupCommand : IAttributeCommand
{
    private readonly string familyId;
    private readonly List<string> provinceIds;
    private readonly string levelId;
    private readonly string? groupId;
    private readonly ProvinceGroup? newGroup;

    /// <summary>Prepares the command.</summary>
    /// <param name="familyId">The group family (an attribute of kind Groups).</param>
    /// <param name="provinceIds">The provinces, at least one.</param>
    /// <param name="levelId">The level the group is on.</param>
    /// <param name="groupId">The group, or null to take the provinces out of every group of that level.</param>
    /// <param name="newGroup">A group to create first (its ID must be <paramref name="groupId"/>), or null.</param>
    public PlaceInGroupCommand(string familyId, IEnumerable<string> provinceIds, string levelId, string? groupId, ProvinceGroup? newGroup = null)
    {
        ArgumentNullException.ThrowIfNull(familyId);
        ArgumentNullException.ThrowIfNull(provinceIds);
        ArgumentNullException.ThrowIfNull(levelId);
        this.familyId = familyId;
        this.provinceIds = new List<string>(provinceIds);
        this.levelId = levelId;
        this.groupId = groupId;
        this.newGroup = newGroup;
        if (this.provinceIds.Count == 0)
        {
            throw new ArgumentException("Give at least one province.", nameof(provinceIds));
        }

        if (newGroup != null && (newGroup.Id != groupId || newGroup.LevelId != levelId))
        {
            throw new ArgumentException("The new group must be the chosen group, on the chosen level.", nameof(newGroup));
        }
    }

    /// <inheritdoc/>
    public string Name
    {
        get { return newGroup != null ? "New group" : groupId == null ? "Leave group" : "Place in group"; }
    }

    /// <inheritdoc/>
    public AttributeEdit Apply(AttributeBook book, ProvinceMap map)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(map);
        AttributeDefinition? family = book.Find(familyId);
        if (family == null || family.Kind != AttributeKind.Groups)
        {
            return AttributeEdit.Refused("This group family no longer exists.");
        }

        int level = family.LevelIndex(levelId);
        if (level < 0)
        {
            return AttributeEdit.Refused("This level no longer exists.");
        }

        if (newGroup != null)
        {
            family = family.WithFamily(family.Levels, Added(family.Groups, newGroup));
        }

        if (groupId != null && family.FindGroup(groupId) == null)
        {
            return AttributeEdit.Refused("This group no longer exists.");
        }

        List<ProvinceGroup> groups = new List<ProvinceGroup>(family.Groups);
        Dictionary<string, AttributeValue?> newValues = new Dictionary<string, AttributeValue?>(StringComparer.Ordinal);
        foreach (string provinceId in provinceIds)
        {
            if (!map.HasProvince(provinceId))
            {
                return AttributeEdit.Refused("A selected province no longer exists.");
            }

            string? refusal = PlaceOne(family, groups, level, book.ValueOf(familyId, provinceId), provinceId, newValues);
            if (refusal != null)
            {
                return AttributeEdit.Refused(refusal);
            }
        }

        AttributeBook result = book.WithChangedAttribute(family.WithFamily(family.Levels, groups));
        foreach (KeyValuePair<string, AttributeValue?> entry in newValues)
        {
            result = result.WithValue(familyId, entry.Key, entry.Value);
        }

        return AttributeEdit.Done(result);
    }

    // Rules 1 to 3 of the file header for one province. Changes go into
    // "groups" (a parent set) or "newValues" (the province's own group).
    private string? PlaceOne(AttributeDefinition family, List<ProvinceGroup> groups, int level, AttributeValue? value,
        string provinceId, Dictionary<string, AttributeValue?> newValues)
    {
        ProvinceGroup? own = value == null ? null : Find(groups, value.ChoiceId!);
        int ownLevel = own == null ? -1 : family.LevelIndex(own.LevelId);
        if (own == null || ownLevel >= level)
        {
            newValues[provinceId] = groupId == null ? null : AttributeValue.FromGroup(groupId);
            if (own != null && groupId != null && ownLevel == level + 1)
            {
                SetParentIfNone(groups, groupId, own.Id);
            }

            return null;
        }

        // Rule 2: find the group just below the chosen level that contains the province.
        ProvinceGroup? below = own;
        while (below != null && family.LevelIndex(below.LevelId) < level - 1)
        {
            below = below.ParentId == null ? null : Find(groups, below.ParentId);
        }

        if (below == null)
        {
            string between = family.Levels[level - 1].Name;
            return "'" + own.Name + "' is in no " + (between.Length > 0 ? between : "group of the level below") + " yet: place it in one first.";
        }

        int index = groups.IndexOf(below);
        groups[index] = below.WithParent(groupId);
        return null;
    }

    private static void SetParentIfNone(List<ProvinceGroup> groups, string childId, string parentId)
    {
        ProvinceGroup child = Find(groups, childId)!;
        if (child.ParentId == null)
        {
            groups[groups.IndexOf(child)] = child.WithParent(parentId);
        }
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
