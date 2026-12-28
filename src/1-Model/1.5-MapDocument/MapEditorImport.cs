// MapEditorImport.cs
//
// WHAT: another part of the MapEditor class ("partial class"): runs the
// commands that change the history and the characters together
// (IStatesAndCharactersCommand.cs), such as "Import characters and states".
//
// WHY THE SAME UNDO STEP AS AN ATTRIBUTE STEP: such a step is an attribute
// step that also brings a new book of characters; RecordAttributeStep
// (MapEditorAttributes.cs) already keeps both, so undo puts both back.
// A command that also changes the timeline (IWorldCommand.cs) goes the same way.

using System;

namespace Worldbuilder.Model.MapDocument;

/// <summary>Commands on the history and the characters together (see the file header).</summary>
public sealed partial class MapEditor
{
    /// <summary>
    /// Runs a command that changes the history and the characters, records it as
    /// ONE undo step and raises Changed, AttributesChanged and CharactersChanged.
    /// A refused command changes nothing.
    /// </summary>
    /// <param name="command">The command, for example an <see cref="ImportSharedPartsCommand"/>.</param>
    /// <returns>What happened.</returns>
    public CommandResult Execute(IStatesAndCharactersCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (ViewMode)
        {
            return RefusedInViewMode(command.Name);
        }

        StatesAndCharactersEdit edit = command.Apply(Timed, Characters);
        if (edit.History == null || edit.Characters == null)
        {
            return CommandResult.Refused(command.Name, edit.RefusalReason ?? "Refused.");
        }

        if (ReferenceEquals(edit.History, Timed) && ReferenceEquals(edit.Characters, Characters))
        {
            return CommandResult.Refused(command.Name, "Nothing changed.");
        }

        return RecordAttributeStep(command.Name, edit.History, null, edit.Characters);
    }

    /// <summary>
    /// Runs a command on the provinces, the characters, the timeline and the election simulator, and records it as ONE undo step.
    /// </summary>
    /// <param name="command">The command, for example the results of elections (subset 1.20).</param>
    /// <returns>What happened.</returns>
    public CommandResult Execute(IWorldCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (ViewMode)
        {
            return RefusedInViewMode(command.Name);
        }

        WorldParts before = new WorldParts(Timed, Characters, TimelineBook, Societies);
        WorldParts after = command.Apply(before);
        if (ReferenceEquals(after.History, Timed) && ReferenceEquals(after.Characters, Characters) && ReferenceEquals(after.Timeline, TimelineBook)
            && ReferenceEquals(after.Elections, Societies))
        {
            return CommandResult.Refused(command.Name, "Nothing changed.");
        }

        return RecordAttributeStep(command.Name, after.History, null, after.Characters, after.Timeline, after.Elections);
    }
}
