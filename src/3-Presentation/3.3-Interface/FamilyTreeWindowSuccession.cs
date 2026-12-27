// FamilyTreeWindowSuccession.cs (subset 3.3 Interface)
//
// WHAT: another part of the FamilyTreeWindow class ("partial class"): the tree
// of the holders of one office ("See succession" in the Offices window,
// 0.82.0, the project owner's request). Every holder is shown with their number
// and years in office, and the relatives between two holders, paler. Holders
// of no common family stand in trees of their own, side by side, in the order of
// time (SuccessionFamilies.cs and TreeFamilies.cs, subset 1.9).
//
// WHY IN THE FAMILY TREE WINDOW: it is the same tree with another start, so "+",
// "−", "Go to...", "Start from here", "Back", the zoom and the mouse all work
// in it without being written twice. The tree follows the holders: a next holder
// just appointed appears at once.

using System;
using System.Collections.Generic;
using Avalonia.Controls;
using Worldbuilder.Model.Characters;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The succession part of the family tree window (see the file header).</summary>
public sealed partial class FamilyTreeWindow
{
    private const string SuccessionHelp =
        "Strong boxes: the holders, with their number and their years in office.\n"
        + "Pale boxes: the relatives between them.\n"
        + "Families without a tie of at most 12 steps stand side by side, in the order of time.\n"
        + PeopleHelp;

    /// <summary>The office whose holders are shown, or null while another tree is.</summary>
    public string? OfficeId
    {
        get { return ShowingHouses ? null : growth.OfficeId; }
    }

    /// <summary>
    /// Shows the holders of an office, in a new window beside the main one or in
    /// the family tree window already open ("Back" then returns to its tree).
    /// </summary>
    /// <param name="owner">The window it is opened from (it then belongs to the main window).</param>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="officeId">The office's ID (a StateFunction).</param>
    /// <returns>The window, already shown.</returns>
    public static FamilyTreeWindow OpenSuccession(Window owner, EditingSession session, string officeId)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(session);
        ArgumentException.ThrowIfNullOrEmpty(officeId);
        Window main = ToolWindows.MainOf(owner);
        FamilyTreeWindow? open = FindOpen(main, session);
        if (open != null)
        {
            open.ShowSuccession(officeId);
            open.Activate();
            return open;
        }

        FamilyTreeWindow window = new FamilyTreeWindow(session, "", null);
        window.ShowSuccession(officeId);
        window.FollowDateShown();  // FamilyTreeWindowOpen.cs
        _ = ToolWindows.ShowBeside(window, main);  // nothing to read when it closes
        return window;
    }

    // Draws the tree of the holders, with the latest one selected and in the middle.
    private void ShowSuccession(string officeId)
    {
        ShowingHouses = false;
        CharacterBook book = session.Editor.Characters;
        List<string> holders = SuccessionFamilies.HoldersOf(book, officeId);
        string latest = holders.Count == 0 ? "" : holders[holders.Count - 1];
        if (growth.OfficeId == officeId)
        {
            Redraw();  // already this tree: keep what was opened in it
            GoToPerson(latest);
            return;
        }

        Grow(FamilyTreeGrowth.OfOffice(officeId), latest);
        ShowInTheMiddle(latest);
    }

    // The title and the line above the tree.
    private void WriteSuccessionTexts(string officeId)
    {
        StateFunction? office = session.Editor.Characters.FindFunction(officeId);
        Title = "Succession" + (office == null ? "" : ": " + office.ShownName);
        if (office == null)
        {
            dateText.Text = "This office is no longer on the map: use Go to... to pick a person.";
            return;
        }

        int count = SuccessionFamilies.HoldersOf(session.Editor.Characters, officeId).Count;
        dateText.Text = count == 0
            ? "Nobody has held this office yet."
            : CountWords.Of(count, "holder") + ", numbered in the order of time.";
        int claims = session.Editor.Characters.ClaimsOn(officeId).Count;
        if (claims > 0)
        {
            dateText.Text += " Those who claim it are marked too.";
        }

        if (Grown.Tree.CutShort)
        {
            dateText.Text += TooLarge;
        }
    }
}
