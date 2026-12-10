// ITimelineCommand.cs
//
// WHAT: the promise kept by every command that changes the timeline
// (format 1.26, subset 1.12): a name for the undo list, and the timeline
// after the command. MapEditor.Execute (MapEditorTimeline.cs) runs them;
// the commands themselves are in TimelineCommands.cs.
//
// WHY ITS OWN KIND OF COMMAND: like the history texts (INoteCommand.cs),
// the timeline is apart from shapes, values and characters; a step that
// changes only it keeps only it.

using Worldbuilder.Model.Chronicle;

namespace Worldbuilder.Model.MapDocument;

/// <summary>A command that changes the timeline (see the file header).</summary>
public interface ITimelineCommand
{
    /// <summary>The command's name, shown in the undo list, for example "Move period".</summary>
    string Name { get; }

    /// <summary>Works out the timeline after the command; it changes nothing itself.</summary>
    /// <param name="timeline">The timeline before.</param>
    /// <returns>The timeline after; the same object when nothing changes.</returns>
    TimelineBook Apply(TimelineBook timeline);
}
