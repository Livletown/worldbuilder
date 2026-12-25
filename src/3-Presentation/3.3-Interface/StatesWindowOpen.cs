// StatesWindowOpen.cs (subset 3.3 Interface)
//
// WHAT: another part of the StatesWindow class ("partial class"): what is
// needed now that the window does not block the main window (ToolWindows.cs):
//   - ShowAsync: opened beside the map, one per States attribute; asked
//     again, the open one comes to the front on the state asked for;
//   - "Put the selected provinces in it (N)" works on the provinces and
//     cities selected in the map NOW, and its count follows the selection
//     (it is hidden while nothing is selected);
//   - the list and the details are read again after any change made
//     elsewhere (a command, an undo or a redo in the main window, another
//     date shown), so they never show a map that is gone.
//
// WHY (inferred): before, the window blocked the map, so the selection
// could not change while it was open and was read once, at opening.
//
// TYPING IS KEPT: once the user changed a box of the details (a name, a
// "from" number...), a change made elsewhere reads the list again but
// leaves the details as they are, until a button of the window is used or
// another state is picked (detailsEdited).

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia.Controls;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The selection and live-change part of the States window (see the file header).</summary>
public sealed partial class StatesWindow
{
    /// <summary>
    /// Opens the window without blocking the main window (ToolWindows.cs), or
    /// brings the open one of this States attribute to the front, on the
    /// state asked for.
    /// </summary>
    /// <param name="owner">The window it is opened from (it then belongs to the main window).</param>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="attributeId">The States attribute shown.</param>
    /// <param name="startStateId">The state selected at first, or null.</param>
    /// <param name="status">Shows a message in the main window's status line.</param>
    /// <returns>A task that ends when the window is closed (at once when it was already open).</returns>
    public static async Task ShowAsync(Window owner, EditingSession session, string attributeId, string? startStateId, Action<string> status)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(session);
        Window main = ToolWindows.MainOf(owner);
        StatesWindow? open = ToolWindows.FindOpen<StatesWindow>(main, w => w.session == session && w.attributeId == attributeId);
        if (open != null)
        {
            if (startStateId != null && (open.browser.SelectedRow?.Id != startStateId || open.browser.SelectedIds.Count > 1))
            {
                open.browser.Reload(startStateId);  // reported by the list: the details follow
            }

            open.Activate();
            return;
        }

        StatesWindow window = new StatesWindow(session, attributeId, status);
        window.browser.Reload(startStateId);
        window.FollowMap();
        await ToolWindows.ShowBeside(window, main);
    }

    // Made once and put back in the details each time they are rebuilt (ShowDetails).
    private readonly Button putButton = new Button();

    // True once the user changed a box of the details shown (see the file header).
    private bool detailsEdited;

    // Connects the window to the map while it is open: changes, selection, the Put button.
    private void FollowMap()
    {
        putButton.Click += (sender, e) => PutSelectedInState();
        ToolWindows.WatchEdits(details, () => detailsEdited = true);
        UpdatePutButton();
        ToolWindows.FollowChanges(this, session.Editor, RefreshAfterChange);
        EventHandler selectionChanged = (sender, e) => UpdatePutButton();
        session.Selection.SelectionChanged += selectionChanged;
        Closed += (sender, e) => session.Selection.SelectionChanged -= selectionChanged;
    }

    // The selected provinces, then the selected cities, that still exist (as the side panel does).
    private List<string> SelectedOwners()
    {
        List<string> owners = new List<string>();
        foreach (string provinceId in session.Selection.Selected)
        {
            if (session.Editor.Map.HasProvince(provinceId))
            {
                owners.Add(provinceId);
            }
        }

        foreach (string cityId in session.Selection.SelectedCities)
        {
            if (session.Editor.Features.FindCity(cityId) != null)
            {
                owners.Add(cityId);
            }
        }

        return owners;
    }

    // Shows the button only with something selected, with how many.
    private void UpdatePutButton()
    {
        int count = SelectedOwners().Count;
        putButton.Content = "Put the selected provinces in it (" + count + ")";
        putButton.IsVisible = count > 0;
    }

    // "Put the selected provinces in it": one undo step for every selected province and city.
    private void PutSelectedInState()
    {
        PoliticalState? state = browser.SelectedIds.Count != 1 ? null : Current()?.FindState(browser.SelectedIds[0]);
        List<string> owners = SelectedOwners();
        if (state != null && owners.Count > 0)
        {
            Run(new SetAttributeValueCommand(attributeId, owners, AttributeValue.FromState(state.Id), session.Editor.Features));
        }
    }

    // After any change of the map (ToolWindows.FollowChanges): the title,
    // the list (with its counts) and the details again, on the same state,
    // unless the user typed in the details (see the file header). An old
    // refusal message goes: it was about the map before the change.
    private void RefreshAfterChange()
    {
        Title = "States: " + (Current()?.Name ?? "");
        browser.Reload();
        UpdatePutButton();  // a removed province is no longer counted
        if (!detailsEdited)
        {
            ShowDetails();
        }
        else
        {
            leagueBrowser?.Reload();  // the leagues' list holds no typing: it always follows
        }
    }
}
