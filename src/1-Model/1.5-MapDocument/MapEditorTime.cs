// MapEditorTime.cs
//
// WHAT: another part of the MapEditor class ("partial class"): which date
// the map is shown at (step 9), and running the commands that change the
// history's dates (DateCommands.cs).
//
// WHY THE DATE SHOWN IS NOT A COMMAND: moving to another date changes what
// you SEE, not the map, like scrolling. It is not undone by Ctrl+Z, does
// not count as an unsaved change, and is not saved in the file.
//
// SPEED (design document: about 100 dates, slow switching is acceptable,
// no lag within a date): ShowDate only forgets the state it had; the next
// read of "Attributes" works it out once (TimedAttributes.StateAt), and the
// screen then draws with no further work.

using System;
using FantasyMap.Model.Time;

namespace FantasyMap.Model.MapDocument;

/// <summary>The date shown and the date commands (see the file header).</summary>
public sealed partial class MapEditor
{
    /// <summary>Raised after another date is shown (also when the date shown was deleted).</summary>
    public event EventHandler? ShownDateChanged;

    /// <summary>The ID of the date the map is shown (and edited) at, or null for the starting values.</summary>
    public string? ShownDateId { get; private set; }

    /// <summary>Shows the map at a date: Attributes becomes the state at that date.</summary>
    /// <param name="dateId">The ID of one of the history's dates, or null for the starting values.</param>
    /// <exception cref="ArgumentException">When no date has that ID.</exception>
    public void ShowDate(string? dateId)
    {
        if (dateId != null && Timed.Timeline.Find(dateId) == null)
        {
            throw new ArgumentException("No date has the ID '" + dateId + "'.", nameof(dateId));
        }

        if (dateId == ShownDateId)
        {
            return;
        }

        ShownDateId = dateId;
        shownState = null;
        ShownDateChanged?.Invoke(this, EventArgs.Empty);
        AttributesChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Runs a date command, records it as one undo step and raises Changed
    /// and AttributesChanged. A refused command changes nothing.
    /// </summary>
    /// <param name="command">The command, for example an <see cref="AddDateCommand"/>.</param>
    /// <returns>What happened.</returns>
    public CommandResult Execute(ITimeCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        TimeEdit edit = command.Apply(Timed);
        if (edit.History == null)
        {
            return CommandResult.Refused(command.Name, edit.RefusalReason ?? "Refused.");
        }

        if (ReferenceEquals(edit.History, Timed))
        {
            return CommandResult.Refused(command.Name, "Nothing changed.");
        }

        string? dateBefore = ShownDateId;
        CommandResult result = RecordAttributeStep(command.Name, edit.History);
        if (dateBefore != ShownDateId)
        {
            ShownDateChanged?.Invoke(this, EventArgs.Empty);
        }

        return result;
    }
}
