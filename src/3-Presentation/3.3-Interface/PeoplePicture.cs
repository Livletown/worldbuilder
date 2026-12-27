// PeoplePicture.cs (subset 3.3 Interface)
//
// WHAT: the right side of "Generate people", the same for every maker: a line of
// words that sums up; a band picture along the years when the maker has one; then
// the family tree or the list of the people made, one at a time.
//   - the tree is the one of the Family tree window (same boxes, "+" and "−",
//     zoom and move); the people added stand out by a thicker frame;
//   - under the tree, one line about the person clicked.
//
// WHY THE TREE BEGINS AT ITS TOP, AT A SIZE THAT CAN BE READ: a throne over a
// thousand years does not fit in the window; shown whole, its names would be dots.

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Presentation.Interface;

/// <summary>A family tree to show.</summary>
/// <param name="Book">The characters.</param>
/// <param name="Growth">Which people: around someone, or the holders of an office.</param>
/// <param name="Up">How many generations above.</param>
/// <param name="Down">How many below.</param>
/// <param name="Marks">What to write on the boxes that stand out.</param>
/// <param name="FirstId">The person selected first.</param>
internal sealed record TreeToShow(CharacterBook Book, FamilyTreeGrowth Growth, int Up, int Down, IReadOnlyDictionary<string, string> Marks, string FirstId);

/// <summary>Shows the people made (see the file header).</summary>
internal sealed class PeoplePicture : DockPanel
{
    // Smaller, the names cannot be read (see the file header).
    private const double SmallestZoom = 0.6;

    // Each person reached is one step more to draw the tree: beyond that many, the "+" show the others.
    private const int MostReached = 200;

    private readonly EditingSession session;
    private readonly DrawingViewer viewer = new DrawingViewer();
    private readonly TextBlock summary = new TextBlock { FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap, Margin = new Avalonia.Thickness(0, 0, 0, 6) };
    private readonly TextBlock personText = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Avalonia.Thickness(0, 6, 0, 0), MinHeight = 20 };
    private readonly RadioButton treeButton = MakeSwitch("Family tree");
    private readonly RadioButton listButton = MakeSwitch("List");
    private readonly DockPanel treeSide = new DockPanel();
    private readonly Control listSide;
    private TreeToShow? shown;
    private GrownTree grown = GrownTree.Empty;
    private FamilyTreeDrawing? drawing;

    /// <summary>Creates the picture, empty.</summary>
    /// <param name="session">The open map's editing session (portraits).</param>
    /// <param name="bands">The picture along the years, or null.</param>
    /// <param name="list">The list of the people.</param>
    /// <param name="treeFirst">True to begin with the tree, false with the list.</param>
    /// <param name="beside">Boxes on the line of the switch, or null.</param>
    public PeoplePicture(EditingSession session, Control? bands, Control list, bool treeFirst = true, Control? beside = null)
    {
        this.session = session;
        listSide = list;
        treeButton.IsChecked = treeFirst;
        listButton.IsChecked = !treeFirst;
        treeButton.IsCheckedChanged += (sender, e) => ShowSide();

        StackPanel bar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Margin = new Avalonia.Thickness(0, 4, 0, 6) };
        bar.Children.Add(treeButton);
        bar.Children.Add(listButton);
        StackPanel zoom = viewer.MakeZoomControls();
        zoom.Name = "Zoom";
        bar.Children.Add(zoom);
        if (beside != null)
        {
            bar.Children.Add(beside);
        }

        SetDock(summary, Dock.Top);
        Children.Add(summary);
        if (bands != null)
        {
            SetDock(bands, Dock.Top);
            Children.Add(bands);
        }

        SetDock(bar, Dock.Top);
        Children.Add(bar);
        SetDock(personText, Dock.Bottom);
        treeSide.Children.Add(personText);
        treeSide.Children.Add(viewer);
        Panel both = new Panel();
        both.Children.Add(treeSide);
        both.Children.Add(listSide);
        Children.Add(both);
        treeButton.IsCheckedChanged += (sender, e) => zoom.IsVisible = treeButton.IsChecked == true;
        zoom.IsVisible = treeFirst;
        ShowSide();
    }

    /// <summary>The words above the picture.</summary>
    public string Summary
    {
        get { return summary.Text ?? ""; }
        set { summary.Text = value; }
    }

    /// <summary>The words about the person selected in the tree.</summary>
    public string PersonWords
    {
        get { return personText.Text ?? ""; }
    }

    /// <summary>The tree shown.</summary>
    public GrownTree Grown
    {
        get { return grown; }
    }

    /// <summary>"1 person", "12 people".</summary>
    /// <param name="count">How many.</param>
    /// <returns>The words.</returns>
    public static string PeopleWords(int count)
    {
        return count == 1 ? "1 person" : count.ToString("N0", System.Globalization.CultureInfo.CurrentCulture) + " people";
    }

    /// <summary>A tree that shows these people too, without a click on "+".</summary>
    /// <param name="growth">The tree.</param>
    /// <param name="people">The people; the first 200 are taken.</param>
    /// <returns>The larger tree.</returns>
    public static FamilyTreeGrowth With(FamilyTreeGrowth growth, IEnumerable<Character> people)
    {
        foreach (Character person in people.Take(MostReached))
        {
            growth = growth.With(TreeStepKind.Reach, person.Id);
        }

        return growth;
    }

    /// <summary>Shows a tree from its beginning, or nothing.</summary>
    /// <param name="tree">The tree, or null for none.</param>
    public void ShowTree(TreeToShow? tree)
    {
        shown = tree;
        personText.Text = "";
        if (tree == null)
        {
            drawing = null;
            grown = GrownTree.Empty;
            viewer.ShowDrawing(new Canvas());
            return;
        }

        Draw(tree.FirstId);
        viewer.ShowWhole(SmallestZoom, drawing!.CentreOf(tree.FirstId));
    }

    /// <summary>Selects a person and brings them in the middle; those hidden are shown first.</summary>
    /// <param name="personId">The person.</param>
    public void GoTo(string personId)
    {
        if (shown == null)
        {
            return;
        }

        treeButton.IsChecked = true;
        if (!grown.Shows(personId))
        {
            shown = shown with { Growth = shown.Growth.With(TreeStepKind.Reach, personId) };
            Draw(personId);
        }

        Select(personId);
        if (drawing?.CentreOf(personId) is Avalonia.Point centre)
        {
            viewer.ShowAt(centre, viewer.MiddleOfView);
        }
    }

    private void Draw(string selectedId)
    {
        grown = shown!.Growth.Build(shown.Book, shown.Up, shown.Down);
        FamilyTreeActions actions = new FamilyTreeActions(Select, Select, id => Grow(TreeStepKind.Open, id), id => Grow(TreeStepKind.Fold, id));
        drawing = new FamilyTreeDrawing(shown.Book, grown, null, actions, session.PortraitOf, shown.Marks);
        viewer.ShowDrawing(drawing.Canvas);
        Select(selectedId);
    }

    // "+" and "−": the person clicked keeps their place.
    private void Grow(TreeStepKind step, string personId)
    {
        Avalonia.Point? before = drawing?.CentreOf(personId) is Avalonia.Point old ? viewer.PlaceOf(old) : null;
        shown = shown! with { Growth = shown.Growth.With(step, personId) };
        Draw(personId);
        if (before != null && drawing!.CentreOf(personId) is Avalonia.Point now)
        {
            viewer.ShowAt(now, before.Value);
        }
    }

    private void Select(string personId)
    {
        drawing?.Select(personId);
        Character? person = shown?.Book.Find(personId);
        personText.Text = person == null ? "" : PersonLine.Of(shown!.Book, person);
    }

    private void ShowSide()
    {
        treeSide.IsVisible = treeButton.IsChecked == true;
        listSide.IsVisible = !treeSide.IsVisible;
    }

    private static RadioButton MakeSwitch(string words)
    {
        RadioButton button = new RadioButton { Content = words };
        button.Classes.Add("tool");
        return button;
    }
}
