// IFolderCommand.cs
//
// WHAT: the promise kept by every command that changes the folders of the
// lists (format 1.30, subset 1.13): a name for the undo list, and the
// folders after the command. MapEditor.Execute (MapEditorFolders.cs) runs them.
//
// WHY ITS OWN KIND OF COMMAND: folders are apart from shapes, values and
// characters; a step that changes only them keeps only them (as for the
// history texts, INoteCommand.cs).

using System;
using Worldbuilder.Model.ListFolders;

namespace Worldbuilder.Model.MapDocument;

/// <summary>A command that changes the folders of the lists (see the file header).</summary>
public interface IFolderCommand
{
    /// <summary>The command's name, shown in the undo list, for example "New folder".</summary>
    string Name { get; }

    /// <summary>Works out the folders after the command; it changes nothing itself.</summary>
    /// <param name="folders">The folders before.</param>
    /// <returns>The folders after; the same object when nothing changes.</returns>
    /// <exception cref="ArgumentException">When the command cannot be done; its message tells the user why.</exception>
    FolderBook Apply(FolderBook folders);
}
