// TimedAttributesEdits.cs
//
// WHAT: another part of the TimedAttributes class ("partial class": one
// class written in several files): every way to make a CHANGED copy of it:
// an attribute command's result written in at a date (WithEdit), dates
// added, changed or removed, and the copies the map's shape commands need.
//
// WHY A SEPARATE FILE: TimedAttributes.cs answers "what is true when?";
// this file answers "how does history change?". Each stays short.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;

namespace Worldbuilder.Model.Time;

/// <summary>Changes of the attributes through time (see the file header).</summary>
public sealed partial class TimedAttributes
{
    /// <summary>
    /// Writes in the result of an attribute command that worked on the state
    /// at a date. Changes to attributes themselves (created, renamed,
    /// choices removed, deleted) apply at every date. Changed values are
    /// written as "from this date on" (or into the starting values when
    /// no date is given). A change that gives back the value the province
    /// already had just before the date is removed instead of written,
    /// so the log holds only real changes.
    /// </summary>
    /// <param name="before">The state at the date, as the command received it (<see cref="StateAt"/>).</param>
    /// <param name="after">The book the command gave back.</param>
    /// <param name="dateId">The date shown while editing, or null for the starting values.</param>
    /// <returns>The new history (this same object when nothing changed).</returns>
    public TimedAttributes WithEdit(AttributeBook before, AttributeBook after, string? dateId)
    {
        ArgumentNullException.ThrowIfNull(before);
        ArgumentNullException.ThrowIfNull(after);
        if (ReferenceEquals(before, after))
        {
            return this;
        }

        HistoryDate? date = Timeline.Find(dateId);
        after = WithDatedMovesKept(after, date);
        if (date == null)
        {
            // Editing the starting values: the command's book IS the new
            // starting book; only the log must follow changed attributes.
            return Trusted(after, Timeline, LogFollowing(after));
        }

        AttributeBook starting = StartingFollowing(after);
        ChangeLog followingLog = LogFollowing(after);
        TimedAttributes withAttributes = Trusted(starting, Timeline, followingLog);

        // When no attribute itself changed (the usual case: values only),
        // the state at the date is the "before" book the command received;
        // working it out again would only cost time.
        bool attributesSame = ReferenceEquals(starting, Starting) && ReferenceEquals(followingLog, Log);
        AttributeBook state = attributesSame ? before : withAttributes.StateAt(date.Id);
        ChangeLog log = withAttributes.Log;
        foreach (AttributeDefinition attribute in after.Attributes)
        {
            log = WriteDifferences(withAttributes, log, attribute.Id, state, after, date);
        }

        return Trusted(withAttributes.Starting, Timeline, log);
    }

    /// <summary>A copy with one more date.</summary>
    /// <param name="date">The new date (unique ID and number).</param>
    /// <returns>The new history.</returns>
    /// <exception cref="ArgumentException">When the ID or the number is taken.</exception>
    public TimedAttributes WithDate(HistoryDate date)
    {
        return Trusted(Starting, Timeline.WithDate(date), Log);
    }

    /// <summary>A copy where a date has a new label or number; its changes stay with it.</summary>
    /// <param name="date">The changed date (ID of an existing date).</param>
    /// <returns>The new history.</returns>
    /// <exception cref="ArgumentException">When no date has that ID, or the number is taken.</exception>
    public TimedAttributes WithChangedDate(HistoryDate date)
    {
        return Trusted(Starting, Timeline.WithChangedDate(date), Log);
    }

    /// <summary>A copy without a date and without every change made at it.</summary>
    /// <param name="dateId">The date's ID.</param>
    /// <returns>The new history, or this same object when there is no such date.</returns>
    public TimedAttributes WithoutDate(string dateId)
    {
        if (Timeline.Find(dateId) == null)
        {
            return this;
        }

        AttributeBook starting = Starting;
        foreach (AttributeDefinition attribute in Starting.Attributes)
        {
            starting = starting.WithChangedAttribute(attribute.WithoutParentChangesAt(dateId).WithoutStateLinkChangesAt(dateId));
        }

        // Without that date, an older link can run on and close a circle
        // with a later one: such circles are cut (TimedAttributesStates.cs).
        Timeline timeline = Timeline.WithoutDate(dateId);
        starting = WithStateCirclesCut(starting, timeline);
        return Trusted(starting, timeline, Log.WithoutDate(dateId));
    }

    /// <summary>
    /// A copy where a new province gets another one's starting values and
    /// history (a province cut in two: the new piece shares the old one's past).
    /// </summary>
    /// <param name="fromId">The province cut.</param>
    /// <param name="toId">The new piece.</param>
    /// <returns>The new history.</returns>
    public TimedAttributes WithProvinceCopied(string fromId, string toId)
    {
        AttributeBook starting = Starting;
        foreach (AttributeDefinition attribute in Starting.Attributes)
        {
            AttributeValue? value = Starting.ValueOf(attribute.Id, fromId);
            if (value != null)
            {
                starting = starting.WithValue(attribute.Id, toId, value);
            }
        }

        return Trusted(starting, Timeline, Log.WithProvinceCopied(fromId, toId));
    }

    /// <summary>A copy holding only the given provinces' values and changes (for saving).</summary>
    /// <param name="keep">Says whether a province ID (or, since step 10c, a city ID: cities have values too) is to be kept.</param>
    /// <returns>The new history, or this same object when nothing was dropped.</returns>
    public TimedAttributes OnlyProvinces(Func<string, bool> keep)
    {
        AttributeBook starting = Starting.OnlyProvinces(keep);
        ChangeLog log = Log.OnlyProvinces(keep);
        if (ReferenceEquals(starting, Starting) && ReferenceEquals(log, Log))
        {
            return this;
        }

        return Trusted(starting, Timeline, log);
    }

    /// <summary>
    /// A copy where a group family (or any attribute) is replaced in the
    /// starting book AS GIVEN, dated moves included (format 1.11). For
    /// commands that change the dated moves themselves; <see cref="WithEdit"/>
    /// would keep the stored ones instead.
    /// </summary>
    /// <param name="attribute">The new version of an existing attribute.</param>
    /// <returns>The new history.</returns>
    /// <exception cref="ArgumentException">When a dated move names a date that does not exist.</exception>
    public TimedAttributes WithStoredAttribute(AttributeDefinition attribute)
    {
        ArgumentNullException.ThrowIfNull(attribute);
        AttributeBook starting = Starting.WithChangedAttribute(attribute);
        ChangeLog log = LogFollowing(starting);
        return new TimedAttributes(starting, Timeline, log);
    }

    // The edited book with the families' dated moves kept (format 1.11,
    // AttributeDefinition.KeepDatedParents): a command or the attribute
    // window works on the families as they are at the date shown.
    private AttributeBook WithDatedMovesKept(AttributeBook after, HistoryDate? date)
    {
        if (!HasDatedMoves())
        {
            return after;
        }

        Dictionary<string, double> orders = OrdersById();
        AttributeBook result = after;
        foreach (AttributeDefinition stored in Starting.Attributes)
        {
            AttributeDefinition? edited = after.Find(stored.Id);
            if (edited != null && stored.HasParentChanges)
            {
                result = result.WithChangedAttribute(stored.KeepDatedParents(edited, orders, date?.Order));
            }

            // States (format 1.12): links change only through their own
            // command, so the stored ones are put back (AttributeDefinitionStateLinks.cs).
            if (edited != null && stored.HasStateLinkChanges)
            {
                result = result.WithChangedAttribute(stored.KeepStoredLinks(edited));
            }
        }

        return result;
    }

    // A copy made by this class's own changes: they keep every rule by
    // construction, so the (slow) full check is skipped.
    private static TimedAttributes Trusted(AttributeBook starting, Timeline timeline, ChangeLog log)
    {
        return new TimedAttributes(starting, timeline, log, false);
    }

    // The starting book with the attributes of "after": removed ones gone,
    // new ones added (with no starting value), changed ones replaced.
    private AttributeBook StartingFollowing(AttributeBook after)
    {
        AttributeBook starting = Starting;
        foreach (AttributeDefinition old in Starting.Attributes)
        {
            if (after.Find(old.Id) == null)
            {
                starting = starting.WithoutAttribute(old.Id);
            }
        }

        foreach (AttributeDefinition attribute in after.Attributes)
        {
            AttributeDefinition? old = starting.Find(attribute.Id);
            if (old == null)
            {
                starting = starting.WithNewAttribute(attribute);
            }
            else if (!old.SameAs(attribute))
            {
                starting = starting.WithChangedAttribute(attribute);
            }
        }

        return starting;
    }

    // The log with the attributes of "after": changes of removed
    // attributes gone, values of changed ones refitted.
    private ChangeLog LogFollowing(AttributeBook after)
    {
        ChangeLog log = Log;
        foreach (AttributeDefinition old in Starting.Attributes)
        {
            AttributeDefinition? now = after.Find(old.Id);
            if (now == null)
            {
                log = log.WithoutAttribute(old.Id);
            }
            else if (!old.SameAs(now))
            {
                log = log.WithRefittedValues(old, now);
            }
        }

        return log;
    }

    // Writes, for one attribute, every province whose value differs
    // between "state" (the date's values once the attributes followed the
    // command) and "after" (what the command wants) as a change at the date.
    private static ChangeLog WriteDifferences(TimedAttributes history, ChangeLog log, string attributeId,
        AttributeBook state, AttributeBook after, HistoryDate date)
    {
        IReadOnlyDictionary<string, AttributeValue> now = state.ValuesOf(attributeId);
        IReadOnlyDictionary<string, AttributeValue> wanted = after.ValuesOf(attributeId);
        if (ReferenceEquals(now, wanted))
        {
            return log;
        }

        Dictionary<string, double> orders = history.OrdersById();
        HashSet<string> provinces = new HashSet<string>(now.Keys, StringComparer.Ordinal);
        provinces.UnionWith(wanted.Keys);
        ChangeLog result = log;
        foreach (string provinceId in provinces)
        {
            now.TryGetValue(provinceId, out AttributeValue? current);
            wanted.TryGetValue(provinceId, out AttributeValue? value);
            if (Equals(current, value))
            {
                continue;
            }

            AttributeValue? justBefore = history.ValueUpTo(attributeId, provinceId, date.Order, false, orders);
            result = Equals(justBefore, value)
                ? result.WithoutChange(attributeId, provinceId, date.Id)
                : result.WithChange(attributeId, provinceId, new ValueChange(date.Id, value));
        }

        return result;
    }
}
