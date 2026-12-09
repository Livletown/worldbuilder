// INoteCommand.cs
//
// WHAT: the promise kept by every command that changes the history texts
// (format 1.25, subset 1.12): a name for the undo list, and the texts
// after the command. MapEditor.Execute (MapEditorNotes.cs) runs them.
//
// WHY ITS OWN KIND OF COMMAND: the texts are apart from shapes, values
// and characters; a step that changes only them keeps only them, so undo
// costs nothing on a big map (as for the characters, ICharacterCommand.cs).

using Worldbuilder.Model.Chronicle;

namespace Worldbuilder.Model.MapDocument;

/// <summary>A command that changes the history texts (see the file header).</summary>
public interface INoteCommand
{
    /// <summary>The command's name, shown in the undo list, for example "Write history".</summary>
    string Name { get; }

    /// <summary>Works out the texts after the command; it changes nothing itself.</summary>
    /// <param name="notes">The texts before.</param>
    /// <returns>The texts after; the same object when nothing changes.</returns>
    HistoryNotes Apply(HistoryNotes notes);
}
