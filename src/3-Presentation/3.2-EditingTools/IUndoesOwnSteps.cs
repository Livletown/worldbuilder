// IUndoesOwnSteps.cs
//
// WHAT: an extra promise a tool can make: "I have steps of my own that
// Ctrl+Z should take back BEFORE the map's undo history" (the project
// owner's request after 0.15.0: "Ctrl-Z while editing, moving background
// or adding nodes with Draw straight"). Examples:
//   - Draw straight: the nodes clicked so far (the line is not drawn yet);
//   - Edit shape: a drag still going on (the mouse button still down);
//   - Move image: the image's last moves (the image is not part of the
//     map's undo history, MapEditorBackground.cs says why).
// EditingSession.Undo and Redo ask the tool in use first; only when it
// has nothing of its own to take back does the map's history undo.
//
// WHY AN INTERFACE: the session does not need to know each tool; a tool
// with no steps of its own simply does not have this promise.

namespace Worldbuilder.Presentation.EditingTools;

/// <summary>A tool whose own unfinished steps Ctrl+Z takes back first (see the file header).</summary>
public interface IUndoesOwnSteps
{
    /// <summary>Takes back the tool's last own step, if it has one.</summary>
    /// <returns>What was taken back, for the status line (for example "the last node"), or null when the tool
    /// had nothing of its own: the map's history is then undone instead.</returns>
    string? UndoOwnStep();

    /// <summary>Puts back the tool's own step last taken back, if any.</summary>
    /// <returns>What was put back, or null when there is none: the map's history is then redone instead.</returns>
    string? RedoOwnStep();

    /// <summary>Forgets the own steps that Redo could put back. Called when Ctrl+Z went past the tool's own
    /// steps to the map's history: Ctrl+Y must then redo that map step, not an older own step.</summary>
    void ForgetRedo();
}
