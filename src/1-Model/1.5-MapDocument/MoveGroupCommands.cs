// MoveGroupCommands.cs
//
// WHAT: two commands on a group's DATED MOVES (format 1.10, ParentChange
// in subset 1.3), asked for by the project owner: "move one subgroup to
// another group, including through dates".
//   - MoveGroupUnderCommand: from a date on, a group lies in another
//     larger group of its family (or in none). Without a date, its first
//     larger group changes, as the side panel always did. Example: from
//     1204, the area Léon lies in Normandy instead of Brittany.
//   - CancelGroupMoveCommand: takes a dated move away again.
// A move at a date that gives back the larger group the group already had
// just before is not written (the history keeps only real changes).
//
// WHY TIME COMMANDS: a dated move belongs to the stored family, not to the
// family as seen at the date shown (TimedAttributes.WithEdit would keep
// the stored moves instead). Only the whole history holds it. Each is one
// undo step, through MapEditor.Execute.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Model.MapDocument;

/// <summary>
/// From a date on, puts a group in another larger group of its family (see the file header).
/// Example: <c>new MoveGroupUnderCommand(geo.Id, "gr-leon", "gr-normandy", "dt-1204")</c>.
/// </summary>
public sealed class MoveGroupUnderCommand : ITimeCommand
{
    private readonly string familyId;
    private readonly string groupId;
    private readonly string? parentId;
    private readonly string? dateId;

    /// <summary>Prepares the command.</summary>
    /// <param name="familyId">The group family's ID.</param>
    /// <param name="groupId">The group that moves.</param>
    /// <param name="parentId">The larger group it lies in from then on (on the level just above), or null for none.</param>
    /// <param name="dateId">The date it moves at, or null to change its first larger group (before every date).</param>
    public MoveGroupUnderCommand(string familyId, string groupId, string? parentId, string? dateId)
    {
        ArgumentNullException.ThrowIfNull(familyId);
        ArgumentNullException.ThrowIfNull(groupId);
        this.familyId = familyId;
        this.groupId = groupId;
        this.parentId = parentId;
        this.dateId = dateId;
    }

    /// <inheritdoc/>
    public string Name
    {
        get { return "Move group"; }
    }

    /// <inheritdoc/>
    public TimeEdit Apply(TimedAttributes history)
    {
        ArgumentNullException.ThrowIfNull(history);
        AttributeDefinition? family = history.Starting.Find(familyId);
        ProvinceGroup? group = family?.FindGroup(groupId);
        if (family == null || group == null)
        {
            return TimeEdit.Refused("This group no longer exists.");
        }

        HistoryDate? date = dateId == null ? null : history.Timeline.Find(dateId);
        if (dateId != null && date == null)
        {
            return TimeEdit.Refused("This date no longer exists.");
        }

        ProvinceGroup moved = date == null ? group.WithParent(parentId) : MovedAt(group, date, DateOrders.Of(history.Timeline));
        return GroupMoves.Store(history, family, moved);
    }

    // The group with a move at the date: replaces a move already there,
    // or none is written when it gives back the larger groups of just
    // before. In an overlapping family, the other larger groups of just
    // before stay (as for a move without a date, ProvinceGroup.WithParent).
    private ProvinceGroup MovedAt(ProvinceGroup group, HistoryDate date, IReadOnlyDictionary<string, double> orders)
    {
        List<ParentChange> changes = new List<ParentChange>(group.ParentChanges);
        changes.RemoveAll(change => change.DateId == date.Id);
        ProvinceGroup without = group.WithParentChanges(changes);
        ParentChange? before = AttributeDefinition.ChangeInEffect(without, orders, date.Order);
        string? parentBefore = before == null ? group.ParentId : before.ParentId;
        List<string> othersBefore = new List<string>(before == null ? group.OtherParentIds : before.OtherParentIds);
        List<string> others = new List<string>();
        if (parentId != null)
        {
            others.AddRange(othersBefore);
            others.Remove(parentId);
        }

        if (parentBefore != parentId || !ParentChange.SameIds(othersBefore, others))
        {
            changes.Add(new ParentChange(date.Id, parentId, others));
            changes.Sort((first, second) => orders[first.DateId].CompareTo(orders[second.DateId]));
        }

        return group.WithParentChanges(changes);
    }
}

/// <summary>
/// Takes one dated move of a group away (see the file header).
/// Example: <c>new CancelGroupMoveCommand(geo.Id, "gr-leon", "dt-1204")</c>.
/// </summary>
public sealed class CancelGroupMoveCommand : ITimeCommand
{
    private readonly string familyId;
    private readonly string groupId;
    private readonly string dateId;

    /// <summary>Prepares the command.</summary>
    /// <param name="familyId">The group family's ID.</param>
    /// <param name="groupId">The group.</param>
    /// <param name="dateId">The date of the move to take away.</param>
    public CancelGroupMoveCommand(string familyId, string groupId, string dateId)
    {
        ArgumentNullException.ThrowIfNull(familyId);
        ArgumentNullException.ThrowIfNull(groupId);
        ArgumentNullException.ThrowIfNull(dateId);
        this.familyId = familyId;
        this.groupId = groupId;
        this.dateId = dateId;
    }

    /// <inheritdoc/>
    public string Name
    {
        get { return "Cancel group move"; }
    }

    /// <inheritdoc/>
    public TimeEdit Apply(TimedAttributes history)
    {
        ArgumentNullException.ThrowIfNull(history);
        AttributeDefinition? family = history.Starting.Find(familyId);
        ProvinceGroup? group = family?.FindGroup(groupId);
        if (family == null || group == null)
        {
            return TimeEdit.Refused("This group no longer exists.");
        }

        List<ParentChange> changes = new List<ParentChange>(group.ParentChanges);
        if (changes.RemoveAll(change => change.DateId == dateId) == 0)
        {
            return TimeEdit.Refused("This group does not move at that date.");
        }

        return GroupMoves.Store(history, family, group.WithParentChanges(changes));
    }
}

/// <summary>Helpers shared by the group move commands.</summary>
internal static class GroupMoves
{
    /// <summary>Stores a changed group in its family, or says why it cannot be.</summary>
    /// <param name="history">The history.</param>
    /// <param name="family">The family as stored.</param>
    /// <param name="changed">The changed group (same ID).</param>
    /// <returns>The new history, or a refusal.</returns>
    public static TimeEdit Store(TimedAttributes history, AttributeDefinition family, ProvinceGroup changed)
    {
        List<ProvinceGroup> groups = new List<ProvinceGroup>();
        foreach (ProvinceGroup group in family.Groups)
        {
            groups.Add(group.Id == changed.Id ? changed : group);
        }

        try
        {
            AttributeDefinition result = family.WithFamily(family.Levels, groups);
            if (result.SameAs(family))
            {
                // Refused rather than done: an empty step would sit in the undo list.
                return TimeEdit.Refused("Nothing changes: the group already lies there at that date.");
            }

            return TimeEdit.Done(history.WithStoredAttribute(result));
        }
        catch (ArgumentException broken)
        {
            // For example a larger group that is not on the level just above.
            return TimeEdit.Refused(broken.Message);
        }
    }
}

/// <summary>Each date's ordering number, by date ID.</summary>
internal static class DateOrders
{
    /// <summary>The numbers of a timeline's dates.</summary>
    /// <param name="timeline">The dates.</param>
    /// <returns>A new dictionary, date ID to number.</returns>
    public static Dictionary<string, double> Of(Timeline timeline)
    {
        Dictionary<string, double> orders = new Dictionary<string, double>(StringComparer.Ordinal);
        foreach (HistoryDate date in timeline.Dates)
        {
            orders[date.Id] = date.Order;
        }

        return orders;
    }
}
