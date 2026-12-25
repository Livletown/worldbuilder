// CommandHistory.cs
//
// WHAT: the undo and redo lists: the steps that can be undone (most recent
// last), and the steps just undone that can be redone.
//
// WHY: the classic rule of every editor: a new command clears the redo
// list (redoing an old step on top of a new one would mix two different
// futures). The history keeps at most MaxSteps steps; the oldest are
// forgotten first, so memory stays bounded during a long session.

using System.Collections.Generic;
using Worldbuilder.Model.ListFolders;

namespace Worldbuilder.Model.MapDocument;

/// <summary>The undo and redo lists (see the file header).</summary>
public sealed class CommandHistory
{
    /// <summary>How many steps can be undone at most.</summary>
    public const int MaxSteps = 1000;

    // Both lists have their most recent step last.
    private readonly List<HistoryEntry> undoSteps = new List<HistoryEntry>();
    private readonly List<HistoryEntry> redoSteps = new List<HistoryEntry>();

    /// <summary>True when there is a step to undo.</summary>
    public bool CanUndo
    {
        get { return undoSteps.Count > 0; }
    }

    /// <summary>True when there is a step to redo.</summary>
    public bool CanRedo
    {
        get { return redoSteps.Count > 0; }
    }

    /// <summary>How many steps can be undone.</summary>
    public int UndoCount
    {
        get { return undoSteps.Count; }
    }

    /// <summary>How many steps can be redone.</summary>
    public int RedoCount
    {
        get { return redoSteps.Count; }
    }

    /// <summary>The name of the step Undo would undo, or null.</summary>
    public string? NextUndoName
    {
        get { return undoSteps.Count > 0 ? undoSteps[undoSteps.Count - 1].Name : null; }
    }

    /// <summary>The name of the step Redo would redo, or null.</summary>
    public string? NextRedoName
    {
        get { return redoSteps.Count > 0 ? redoSteps[redoSteps.Count - 1].Name : null; }
    }

    /// <summary>Adds a new step: clears the redo list, forgets the oldest step beyond MaxSteps.</summary>
    /// <param name="entry">The step just done.</param>
    internal void AddNew(HistoryEntry entry)
    {
        redoSteps.Clear();
        undoSteps.Add(entry);
        if (undoSteps.Count > MaxSteps)
        {
            undoSteps.RemoveAt(0);
        }
    }

    /// <summary>Makes the step just done also hold a change of the lists' folders, so one undo takes both back.</summary>
    /// <param name="before">The folders before it.</param>
    /// <param name="after">The folders after it.</param>
    internal void AddFoldersToLast(FolderBook before, FolderBook after)
    {
        HistoryEntry last = undoSteps[undoSteps.Count - 1];
        last.FoldersBefore = before;
        last.FoldersAfter = after;
    }

    /// <summary>Moves the most recent step from the undo list to the redo list.</summary>
    /// <returns>The step to undo, or null when there is none.</returns>
    internal HistoryEntry? TakeForUndo()
    {
        if (undoSteps.Count == 0)
        {
            return null;
        }

        HistoryEntry entry = undoSteps[undoSteps.Count - 1];
        undoSteps.RemoveAt(undoSteps.Count - 1);
        redoSteps.Add(entry);
        return entry;
    }

    /// <summary>Moves the most recent undone step back to the undo list.</summary>
    /// <returns>The step to redo, or null when there is none.</returns>
    internal HistoryEntry? TakeForRedo()
    {
        if (redoSteps.Count == 0)
        {
            return null;
        }

        HistoryEntry entry = redoSteps[redoSteps.Count - 1];
        redoSteps.RemoveAt(redoSteps.Count - 1);
        undoSteps.Add(entry);
        return entry;
    }

    /// <summary>Forgets every step (for example when another map is opened).</summary>
    internal void Clear()
    {
        undoSteps.Clear();
        redoSteps.Clear();
    }
}
