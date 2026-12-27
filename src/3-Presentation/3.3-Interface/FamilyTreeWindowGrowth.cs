// FamilyTreeWindowGrowth.cs (subset 3.3 Interface)
//
// WHAT: another part of the FamilyTreeWindow class ("partial class"): the
// tree of people and how it GROWS (0.72.0; the growth itself is worked out
// by FamilyTreeGrowth, subset 1.9):
//   - "+" shows the relatives of a person still hidden, "−" hides the
//     people reached through them; the person clicked keeps their place on
//     the screen, so the eyes do not have to search for them;
//   - a click selects a person, a double-click opens their character sheet
//     (the Characters window);
//   - "Go to..." (and "Family tree..." in the Characters window) adds the
//     person with the relatives in between; only someone tied to nobody
//     shown, or too far for the tree's 1,000 people, starts a new tree;
//   - "Start from here" draws a new tree around the person selected;
//   - "Back" returns to the tree before each of these.
//
// WHY (the project owner's request, December 2026): each click used to draw
// another tree, and one lost one's bearings.

using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The growing tree of the family tree window (see the file header).</summary>
public sealed partial class FamilyTreeWindow
{
    private const string PeopleHelp =
        "+ on a person: show their other relatives.\n"
        + "− on a person: hide the people reached through them.\n"
        + "Click: select. Double-click: open the character sheet.\n"
        + "Start from here: a new tree around the person selected.\n"
        + MouseHelp;

    private const string TooLarge = " The tree is too large: some people are left out (hide some with −, or show fewer generations).";

    private const string MouseHelp =
        "Wheel: zoom.\nDrag with the wheel button, or from an empty place: move.";

    private readonly Stack<(FamilyTreeGrowth Growth, string SelectedId)> before = new Stack<(FamilyTreeGrowth Growth, string SelectedId)>();
    private readonly Button startHereButton = new Button { Content = "Start from here" };
    private FamilyTreeGrowth growth;
    private GrownTree? lastBuilt;
    private (FamilyTreeGrowth Growth, CharacterBook Book, int Up, int Down)? lastBuiltFrom;
    private FamilyTreeDrawing? drawnPeople;  // null while the dynasties are shown

    /// <summary>The person selected (thick frame), or "" when the window was opened on the dynasties.</summary>
    public string SelectedId { get; private set; }

    /// <summary>The person the tree started from; "" for the tree of an office.</summary>
    public string StartId
    {
        get { return growth.StartId; }
    }

    /// <summary>The tree of people drawn last, with who can be opened or folded (for the tests).</summary>
    public GrownTree Grown { get; private set; } = GrownTree.Empty;

    private Button MakeStartHereButton()
    {
        ToolTip.SetTip(startHereButton, "Draw a new tree around the person selected");
        startHereButton.Click += (sender, e) => StartFrom(SelectedId);
        return startHereButton;
    }

    /// <summary>Selects a person shown.</summary>
    /// <param name="characterId">The person; nothing happens when they are not in the tree.</param>
    public void Select(string characterId)
    {
        if (!Grown.Shows(characterId))
        {
            return;
        }

        SelectedId = characterId;
        drawnPeople?.Select(characterId);
        startHereButton.IsEnabled = CanStartHere;
    }

    /// <summary>"+": shows the relatives of a person still hidden.</summary>
    /// <param name="characterId">The person, shown in the tree.</param>
    public void OpenPerson(string characterId)
    {
        Grow(growth.With(TreeStepKind.Open, characterId), characterId);
    }

    /// <summary>"−": hides the people reached through a person.</summary>
    /// <param name="characterId">The person, shown in the tree.</param>
    public void FoldPerson(string characterId)
    {
        Grow(growth.With(TreeStepKind.Fold, characterId), characterId);
    }

    /// <summary>
    /// Goes to a person: selects them when they are shown; else adds them,
    /// the relatives in between and their own relatives; else, when no family
    /// tie leads to them (or the tree has no room for the way), starts a new tree around them.
    /// </summary>
    /// <param name="characterId">The person; nothing happens when they are not on the map.</param>
    public void GoToPerson(string characterId)
    {
        if (session.Editor.Characters.Find(characterId) == null)
        {
            return;
        }

        if (!Grown.Shows(characterId))
        {
            FamilyTreeGrowth reached = growth.With(TreeStepKind.Reach, characterId).With(TreeStepKind.Open, characterId);
            if (!Build(reached).Shows(characterId))
            {
                StartFrom(characterId);
                return;
            }

            Grow(reached, characterId);
        }

        Select(characterId);
        ShowInTheMiddle(characterId);
    }

    /// <summary>Starts a new tree around a person ("Back" returns to the one before).</summary>
    /// <param name="characterId">The person; nothing happens when they are not on the map.</param>
    public void StartFrom(string characterId)
    {
        if (session.Editor.Characters.Find(characterId) == null)
        {
            return;
        }

        Grow(new FamilyTreeGrowth(characterId), characterId);
        ShowInTheMiddle(characterId);
    }

    // False when the tree is already the one "Start from here" would draw.
    private bool CanStartHere
    {
        get { return Grown.Shows(SelectedId) && (growth.OfficeId != null || SelectedId != StartId || growth.Steps.Count > 0); }
    }

    // Takes the next tree, remembers the one before, and selects a person.
    private void Grow(FamilyTreeGrowth next, string selectId)
    {
        if (StartId.Length > 0 || growth.OfficeId != null)  // "" when the window was opened on the dynasties: no tree to return to
        {
            before.Push((growth, SelectedId));
        }

        growth = next;
        SelectedId = selectId;
        Redraw();
    }

    private void GoBackInTree()
    {
        if (before.Count == 0)
        {
            return;
        }

        (growth, string selectedBefore) = before.Pop();
        if (!Build(growth).Shows(SelectedId))
        {
            SelectedId = selectedBefore;
        }

        // The person selected keeps their place; then the one selected
        // before is selected again, and brought back when out of sight.
        Redraw();
        Select(selectedBefore);
        if (drawnPeople?.CentreOf(selectedBefore) is Point centre && !new Rect(scroller.Bounds.Size).Contains(PlaceOf(centre)))
        {
            ShowInTheMiddle(selectedBefore);
        }
    }

    // The tree after its steps. The last one is kept: "Back" and "Go to..."
    // ask twice for the same tree, and another date shown changes only the ages.
    private GrownTree Build(FamilyTreeGrowth tree)
    {
        int up = (int)(upBox.Value ?? StartGenerations);
        int down = (int)(downBox.Value ?? StartGenerations);
        CharacterBook book = session.Editor.Characters;  // never changed: another book is another object
        if (lastBuilt == null || lastBuiltFrom != (tree, book, up, down))
        {
            lastBuilt = tree.Build(book, up, down);
            lastBuiltFrom = (tree, book, up, down);
        }

        return lastBuilt;
    }

    // Draws the tree of people. The person selected keeps their place on the screen.
    private void RedrawPeople()
    {
        CharacterBook book = session.Editor.Characters;
        Point? oldPlace = drawnPeople?.CentreOf(SelectedId) is Point centre ? PlaceOf(centre) : null;
        Grown = Build(growth);
        if (!Grown.Shows(SelectedId) && Grown.Tree.Boxes.Count > 0)
        {
            SelectedId = Grown.Tree.Boxes[0].CharacterId;  // the start person or the first holder, when the one selected is hidden or no longer on the map
            oldPlace = null;
        }

        HistoryDate? shown = session.Editor.Timed.Timeline.Find(session.Editor.ShownDateId);
        FamilyTreeActions actions = new FamilyTreeActions(Select, OpenSheet, OpenPerson, FoldPerson);
        drawnPeople = new FamilyTreeDrawing(book, Grown, shown?.Order, actions, session.PortraitOf,
            growth.OfficeId == null ? null : SuccessionFamilies.MarksOf(book, growth.OfficeId));
        ShowDrawing(drawnPeople.Canvas);  // FamilyTreeWindowZoom.cs
        Select(SelectedId);
        WriteTexts(book.Find(StartId), shown);
        if (oldPlace != null && drawnPeople.CentreOf(SelectedId) is Point newCentre)
        {
            ShowAt(newCentre, oldPlace.Value);  // FamilyTreeWindowMove.cs
        }
        else
        {
            ShowInTheMiddle(SelectedId);
        }
    }

    private void WriteTexts(Character? start, HistoryDate? shown)
    {
        Title = "Family tree" + (start == null ? "" : ": " + session.Editor.Characters.WholeNameOf(start));
        backButton.IsEnabled = before.Count > 0;
        startHereButton.IsEnabled = CanStartHere;
        if (growth.OfficeId != null)
        {
            WriteSuccessionTexts(growth.OfficeId);  // FamilyTreeWindowSuccession.cs
            return;
        }

        if (start == null)
        {
            dateText.Text = "This person is no longer on the map: use Go to... to pick another.";
            return;
        }

        dateText.Text = shown == null ? "Show a date in the main window to see ages." : "Ages in " + shown.Label + ".";
        if (Grown.Tree.CutShort)
        {
            dateText.Text += TooLarge;
        }
    }

    private void ShowInTheMiddle(string characterId)
    {
        if (drawnPeople?.CentreOf(characterId) is Point centre)
        {
            ShowAt(centre, MiddleOfView);
        }
    }

    // A double-click: the Characters window on this person, beside the tree.
    private void OpenSheet(string characterId)
    {
        if (ToolWindows.MainOf(this) is MainWindow main)
        {
            _ = main.ShowCharacterAsync(characterId);  // MainWindowWorld.cs; not awaited: both stay open
        }
    }
}
