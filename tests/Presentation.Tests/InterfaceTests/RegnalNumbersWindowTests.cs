// RegnalNumbersWindowTests.cs
//
// WHAT: the numbers of rulers who share a name (format 1.38) in the windows:
// the table of the offices numbers the kings, its menu corrects a number, "Number
// same names" turns them off, and the list of characters and a family tree
// show them too.
// WHY: the numbers are counted in one place (RegnalNumbers.cs, subset 1.9); each
// window must ask for them.

using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.ObjectLists;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class RegnalNumbersWindowTests
{
    // Ten kings of Arles named Harold, father to son, ten years each from the year 1000.
    internal static void TenHarolds(MapEditor editor)
    {
        Assert.True(editor.Execute(new CreateAttributeCommand(AttributeDefinition.MakeStates("at-s", "States", new LinkKind[0],
            new[] { new PoliticalState("st-a", "Arles", new MapColour(1, 2, 3), null, null) }))).WasDone);
        Assert.True(editor.Execute(new AddFunctionCommand(new StateFunction("fn-king", "st-a", "King") { IsHeadOfState = true })).WasDone);
        for (int i = 1; i <= 10; i++)
        {
            string? father = i == 1 ? null : "ch-" + (i - 1);
            Assert.True(editor.Execute(new AddCharacterCommand(new Character("ch-" + i, "Harold") { FatherId = father })).WasDone);
            Assert.True(editor.Execute(new AddHoldingCommand(new Holding("hd-" + i, "ch-" + i, "fn-king") { Start = 990 + (10 * i), End = 1000 + (10 * i) })).WasDone);
        }
    }

    // The buttons of the column Number, one for each line of the table.
    private static List<Button> NumberButtons(Window window)
    {
        return window.GetLogicalDescendants().OfType<Button>().Where(button => button.Flyout is MenuFlyout && button.IsEffectivelyVisible).ToList();
    }

    private static string WordsOn(Button button)
    {
        return string.Join("", ((Control)button.Content!).GetSelfAndLogicalDescendants().OfType<TextBlock>().Select(block => block.Text)).Trim();
    }

    // Opens the menu of one line and chooses.
    private static void ChooseNumber(Window window, int line, string words)
    {
        Button button = NumberButtons(window)[line];
        MenuFlyout menu = (MenuFlyout)button.Flyout!;
        menu.ShowAt(button);
        Dispatcher.UIThread.RunJobs();
        MenuItem item = menu.Items.OfType<MenuItem>().Single(choice => choice.Header as string == words);
        item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        menu.Hide();
        Dispatcher.UIThread.RunJobs();
    }

    private static CheckBox Tick(Window window, string words)
    {
        return window.GetLogicalDescendants().OfType<CheckBox>().Single(box => box.Content as string == words);
    }

    private static List<string> HaroldsIn(Window window)
    {
        return StatesPanelTestsAccess.Texts(window).FindAll(text => text.StartsWith("Harold")).ConvertAll(text => text.Trim());
    }

    [AvaloniaFact]
    public void The_table_of_an_office_numbers_its_holders_and_corrects_a_number()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            MapEditor editor = window.Session!.Editor;
            TenHarolds(editor);
            FunctionsWindow offices = FunctionsWindow.Open(window, window.Session!, "st-a", "Arles", null, message => { });
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new[] { "Harold I", "Harold II", "Harold III" }, HaroldsIn(offices).GetRange(0, 3));

            // The third one becomes Harold V; the next one follows him. One undo step.
            ChooseNumber(offices, 2, "V");
            Assert.Equal(new[] { "Harold II", "Harold V", "Harold VI" }, HaroldsIn(offices).GetRange(1, 3));
            Assert.Equal("V", WordsOn(NumberButtons(offices)[2]));
            editor.Undo();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("Harold III", HaroldsIn(offices)[2]);

            // "No number" takes the second one out of the count.
            ChooseNumber(offices, 1, "No number");
            Assert.Equal(new[] { "Harold I", "Harold", "Harold II" }, HaroldsIn(offices).GetRange(0, 3));

            // Unticked: no numbers, no menus.
            Tick(offices, "Number same names").IsChecked = false;
            CharactersWindowTests.Press(offices, "Save");
            Dispatcher.UIThread.RunJobs();
            Assert.False(editor.Characters.FindFunction("fn-king")!.NumbersNames);
            Assert.Empty(NumberButtons(offices));
            Assert.All(HaroldsIn(offices), text => Assert.Equal("Harold", text));
            offices.Close();
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void A_tick_left_alone_follows_the_head_of_state()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            MapEditor editor = window.Session!.Editor;
            TenHarolds(editor);
            FunctionsWindow offices = FunctionsWindow.Open(window, window.Session!, "st-a", "Arles", null, message => { });
            Dispatcher.UIThread.RunJobs();
            Tick(offices, "Head of state").IsChecked = false;
            Assert.False(Tick(offices, "Number same names").IsChecked);  // seen before Save
            CharactersWindowTests.Press(offices, "Save");
            Dispatcher.UIThread.RunJobs();
            StateFunction office = editor.Characters.FindFunction("fn-king")!;
            Assert.Null(office.NumbersNamesChoice);
            Assert.False(office.NumbersNames);
            offices.Close();
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void One_choice_numbers_both_reigns_and_view_mode_refuses_it()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            MapEditor editor = window.Session!.Editor;
            TenHarolds(editor);
            Assert.True(editor.Execute(new AddHoldingCommand(new Holding("hd-again", "ch-1", "fn-king") { Start = 1100, End = 1110 })).WasDone);
            FunctionsWindow offices = FunctionsWindow.Open(window, window.Session!, "st-a", "Arles", null, message => { });
            Dispatcher.UIThread.RunJobs();
            ChooseNumber(offices, 0, "III");
            Assert.Equal(3, editor.Characters.FindHolding("hd-1")!.RegnalNumber);
            Assert.Equal(3, editor.Characters.FindHolding("hd-again")!.RegnalNumber);
            Assert.Equal("Harold III", HaroldsIn(offices)[10]);

            editor.SetViewMode(true);
            ChooseNumber(offices, 0, "Automatic");
            Assert.Equal(3, editor.Characters.FindHolding("hd-1")!.RegnalNumber);
            Assert.Equal("III", WordsOn(NumberButtons(offices)[0]));
            offices.Close();
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Lists_put_the_ninth_after_the_eighth_and_trees_show_the_numbers()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            MapEditor editor = window.Session!.Editor;
            TenHarolds(editor);
            List<ObjectRow> rows = CharacterListing.RowsOf(editor.Characters, null);
            rows.Sort(ListOrder.NameAToZ.Compare!);
            Assert.Equal(new[] { "Harold VIII", "Harold IX", "Harold X" }, rows.GetRange(7, 3).ConvertAll(row => row.Name));

            FamilyTreeDrawing tree = new FamilyTreeDrawing(editor.Characters, new FamilyTreeGrowth("ch-2").Build(editor.Characters, 2, 2), null,
                new FamilyTreeActions(id => { }, id => { }, id => { }, id => { }), window.Session!.PortraitOf);
            List<string?> texts = tree.Canvas.GetLogicalDescendants().OfType<TextBlock>().Select(block => block.Text).ToList();
            Assert.Contains("Harold I", texts);
            Assert.Contains("Harold II", texts);
        }
        finally
        {
            window.Close();
        }
    }
}
