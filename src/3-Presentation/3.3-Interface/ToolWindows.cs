// ToolWindows.cs (subset 3.3 Interface)
//
// WHAT: the rules shared by the app's "tool windows": the long-lived
// windows that are kept open beside the map (States, Characters, Lineages,
// Family tree, Name lists, Hide or show by tag). Some smaller windows were
// already shown this way before and keep their own code (the Look window,
// Order of map modes, the state panel's "⚙"): they too belong to the main
// window and are closed by CloseMapWindows.
//   - they are shown WITHOUT BLOCKING the main window (Show, not
//     ShowDialog), so the map and the other windows stay usable;
//   - each belongs to the MAIN window, even when opened from another tool
//     window, so closing the Characters window does not close the family
//     tree opened from it, and every one is found in one place;
//   - one of each kind: asking again brings the open one to the front
//     (FindOpen), instead of piling up copies;
//   - each follows changes made elsewhere (FollowChanges): a command, an
//     undo or a redo in the main window, or another date shown;
//   - they are closed when another map is opened (CloseMapWindows), since
//     they show the map that was open.
//
// WHAT STAYS BLOCKING (AskAsync): the small windows that ask a question
// and wait for the answer before anything happens (OK / Cancel, a date, a
// person to choose, the attribute window with its draft, the export
// choices...). They are short, and the answer would be wrong if the map
// changed underneath. Avalonia's ShowDialog blocks only the window it is
// opened from, so AskAsync also blocks the main window and every tool
// window while the question is open: nothing can change the map meanwhile.
//
// WHY (the project owner's request, December 2026): "windows often block
// me from navigating between them until they are closed".

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Threading;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Opens, finds, refreshes and closes the non-blocking tool windows (see the file header).</summary>
public static class ToolWindows
{
    /// <summary>
    /// The main window a window belongs to: its owner, the owner's owner, and
    /// so on, up to the window that has no owner.
    /// </summary>
    /// <param name="window">Any window of the app.</param>
    /// <returns>The top window (the window itself when it has no owner).</returns>
    public static Window MainOf(Window window)
    {
        ArgumentNullException.ThrowIfNull(window);
        Window top = window;
        while (top.Owner is Window owner)
        {
            top = owner;
        }

        return top;
    }

    /// <summary>
    /// The open tool window of one kind that fits a test, or null.
    /// Example: <c>FindOpen&lt;CharactersWindow&gt;(main, w =&gt; true)</c>.
    /// </summary>
    /// <typeparam name="T">The kind of window.</typeparam>
    /// <param name="main">The main window (see MainOf).</param>
    /// <param name="fits">True for the window wanted (for example the same map).</param>
    /// <returns>The first such window, or null.</returns>
    public static T? FindOpen<T>(Window main, Func<T, bool> fits) where T : Window
    {
        ArgumentNullException.ThrowIfNull(main);
        ArgumentNullException.ThrowIfNull(fits);
        foreach (Window owned in main.OwnedWindows)
        {
            if (owned is T window && fits(window))
            {
                return window;
            }
        }

        return null;
    }

    /// <summary>
    /// Shows a tool window without blocking, owned by the main window, and
    /// gives a task that ends when it is closed (so the caller can still
    /// read what was chosen last, as before).
    /// </summary>
    /// <param name="window">The new tool window.</param>
    /// <param name="main">The main window (see MainOf).</param>
    /// <returns>A task that ends when the window is closed.</returns>
    public static Task ShowBeside(Window window, Window main)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(main);
        TaskCompletionSource closed = new TaskCompletionSource();
        window.Closed += (sender, e) => closed.TrySetResult();
        window.Show(main);
        return closed.Task;
    }

    /// <summary>
    /// Shows a question window (see the file header) and waits for its
    /// answer, with the main window and every tool window blocked meanwhile.
    /// </summary>
    /// <typeparam name="T">The kind of answer.</typeparam>
    /// <param name="dialog">The question window.</param>
    /// <param name="owner">The window it is asked from.</param>
    /// <returns>The answer given to the dialog's Close, or the default (null) when closed otherwise.</returns>
    public static async Task<T> AskAsync<T>(Window dialog, Window owner)
    {
        ArgumentNullException.ThrowIfNull(dialog);
        ArgumentNullException.ThrowIfNull(owner);
        List<Window> blocked = BlockAll(MainOf(owner));
        try
        {
            return await dialog.ShowDialog<T>(owner);
        }
        finally
        {
            Unblock(blocked);
        }
    }

    /// <summary>Like AskAsync&lt;T&gt;, for a question window that gives no answer through Close.</summary>
    /// <param name="dialog">The question window.</param>
    /// <param name="owner">The window it is asked from.</param>
    /// <returns>A task that ends when the window is closed.</returns>
    public static async Task AskAsync(Window dialog, Window owner)
    {
        ArgumentNullException.ThrowIfNull(dialog);
        ArgumentNullException.ThrowIfNull(owner);
        List<Window> blocked = BlockAll(MainOf(owner));
        try
        {
            await dialog.ShowDialog(owner);
        }
        finally
        {
            Unblock(blocked);
        }
    }

    // Blocks the main window and every window it owns, and the windows
    // those own (the Functions window belongs to the States window);
    // returns those that were usable before, so only they are unblocked
    // afterwards (a window that a question asked earlier still blocks
    // stays blocked). The wiki stays usable: it changes nothing, and it
    // may be needed to answer.
    private static List<Window> BlockAll(Window main)
    {
        List<Window> blocked = new List<Window>();
        List<Window> all = new List<Window> { main };
        for (int i = 0; i < all.Count; i++)  // the list grows while it is read: each window adds those it owns
        {
            all.AddRange(all[i].OwnedWindows);
        }

        foreach (Window window in all)
        {
            if (window.IsEnabled && window is not WikiWindow)
            {
                window.IsEnabled = false;
                blocked.Add(window);
            }
        }

        return blocked;
    }

    private static void Unblock(List<Window> blocked)
    {
        foreach (Window window in blocked)
        {
            window.IsEnabled = true;
        }
    }

    /// <summary>
    /// Calls "refresh" after every change of the map while the window is
    /// open: any command, undo or redo (made in this window, the main window
    /// or another one), and another date shown. Several changes in a row
    /// give one refresh, run after them (posted, so a clicked button is
    /// never removed while it handles its click).
    /// </summary>
    /// <remarks>
    /// The window's own buttons also refresh it after their command, so a
    /// change made in the window is shown twice in a row. That costs a
    /// little time but keeps one simple rule: whatever changed, the window
    /// ends up showing the map as it is.
    /// </remarks>
    /// <param name="window">The tool window.</param>
    /// <param name="editor">The open map's editor.</param>
    /// <param name="refresh">Reads the map again and shows it.</param>
    public static void FollowChanges(Window window, MapEditor editor, Action refresh)
    {
        ArgumentNullException.ThrowIfNull(window);
        ArgumentNullException.ThrowIfNull(editor);
        ArgumentNullException.ThrowIfNull(refresh);
        bool waiting = false;  // a refresh is already posted
        bool closed = false;

        void OnChange()
        {
            if (closed || waiting)
            {
                return;
            }

            waiting = true;
            Dispatcher.UIThread.Post(() =>
            {
                waiting = false;
                if (!closed)
                {
                    refresh();
                }
            });
        }

        EventHandler<ProvinceChanges> changed = (sender, e) => OnChange();
        EventHandler dateShown = (sender, e) => OnChange();
        EventHandler refused = (sender, e) => OnChange();  // view mode (0.48.0): show the true values again
        editor.Changed += changed;
        editor.ShownDateChanged += dateShown;
        editor.EditRefused += refused;
        window.Closed += (sender, e) =>
        {
            closed = true;
            editor.Changed -= changed;
            editor.ShownDateChanged -= dateShown;
            editor.EditRefused -= refused;
        };
    }

    /// <summary>
    /// Calls "edited" each time a box inside an area changes: a text, a
    /// drop-down list or a tick box. A tool window uses it to know whether
    /// its boxes hold typing of the user (to keep) or only what was read
    /// from the map (which may be read again at any time). Filling the boxes
    /// counts too, and Avalonia tells of a text change a moment later, so
    /// after filling them the window forgets those with AfterFilling.
    /// </summary>
    /// <param name="area">The panel holding the boxes (the events bubble up to it).</param>
    /// <param name="edited">Called on each change.</param>
    public static void WatchEdits(Control area, Action edited)
    {
        ArgumentNullException.ThrowIfNull(area);
        ArgumentNullException.ThrowIfNull(edited);
        area.AddHandler(TextBox.TextChangedEvent, (sender, e) => edited());
        area.AddHandler(SelectingItemsControl.SelectionChangedEvent, (sender, e) => edited());
        area.AddHandler(ToggleButton.IsCheckedChangedEvent, (sender, e) => edited());
    }

    /// <summary>
    /// Runs "forget" once the boxes just filled have told of their changes
    /// (posted with a low priority, after Avalonia's own posted events).
    /// Example: <c>ToolWindows.AfterFilling(() =&gt; detailsEdited = false)</c>.
    /// </summary>
    /// <param name="forget">Sets the window's "edited" flag back to false.</param>
    public static void AfterFilling(Action forget)
    {
        ArgumentNullException.ThrowIfNull(forget);
        Dispatcher.UIThread.Post(forget, DispatcherPriority.Background);
    }

    /// <summary>
    /// Asks every open tool window holding typing not saved yet to save it
    /// into the map (IHoldsTypedText): called before the map is saved and
    /// before the app asks whether to drop unsaved changes.
    /// </summary>
    /// <param name="main">The main window.</param>
    public static void SaveTypedText(Window main)
    {
        ArgumentNullException.ThrowIfNull(main);
        foreach (Window owned in new List<Window>(main.OwnedWindows))
        {
            if (owned is IHoldsTypedText holder)
            {
                holder.SaveTypedText();
            }
        }
    }

    /// <summary>
    /// Closes the windows of the main window that show the open map, before
    /// another map is opened: States, Characters, Dynasties, Family tree,
    /// Hide by tag, and also the Look window, Order of map modes and
    /// the state panel's "⚙" (their own closing code then finds them closed
    /// already, which is harmless). The Name lists, Settings,
    /// Keyboard, Updates and Wiki windows stay: they belong to the app, not to a map.
    /// </summary>
    /// <param name="main">The main window.</param>
    public static void CloseMapWindows(Window main)
    {
        ArgumentNullException.ThrowIfNull(main);

        // A copy: closing a window takes it out of OwnedWindows.
        List<Window> open = new List<Window>(main.OwnedWindows);
        foreach (Window window in open)
        {
            if (window is not NameListsWindow && window is not SettingsWindow && window is not KeyboardWindow && window is not WikiWindow && window is not UpdateWindow)
            {
                window.Close();
            }
        }
    }
}
