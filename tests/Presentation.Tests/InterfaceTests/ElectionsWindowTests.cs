// ElectionsWindowTests.cs (tests of subset 3.3 Interface)
//
// WHAT: World > Elections: uses the window as a person would, with a real mouse
// and keyboard sent through the window. The simulation itself is tested in
// Model.Tests (ElectionTests).

using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Tests.WikiTests;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

/// <summary>Tests of the Elections window.</summary>
public sealed class ElectionsWindowTests
{
    /// <summary>A click on a card adds a country that runs at once; Undo takes it away and the cards are back.</summary>
    [AvaloniaFact]
    public void A_card_adds_a_country_that_runs()
    {
        (MainWindow window, ElectionsWindow elections) = Open(null);
        Button card = elections.GetVisualDescendants().OfType<Button>().First(button => Words(button).Contains("A century of reforms"));
        Click(elections, Middle(card, elections));
        ElectionsWikiPictures.Wait(elections);

        Assert.NotNull(elections.Desk.Society);
        Assert.NotNull(elections.Desk.History);
        Assert.Single(window.Session!.Editor.Societies.Societies);
        window.Session.Editor.Undo();
        ElectionsWikiPictures.Wait(elections);
        Assert.Null(elections.Desk.Society);
        Assert.Contains(elections.GetVisualDescendants().OfType<Button>(), button => button.IsEffectivelyVisible && Words(button).Contains("Almost empty"));
        window.Close();
    }

    /// <summary>A press and a move in a box of the table of parties sets a leaning, in one undo step.</summary>
    [AvaloniaFact]
    public void A_leaning_is_dragged()
    {
        (MainWindow window, ElectionsWindow elections) = Open(ReadySocieties.Make(3, "Valmere", 1900, 1950, 1));
        elections.Pages.SelectedIndex = 1;
        Dispatcher.UIThread.RunJobs();
        LeaningCell cell = elections.GetVisualDescendants().OfType<LeaningCell>().First();
        elections.MouseDown(Place(cell, cell.PlaceOf(0), elections), MouseButton.Left);
        elections.MouseMove(Place(cell, cell.PlaceOf(1), elections));
        elections.MouseMove(Place(cell, cell.PlaceOf(2), elections));
        Assert.Empty(elections.Desk.Society!.Leanings.All);  // only shown until the button is let go
        elections.MouseUp(Place(cell, cell.PlaceOf(2), elections), MouseButton.Left);
        ElectionsWikiPictures.Wait(elections);

        Assert.Equal(2, Assert.Single(elections.Desk.Society!.Leanings.All).Value);
        Assert.Same(cell, elections.GetVisualDescendants().OfType<LeaningCell>().First());  // the table is not made again
        window.Session!.Editor.Undo();
        ElectionsWikiPictures.Wait(elections);
        Assert.Empty(elections.Desk.Society!.Leanings.All);
        Assert.Equal(0, cell.Value);
        window.Close();
    }

    /// <summary>"or" is dragged into the rule, a question into its first empty place, its value ticked in the list, then the question is dragged out.</summary>
    [AvaloniaFact]
    public void Blocks_are_dragged_into_the_rule_and_out_of_it()
    {
        (MainWindow window, ElectionsWindow elections) = OpenRule();
        Assert.Empty(Rule(elections).Blocks);

        Drag(elections, Middle(Board(elections).Pieces.Children[2], elections), Middle(Slots(elections)[0], elections));
        RuleGroup or = Assert.IsType<RuleGroup>(Assert.Single(Rule(elections).Blocks));
        Assert.Equal(RuleGroupKind.Any, or.Kind);
        Assert.Equal(2, Slots(elections).Count);

        Drag(elections, Left(Board(elections).Pieces.Children[0], elections), Middle(Slots(elections)[1], elections));
        or = Assert.IsType<RuleGroup>(Assert.Single(Rule(elections).Blocks));
        RuleIs question = Assert.IsType<RuleIs>(Assert.Single(or.Blocks));
        Assert.Empty(question.ValueIds);

        // The list of values opened by itself: tick "Towns" and close it.
        CheckBox towns = Board(elections).OpenList!.GetLogicalDescendants().OfType<CheckBox>().First(box => box.GetLogicalDescendants().OfType<TextBlock>().Any(text => text.Text == "Towns"));
        towns.IsChecked = true;
        Board(elections).OpenList!.Close();
        Dispatcher.UIThread.RunJobs();
        or = (RuleGroup)Rule(elections).Blocks[0];
        Assert.Single(((RuleIs)or.Blocks[0]).ValueIds);

        // The question is taken by its point and dropped far from the rule: it is removed.
        RuleHexagon shown = Board(elections).Stack.GetVisualDescendants().OfType<RuleHexagon>().First(one => one.Rule is RuleIs);
        Drag(elections, Left(shown, elections), Middle(Board(elections).Pieces.Children[1], elections));
        Assert.Empty(((RuleGroup)Rule(elections).Blocks[0]).Blocks);
        window.Close();
    }

    /// <summary>A click on the pieces, without dragging: a question goes in, "not" takes the rule in, "and" takes it in again, the next question fills its place.</summary>
    [AvaloniaFact]
    public void A_click_on_a_piece_adds_it()
    {
        (MainWindow window, ElectionsWindow elections) = OpenRule();
        ClickPiece(elections, 0);
        Assert.IsType<RuleIs>(Assert.Single(Rule(elections).Blocks));
        ClickPiece(elections, 3);
        Assert.Equal(RuleGroupKind.None, Rule(elections).Kind);
        ClickPiece(elections, 1);
        Assert.Equal(RuleGroupKind.All, Rule(elections).Kind);
        Assert.Single(Slots(elections));
        ClickPiece(elections, 0);
        RuleGroup and = Assert.IsType<RuleGroup>(Assert.Single(Rule(elections).Blocks));
        Assert.Collection(and.Blocks, one => Assert.Equal(RuleGroupKind.None, ((RuleGroup)one).Kind), one => Assert.IsType<RuleIs>(one));
        Assert.Empty(Slots(elections));
        window.Close();
    }

    /// <summary>"and" dropped on a question takes it in; a question dropped before another one goes first.</summary>
    [AvaloniaFact]
    public void A_question_is_taken_in_and_blocks_keep_their_order()
    {
        (MainWindow window, ElectionsWindow elections) = OpenRule();
        ClickPiece(elections, 0);
        VoterRule first = Rule(elections).Blocks[0];
        RuleHexagon shown = Board(elections).Stack.GetVisualDescendants().OfType<RuleHexagon>().Single();
        Drag(elections, Left(Board(elections).Pieces.Children[0], elections), Left(shown, elections));
        Assert.Same(first, Rule(elections).Blocks[1]);
        Board(elections).OpenList!.Close();
        Dispatcher.UIThread.RunJobs();

        shown = Board(elections).Stack.GetVisualDescendants().OfType<RuleHexagon>().First(one => ReferenceEquals(one.Rule, first));
        Drag(elections, Middle(Board(elections).Pieces.Children[2], elections), Middle(shown, elections));
        RuleGroup or = Assert.IsType<RuleGroup>(Rule(elections).Blocks[1]);
        Assert.Same(first, Assert.Single(or.Blocks));
        window.Close();
    }

    /// <summary>Escape gives a drag up: the block stays where it was, and letting the button go then does nothing.</summary>
    [AvaloniaFact]
    public void Escape_gives_a_drag_up()
    {
        (MainWindow window, ElectionsWindow elections) = OpenRule();
        ClickPiece(elections, 0);
        RuleGroup before = Rule(elections);
        Point from = Left(Board(elections).Stack.GetVisualDescendants().OfType<RuleHexagon>().Single(), elections);
        Point outside = Middle(Board(elections).Pieces.Children[1], elections);
        elections.MouseMove(from);
        elections.MouseDown(from, MouseButton.Left);
        elections.MouseMove(outside, RawInputModifiers.LeftMouseButton);
        elections.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.LeftMouseButton);
        elections.MouseUp(outside, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
        Assert.True(elections.IsVisible);
        Assert.Same(before, Rule(elections));
        window.Close();
    }

    /// <summary>Undo while the list of values is open: the ticks of the list do not bring the old rule back.</summary>
    [AvaloniaFact]
    public void An_old_list_of_values_does_not_undo_an_undo()
    {
        (MainWindow window, ElectionsWindow elections) = OpenRule();
        Click(elections, Left(Board(elections).Pieces.Children[0], elections));
        PickList list = Board(elections).OpenList!;
        list.GetLogicalDescendants().OfType<CheckBox>().First().IsChecked = true;
        window.Session!.Editor.Undo();
        Dispatcher.UIThread.RunJobs();
        list.Close();
        Dispatcher.UIThread.RunJobs();
        Assert.Empty(Rule(elections).Blocks);

        // The list of values opens once, not each time one comes back to the page.
        Click(elections, Left(Board(elections).Pieces.Children[0], elections));
        list = Board(elections).OpenList!;
        list.Close();
        elections.Pages.SelectedIndex = 1;
        Dispatcher.UIThread.RunJobs();
        elections.Pages.SelectedIndex = 2;
        Dispatcher.UIThread.RunJobs();
        Assert.Same(list, Board(elections).OpenList);
        window.Close();
    }

    /// <summary>With fourteen traits the table of parties is folded, a search shows the values found, and typing keeps the box.</summary>
    [AvaloniaFact]
    public void Many_traits_are_folded_and_found()
    {
        (MainWindow window, ElectionsWindow elections) = Open(ManyTraitsPictures.Country());
        ElectionsWikiPictures.Wait(elections);
        Assert.NotNull(elections.Desk.History);
        elections.Pages.SelectedIndex = 1;
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(9, elections.GetVisualDescendants().OfType<LeaningCell>().Count());  // only the line Everybody
        TextBox find = elections.GetVisualDescendants().OfType<TextBox>().Single(box => box.Name == "FindTrait");
        Click(elections, Middle(find, elections));
        elections.KeyTextInput("ma");
        elections.KeyTextInput("rsh");
        Dispatcher.UIThread.RunJobs();
        Assert.Equal("marsh", find.Text);
        Assert.Equal(18, elections.GetVisualDescendants().OfType<LeaningCell>().Count());  // Marsh folk and Marsh

        find.Text = "";
        Dispatcher.UIThread.RunJobs();
        Button fold = elections.GetVisualDescendants().OfType<Button>().Single(button => button.Name == "Fold:tr-Sex");
        Click(elections, Middle(fold, elections));
        Assert.Equal(27, elections.GetVisualDescendants().OfType<LeaningCell>().Count());
        window.Close();
    }

    /// <summary>A number typed, then a click on a button without Enter: both the number and the button count.</summary>
    [AvaloniaFact]
    public void Typing_then_clicking_a_button_keeps_both()
    {
        (MainWindow window, ElectionsWindow elections) = Open(ReadySocieties.Make(3, "Valmere", 1900, 1950, 1));
        NumberField people = elections.GetVisualDescendants().OfType<NumberField>().First(field => field.Name == "People");
        Click(elections, Middle(people, elections));
        people.SelectAll();
        elections.KeyTextInput("5,000,000");
        Button add = elections.GetVisualDescendants().OfType<Button>().First(button => button.Content as string == "+ Add a trait");
        int before = elections.Desk.Society!.Traits.Count;
        Click(elections, Middle(add, elections));
        ElectionsWikiPictures.Wait(elections);

        Assert.Equal(5_000_000, elections.Desk.Society!.People);
        Assert.Equal(before + 1, elections.Desk.Society!.Traits.Count);
        window.Close();
    }

    /// <summary>A country that cannot run says why instead of showing old results.</summary>
    [AvaloniaFact]
    public void A_country_that_cannot_run_says_why()
    {
        Society society = ReadySocieties.Make(3, "Valmere", 1900, 1950, 1);
        (MainWindow window, ElectionsWindow elections) = Open(society);
        window.Session!.Editor.Execute(new PutSocietyCommand("Remove parties", society with { Parties = new List<Party>() }));
        ElectionsWikiPictures.Wait(elections);
        Assert.Null(elections.Desk.History);
        Assert.NotEqual("", elections.Desk.Problem);
        Assert.Contains(elections.Results.GetVisualDescendants().OfType<TextBlock>(), text => text.IsEffectivelyVisible && (text.Text ?? "").Contains(elections.Desk.Problem));
        window.Close();
    }

    /// <summary>Numbers are read as people write them, in English or in French.</summary>
    /// <param name="typed">What is typed.</param>
    /// <param name="whole">Whether decimals are refused.</param>
    /// <param name="expected">The number read.</param>
    [Theory]
    [InlineData("1,5", false, 1.5)]
    [InlineData("1.5", false, 1.5)]
    [InlineData("20,000,000", false, 20000000.0)]
    [InlineData("20 000", true, 20000.0)]
    [InlineData("20,000", true, 20000.0)]
    [InlineData("12 %", false, 12.0)]
    [InlineData("many", false, null)]
    public void Numbers_are_read_as_people_write_them(string typed, bool whole, double? expected)
    {
        Assert.Equal(expected, NumberField.Read(typed, whole));
    }

    /// <summary>The steps of the years under the chart are round.</summary>
    [Fact]
    public void Steps_are_round()
    {
        Assert.Equal(20, ElectionChart.RoundStep(13), 9);
        Assert.Equal(0.5, ElectionChart.RoundStep(0.3), 9);
        Assert.Equal(100, ElectionChart.RoundStep(100), 9);
    }

    private static (MainWindow Window, ElectionsWindow Elections) Open(Society? society)
    {
        MainWindow window = WikiPictures.OpenWorld();
        if (society != null)
        {
            window.Session!.Editor.Execute(new PutSocietyCommand("Add country", society));
        }

        window.FindControl<MenuItem>("ElectionsMenuItem")!.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        ElectionsWindow elections = window.OwnedWindows.OfType<ElectionsWindow>().Single();
        ElectionsWikiPictures.Wait(elections);
        return (window, elections);
    }

    // The almost empty country, with its first election open.
    private static (MainWindow Window, ElectionsWindow Elections) OpenRule()
    {
        (MainWindow window, ElectionsWindow elections) = Open(ReadySocieties.Make(3, "Valmere", 1900, 1950, 1));
        elections.Height = 1000;
        elections.Pages.SelectedIndex = 2;
        Dispatcher.UIThread.RunJobs();
        return (window, elections);
    }

    private static List<RuleSlot> Slots(ElectionsWindow elections)
    {
        return Board(elections).Stack.GetVisualDescendants().OfType<RuleSlot>().ToList();
    }

    // Clicks on a piece at its left point, where there is no field; then closes the list of values that opened.
    private static void ClickPiece(ElectionsWindow elections, int piece)
    {
        Click(elections, Left(Board(elections).Pieces.Children[piece], elections));
        Board(elections).OpenList?.Close();
        Dispatcher.UIThread.RunJobs();
    }

    // The left point of a hexagon: there is no field there, so the block itself is taken.
    private static Point Left(Control control, Window window)
    {
        return Place(control, new Point(6, control.Bounds.Height / 2), window);
    }

    private static VoterRuleBoard Board(ElectionsWindow elections)
    {
        return elections.Offices.Board!;
    }

    private static RuleGroup Rule(ElectionsWindow elections)
    {
        return elections.Desk.Society!.Elections[0].Laws[0].WhoVotes;
    }

    private static string Words(Visual root)
    {
        return string.Join(" ", root.GetVisualDescendants().OfType<TextBlock>().Select(text => text.Text));
    }

    private static Point Middle(Control control, Window window)
    {
        return Place(control, new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), window);
    }

    private static Point Place(Control control, Point at, Window window)
    {
        return control.TranslatePoint(at, window)!.Value;
    }

    private static void Click(Window window, Point at)
    {
        window.MouseMove(at);
        window.MouseDown(at, MouseButton.Left);
        window.MouseUp(at, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    private static void Drag(Window window, Point from, Point to)
    {
        window.MouseMove(from);
        window.MouseDown(from, MouseButton.Left);
        for (int step = 1; step <= 5; step++)
        {
            window.MouseMove(from + ((to - from) * (step / 5.0)), RawInputModifiers.LeftMouseButton);
        }

        window.MouseUp(to, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }
}
