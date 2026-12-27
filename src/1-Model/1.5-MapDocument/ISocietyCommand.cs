// ISocietyCommand.cs
//
// WHAT: the promise kept by every command that changes the countries of the
// election simulator (format 1.37, subset 1.18): a name for the undo list, and
// the countries after the command. MapEditor.Execute (MapEditorElections.cs)
// runs them; the commands themselves are in SocietyCommands.cs.
//
// WHY ITS OWN KIND OF COMMAND: like the timeline (ITimelineCommand.cs), the
// simulator is apart from shapes, values and characters; a step that changes
// only it keeps only it.

using Worldbuilder.Model.Elections;

namespace Worldbuilder.Model.MapDocument;

/// <summary>A command that changes the election simulator (see the file header).</summary>
public interface ISocietyCommand
{
    /// <summary>The command's name, shown in the undo list, for example "Change turnout".</summary>
    string Name { get; }

    /// <summary>Works out the countries after the command; it changes nothing itself.</summary>
    /// <param name="societies">The countries before.</param>
    /// <returns>The countries after; the same object when nothing changes.</returns>
    SocietyBook Apply(SocietyBook societies);
}
