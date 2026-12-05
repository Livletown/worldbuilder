// ChangeLog.cs
//
// WHAT: every dated change of every province, for every attribute (step 9):
// for each attribute and each province, a short list of ValueChange
// ("from date X on, the value is V"). Example: province "Léon", attribute
// "Owner": from 1066 Realm of Ash, from 1204 Realm of Oak.
//
// WHAT IT DOES NOT HOLD: the values the map has before any date (the
// "starting values"); those stay in the attribute book (subset 1.3), so the
// whole app built in steps 7 and 8 keeps working with them. TimedAttributes
// (TimedAttributes.cs) puts the two together.
//
// WHY IT IS NEVER CHANGED ("immutable"): like the attribute book, every
// change gives a new log that shares almost all its memory with the old
// one, so undo keeps the old log and puts it back.
//
// WHY A PROVINCE'S LIST IS NOT SORTED: a date's number can be changed
// later, which would change the order of every list. Lists are short (a
// province changes owner a few times), so the order is worked out when it
// is needed, from the timeline (see TimedAttributes.LatestChange).

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using Worldbuilder.Model.Attributes;

namespace Worldbuilder.Model.Time;

/// <summary>
/// The dated changes of all provinces (see the file header).
/// Example: <c>ChangeLog.Empty.WithChange("at-owner", "pv-1", new ValueChange("dt-1066", AttributeValue.FromChoice("ch-ash")))</c>.
/// </summary>
public sealed class ChangeLog
{
    /// <summary>A log with no change.</summary>
    public static readonly ChangeLog Empty = new ChangeLog(
        ImmutableDictionary.Create<string, ImmutableDictionary<string, ImmutableList<ValueChange>>>(StringComparer.Ordinal));

    // Attribute ID -> (province ID -> its changes). Empty lists and empty
    // tables are never kept, so "has an entry" means "has a change".
    private readonly ImmutableDictionary<string, ImmutableDictionary<string, ImmutableList<ValueChange>>> changes;

    private ChangeLog(ImmutableDictionary<string, ImmutableDictionary<string, ImmutableList<ValueChange>>> changes)
    {
        this.changes = changes;
    }

    /// <summary>The IDs of the attributes that have at least one change.</summary>
    public IEnumerable<string> AttributeIds
    {
        get { return changes.Keys; }
    }

    /// <summary>True when there is no change at all.</summary>
    public bool IsEmpty
    {
        get { return changes.IsEmpty; }
    }

    /// <summary>The changes of every province for one attribute.</summary>
    /// <param name="attributeId">The attribute's ID.</param>
    /// <returns>Province ID to its changes (empty when none).</returns>
    public IReadOnlyDictionary<string, ImmutableList<ValueChange>> ChangesOf(string attributeId)
    {
        if (changes.TryGetValue(attributeId, out ImmutableDictionary<string, ImmutableList<ValueChange>>? table))
        {
            return table;
        }

        return ImmutableDictionary<string, ImmutableList<ValueChange>>.Empty;
    }

    /// <summary>One province's changes for one attribute, in no particular order.</summary>
    /// <param name="attributeId">The attribute's ID.</param>
    /// <param name="provinceId">The province's ID.</param>
    /// <returns>The changes (empty when none).</returns>
    public IReadOnlyList<ValueChange> ChangesOf(string attributeId, string provinceId)
    {
        if (changes.TryGetValue(attributeId, out ImmutableDictionary<string, ImmutableList<ValueChange>>? table)
            && table.TryGetValue(provinceId, out ImmutableList<ValueChange>? list))
        {
            return list;
        }

        return ImmutableList<ValueChange>.Empty;
    }

    /// <summary>The change at one date, if any.</summary>
    /// <param name="attributeId">The attribute's ID.</param>
    /// <param name="provinceId">The province's ID.</param>
    /// <param name="dateId">The date's ID.</param>
    /// <returns>The change, or null when there is none at that date.</returns>
    public ValueChange? ChangeAt(string attributeId, string provinceId, string dateId)
    {
        foreach (ValueChange change in ChangesOf(attributeId, provinceId))
        {
            if (change.DateId == dateId)
            {
                return change;
            }
        }

        return null;
    }

    /// <summary>A new log where a province has this change (replacing any change at the same date).</summary>
    /// <param name="attributeId">The attribute's ID.</param>
    /// <param name="provinceId">The province's ID.</param>
    /// <param name="change">The change.</param>
    /// <returns>The new log, or this same log when the change was already there.</returns>
    public ChangeLog WithChange(string attributeId, string provinceId, ValueChange change)
    {
        ArgumentNullException.ThrowIfNull(attributeId);
        ArgumentNullException.ThrowIfNull(provinceId);
        ArgumentNullException.ThrowIfNull(change);
        ValueChange? old = ChangeAt(attributeId, provinceId, change.DateId);
        if (change.Equals(old))
        {
            return this;
        }

        ImmutableList<ValueChange> list = (ImmutableList<ValueChange>)ChangesOf(attributeId, provinceId);
        list = old == null ? list.Add(change) : list.Replace(old, change);
        return WithList(attributeId, provinceId, list);
    }

    /// <summary>A new log without the change at one date.</summary>
    /// <param name="attributeId">The attribute's ID.</param>
    /// <param name="provinceId">The province's ID.</param>
    /// <param name="dateId">The date's ID.</param>
    /// <returns>The new log, or this same log when there was no such change.</returns>
    public ChangeLog WithoutChange(string attributeId, string provinceId, string dateId)
    {
        ValueChange? old = ChangeAt(attributeId, provinceId, dateId);
        if (old == null)
        {
            return this;
        }

        ImmutableList<ValueChange> list = (ImmutableList<ValueChange>)ChangesOf(attributeId, provinceId);
        return WithList(attributeId, provinceId, list.Remove(old));
    }

    /// <summary>A new log where a province has exactly these changes for one attribute (none: an empty list).</summary>
    /// <param name="attributeId">The attribute's ID.</param>
    /// <param name="provinceId">The province's ID.</param>
    /// <param name="list">The changes, at most one per date.</param>
    /// <returns>The new log.</returns>
    public ChangeLog WithList(string attributeId, string provinceId, ImmutableList<ValueChange> list)
    {
        ArgumentNullException.ThrowIfNull(list);
        changes.TryGetValue(attributeId, out ImmutableDictionary<string, ImmutableList<ValueChange>>? table);
        table ??= ImmutableDictionary.Create<string, ImmutableList<ValueChange>>(StringComparer.Ordinal);
        table = list.IsEmpty ? table.Remove(provinceId) : table.SetItem(provinceId, list);
        return new ChangeLog(table.IsEmpty ? changes.Remove(attributeId) : changes.SetItem(attributeId, table));
    }

    /// <summary>A new log without any change of one attribute (the attribute was deleted).</summary>
    /// <param name="attributeId">The attribute's ID.</param>
    /// <returns>The new log, or this same log when the attribute had no change.</returns>
    public ChangeLog WithoutAttribute(string attributeId)
    {
        return changes.ContainsKey(attributeId) ? new ChangeLog(changes.Remove(attributeId)) : this;
    }

    /// <summary>
    /// A new log where every value of one attribute is fitted to its changed
    /// version (the rule of <see cref="AttributeBook.Refitted"/>): a value
    /// whose choice was removed becomes "no value"; in a group family, the
    /// nearest larger group left.
    /// </summary>
    /// <param name="oldDefinition">The attribute before the change.</param>
    /// <param name="newDefinition">The attribute after it (same ID and kind).</param>
    /// <returns>The new log, or this same log when every value still fits.</returns>
    public ChangeLog WithRefittedValues(AttributeDefinition oldDefinition, AttributeDefinition newDefinition)
    {
        ArgumentNullException.ThrowIfNull(oldDefinition);
        ArgumentNullException.ThrowIfNull(newDefinition);
        ChangeLog result = this;
        foreach (KeyValuePair<string, ImmutableList<ValueChange>> entry in ChangesOf(oldDefinition.Id))
        {
            foreach (ValueChange change in entry.Value)
            {
                if (change.Value == null || change.Value.Fits(newDefinition))
                {
                    continue;
                }

                AttributeValue? kept = AttributeBook.Refitted(oldDefinition, newDefinition, change.Value);
                result = result.WithChange(oldDefinition.Id, entry.Key, new ValueChange(change.DateId, kept));
            }
        }

        return result;
    }

    /// <summary>A new log without any change at one date (the date was deleted).</summary>
    /// <param name="dateId">The date's ID.</param>
    /// <returns>The new log, or this same log when nothing was at that date.</returns>
    public ChangeLog WithoutDate(string dateId)
    {
        ChangeLog result = this;
        foreach (KeyValuePair<string, ImmutableDictionary<string, ImmutableList<ValueChange>>> attribute in changes)
        {
            foreach (string provinceId in attribute.Value.Keys)
            {
                result = result.WithoutChange(attribute.Key, provinceId, dateId);
            }
        }

        return result;
    }

    /// <summary>How many changes (all provinces, all attributes) are at one date.</summary>
    /// <param name="dateId">The date's ID.</param>
    /// <returns>The count.</returns>
    public int CountAt(string dateId)
    {
        int count = 0;
        foreach (ImmutableDictionary<string, ImmutableList<ValueChange>> table in changes.Values)
        {
            foreach (ImmutableList<ValueChange> list in table.Values)
            {
                foreach (ValueChange change in list)
                {
                    if (change.DateId == dateId)
                    {
                        count++;
                    }
                }
            }
        }

        return count;
    }

    /// <summary>A new log where a province gets a copy of another's changes (a province cut in two: the new piece shares the old one's history).</summary>
    /// <param name="fromId">The province to copy from.</param>
    /// <param name="toId">The province that gets the copy (a new piece, so it has no changes yet; for each attribute the first province has changes for, the list is replaced).</param>
    /// <returns>The new log, or this same log when the first province had no change.</returns>
    public ChangeLog WithProvinceCopied(string fromId, string toId)
    {
        ChangeLog result = this;
        foreach (KeyValuePair<string, ImmutableDictionary<string, ImmutableList<ValueChange>>> attribute in changes)
        {
            if (attribute.Value.TryGetValue(fromId, out ImmutableList<ValueChange>? list))
            {
                result = result.WithList(attribute.Key, toId, list);
            }
        }

        return result;
    }

    /// <summary>A new log holding only the changes of the given provinces (for example before saving).</summary>
    /// <param name="keep">Says whether a province ID is to be kept.</param>
    /// <returns>The new log, or this same log when nothing was dropped.</returns>
    public ChangeLog OnlyProvinces(Func<string, bool> keep)
    {
        ArgumentNullException.ThrowIfNull(keep);
        ChangeLog result = this;
        foreach (KeyValuePair<string, ImmutableDictionary<string, ImmutableList<ValueChange>>> attribute in changes)
        {
            foreach (string provinceId in attribute.Value.Keys)
            {
                if (!keep(provinceId))
                {
                    result = result.WithList(attribute.Key, provinceId, ImmutableList<ValueChange>.Empty);
                }
            }
        }

        return result;
    }
}
