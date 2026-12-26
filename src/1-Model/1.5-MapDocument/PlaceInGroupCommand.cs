// PlaceInGroupCommand.cs
//
// WHAT: the command "put these provinces in this group" (step 7 part B),
// for one level of a group family, for example: put the selected provinces
// in the region "Brittany". It can also create the group first ("New group"),
// in the same undo step, or take the provinces out of that level ("none").
//
// THE RULES, for each province (levels counted from the smallest; "own
// group" = the smallest group the province is in):
//   1. No group yet, or its own group is on the chosen level: the chosen
//      group becomes its own group.
//   2. Its own group is ABOVE the chosen level (the province is directly in
//      the region "Brittany" and an area is chosen): the chosen group becomes
//      its own group, and must lie in the old one, so the province keeps its
//      larger group. An area without a region is put into the province's
//      region; an area in a region of its own is allowed when the old group
//      was just above (the user picked it: the province moves with it);
//      otherwise the command refuses and says what to do first.
//   3. Its own group is BELOW the chosen level (it is in the area "Léon"
//      and a region is chosen): then it is "Léon" (or the group containing
//      it just below the chosen level) that goes into the chosen group, with
//      all its provinces, since one province cannot be in another region
//      than the rest of its area. If that in-between group does not exist,
//      the command refuses. MovedGroups names the groups moved like this.
//   "None" (no group): the province leaves the chosen level only. Its own
//   group on that level is replaced by that group's parent; a group below
//   leaves its group of that level; above it, nothing changes.
// CITIES (step 10c): when the map's cities are handed over, the IDs may
// also be cities: a city is placed in groups exactly like a province (the
// project owner asked cities to behave like provinces).
// LAST USED (0.18.0): when the command changes something, the chosen
// group's "last used" counter goes up, in the same undo step, so the lists
// can show recently used groups first. Painting provinces that are already
// in the group changes nothing, and so does not count as a use.
// Before anything, provinces whose own groups lie in DIFFERENT groups just
// above, given a group with no parent yet, are refused: otherwise the order
// of clicks would decide which larger group they all end up in.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.MapDocument;

/// <summary>
/// Puts provinces in a group of one level (see the file header).
/// Example: <c>new PlaceInGroupCommand(family.Id, selected, regionLevel.Id, brittany.Id)</c>.
/// </summary>
public sealed partial class PlaceInGroupCommand : IAttributeCommand
{
    private readonly string familyId;
    private readonly List<string> provinceIds;
    private readonly string levelId;
    private readonly string? groupId;
    private readonly ProvinceGroup? newGroup;
    private readonly MapFeatures? features;

    /// <summary>Prepares the command.</summary>
    /// <param name="familyId">The group family (an attribute of kind Groups).</param>
    /// <param name="provinceIds">The provinces, at least one.</param>
    /// <param name="levelId">The level the group is on.</param>
    /// <param name="groupId">The group, or null to take the provinces out of that level ("none" in the file header).</param>
    /// <param name="newGroup">A group to create first (its ID must be <paramref name="groupId"/>), or null.</param>
    /// <param name="features">The map's rivers and cities as they are now, so city IDs are accepted; null: provinces only.</param>
    public PlaceInGroupCommand(string familyId, IEnumerable<string> provinceIds, string levelId, string? groupId,
        ProvinceGroup? newGroup = null, MapFeatures? features = null)
    {
        ArgumentNullException.ThrowIfNull(familyId);
        ArgumentNullException.ThrowIfNull(provinceIds);
        ArgumentNullException.ThrowIfNull(levelId);
        this.familyId = familyId;
        this.provinceIds = new List<string>(provinceIds);
        this.levelId = levelId;
        this.groupId = groupId;
        this.newGroup = newGroup;
        this.features = features;
        if (this.provinceIds.Count == 0)
        {
            throw new ArgumentException("Give at least one province or city.", nameof(provinceIds));
        }

        if (newGroup != null && (newGroup.Id != groupId || newGroup.LevelId != levelId))
        {
            throw new ArgumentException("The new group must be the chosen group, on the chosen level.", nameof(newGroup));
        }
    }

    /// <inheritdoc/>
    public string Name
    {
        get
        {
            if (newGroup != null)
            {
                return "New group";
            }

            if (groupId == null)
            {
                return "Leave group";
            }

            return "Place in group";
        }
    }

    /// <summary>The names of the groups moved whole by the last <see cref="Apply"/> (rule 3), to tell the user.</summary>
    public List<string> MovedGroups { get; } = new List<string>();

    /// <inheritdoc/>
    public AttributeEdit Apply(AttributeBook book, ProvinceMap map)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(map);
        MovedGroups.Clear();
        AttributeDefinition? family = book.Find(familyId);
        if (family == null || family.Kind != AttributeKind.Groups)
        {
            return AttributeEdit.Refused("These nested groups no longer exist.");
        }

        int level = family.LevelIndex(levelId);
        if (level < 0)
        {
            return AttributeEdit.Refused("This level no longer exists.");
        }

        if (newGroup != null)
        {
            if (family.FindGroup(newGroup.Id) != null)
            {
                return AttributeEdit.Refused("A group with this ID already exists.");
            }

            family = family.WithFamily(family.Levels, Added(family.Groups, newGroup));
        }

        if (groupId != null && family.FindGroup(groupId) == null)
        {
            return AttributeEdit.Refused("This group no longer exists.");
        }

        foreach (string provinceId in provinceIds)
        {
            if (!map.HasProvince(provinceId) && features?.FindCity(provinceId) == null)
            {
                return AttributeEdit.Refused("A selected province or city no longer exists.");
            }
        }

        string? refusal = CheckOneLargerGroup(family, book, level);
        if (refusal != null)
        {
            return AttributeEdit.Refused(refusal);
        }

        return PlaceAll(family, book, level);
    }

    private AttributeEdit PlaceAll(AttributeDefinition family, AttributeBook book, int level)
    {
        List<ProvinceGroup> groups = new List<ProvinceGroup>(family.Groups);
        Dictionary<string, AttributeValue?> newValues = new Dictionary<string, AttributeValue?>(StringComparer.Ordinal);
        foreach (string provinceId in provinceIds)
        {
            AttributeValue? value = book.ValueOf(familyId, provinceId);
            ProvinceGroup? own = value == null ? null : Find(groups, value.ChoiceId!);
            string? refusal = groupId == null
                ? LeaveOne(family, groups, level, own, provinceId, newValues)
                : PlaceOne(family, groups, level, own, provinceId, newValues);
            if (refusal != null)
            {
                return AttributeEdit.Refused(refusal);
            }
        }

        if (groupId != null && ChangesSomething(family, book, groups, newValues))
        {
            int chosen = groups.FindIndex(group => group.Id == groupId);
            groups[chosen] = groups[chosen].WithLastUsed(family.NextLastUsed());
        }

        AttributeBook result = book.WithChangedAttribute(family.WithFamily(family.Levels, groups));
        foreach (KeyValuePair<string, AttributeValue?> entry in newValues)
        {
            result = result.WithValue(familyId, entry.Key, entry.Value);
        }

        return AttributeEdit.Done(result);
    }

    // True when the placing changes a province's value or a group's parent,
    // or creates the group (the groups list then differs from the family's).
    private bool ChangesSomething(AttributeDefinition family, AttributeBook book, List<ProvinceGroup> groups,
        Dictionary<string, AttributeValue?> newValues)
    {
        foreach (KeyValuePair<string, AttributeValue?> entry in newValues)
        {
            if (!Equals(book.ValueOf(familyId, entry.Key), entry.Value))
            {
                return true;
            }
        }

        if (newGroup != null || groups.Count != family.Groups.Count)
        {
            return true;
        }

        for (int i = 0; i < groups.Count; i++)
        {
            if (!ReferenceEquals(groups[i], family.Groups[i]))
            {
                return true;
            }
        }

        return false;
    }
}
