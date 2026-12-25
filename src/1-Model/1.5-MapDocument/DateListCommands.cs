// DateListCommands.cs
//
// WHAT: what the list of history dates does with several of them at once
// (0.59.0), each ONE undo step:
//   - DeleteDatesCommand: removes dates and every change made at them;
//   - PasteDatesCommand: adds copies, in this map or in another one.
// The commands for one date are in DateCommands.cs.
//
// WHAT A COPIED DATE KEEPS: its label and its number. Not the values set at
// it: they belong to provinces. Two dates never share a number (Timeline.cs),
// so a copy whose number is used gets the next free one: 1066 gives 1067.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Model.MapDocument;

/// <summary>Removes several dates and the changes made at them. Example: <c>new DeleteDatesCommand(ids)</c>.</summary>
public sealed class DeleteDatesCommand : ITimeCommand
{
    private readonly HashSet<string> dateIds;

    /// <summary>Creates the command.</summary>
    /// <param name="dateIds">The dates' IDs (copied). Those already gone are passed over.</param>
    public DeleteDatesCommand(IEnumerable<string> dateIds)
    {
        ArgumentNullException.ThrowIfNull(dateIds);
        this.dateIds = new HashSet<string>(dateIds, StringComparer.Ordinal);
    }

    /// <inheritdoc />
    public string Name => dateIds.Count == 1 ? "Delete date" : "Delete " + dateIds.Count + " dates";

    /// <inheritdoc />
    public TimeEdit Apply(TimedAttributes history)
    {
        ArgumentNullException.ThrowIfNull(history);
        TimedAttributes result = history;
        foreach (string id in dateIds)
        {
            result = result.Timeline.Find(id) == null ? result : result.WithoutDate(id);
        }

        return ReferenceEquals(result, history) ? TimeEdit.Refused("These dates no longer exist.") : TimeEdit.Done(result);
    }
}

/// <summary>Adds copies of dates (see the file header). Example: <c>new PasteDatesCommand(copiedDates)</c>.</summary>
public sealed class PasteDatesCommand : ITimeCommand
{
    private readonly List<HistoryDate> copied;
    private readonly Dictionary<string, string> newIds = new Dictionary<string, string>(StringComparer.Ordinal);

    /// <summary>Creates the command.</summary>
    /// <param name="copied">The dates, as they were when copied.</param>
    public PasteDatesCommand(IEnumerable<HistoryDate> copied)
    {
        ArgumentNullException.ThrowIfNull(copied);
        this.copied = new List<HistoryDate>(copied);
        foreach (HistoryDate date in this.copied)
        {
            newIds[date.Id] = StableIds.NewDateId();
        }
    }

    /// <inheritdoc />
    public string Name => "Paste dates";

    /// <summary>Each copied date's ID, and the ID of its copy.</summary>
    public IReadOnlyDictionary<string, string> NewIds
    {
        get { return newIds; }
    }

    /// <inheritdoc />
    public TimeEdit Apply(TimedAttributes history)
    {
        ArgumentNullException.ThrowIfNull(history);
        if (copied.Count == 0)
        {
            return TimeEdit.Refused("There is no copied date.");
        }

        HashSet<string> taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (HistoryDate date in history.Timeline.Dates)
        {
            taken.Add(date.Label);
        }

        TimedAttributes result = history;
        foreach (HistoryDate date in copied)
        {
            string label = CharacterCopies.CopyName(date.Label, taken);
            double number = FreeNumber(date.Order, result.Timeline);
            if (!double.IsFinite(number))
            {
                return TimeEdit.Refused("There is no free number after the date '" + date.Label + "'.");
            }

            result = result.WithDate(new HistoryDate(newIds[date.Id], label, number, date.Extras));
        }

        return TimeEdit.Done(result);
    }

    // The number itself, or the next one, two... higher that no date uses.
    private static double FreeNumber(double wanted, Timeline timeline)
    {
        double number = wanted;
        while (timeline.FindByOrder(number) != null)
        {
            // Beyond about 9 million billions, adding 1 changes nothing: the
            // next number a computer can write is taken instead.
            number = Math.Max(number + 1, Math.BitIncrement(number));
        }

        return number;
    }
}
