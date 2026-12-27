// ToolWindowsTests.cs
//
// WHAT: the long-lived windows (Characters, Lineages, Family tree, States,
// Name lists, Hide or show by tag) no longer block the main window
// (ToolWindows.cs): asking for one again brings the open one to the front
// on what was asked; each follows changes made elsewhere (an undo in the
// main window, another date shown); the States window's "Put the selected
// provinces in it" follows the selection on the map; opening another map
// closes the windows of the map that goes, but not the Name lists.

using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Time;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Tests.LookTests;
using Xunit;
using Worldbuilder.Presentation.ObjectLists;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class ToolWindowsTests
{
    [AvaloniaFact]
    public void The_characters_window_is_opened_once_and_follows_an_undo_in_the_main_window()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            EditingSession session = window.Session!;
            MapEditor editor = session.Editor;
            editor.Execute(new AddCharacterCommand(new Character("ch-robert", "Robert")));
            editor.Execute(new AddCharacterCommand(new Character("ch-adela", "Adela")));

            _ = CharactersWindow.ShowAsync(window, session, "ch-robert", message => { });
            Dispatcher.UIThread.RunJobs();
            CharactersWindow characters = Assert.IsType<CharactersWindow>(Assert.Single(window.OwnedWindows));
            Assert.True(window.IsEnabled);  // the main window is still usable
            Assert.Equal("ch-robert", characters.SelectedId);

            // Asked again (for example from the state panel): the same window, on Adela.
            _ = CharactersWindow.ShowAsync(window, session, "ch-adela", message => { });
            Dispatcher.UIThread.RunJobs();
            Assert.Same(characters, Assert.Single(window.OwnedWindows));
            Assert.Equal("ch-adela", characters.SelectedId);

            // An undo made in the main window takes Adela away from the open window.
            Assert.Equal(2, ListedRows(characters));
            editor.Undo();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(1, ListedRows(characters));
            Assert.DoesNotContain("Adela", CharactersWindowTests.Texts(characters));

            // A family tree opened from the Characters window belongs to the main window.
            _ = FamilyTreeWindow.ShowAsync(characters, session, "ch-robert");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(2, window.OwnedWindows.Count);
            characters.Close();
            Dispatcher.UIThread.RunJobs();
            Assert.IsType<FamilyTreeWindow>(Assert.Single(window.OwnedWindows));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void The_family_tree_is_opened_once_and_switches_between_people_and_houses()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            EditingSession session = window.Session!;
            MapEditor editor = session.Editor;
            editor.Execute(new AddLineageCommand(new Lineage("ln-a", "Capet", new MapColour(1, 2, 3))));
            editor.Execute(new AddCharacterCommand(new Character("ch-hugh", "Hugh") { LineageId = "ln-a" }));
            editor.Execute(new AddCharacterCommand(new Character("ch-odo", "Odo")));

            _ = FamilyTreeWindow.ShowAsync(window, session, "ch-hugh");
            Dispatcher.UIThread.RunJobs();
            FamilyTreeWindow tree = Assert.IsType<FamilyTreeWindow>(Assert.Single(window.OwnedWindows));
            Assert.Equal("ch-hugh", tree.SelectedId);

            // The house view asked for: the same window shows it.
            _ = FamilyTreeWindow.ShowHousesAsync(window, session, "ln-a");
            Dispatcher.UIThread.RunJobs();
            Assert.Same(tree, Assert.Single(window.OwnedWindows));
            Assert.True(tree.ShowingHouses);
            Assert.Equal("ln-a", tree.HouseFocusId);

            // Another person asked for: back to the family tree, on Odo.
            _ = FamilyTreeWindow.ShowAsync(window, session, "ch-odo");
            Dispatcher.UIThread.RunJobs();
            Assert.Same(tree, Assert.Single(window.OwnedWindows));
            Assert.False(tree.ShowingHouses);
            Assert.Equal("ch-odo", tree.SelectedId);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void The_states_window_follows_the_selection_and_changes_made_elsewhere()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            EditingSession session = window.Session!;
            MapEditor editor = session.Editor;
            AttributeDefinition states = AttributeDefinition.MakeStates("at-s", "Realms", new LinkKind[0],
                new[] { new PoliticalState("st-a", "Runios", new MapColour(1, 2, 3), null, null) });
            Assert.True(editor.Execute(new CreateAttributeCommand(states)).WasDone);
            session.Selection.ClearSelection();

            _ = StatesWindow.ShowAsync(window, session, "at-s", "st-a", message => { });
            Dispatcher.UIThread.RunJobs();
            StatesWindow statesWindow = Assert.IsType<StatesWindow>(Assert.Single(window.OwnedWindows));
            Assert.False(PutButton(statesWindow).IsVisible);  // nothing selected

            // Both provinces selected on the map while the window is open.
            session.Selection.SelectAll();
            Dispatcher.UIThread.RunJobs();
            Button put = PutButton(statesWindow);
            Assert.True(put.IsVisible);
            Assert.Equal("Put the selected provinces in it (2)", put.Content);
            CharactersWindowTests.Press(statesWindow, "Put the selected provinces in it (2)");
            foreach (Province province in editor.Map.Provinces)
            {
                Assert.Equal("st-a", editor.Attributes.ValueOf("at-s", province.Id)!.ChoiceId);
            }

            // A rename undone in the main window shows in the open window.
            Assert.True(editor.Execute(new ChangeStateCommand("at-s", editor.Attributes.Find("at-s")!.FindState("st-a")!.WithName("Ostland"))).WasDone);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("Ostland", NameBox(statesWindow).Text);
            editor.Undo();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("Runios", NameBox(statesWindow).Text);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Another_map_closes_the_map_windows_but_not_the_name_lists()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            EditingSession session = window.Session!;
            session.Editor.Execute(new AddCharacterCommand(new Character("ch-robert", "Robert")));
            _ = CharactersWindow.ShowAsync(window, session, "ch-robert", message => { });
            _ = LineagesWindow.ShowAsync(window, session, null, message => { });
            _ = NameListsWindow.ShowAsync(window, new NameListKeeper(new NameListsInMemory(NameLibrary.Empty)), message => { });
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(3, window.OwnedWindows.Count);

            window.StartEmptyMap();
            Dispatcher.UIThread.RunJobs();
            Assert.IsType<NameListsWindow>(Assert.Single(window.OwnedWindows));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Typing_survives_changes_elsewhere_and_an_undo_elsewhere_is_never_put_back()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            EditingSession session = window.Session!;
            MapEditor editor = session.Editor;
            editor.Execute(new AddCharacterCommand(new Character("ch-robert", "Robert")));
            editor.Execute(new AddCharacterCommand(new Character("ch-odo", "Odo")));
            _ = CharactersWindow.ShowAsync(window, session, "ch-robert", message => { });
            Dispatcher.UIThread.RunJobs();
            CharactersWindow characters = Assert.IsType<CharactersWindow>(Assert.Single(window.OwnedWindows));

            // Notes typed, then a change made elsewhere: the typing stays in the box.
            TextBox notes = CharactersWindowTests.FindBox(characters, "Notes");
            notes.Text = "Duke of the north";
            Dispatcher.UIThread.RunJobs();
            editor.Execute(new AddCharacterCommand(new Character("ch-emma", "Emma")));
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("Duke of the north", CharactersWindowTests.FindBox(characters, "Notes").Text);
            Assert.Equal(3, ListedRows(characters));

            // Saved by picking another person; only the notes were changed.
            characters.Select("ch-odo");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("Duke of the north", editor.Characters.Find("ch-robert")!.Notes);

            // Odo renamed by the window, the rename undone in the main window:
            // the untouched boxes follow, and picking another person saves nothing.
            TextBox name = CharactersWindowTests.FindBox(characters, "Name");
            name.Text = "Odo the Great";
            CharactersWindowTests.Press(characters, "Save changes");
            Assert.Equal("Odo the Great", editor.Characters.Find("ch-odo")!.Name);
            editor.Undo();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("Odo", CharactersWindowTests.FindBox(characters, "Name").Text);
            characters.Select("ch-robert");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("Odo", editor.Characters.Find("ch-odo")!.Name);
            Assert.True(editor.History.RedoCount > 0);  // the redo list was not cleared by a save
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void A_question_window_blocks_the_main_window_and_the_tool_windows_until_answered()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            EditingSession session = window.Session!;
            _ = CharactersWindow.ShowAsync(window, session, null, message => { });
            Dispatcher.UIThread.RunJobs();
            CharactersWindow characters = Assert.IsType<CharactersWindow>(Assert.Single(window.OwnedWindows));

            // A date asked from the Characters window: everything else waits.
            _ = DateDialog.AskAsync(characters, null, 1000);
            Dispatcher.UIThread.RunJobs();
            Assert.False(window.IsEnabled);
            Assert.False(characters.IsEnabled);
            Window question = Assert.Single(characters.OwnedWindows);
            question.Close();
            Dispatcher.UIThread.RunJobs();
            Assert.True(window.IsEnabled);
            Assert.True(characters.IsEnabled);
        }
        finally
        {
            window.Close();
        }
    }

    // How many people the Characters window lists.
    private static int ListedRows(CharactersWindow characters)
    {
        foreach (ILogical item in characters.GetLogicalDescendants())
        {
            if (item is ObjectBrowser browser)
            {
                return browser.ShownRows.Count;
            }
        }

        throw new Xunit.Sdk.XunitException("No list of characters.");
    }

    private static Button PutButton(Control root)
    {
        foreach (ILogical item in root.GetLogicalDescendants())
        {
            if (item is Button button && ButtonWords.Of(button) is string text && text.StartsWith("Put the selected provinces in it"))
            {
                return button;
            }
        }

        throw new Xunit.Sdk.XunitException("No Put button.");
    }

    // The state's name box (the box of its short name, StateNameBoxes.cs).
    private static TextBox NameBox(Control root)
    {
        return CharactersWindowTests.FindBox(root, "France, or USSR");
    }
}
