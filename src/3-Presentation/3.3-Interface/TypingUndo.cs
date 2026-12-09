// TypingUndo.cs (subset 3.3 Interface)
//
// WHAT: the undo list INSIDE the history panel's text (0.46.0): Ctrl+Z
// there takes back the last typing, deleting, pasting, bold or bullet;
// Ctrl+Y puts it back. Each entry is the whole text as it was before
// (a RichText, which is never changed, so keeping it is safe).
//
// WHY ITS OWN LIST, AND NOT THE EDITOR'S: AvaloniaEdit's own undo knows
// only the letters, not the bold or italic parts kept beside them
// (RichTextColouring.cs); undoing with it would bring back deleted words
// without their bold. Keeping whole texts is the plain way: a history text
// is a few thousand characters, and the list keeps at most 200 entries.
//
// WHY LETTERS TYPED IN A ROW ARE ONE STEP: as in a word processor, Ctrl+Z
// takes back a run of typing, not one letter at a time. A run ends after
// a pause of more than 1.5 seconds, or when something else is done.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Chronicle;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The undo list of the history text (see the file header).</summary>
internal sealed class TypingUndo
{
    // At most this many steps are kept (the oldest are forgotten).
    private const int MostSteps = 200;

    // A pause longer than this ends a run of typing.
    private static readonly TimeSpan RunPause = TimeSpan.FromSeconds(1.5);

    private readonly List<(RichText Text, int Caret)> undoSteps = new List<(RichText, int)>();
    private readonly List<(RichText Text, int Caret)> redoSteps = new List<(RichText, int)>();
    private bool lastWasTyping;
    private DateTime lastTime = DateTime.MinValue;

    /// <summary>True when there is something to undo.</summary>
    public bool CanUndo => undoSteps.Count > 0;

    /// <summary>True when there is something to redo.</summary>
    public bool CanRedo => redoSteps.Count > 0;

    /// <summary>Keeps the text as it is before a change (unless the change continues a run of typing).</summary>
    /// <param name="before">The text before the change.</param>
    /// <param name="caret">The cursor's position before the change.</param>
    /// <param name="typing">True for one letter typed or deleted (part of a run).</param>
    public void Remember(RichText before, int caret, bool typing)
    {
        DateTime now = DateTime.UtcNow;
        bool continuesRun = typing && lastWasTyping && now - lastTime < RunPause;
        lastWasTyping = typing;
        lastTime = now;
        redoSteps.Clear();
        if (continuesRun)
        {
            return;
        }

        undoSteps.Add((before, caret));
        if (undoSteps.Count > MostSteps)
        {
            undoSteps.RemoveAt(0);
        }
    }

    /// <summary>Takes the last kept text, keeping the present one for redo.</summary>
    /// <param name="now">The text now.</param>
    /// <param name="caret">The cursor's position now.</param>
    /// <returns>The text to show again with its cursor, or null when there is nothing to undo.</returns>
    public (RichText Text, int Caret)? Undo(RichText now, int caret)
    {
        return Move(undoSteps, redoSteps, now, caret);
    }

    /// <summary>Takes back the last undo.</summary>
    /// <param name="now">The text now.</param>
    /// <param name="caret">The cursor's position now.</param>
    /// <returns>The text to show again with its cursor, or null when there is nothing to redo.</returns>
    public (RichText Text, int Caret)? Redo(RichText now, int caret)
    {
        return Move(redoSteps, undoSteps, now, caret);
    }

    /// <summary>Forgets everything (another text is shown).</summary>
    public void Clear()
    {
        undoSteps.Clear();
        redoSteps.Clear();
        lastWasTyping = false;
    }

    // Takes the last entry of one list, and puts the present text on the other.
    private (RichText Text, int Caret)? Move(List<(RichText Text, int Caret)> from, List<(RichText Text, int Caret)> to,
        RichText now, int caret)
    {
        if (from.Count == 0)
        {
            return null;
        }

        (RichText Text, int Caret) step = from[from.Count - 1];
        from.RemoveAt(from.Count - 1);
        to.Add((now, caret));
        lastWasTyping = false;  // the next letter typed starts a new run
        return step;
    }
}
