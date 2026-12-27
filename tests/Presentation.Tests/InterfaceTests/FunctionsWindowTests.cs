// FunctionsWindowTests.cs
//
// WHAT: the Functions window with a long list (100 kings): it opens beside
// the main window without blocking it, the table counts the holders, the
// name search and the years narrow it, the "Holder" title sorts it by
// name, "Generate all dates" with "until death" dates every reign in one
// undo step, "Add holder..." offers the
// people alive when the new holder starts, and the window follows an undo made outside it. A picture
// of it is saved for people (artifacts/visual-tests/functions-window.png).

using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Time;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Tests.LookTests;
using Xunit;
using Worldbuilder.Presentation.ObjectLists;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class FunctionsWindowTests
{
    // 100 kings of Arles: "Ruler 1" to "Ruler 100"; ruler i reigns from 1000 + 10i and dies in 1005 + 10i.
    private static void HundredKings(MapEditor editor)
    {
        Assert.True(editor.Execute(new CreateAttributeCommand(AttributeDefinition.MakeStates("at-s", "States", new LinkKind[0],
            new[] { new PoliticalState("st-a", "Arles", new MapColour(1, 2, 3), null, null) }))).WasDone);
        Assert.True(editor.Execute(new AddFunctionCommand(new StateFunction("fn-king", "st-a", "King") { IsHeadOfState = true })).WasDone);
        for (int i = 1; i <= 100; i++)
        {
            string id = "ch-" + i;
            Assert.True(editor.Execute(new AddCharacterCommand(new Character(id, "Ruler " + i) { Death = new CharacterDate(1005 + (10 * i), "") })).WasDone);
            Assert.True(editor.Execute(new AddHoldingCommand(new Holding("hd-" + i, id, "fn-king") { Start = 1000 + (10 * i) })).WasDone);
        }
    }

    private static void Type(Window target, string placeholder, string text)
    {
        TextBox box = CharactersWindowTests.FindBox(target, placeholder);
        box.Text = text;
        box.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Enter });
        Dispatcher.UIThread.RunJobs();
    }

    // The holders' names in the order of the table's lines.
    private static List<string> Lines(Window target)
    {
        return StatesPanelTestsAccess.Texts(target).FindAll(text => text.StartsWith("Ruler "));
    }

    [AvaloniaFact]
    public void A_hundred_kings_can_be_found_sorted_and_dated_in_one_step()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            MapEditor editor = window.Session!.Editor;
            HundredKings(editor);
            FunctionsWindow functions = FunctionsWindow.Open(window, window.Session!, "st-a", "Arles", null, message => { });
            Dispatcher.UIThread.RunJobs();
            Assert.Contains(functions, window.OwnedWindows);
            Assert.True(window.IsEnabled);  // not a dialog: the map stays usable
            Assert.Equal("fn-king", functions.ShownFunctionId);
            Assert.Contains("100 holders", StatesPanelTestsAccess.Texts(functions));
            Assert.Equal(100, Lines(functions).Count);

            // "Ruler 9" finds 9 and 90 to 99; the years 1300 to 1320 keep the three who reign then (29 died in 1295).
            Type(functions, "Find a holder (part of a name)", "Ruler 9");
            Assert.Contains("Showing 11 of 100 holders", StatesPanelTestsAccess.Texts(functions));

            // A nickname is found with or without its marks, and so is the name typed without it.
            Character king = editor.Characters.Find(editor.Characters.FindHolding("hd-1")!.CharacterId)!;
            editor.Execute(new ChangeCharacterCommand(king with { Name = "Charles Karling", Nickname = "The Bold" }));
            Dispatcher.UIThread.RunJobs();
            foreach (string search in new[] { "\"The Bold\"", "karling “the", "charles karling" })
            {
                Type(functions, "Find a holder (part of a name)", search);
                Assert.Contains("Showing 1 of 100 holders", StatesPanelTestsAccess.Texts(functions));
            }

            editor.Undo();
            Dispatcher.UIThread.RunJobs();
            Type(functions, "Find a holder (part of a name)", "");
            Type(functions, "first year", "1300");
            Type(functions, "last year", "1320");
            Assert.Equal(new[] { "Ruler 30", "Ruler 31", "Ruler 32" }, Lines(functions).ConvertAll(text => text.Split("  ")[0]));
            Type(functions, "first year", "");
            Type(functions, "last year", "");

            // The "Holder" title sorts by name; a second click reverses.
            CharactersWindowTests.Press(functions, "Holder");
            Assert.StartsWith("Ruler 1  ", Lines(functions)[0]);
            Assert.StartsWith("Ruler 2  ", Lines(functions)[1]);
            CharactersWindowTests.Press(functions, "Holder");
            Assert.StartsWith("Ruler 100  ", Lines(functions)[0]);

            // "Generate all dates", until death: each reign ends at the death, the next starts there.
            foreach (Avalonia.LogicalTree.ILogical item in Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(functions))
            {
                if (item is CheckBox box && box.Content as string == "until death")
                {
                    box.IsChecked = true;
                }
            }

            CharactersWindowTests.Press(functions, "Generate all dates");
            Assert.Equal(1015, editor.Characters.FindHolding("hd-1")!.End);
            Assert.Equal(1015, editor.Characters.FindHolding("hd-2")!.Start);
            Assert.Equal(2005, editor.Characters.FindHolding("hd-100")!.End);

            // One Ctrl+Z (here: the editor's undo, as the main window does) takes it all back; the window follows.
            editor.Undo();
            Dispatcher.UIThread.RunJobs();
            Assert.Null(editor.Characters.FindHolding("hd-1")!.End);
            Assert.Equal(1020, editor.Characters.FindHolding("hd-2")!.Start);
            Assert.Contains(StatesPanelTestsAccess.Texts(functions), text => text == "100 holders");

            // Without the tick: random ends, still a chain.
            foreach (Avalonia.LogicalTree.ILogical item in Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(functions))
            {
                if (item is CheckBox box && box.Content as string == "until death")
                {
                    box.IsChecked = false;
                }
            }

            CharactersWindowTests.Press(functions, "Generate all dates");
            Holding first = editor.Characters.FindHolding("hd-1")!;
            Assert.InRange(first.End!.Value, 1011, 1015);
            Assert.Equal(first.End, editor.Characters.FindHolding("hd-2")!.Start);

            // A picture for people (artifacts/visual-tests/functions-window.png).
            Dispatcher.UIThread.RunJobs();
            RenderingTests.MapImages.Save(functions.CaptureRenderedFrame()!, "functions-window.png");
            functions.Close();
        }
        finally
        {
            window.Close();
        }
    }

    // "Add holder..." offers the people alive when the new king starts (0.56.0).
    [AvaloniaFact]
    public void A_new_holder_is_chosen_among_the_people_alive_then()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            MapEditor editor = window.Session!.Editor;
            HundredKings(editor);
            editor.Execute(new AddCharacterCommand(new Character("ch-heir", "Heir") { Birth = new CharacterDate(1980, ""), Death = new CharacterDate(2040, "") }));
            editor.Execute(new AddCharacterCommand(new Character("ch-late", "Late") { Birth = new CharacterDate(2100, "") }));
            editor.Execute(new AddDateCommand(new HistoryDate("dt-1500", "Year 1500", 1500)));
            editor.ShowDate("dt-1500");
            FunctionsWindow functions = FunctionsWindow.Open(window, window.Session!, "st-a", "Arles", null, message => { });
            Dispatcher.UIThread.RunJobs();

            // The last king dies in 2005: his successor starts then, and only the heir is alive.
            CharactersWindowTests.Press(functions, "Add holder...");
            CharacterChooserWindow chooser = Assert.IsType<CharacterChooserWindow>(Assert.Single(functions.OwnedWindows));
            Assert.Equal("Who holds King from 2005?", chooser.Title);
            ObjectBrowser browser = Browser(chooser);
            Assert.Equal("ch-heir", Assert.Single(browser.ShownRows).Id);
            Assert.Equal("alive, 25", browser.ShownRows[0].Note);
            RenderingTests.MapImages.Save(chooser.CaptureRenderedFrame()!, "choose-holder.png");

            // Another year, then no filter at all.
            CharactersWindowTests.FindBox(chooser, "a year, such as 1066").Text = "2100";
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("ch-late", Assert.Single(browser.ShownRows).Id);
            CharactersWindowTests.Press(chooser, "Clear");
            Assert.Equal(102, browser.ShownRows.Count);
            Assert.Equal("alive, 25", FindRow(browser, "ch-heir").Note);  // still told in 2005, not at the date shown (1500)

            // Ages are asked for at that same date.
            CharactersWindowTests.FindBox(chooser, "youngest").Text = "25";
            CharactersWindowTests.FindBox(chooser, "oldest").Text = "25";
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("ch-heir", Assert.Single(browser.ShownRows).Id);
            Assert.Contains(CharactersWindowTests.Texts(chooser), text => text.EndsWith("ages at 2005"));
            CharactersWindowTests.Press(chooser, "Clear");

            // One row at a time here, although there is a filter.
            Assert.DoesNotContain(Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(chooser), item => item is Button button && ButtonWords.Of(button) == "Select all shown");

            browser.Reload("ch-heir");
            CharactersWindowTests.Press(chooser, "Choose");
            Holding added = editor.Characters.Holdings[100];
            Assert.Equal("ch-heir", added.CharacterId);
            Assert.Equal(2005, added.Start);
            functions.Close();
        }
        finally
        {
            window.Close();
        }
    }

    // Several seats: the date shown on the map; and no date at all: everyone.
    [AvaloniaFact]
    public void A_holder_starts_at_the_date_shown_or_without_a_date()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            MapEditor editor = window.Session!.Editor;
            HundredKings(editor);
            editor.Execute(new AddFunctionCommand(new StateFunction("fn-peer", "st-a", "Peer") { Seats = 3 }));
            editor.Execute(new AddDateCommand(new HistoryDate("dt-1500", "Year 1500", 1500)));
            FunctionsWindow functions = FunctionsWindow.Open(window, window.Session!, "st-a", "Arles", "fn-peer", message => { });
            Dispatcher.UIThread.RunJobs();

            CharactersWindowTests.Press(functions, "Add holder...");
            CharacterChooserWindow chooser = Assert.IsType<CharacterChooserWindow>(Assert.Single(functions.OwnedWindows));
            Assert.Equal("Who holds Peer?", chooser.Title);
            Assert.Equal(100, Browser(chooser).ShownRows.Count);
            Browser(chooser).Reload("ch-1");
            CharactersWindowTests.Press(chooser, "Choose");
            Assert.Null(editor.Characters.Holdings[100].Start);

            editor.ShowDate("dt-1500");
            Dispatcher.UIThread.RunJobs();
            CharactersWindowTests.Press(functions, "Add holder...");
            chooser = Assert.IsType<CharacterChooserWindow>(Assert.Single(functions.OwnedWindows));
            Assert.Equal("Who holds Peer from 1500?", chooser.Title);
            Assert.Equal(51, Browser(chooser).ShownRows.Count);  // rulers 50 to 100 die after 1500
            Browser(chooser).Reload("ch-60");
            CharactersWindowTests.Press(chooser, "Choose");
            Assert.Equal(1500, editor.Characters.Holdings[101].Start);
            functions.Close();
        }
        finally
        {
            window.Close();
        }
    }

    private static ObjectRow FindRow(ObjectBrowser browser, string id)
    {
        foreach (ObjectRow row in browser.ShownRows)
        {
            if (row.Id == id)
            {
                return row;
            }
        }

        throw new Xunit.Sdk.XunitException("No row for '" + id + "'.");
    }

    private static ObjectBrowser Browser(Window target)
    {
        foreach (Avalonia.LogicalTree.ILogical item in Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(target))
        {
            if (item is ObjectBrowser browser)
            {
                return browser;
            }
        }

        throw new Xunit.Sdk.XunitException("No list of characters.");
    }
}
