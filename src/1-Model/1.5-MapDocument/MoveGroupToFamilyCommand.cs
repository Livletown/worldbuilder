// MoveGroupToFamilyCommand.cs
//
// WHAT: the command "move a group, with its smaller groups, into another
// family, from a date on" (the project owner's request after 0.18.0, his
// choice "Both" on 6 December 2026). Example: from 1204, the county of
// Léon and its parishes leave the family "Geography" and join the family
// "Church", inside the diocese of Quimper.
//
// HOW (in this order):
//   1. the group and every group inside it (through main larger groups,
//      as the family is at the date: GroupCopies.cs) are COPIED into the other family, with new IDs, the
//      same names, colours, tags and stars. The group lands on the level
//      chosen; each smaller group lands as many levels lower as it was.
//      When the other family has fewer levels below, the smallest groups
//      are not copied: their provinces go to the nearest copied group.
//   2. the provinces' values move: from the date on, a province of the
//      moved groups has no value in the old family and the copy's value
//      in the new one (a value it had there is replaced: OverwrittenCount
//      says how many). A later dated change that puts a province into a
//      moved group is moved too; one that takes it out of them gives it
//      back the value it had in the new family before the move, if any.
//   3. without a date ("from the start"), the old groups are then empty at
//      every date, so they are removed from the old family (other groups'
//      links to them are dropped). With a date, they stay: they still hold
//      the provinces before it.
// Known limits: dated moves of the copied groups are not copied, and a
// group that joins the moved group after the date stays in the old family.
//
// WHY COPIES: a group belongs to one family; families are independent
// (GroupFamily.cs). Copying keeps the old family's history before the date
// intact, so going back in time still shows the group where it was.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Model.MapDocument;

/// <summary>
/// Moves a group and its smaller groups into another family from a date on (see the file header).
/// Example: <c>new MoveGroupToFamilyCommand(geo.Id, "gr-leon", church.Id, "lv-county", "gr-quimper", "dt-1204")</c>.
/// </summary>
public sealed class MoveGroupToFamilyCommand : ITimeCommand
{
    private readonly string sourceId;
    private readonly string groupId;
    private readonly string targetId;
    private readonly string targetLevelId;
    private readonly string? targetParentId;
    private readonly string? dateId;

    /// <summary>Prepares the command.</summary>
    /// <param name="sourceId">The family the group is in.</param>
    /// <param name="groupId">The group that moves.</param>
    /// <param name="targetId">The other family.</param>
    /// <param name="targetLevelId">The level of the other family the group lands on.</param>
    /// <param name="targetParentId">The larger group it lies in there (on the level just above), or null for none.</param>
    /// <param name="dateId">The date it moves at, or null for "from the start" (the old groups are removed).</param>
    public MoveGroupToFamilyCommand(string sourceId, string groupId, string targetId, string targetLevelId,
        string? targetParentId, string? dateId)
    {
        ArgumentNullException.ThrowIfNull(sourceId);
        ArgumentNullException.ThrowIfNull(groupId);
        ArgumentNullException.ThrowIfNull(targetId);
        ArgumentNullException.ThrowIfNull(targetLevelId);
        this.sourceId = sourceId;
        this.groupId = groupId;
        this.targetId = targetId;
        this.targetLevelId = targetLevelId;
        this.targetParentId = targetParentId;
        this.dateId = dateId;
    }

    /// <inheritdoc/>
    public string Name
    {
        get { return "Move group to another family"; }
    }

    // Unlike most commands, this one remembers what its last run did, so
    // the side panel can say it and tests can check it. Running it again
    // (redo does not: it reuses the stored history) would replace them.

    /// <summary>The IDs of the copies made by the last run: original group ID to copy ID (for tests and messages).</summary>
    public IReadOnlyDictionary<string, string> CopyOf { get; private set; } = new Dictionary<string, string>();

    /// <summary>How many provinces had a value in the new family that the last run replaced at the date.</summary>
    public int OverwrittenCount { get; private set; }

    /// <inheritdoc/>
    public TimeEdit Apply(TimedAttributes history)
    {
        ArgumentNullException.ThrowIfNull(history);
        AttributeDefinition? source = history.Starting.Find(sourceId);
        AttributeDefinition? target = history.Starting.Find(targetId);
        string? refusal = FindRefusal(history, source, target);
        if (refusal != null)
        {
            return TimeEdit.Refused(refusal);
        }

        // The family as it is at the date: dated moves decide which groups are inside.
        AttributeDefinition sourceThen = history.StateAt(dateId).Find(sourceId)!;
        GroupCopies copies = GroupCopies.Make(sourceThen, groupId, target!, targetLevelId, targetParentId);
        OverwrittenCount = 0;
        CopyOf = copies.CopyOf;
        try
        {
            List<ProvinceGroup> targetGroups = new List<ProvinceGroup>(target!.Groups);
            targetGroups.AddRange(copies.Made);
            TimedAttributes result = history.WithStoredAttribute(target.WithFamily(target.Levels, targetGroups));
            result = MoveValues(history, result, copies);
            if (dateId == null)
            {
                result = WithoutOldGroups(result, copies);
            }

            return TimeEdit.Done(result);
        }
        catch (ArgumentException broken)
        {
            return TimeEdit.Refused(broken.Message);
        }
    }

    // Why the command cannot run, or null when it can.
    private string? FindRefusal(TimedAttributes history, AttributeDefinition? source, AttributeDefinition? target)
    {
        if (source == null || source.FindGroup(groupId) == null)
        {
            return "This group no longer exists.";
        }

        if (target == null || target.Kind != AttributeKind.Groups)
        {
            return "Choose another group family.";
        }

        if (target.Id == source.Id)
        {
            return "The group is already in this family: use \"Under another larger group\" instead.";
        }

        int level = target.LevelIndex(targetLevelId);
        if (level < 0)
        {
            return "Choose a level of the other family.";
        }

        ProvinceGroup? parent = targetParentId == null ? null : target.FindGroup(targetParentId);
        if (targetParentId != null && (parent == null || target.LevelIndex(parent.LevelId) != level + 1))
        {
            return "The larger group must be on the level just above the chosen one.";
        }

        if (dateId != null && history.Timeline.Find(dateId) == null)
        {
            return "This date no longer exists.";
        }

        return null;
    }

    // Step 2 of the file header, date by date: the first date (or the
    // starting values), then each later date where the old family changes.
    private TimedAttributes MoveValues(TimedAttributes original, TimedAttributes result, GroupCopies copies)
    {
        HistoryDate? first = dateId == null ? null : original.Timeline.Find(dateId);
        List<HistoryDate> later = new List<HistoryDate>();
        HashSet<string> changeDates = ChangeDates(original);
        foreach (HistoryDate date in original.Timeline.Dates)
        {
            bool after = first == null || date.Order > first.Order;
            if (after && changeDates.Contains(date.Id))
            {
                later.Add(date);
            }
        }

        result = MoveValuesAt(original, result, copies, first?.Id, null, true);
        foreach (HistoryDate date in later)
        {
            result = MoveValuesAt(original, result, copies, date.Id, date.Id, false);
        }

        return result;
    }

    // The dates where some province's value in the old family changes.
    private HashSet<string> ChangeDates(TimedAttributes original)
    {
        HashSet<string> dates = new HashSet<string>(StringComparer.Ordinal);
        foreach (KeyValuePair<string, ImmutableList<ValueChange>> entry in original.Log.ChangesOf(sourceId))
        {
            foreach (ValueChange change in entry.Value)
            {
                dates.Add(change.DateId);
            }
        }

        return dates;
    }

    // One date: every province (onlyChangedAt null) or only those whose old
    // value changes at that date. A province in a moved group: no value in
    // the old family, the copy's in the new one. A province that leaves
    // the moved groups gets back its value of the original history there.
    private TimedAttributes MoveValuesAt(TimedAttributes original, TimedAttributes result, GroupCopies copies,
        string? dateId, string? onlyChangedAt, bool countOverwritten)
    {
        AttributeBook originalThen = original.StateAt(dateId);
        IReadOnlyDictionary<string, AttributeValue> oldValues = originalThen.ValuesOf(sourceId);
        IReadOnlyDictionary<string, AttributeValue> originalTarget = originalThen.ValuesOf(targetId);
        AttributeBook before = result.StateAt(dateId);
        IReadOnlyDictionary<string, AttributeValue> newValues = before.ValuesOf(targetId);
        List<KeyValuePair<string, AttributeValue?>> sourceEdits = new List<KeyValuePair<string, AttributeValue?>>();
        List<KeyValuePair<string, AttributeValue?>> targetEdits = new List<KeyValuePair<string, AttributeValue?>>();
        foreach (string provinceId in ProvincesToLookAt(original, oldValues, onlyChangedAt))
        {
            oldValues.TryGetValue(provinceId, out AttributeValue? oldValue);
            string? oldGroup = oldValue?.ChoiceId;
            if (oldGroup != null && copies.CopyOf.TryGetValue(oldGroup, out string? copyId))
            {
                if (countOverwritten && newValues.ContainsKey(provinceId))
                {
                    OverwrittenCount++;
                }

                sourceEdits.Add(new KeyValuePair<string, AttributeValue?>(provinceId, null));
                targetEdits.Add(new KeyValuePair<string, AttributeValue?>(provinceId, AttributeValue.FromGroup(copyId)));
            }
            else if (newValues.TryGetValue(provinceId, out AttributeValue? newValue) && copies.IsCopy(newValue.ChoiceId))
            {
                originalTarget.TryGetValue(provinceId, out AttributeValue? wasThere);
                targetEdits.Add(new KeyValuePair<string, AttributeValue?>(provinceId, wasThere));
            }
        }

        AttributeBook after = before.WithValues(sourceId, sourceEdits).WithValues(targetId, targetEdits);
        return result.WithEdit(before, after, dateId);
    }

    // Every province with an old value, or only those changed at a date.
    private IEnumerable<string> ProvincesToLookAt(TimedAttributes original, IReadOnlyDictionary<string, AttributeValue> oldValues,
        string? onlyChangedAt)
    {
        if (onlyChangedAt == null)
        {
            return new List<string>(oldValues.Keys);
        }

        List<string> changed = new List<string>();
        foreach (KeyValuePair<string, ImmutableList<ValueChange>> entry in original.Log.ChangesOf(sourceId))
        {
            if (entry.Value.Exists(change => change.DateId == onlyChangedAt))
            {
                changed.Add(entry.Key);
            }
        }

        return changed;
    }

    // Step 3 of the file header: the old groups, empty at every date, go;
    // other groups' links to them (other larger groups, dated moves) too.
    private TimedAttributes WithoutOldGroups(TimedAttributes result, GroupCopies copies)
    {
        AttributeDefinition source = result.Starting.Find(sourceId)!;
        List<ProvinceGroup> kept = new List<ProvinceGroup>();
        foreach (ProvinceGroup group in source.Groups)
        {
            if (!copies.CopyOf.ContainsKey(group.Id))
            {
                kept.Add(WithoutLinksTo(group, copies));
            }
        }

        return result.WithStoredAttribute(source.WithFamily(source.Levels, kept));
    }

    // A group without its links to removed groups.
    private static ProvinceGroup WithoutLinksTo(ProvinceGroup group, GroupCopies copies)
    {
        List<string> others = new List<string>(group.OtherParentIds);
        others.RemoveAll(id => copies.CopyOf.ContainsKey(id));
        List<ParentChange> changes = new List<ParentChange>();
        foreach (ParentChange change in group.ParentChanges)
        {
            if (change.ParentId == null || !copies.CopyOf.ContainsKey(change.ParentId))
            {
                List<string> changeOthers = new List<string>(change.OtherParentIds);
                changeOthers.RemoveAll(id => copies.CopyOf.ContainsKey(id));
                changes.Add(change.WithParents(change.ParentId, changeOthers));
            }
        }

        return group.WithParents(group.ParentId, others).WithParentChanges(changes);
    }
}
