// ParliamentWindowOpen.cs (subset 3.3 Interface)
//
// WHAT: another part of the ParliamentWindow class ("partial class"): how
// the window is opened beside the map without blocking it
// (ToolWindows.cs), one at a time, and how it follows changes made
// elsewhere (a new member, a value changed, another date shown, Ctrl+Z).
//
// WHY ONE WINDOW AT A TIME: like the other tool windows (ToolWindows.cs,
// "one of each kind"); asking for another function's parliament shows it
// in the open window, whose "Function" list switches between them.

using System;
using System.Threading.Tasks;
using Avalonia.Controls;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The "open beside the map" part of the parliament view (see the file header).</summary>
public sealed partial class ParliamentWindow
{
    /// <summary>
    /// Opens the parliament view of a function without blocking the main
    /// window, or brings the open one to the front showing that function.
    /// </summary>
    /// <param name="owner">The window it is opened from (it then belongs to the main window).</param>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="functionId">The function to show.</param>
    /// <param name="status">Shows a message in the main window's status line.</param>
    /// <returns>The window, already shown (the open one when there was one).</returns>
    public static ParliamentWindow Open(Window owner, EditingSession session, string functionId, Action<string> status)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(session);
        ArgumentException.ThrowIfNullOrEmpty(functionId);
        ArgumentNullException.ThrowIfNull(status);
        Window main = ToolWindows.MainOf(owner);
        ParliamentWindow? open = ToolWindows.FindOpen<ParliamentWindow>(main, w => w.session == session);
        if (open != null)
        {
            open.ShowFunction(functionId);
            open.Activate();
            return open;
        }

        ParliamentWindow window = new ParliamentWindow(session, functionId, status);
        window.Refresh();
        ToolWindows.FollowChanges(window, session.Editor, window.Refresh);
        Task closed = ToolWindows.ShowBeside(window, main);
        _ = closed;  // nothing to read when it closes
        return window;
    }

    /// <summary>A "Parliament view..." button opening the view of a function (the Functions window shows it).</summary>
    /// <param name="owner">The window holding the button.</param>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="functionId">The function to show.</param>
    /// <param name="status">Shows a message in the main window's status line.</param>
    /// <returns>The button.</returns>
    public static Button MakeOpenButton(Window owner, EditingSession session, string functionId, Action<string> status)
    {
        Button button = new Button { Content = "Parliament view..." };
        ToolTip.SetTip(button, "Show its seats as a parliament, coloured by party, faith or dynasty, with a legend");
        button.Click += (sender, e) => Open(owner, session, functionId, status);
        return button;
    }
}
