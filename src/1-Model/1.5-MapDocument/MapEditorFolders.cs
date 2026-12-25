// MapEditorFolders.cs
//
// WHAT: another part of the MapEditor class ("partial class"): the folders
// of the lists (format 1.30, subset 1.13), changed only by folder commands
// (IFolderCommand.cs), each one undo step.
//
// WHY: the rules say the map changes only through commands (CLAUDE.md,
// rule 6); the folders are part of the map (saved in its file), so they too.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.ListFolders;
using Worldbuilder.Model.TerrainStyles;

namespace Worldbuilder.Model.MapDocument;

/// <summary>The folders of the lists of a map open for editing (see the file header).</summary>
public sealed partial class MapEditor
{
    /// <summary>Raised after the folders changed (command, undo, redo).</summary>
    public event EventHandler? FoldersChanged;

    /// <summary>The folders of the lists. Read them; change them only with folder commands.</summary>
    public FolderBook Folders { get; private set; } = FolderBook.Empty;

    /// <summary>
    /// Runs a folder command, records it as one undo step and raises Changed
    /// and FoldersChanged. A command that changes nothing is refused ("Nothing changed.").
    /// </summary>
    /// <param name="command">The command, for example an <see cref="AddFolderCommand"/>.</param>
    /// <returns>What happened.</returns>
    public CommandResult Execute(IFolderCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (ViewMode)
        {
            return RefusedInViewMode(command.Name);
        }

        FolderBook after;
        try
        {
            after = command.Apply(Folders);
        }
        catch (ArgumentException refused)
        {
            return CommandResult.Refused(command.Name, refused.Message);
        }

        if (ReferenceEquals(after, Folders))
        {
            return CommandResult.Refused(command.Name, "Nothing changed.");
        }

        // A step with no shape, value or feature change: only the folders.
        ElementStates noElements = EmptyStates();
        History.AddNew(new HistoryEntry(command.Name, noElements, noElements, new List<BorderRecipe>(), null, Timed, Timed, Features, Features)
        {
            FoldersBefore = Folders,
            FoldersAfter = after,
        });
        Folders = after;
        ChangeCount++;
        ProvinceChanges noShapeChanges = ElementStates.Compare(noElements, noElements);
        Changed?.Invoke(this, noShapeChanges);
        FoldersChanged?.Invoke(this, EventArgs.Empty);
        return CommandResult.Done(command.Name, noShapeChanges);
    }

    /// <summary>
    /// Runs a command that adds objects, then puts those objects in folders,
    /// all as ONE undo step ("Paste" puts each copy in its original's folder).
    /// </summary>
    /// <param name="add">Runs the command that adds the objects.</param>
    /// <param name="place">Puts them in folders; not used when the first command is refused.</param>
    /// <returns>What the first command answered.</returns>
    /// <exception cref="ArgumentException">When a folder does not exist: check before.</exception>
    public CommandResult ExecuteThenPlace(Func<CommandResult> add, Func<FolderBook, FolderBook> place)
    {
        ArgumentNullException.ThrowIfNull(add);
        ArgumentNullException.ThrowIfNull(place);
        CommandResult result = add();
        FolderBook after = result.WasDone ? place(Folders) : Folders;
        if (!ReferenceEquals(after, Folders))
        {
            History.AddFoldersToLast(Folders, after);
            Folders = after;
            FoldersChanged?.Invoke(this, EventArgs.Empty);
        }

        return result;
    }

    // Tells that undo or redo put other folders back (UndoStep did it before
    // telling anyone of the change); nothing for a step that did not change them (null).
    private void TellFoldersIfChanged(FolderBook? folders)
    {
        if (folders != null)
        {
            FoldersChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
