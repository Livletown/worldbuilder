// NameListsWindowOpen.cs (subset 3.3 Interface)
//
// WHAT: another part of the NameListsWindow class ("partial class"): how
// the window is opened beside the map without blocking it (ToolWindows.cs),
// one at a time, and when its working copy is saved: a last time when it
// is closed, and quietly whenever another window is clicked (see
// NameListsWindow.cs, "why the changes are saved when the window closes
// or is left").
//
// WHY A FILE OF ITS OWN: NameListsWindow.cs holds the window's layout and
// its boxes; this part only connects it to the main window and the keeper.

using System;
using System.Threading.Tasks;
using Avalonia.Controls;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The "open beside the map" part of the Name lists window (see the file header).</summary>
public sealed partial class NameListsWindow
{
    /// <summary>
    /// Opens the window without blocking the main window (ToolWindows.cs), or
    /// brings the open one to the front.
    /// </summary>
    /// <param name="owner">The window it is opened from (it then belongs to the main window).</param>
    /// <param name="keeper">The name lists of this computer.</param>
    /// <param name="status">Shows a message in the main window's status line.</param>
    /// <returns>A task that ends when the window is closed (at once when it was already open).</returns>
    public static async Task ShowAsync(Window owner, NameListKeeper keeper, Action<string> status)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(keeper);
        ArgumentNullException.ThrowIfNull(status);
        Window main = ToolWindows.MainOf(owner);
        NameListsWindow? open = ToolWindows.FindOpen<NameListsWindow>(main, w => w.keeper == keeper);
        if (open != null)
        {
            open.Activate();
            return;
        }

        NameListsWindow window = new NameListsWindow(keeper, status);
        await ToolWindows.ShowBeside(window, main);
    }

    // Saves the working copy a last time, when the window is closed.
    private void SaveOnce()
    {
        if (saved)
        {
            return;
        }

        saved = true;
        string? problem = SaveCopy();
        status(problem ?? "Name lists saved (" + working.Lists.Count + (working.Lists.Count == 1 ? " list)." : " lists)."));
    }

    // Another window was clicked: the copy is saved quietly (see the file
    // header), unless the window is closed (then SaveOnce saved it). A
    // rename typed in the name box is applied too, so the list of lists
    // is filled again with the new name.
    private void SaveWhenLeft()
    {
        if (saved)
        {
            return;
        }

        string? before = shownList;
        string? problem = SaveCopy();
        if (shownList != before)
        {
            FillLists(shownList);
        }
        else
        {
            browser.Reload();  // the counts follow the names typed
        }

        if (problem != null && problem != toldProblem)
        {
            status(problem);
        }

        toldProblem = problem;
    }

    // Reads the boxes into the copy and hands it to the keeper (which saves
    // it on this computer). Returns what went wrong, or null.
    private string? SaveCopy()
    {
        ReadBoxes();
        return keeper.Replace(working);
    }
}
