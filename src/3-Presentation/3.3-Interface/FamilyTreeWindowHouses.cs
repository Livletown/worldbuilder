// FamilyTreeWindowHouses.cs (subset 3.3 Interface)
//
// WHAT: another part of the FamilyTreeWindow class ("partial class"): the
// HOUSE VIEW (format 1.14, spec 4, the project owner's "dynasty of
// dynasties"): boxes are lineages, lines go from older lineages down to
// the branches and houses that come from them; a house born of two
// lineages has a line from each. Laid out by LineageTreeLayout (subset
// 1.9), drawn by LineageTreeDrawing.cs.
//   - "Dynasties" switches the window to it, around the lineage of the person
//     shown; "People" switches back to the family tree;
//   - a click on a box draws the view around that lineage; "Back" and
//     "Go to..." work on lineages while the house view is shown.
//
// WHY IN THE SAME WINDOW (the spec, section 4): going from a person to
// their house and back is one click, without a second window to manage.

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia.Controls;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The house view part of the family tree window (see the file header).</summary>
public sealed partial class FamilyTreeWindow
{
    private const string HousesHelp = "Click a dynasty: draw the tree around it.\n" + MouseHelp;

    private readonly Stack<string> visitedHouses = new Stack<string>();
    private readonly Button modeButton = new Button();

    /// <summary>True while the house view (lineages) is shown instead of the family tree (people).</summary>
    public bool ShowingHouses { get; private set; }

    /// <summary>The lineage the house view is drawn around, or null before it is first shown.</summary>
    public string? HouseFocusId { get; private set; }

    /// <summary>The house view drawn last (for the tests).</summary>
    public LineageTree HouseTree { get; private set; } = LineageTree.Empty;

    /// <summary>
    /// Opens the window on the house view without blocking the main window
    /// (ToolWindows.cs), or brings the open one to the front, on the house
    /// view of the lineage asked for.
    /// </summary>
    /// <param name="owner">The window it is opened from (it then belongs to the main window).</param>
    /// <param name="session">The open map's editing session.</param>
    /// <param name="lineageId">The lineage shown first.</param>
    /// <returns>
    /// A task that ends when the window is closed; its result is the lineage
    /// the view was last drawn around. When the window was already open, the
    /// task ends at once with null.
    /// </returns>
    public static async Task<string?> ShowHousesAsync(Window owner, EditingSession session, string lineageId)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(session);
        ArgumentException.ThrowIfNullOrEmpty(lineageId);
        Window main = ToolWindows.MainOf(owner);
        FamilyTreeWindow? open = FindOpen(main, session);
        if (open != null)
        {
            open.ShowHouse(lineageId);  // FamilyTreeWindowOpen.cs
            open.Activate();
            return null;
        }

        FamilyTreeWindow window = new FamilyTreeWindow(session, null, lineageId);
        window.FollowDateShown();
        await ToolWindows.ShowBeside(window, main);
        return session.Editor.Characters.FindLineage(window.HouseFocusId) == null ? null : window.HouseFocusId;
    }

    /// <summary>Draws the house view around another lineage ("Back" returns to the one before).</summary>
    /// <param name="lineageId">The lineage.</param>
    public void CentreOnHouse(string lineageId)
    {
        if (lineageId == HouseFocusId || session.Editor.Characters.FindLineage(lineageId) == null)
        {
            return;
        }

        if (HouseFocusId != null)
        {
            visitedHouses.Push(HouseFocusId);
        }

        HouseFocusId = lineageId;
        Redraw();
    }

    /// <summary>
    /// Switches between the family tree and the house view. To the house
    /// view: around the shown person's lineage (else the lineage shown
    /// before, else the first one). To the family tree: around the person
    /// shown before, else the first member of the lineage, else the first person.
    /// </summary>
    public void SwitchMode()
    {
        CharacterBook book = session.Editor.Characters;
        if (!ShowingHouses)
        {
            string? lineageId = book.Find(SelectedId)?.LineageId ?? book.FindLineage(HouseFocusId)?.Id;
            if (lineageId == null && book.Lineages.Count > 0)
            {
                lineageId = book.Lineages[0].Id;
            }

            if (lineageId == null)
            {
                dateText.Text = "This map has no dynasties yet: add some with World > Dynasties...";
                return;
            }

            HouseFocusId = lineageId;
            ShowingHouses = true;
        }
        else
        {
            string? personId = book.Find(SelectedId)?.Id;
            if (personId == null && HouseFocusId != null)
            {
                List<Character> members = book.MembersOf(HouseFocusId);
                personId = members.Count > 0 ? members[0].Id : null;
            }

            if (personId == null && book.Characters.Count > 0)
            {
                personId = book.Characters[0].Id;
            }

            if (personId == null)
            {
                dateText.Text = "This map has no characters yet: add some with World > Characters...";
                return;
            }

            ShowingHouses = false;
            if (Grown.Shows(personId) || growth.StartId == personId)
            {
                SelectedId = personId;
            }
            else
            {
                StartFrom(personId);
                return;
            }
        }

        Redraw();
    }

    // Draws the house view around HouseFocusId.
    private void RedrawHouses()
    {
        CharacterBook book = session.Editor.Characters;
        Lineage? focus = book.FindLineage(HouseFocusId);
        Title = "Dynasty tree" + (focus == null ? "" : ": " + focus.FullName);
        backButton.IsEnabled = visitedHouses.Count > 0;
        HouseTree = focus == null ? LineageTree.Empty : LineageTreeLayout.Build(book, focus.Id);
        drawnPeople = null;
        LineageTreeDrawing drawing = new LineageTreeDrawing(book, HouseTree, CentreOnHouse);
        ShowDrawing(drawing.Canvas);  // FamilyTreeWindowZoom.cs
        dateText.Text = focus == null
            ? "This dynasty no longer exists: use Go to... to pick another."
            : "Parents above, branches below.";
        if (HouseTree.CutShort)
        {
            dateText.Text += " The view is too large: some dynasties are left out.";
        }

        ShowAt(drawing.FocusCentre, MiddleOfView);  // FamilyTreeWindowMove.cs
    }
}
