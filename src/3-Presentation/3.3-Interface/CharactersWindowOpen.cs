// CharactersWindowOpen.cs (subset 3.3 Interface)
//
// WHAT: another part of the CharactersWindow class ("partial class"): how
// the window is opened beside the map without blocking it (ToolWindows.cs),
// one at a time, and how it follows changes made elsewhere.
//
// WHY A FILE OF ITS OWN: CharactersWindow.cs holds the window's layout and
// its buttons; this part only connects it to the main window.

using System;
using System.Threading.Tasks;
using Avalonia.Controls;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The "open beside the map" part of the Characters window (see the file header).</summary>
public sealed partial class CharactersWindow
{
    /// <summary>
    /// Opens the window without blocking the main window (ToolWindows.cs), or
    /// brings the open one to the front, on the character asked for.
    /// </summary>
    /// <param name="owner">The window it is opened from (it then belongs to the main window).</param>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="startId">The character selected at first, or null.</param>
    /// <param name="status">Shows a message in the main window's status line.</param>
    /// <returns>
    /// A task that ends when the window is closed; its result is the character
    /// selected last, or null. When the window was already open, the task ends
    /// at once with null.
    /// </returns>
    public static async Task<string?> ShowAsync(Window owner, EditingSession session, string? startId, Action<string> status)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(status);
        Window main = ToolWindows.MainOf(owner);
        CharactersWindow? open = ToolWindows.FindOpen<CharactersWindow>(main, w => w.session == session);
        if (open != null)
        {
            if (startId != null && (startId != open.SelectedId || open.browser.SelectedIds.Count > 1))
            {
                open.SaveTypedFields();  // the person shown before keeps what was typed
                open.Select(startId);
            }

            open.Activate();
            return null;
        }

        CharactersWindow window = new CharactersWindow(session, status);
        window.browser.Reload(startId);
        window.ShowDetails();
        ToolWindows.FollowChanges(window, session.Editor, window.RefreshAfterChange);
        await ToolWindows.ShowBeside(window, main);
        return window.SelectedId;
    }

    // After any change of the map (ToolWindows.FollowChanges): the list
    // again, and the details too, unless their boxes hold typed changes not
    // saved yet (rebuilding them would lose the typing).
    private void RefreshAfterChange()
    {
        // (When the person shown is gone, Reload selects another one, and the
        // list's SelectionChanged rebuilds the details by itself.)
        bool typing = fieldsChanged?.Invoke() == true;
        browser.Reload(selectedIsEdited: typing);
        if (!typing)
        {
            ShowDetails(lastProblem);
        }
    }
}
