// FamilyTreeWindowOpen.cs (subset 3.3 Interface)
//
// WHAT: another part of the FamilyTreeWindow class ("partial class"): what
// is needed now that the window does not block the main window
// (ToolWindows.cs):
//   - FindOpen: the family tree window already open for this map, if any;
//   - ShowPerson and ShowHouse: the open window asked for a person or a
//     lineage switches to the family tree or the house view. A person is
//     added to the tree already drawn when a family tie leads to them
//     (GoToPerson); the house view is drawn around the lineage;
//   - FollowDateShown: the ages are given at the date shown in the main
//     window, which can now change while the tree is open, so the tree is
//     drawn again then. (Changes of the characters are followed since the
//     tree was made: OnCharactersChanged.)
//
// WHY A FILE OF ITS OWN: FamilyTreeWindow.cs holds the window and its
// drawing; this part only connects it to the other windows.

using System;
using Avalonia.Controls;
using Avalonia.Threading;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The "open beside the map" part of the family tree window (see the file header).</summary>
public sealed partial class FamilyTreeWindow
{
    // The family tree window open for this map's session, or null.
    private static FamilyTreeWindow? FindOpen(Window main, EditingSession session)
    {
        return ToolWindows.FindOpen<FamilyTreeWindow>(main, w => w.session == session);
    }

    /// <summary>Shows the family tree (not the house view) with a person selected.</summary>
    /// <param name="characterId">The person; nothing happens when they are not in the map.</param>
    public void ShowPerson(string characterId)
    {
        if (session.Editor.Characters.Find(characterId) == null)
        {
            return;
        }

        if (ShowingHouses)
        {
            if (StartId.Length == 0)
            {
                SelectedId = characterId;  // no tree of people yet: it starts from this person
            }

            SwitchMode();  // to the family tree, around the person shown before
        }

        if (OfficeId != null)
        {
            StartFrom(characterId);  // asked for a person, not for the succession shown now ("Back" returns to it)
            return;
        }

        GoToPerson(characterId);
    }

    /// <summary>Shows the house view drawn around a lineage.</summary>
    /// <param name="lineageId">The lineage; nothing happens when it is not in the map.</param>
    public void ShowHouse(string lineageId)
    {
        if (session.Editor.Characters.FindLineage(lineageId) == null)
        {
            return;
        }

        if (!ShowingHouses)
        {
            SwitchMode();  // to the house view, around the shown person's lineage
        }

        CentreOnHouse(lineageId);
    }

    // Draws the tree again when the main window shows another date (the ages change).
    private void FollowDateShown()
    {
        EventHandler redraw = (sender, e) => Dispatcher.UIThread.Post(Redraw);
        session.Editor.ShownDateChanged += redraw;
        Closed += (sender, e) => session.Editor.ShownDateChanged -= redraw;
    }
}
