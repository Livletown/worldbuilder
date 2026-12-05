// DateCommands.cs
//
// WHAT: the three commands that change the history's DATES (step 9):
//   - AddDateCommand: a new date, for example "Year 1066" (number 1066);
//   - ChangeDateCommand: a new label or number for a date (its changes
//     stay with it, and it moves to its new place in the order);
//   - DeleteDateCommand: removes a date AND every change made at it.
// Each is one undo step (MapEditor.Execute).
//
// WHY THEY CHECK BEFORE ACTING: the timeline refuses two dates with the
// same number (Timeline.cs) by throwing an error, which is right for
// programming mistakes but not for a user typing a number already used.
// These commands give a plain refusal message instead.

using System;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Model.MapDocument;

/// <summary>Adds a date to the history. Example: <c>new AddDateCommand(new HistoryDate("dt-1", "Year 1066", 1066))</c>.</summary>
public sealed class AddDateCommand : ITimeCommand
{
    private readonly HistoryDate date;

    /// <summary>Prepares the command.</summary>
    /// <param name="date">The new date (with a new ID, from StableIds.NewDateId).</param>
    public AddDateCommand(HistoryDate date)
    {
        ArgumentNullException.ThrowIfNull(date);
        this.date = date;
    }

    /// <inheritdoc/>
    public string Name
    {
        get { return "Add date"; }
    }

    /// <inheritdoc/>
    public TimeEdit Apply(TimedAttributes history)
    {
        ArgumentNullException.ThrowIfNull(history);
        if (history.Timeline.Find(date.Id) != null)
        {
            return TimeEdit.Refused("A date with this ID already exists.");
        }

        HistoryDate? same = history.Timeline.FindByOrder(date.Order);
        if (same != null)
        {
            return TimeEdit.Refused(NumberTaken(same));
        }

        return TimeEdit.Done(history.WithDate(date));
    }

    /// <summary>The refusal message when a number is already used.</summary>
    /// <param name="same">The date that has the number.</param>
    /// <returns>The message.</returns>
    internal static string NumberTaken(HistoryDate same)
    {
        return "The date '" + same.Label + "' already has this number; each date needs its own number to keep them in order.";
    }
}

/// <summary>
/// Gives a date a new label or number. Example: <c>new ChangeDateCommand(date.With("Year 1067", 1067))</c>.
/// </summary>
public sealed class ChangeDateCommand : ITimeCommand
{
    private readonly HistoryDate date;

    /// <summary>Prepares the command.</summary>
    /// <param name="date">The changed date, with the ID of an existing date.</param>
    public ChangeDateCommand(HistoryDate date)
    {
        ArgumentNullException.ThrowIfNull(date);
        this.date = date;
    }

    /// <inheritdoc/>
    public string Name
    {
        get { return "Change date"; }
    }

    /// <inheritdoc/>
    public TimeEdit Apply(TimedAttributes history)
    {
        ArgumentNullException.ThrowIfNull(history);
        HistoryDate? old = history.Timeline.Find(date.Id);
        if (old == null)
        {
            return TimeEdit.Refused("This date no longer exists.");
        }

        if (old.Equals(date))
        {
            return TimeEdit.Refused("Nothing changed.");
        }

        HistoryDate? same = history.Timeline.FindByOrder(date.Order);
        if (same != null && same.Id != date.Id)
        {
            return TimeEdit.Refused(AddDateCommand.NumberTaken(same));
        }

        return TimeEdit.Done(history.WithChangedDate(date));
    }
}

/// <summary>Removes a date and every change made at it. Example: <c>new DeleteDateCommand("dt-1")</c>.</summary>
public sealed class DeleteDateCommand : ITimeCommand
{
    private readonly string dateId;

    /// <summary>Prepares the command.</summary>
    /// <param name="dateId">The date's ID.</param>
    public DeleteDateCommand(string dateId)
    {
        ArgumentNullException.ThrowIfNull(dateId);
        this.dateId = dateId;
    }

    /// <inheritdoc/>
    public string Name
    {
        get { return "Delete date"; }
    }

    /// <inheritdoc/>
    public TimeEdit Apply(TimedAttributes history)
    {
        ArgumentNullException.ThrowIfNull(history);
        if (history.Timeline.Find(dateId) == null)
        {
            return TimeEdit.Refused("This date no longer exists.");
        }

        return TimeEdit.Done(history.WithoutDate(dateId));
    }
}
