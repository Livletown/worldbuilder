// IHoldsTypedText.cs (subset 3.3 Interface)
//
// WHAT: a tool window whose boxes can hold typing not saved into the map
// yet (the Characters and Lineages windows: their "Save changes" boxes).
//
// WHY: these windows do not block the main window (ToolWindows.cs), so the
// map can be saved, or another map opened, while something is typed there.
// The main window first asks every such window to save its typing
// (ToolWindows.SaveTypedText), so the typing is part of the saved file, or
// counts as an unsaved change when the app asks "Save changes?".

namespace Worldbuilder.Presentation.Interface;

/// <summary>A tool window that can save typing not saved yet (see the file header).</summary>
public interface IHoldsTypedText
{
    /// <summary>Saves what the user typed and did not save yet, as one undo step; does nothing when nothing was typed.</summary>
    void SaveTypedText();
}
