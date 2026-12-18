// MapEditorTimeline.cs
//
// WHAT: another part of the MapEditor class ("partial class"): the
// timeline (format 1.26, subset 1.12): periods, events and the rulers row,
// changed only by timeline commands (ITimelineCommand.cs), each one undo
// step that keeps only the timeline before and after.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Chronicle;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.MapDocument;

/// <summary>The timeline of a map open for editing (see the file header).</summary>
public sealed partial class MapEditor
{
    /// <summary>Raised after the timeline changed (command, undo, redo).</summary>
    public event EventHandler? TimelineChanged;

    /// <summary>
    /// The timeline (periods and events). Read it; change it only with
    /// timeline commands. Not called "Timeline": that name is the history's
    /// list of dates (subset 1.4, Timed.Timeline).
    /// </summary>
    public TimelineBook TimelineBook { get; private set; } = TimelineBook.Empty;

    /// <summary>
    /// Runs a timeline command, records it as one undo step and raises
    /// Changed and TimelineChanged. A command that changes nothing is refused ("Nothing changed.").
    /// </summary>
    /// <param name="command">The command, for example a <see cref="PutPeriodCommand"/>.</param>
    /// <returns>What happened.</returns>
    public CommandResult Execute(ITimelineCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (ViewMode)
        {
            return RefusedInViewMode(command.Name);
        }

        TimelineBook after = command.Apply(TimelineBook);
        if (ReferenceEquals(after, TimelineBook))
        {
            return CommandResult.Refused(command.Name, "Nothing changed.");
        }

        // A step with no shape, value or feature change: only the timeline.
        ElementStates noElements = EmptyStates();
        History.AddNew(new HistoryEntry(command.Name, noElements, noElements, new List<BorderRecipe>(), null, Timed, Timed, Features, Features)
        {
            TimelineBefore = TimelineBook,
            TimelineAfter = after,
        });
        TimelineBook = after;
        ChangeCount++;
        ProvinceChanges noShapeChanges = ElementStates.Compare(noElements, noElements);
        Changed?.Invoke(this, noShapeChanges);
        TimelineChanged?.Invoke(this, EventArgs.Empty);
        return CommandResult.Done(command.Name, noShapeChanges);
    }

    // Puts back the timeline kept in an undo step (undo and redo); nothing
    // for a step that did not change it (null).
    private void PutBackTimeline(TimelineBook? timeline)
    {
        if (timeline == null)
        {
            return;
        }

        TimelineBook = timeline;
        TimelineChanged?.Invoke(this, EventArgs.Empty);
    }
}
