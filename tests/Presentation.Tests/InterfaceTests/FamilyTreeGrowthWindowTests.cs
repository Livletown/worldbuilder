// FamilyTreeGrowthWindowTests.cs
//
// WHAT: moving about in the family tree window (0.72.0): "+" adds relatives
// and keeps the person clicked in place, "−" hides them, a double-click opens
// the character sheet with the dynasty on its first part, "Go to" grows the
// tree, the wheel zooms round the mouse, and the wheel button moves the view.

using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Interface;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class FamilyTreeGrowthWindowTests
{
    [AvaloniaFact]
    public void Plus_grows_the_tree_in_place_minus_folds_it_and_back_undoes_it()
    {
        MainWindow window = OpenWithTwoFamilies();
        try
        {
            FamilyTreeWindow tree = OpenTree(window, "hugh");
            Assert.Equal(3, tree.Grown.Tree.Boxes.Count);  // Robert, Hugh, Emma
            Point before = MiddleOf(tree, "emma");

            PressSign(tree, "Show 2 more relatives");  // Emma's father and brother
            Assert.Equal(5, tree.Grown.Tree.Boxes.Count);
            Assert.Equal("hugh", tree.StartId);
            Assert.Equal("emma", tree.SelectedId);
            AssertNear(before, MiddleOf(tree, "emma"));

            PressSign(tree, "Hide the 2 people reached through Emma");
            Assert.Equal(3, tree.Grown.Tree.Boxes.Count);
            AssertNear(before, MiddleOf(tree, "emma"));
            CharactersWindowTests.Press(tree, "Back");
            Assert.True(tree.Grown.Shows("guy"));
            CharactersWindowTests.Press(tree, "Back");
            Assert.False(tree.Grown.Shows("guy"));
            Assert.Equal("hugh", tree.SelectedId);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void The_window_survives_the_removal_of_the_person_it_started_from()
    {
        MainWindow window = OpenWithTwoFamilies();
        try
        {
            FamilyTreeWindow tree = OpenTree(window, "hugh");
            MapEditor editor = window.Session!.Editor;
            tree.StartFrom("odo");
            Settle();
            editor.Execute(new RemoveCharacterCommand("odo"));
            Settle();
            Assert.Empty(tree.Grown.Tree.Boxes);
            Assert.Contains(CharactersWindowTests.Texts(tree), text => text.StartsWith("This person is no longer on the map", System.StringComparison.Ordinal));

            editor.Execute(new RemoveCharacterCommand("hugh"));
            CharactersWindowTests.Press(tree, "Back");  // to Hugh, removed too
            Assert.Empty(tree.Grown.Tree.Boxes);
            editor.Undo();
            Settle();
            Assert.True(tree.Grown.Shows("hugh"));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Going_to_a_relative_grows_the_tree_and_to_a_stranger_starts_another()
    {
        MainWindow window = OpenWithTwoFamilies();
        try
        {
            FamilyTreeWindow tree = OpenTree(window, "robert");
            _ = FamilyTreeWindow.ShowAsync(window, window.Session!, "guy");  // as "Family tree..." of Guy's sheet does
            Settle();
            Assert.Equal("robert", tree.StartId);
            Assert.Equal("guy", tree.SelectedId);
            Assert.True(tree.Grown.Shows("robert"));
            Assert.True(tree.Grown.Shows("emma"));

            tree.GoToPerson("stranger");
            Settle();
            Assert.Equal("stranger", tree.StartId);
            CharactersWindowTests.Press(tree, "Back");
            Assert.Equal("robert", tree.StartId);
            Assert.True(tree.Grown.Shows("guy"));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void A_double_click_opens_the_character_sheet_with_the_dynasty()
    {
        MainWindow window = OpenWithTwoFamilies();
        try
        {
            FamilyTreeWindow tree = OpenTree(window, "hugh");
            Point emma = MiddleOf(tree, "emma");
            tree.MouseDown(emma, MouseButton.Left);
            tree.MouseUp(emma, MouseButton.Left);
            Settle();
            Assert.Equal("emma", tree.SelectedId);
            Assert.Single(window.OwnedWindows);  // one click only selects

            tree.MouseDown(emma, MouseButton.Left);
            tree.MouseUp(emma, MouseButton.Left);
            Settle();
            CharactersWindow sheet = Assert.Single(window.OwnedWindows.OfType<CharactersWindow>());
            Assert.Equal("emma", sheet.SelectedId);
            Assert.Contains(tree, window.OwnedWindows);
            Assert.Equal(3, tree.Grown.Tree.Boxes.Count);
            Assert.Contains(sheet.GetVisualDescendants().OfType<TextBlock>(), text => text.Text == "Estval" && text.IsEffectivelyVisible);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void The_wheel_zooms_round_the_mouse_and_its_button_moves_the_view()
    {
        MainWindow window = OpenWithTwoFamilies();
        try
        {
            FamilyTreeWindow tree = OpenTree(window, "hugh");
            Point robert = MiddleOf(tree, "robert");
            tree.MouseWheel(robert, new Vector(0, 2));
            Settle();
            Assert.Equal(1.44, tree.Viewer.Zoom, 3);
            AssertNear(robert, MiddleOf(tree, "robert"));
            tree.MouseWheel(robert, new Vector(0, -20));
            Settle();
            Assert.Equal(0.1, tree.Viewer.Zoom, 3);  // the smallest
            AssertNear(robert, MiddleOf(tree, "robert"));

            // From a box, with the wheel button: the view moves, nothing is selected.
            tree.Viewer.SetZoom(1);
            tree.GoToPerson("hugh");  // back in the middle
            Settle();
            Drag(tree, MiddleOf(tree, "robert"), new Vector(-120, 80), MouseButton.Middle);
            Assert.Equal("hugh", tree.SelectedId);

            // From an empty place, with the left button.
            Point hugh = MiddleOf(tree, "hugh");
            Drag(tree, hugh + new Vector(0, 150), new Vector(60, 40), MouseButton.Left);
            AssertNear(hugh + new Vector(60, 40), MiddleOf(tree, "hugh"));
        }
        finally
        {
            window.Close();
        }
    }

    // Presses, moves in two parts, releases; what was under the mouse must follow it.
    private static void Drag(FamilyTreeWindow tree, Point from, Vector by, MouseButton button)
    {
        Point robert = MiddleOf(tree, "robert");
        tree.MouseDown(from, button);
        tree.MouseMove(from + (by / 2));
        tree.MouseMove(from + by);
        tree.MouseUp(from + by, button);
        Settle();
        AssertNear(robert + by, MiddleOf(tree, "robert"));
        tree.MouseMove(from);  // released: nothing moves any more
        Settle();
        AssertNear(robert + by, MiddleOf(tree, "robert"));
    }

    // Robert is the father of Hugh, whose wife Emma has a father, Odo, and a brother, Guy.
    private static MainWindow OpenWithTwoFamilies()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        MapEditor editor = window.Session!.Editor;
        editor.Execute(new AddLineageCommand(new Lineage("ln-e", "Estval", new MapColour(21, 101, 192))));
        editor.Execute(new AddCharacterCommand(new Character("robert", "Robert")));
        editor.Execute(new AddCharacterCommand(new Character("hugh", "Hugh") { FatherId = "robert" }));
        editor.Execute(new AddCharacterCommand(new Character("odo", "Odo")));
        editor.Execute(new AddCharacterCommand(new Character("emma", "Emma") { FatherId = "odo", LineageId = "ln-e" }));
        editor.Execute(new AddCharacterCommand(new Character("guy", "Guy") { FatherId = "odo" }));
        editor.Execute(new AddCharacterCommand(new Character("stranger", "Stranger")));
        editor.Execute(new AddMarriageCommand(new Marriage("m1", "hugh", "emma")));
        return window;
    }

    private static FamilyTreeWindow OpenTree(MainWindow window, string id)
    {
        _ = FamilyTreeWindow.ShowAsync(window, window.Session!, id);
        Settle();
        return Assert.IsType<FamilyTreeWindow>(Assert.Single(window.OwnedWindows));
    }

    private static void Settle()
    {
        Dispatcher.UIThread.RunJobs();
        Dispatcher.UIThread.RunJobs();
    }

    // Where the middle of someone's box is in the window.
    private static Point MiddleOf(FamilyTreeWindow tree, string id)
    {
        tree.UpdateLayout();
        Border box = tree.GetLogicalDescendants().OfType<Border>().Single(border => border.Tag as string == id);
        return box.TranslatePoint(new Point(box.Bounds.Width / 2, box.Bounds.Height / 2), tree)!.Value;
    }

    private static void PressSign(FamilyTreeWindow tree, string tip)
    {
        Button sign = tree.GetLogicalDescendants().OfType<Button>().Single(button => ToolTip.GetTip(button) as string == tip);
        sign.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        Settle();
    }

    private static void AssertNear(Point expected, Point actual)
    {
        Assert.True(Point.Distance(expected, actual) < 2, "Expected " + expected + ", found " + actual);
    }
}
