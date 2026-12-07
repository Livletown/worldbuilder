// FamilyTreeWindowOpen.cs (subset 3.3 Interface)
//
// WHAT: another part of the FamilyTreeWindow class ("partial class"): what
// is needed now that the window does not block the main window
// (ToolWindows.cs):
//   - FindOpen: the family tree window already open for this map, if any;
//   - ShowPerson and ShowHouse: the open window asked again for a person
//     or a lineage switches to the family tree or the house view and is
//     drawn around them ("Back" returns to what was shown before);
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

    /// <summary>Shows the family tree (not the house view) drawn around a person.</summary>
    /// <param name="characterId">The person; nothing happens when they are not in the map.</param>
    public void ShowPerson(string characterId)
    {
        if (session.Editor.Characters.Find(characterId) == null)
        {
            return;
        }

        if (ShowingHouses)
        {
            SwitchMode();  // to the family tree, around the person shown before
        }

        CentreOn(characterId);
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
