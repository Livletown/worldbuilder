// ListsOfTheWindowsTests.cs
//
// WHAT: tests that the lists of states, lineages, attributes and groups
// work as the list of characters does (ObjectBrowserTests.cs): the same
// groupings, copy and paste, several removed at once, folders; and
// pictures of them for the project owner (artifacts/visual-tests).

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.ListFolders;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.ObjectLists;
using Worldbuilder.Presentation.Tests.InterfaceTests;
using Xunit;
using static Worldbuilder.Presentation.Tests.ObjectListTests.ObjectBrowserTests;

namespace Worldbuilder.Presentation.Tests.ObjectListTests;

public sealed class ListsOfTheWindowsTests
{
    [AvaloniaFact]
    public void States_are_grouped_copied_filtered_and_removed_together()
    {
        WithMap((session, main) =>
        {
            _ = StatesWindow.ShowAsync(main, session, "at-s", null, message => { });
            Dispatcher.UIThread.RunJobs();
            Window window = Assert.Single(main.OwnedWindows);
            ObjectBrowser browser = BrowserOf(window);
            GroupBy(browser, "State above");
            Assert.Equal(new[] { "▾France (3)", "  ▾Burgundy (2)", "    Burgundy", "    Dijon", "  France", "Empire" }, Lines(browser));
            Save(window, "lists-states.png");

            // The branch copied: Dijon's copy lies under Burgundy's copy.
            SelectHeading(browser, "Burgundy");
            Press(browser, Key.C, KeyModifiers.Control);
            Press(browser, Key.V, KeyModifiers.Control);
            IReadOnlyList<PoliticalState> states = session.Editor.Attributes.Find("at-s")!.States;
            Assert.Equal(6, states.Count);
            PoliticalState copy = states.Single(state => state.Name == "Dijon (copy)");
            Assert.Equal("Burgundy (copy)", states.Single(state => state.Id == copy.UpperId).Name);

            // The copies are selected: the right side sums them up, one button removes them.
            CharactersWindowTests.Press(window, "Remove these 2 states");
            Assert.Equal(4, session.Editor.Attributes.Find("at-s")!.States.Count);
            PressUndo(window);
            Assert.Equal(6, session.Editor.Attributes.Find("at-s")!.States.Count);
            Assert.Equal(6, browser.ShownRows.Count);
        });
    }

    [AvaloniaFact]
    public void Lineages_have_folders_tags_and_a_founding_date_to_filter_by()
    {
        WithMap((session, main) =>
        {
            _ = LineagesWindow.ShowAsync(main, session, null, message => { });
            Dispatcher.UIThread.RunJobs();
            LineagesWindow window = Assert.IsType<LineagesWindow>(Assert.Single(main.OwnedWindows));
            ObjectBrowser browser = BrowserOf(window);
            Select(browser, "ln-capet", "ln-valois");
            Do(browser, "New folder with the selection...");
            TypeName(browser, "Kings of France");
            Do(browser, "Add tag...");
            TypeName(browser, "Royal");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new[] { "Royal" }, session.Editor.Characters.FindLineage("ln-capet")!.Tags);
            Save(window, "lists-lineages.png");

            GroupBy(browser, "Parent dynasty");
            Assert.Equal(new[] { "▾House Capet (2)", "  House Capet", "  House Valois", "House Welf" }, Lines(browser));

            ComboBox date = browser.GetLogicalDescendants().OfType<ComboBox>().Single(box => box.ItemsSource?.Cast<string>().Contains("at a number...") == true);
            date.SelectedItem = "at a number...";
            Dispatcher.UIThread.RunJobs();
            CharactersWindowTests.FindBox(browser, "a year, such as 1066").Text = "1000";
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new[] { "ln-capet", "ln-welf" }, browser.ShownRows.Select(row => row.Id));  // Welf: no known founding
        });
    }

    [AvaloniaFact]
    public void Attributes_are_grouped_copied_and_deleted_in_the_side_panel()
    {
        WithMap((session, main) =>
        {
            AttributePanel panel = main.FindControl<AttributePanel>("AttributeSidePanel")!;
            ObjectBrowser browser = panel.ListPart.GetLogicalDescendants().OfType<ObjectBrowser>().Single();
            main.FindControl<TabItem>("AttributesTab")!.IsSelected = true;
            Assert.Equal(new[] { "States", "Culture", "Geography" }, Lines(browser));  // in the order made
            Expander choices = browser.GetLogicalDescendants().OfType<Expander>().Single();
            choices.IsExpanded = true;
            Dispatcher.UIThread.RunJobs();
            GroupBy(browser, "Kind");
            Assert.Equal(new[] { "▾Category (1)", "  Culture", "▾Nested groups (1)", "  Geography", "▾States (1)", "  States" }, Lines(browser));
            main.Width = 1280;
            main.Height = 900;
            Save(main, "lists-attributes.png");

            Select(browser, "at-culture", "at-geo");
            Press(browser, Key.C, KeyModifiers.Control);
            Press(browser, Key.V, KeyModifiers.Control);
            Assert.Equal(5, session.Editor.Attributes.Attributes.Count);
            Dispatcher.UIThread.RunJobs();
            Press(browser, Key.Delete);  // the copies are the ones selected
            Assert.Equal(3, session.Editor.Attributes.Attributes.Count);
            Assert.NotNull(session.Editor.Attributes.Find("at-culture"));
        });
    }

    [AvaloniaFact]
    public void Folders_made_in_the_groups_window_reach_the_map_with_the_attribute_in_one_step()
    {
        WithMap((session, main) =>
        {
            AttributePanel panel = main.FindControl<AttributePanel>("AttributeSidePanel")!;
            AttributeDefinition family = session.Editor.Attributes.Find("at-geo")!;
            AttributeDraft draft = AttributeDraft.From(family);
            draft.Folders = new DraftFolders(session.Editor.Folders);
            GroupListWindow window = new GroupListWindow(draft, draft.Levels[0], family);
            window.Show();
            Dispatcher.UIThread.RunJobs();
            Select(window.Browser, "gr-leon", "gr-tregor");
            Do(window.Browser, "New folder with the selection...");
            TypeName(window.Browser, "Brittany");
            Press(window.Browser, Key.C, KeyModifiers.Control);
            SelectHeading(window.Browser, "Brittany");
            Press(window.Browser, Key.V, KeyModifiers.Control);
            Dispatcher.UIThread.RunJobs();
            Save(window, "lists-groups.png");
            window.Close();
            Assert.Empty(session.Editor.Folders.Folders);  // nothing reaches the map before OK

            Assert.True(panel.ChangeAttribute(draft)!.WasDone);
            ListFolder folder = Assert.Single(session.Editor.Folders.Folders);
            Assert.Equal(FolderLists.Groups("at-geo", "lv-area"), folder.ListKey);
            AttributeDefinition after = session.Editor.Attributes.Find("at-geo")!;
            Assert.Equal(5, after.Groups.Count);
            Assert.Equal(4, after.Groups.Count(group => session.Editor.Folders.PlaceOf(group.Id) == folder.Id));
            session.Editor.Undo();
            Assert.Empty(session.Editor.Folders.Folders);
            Assert.Equal(3, session.Editor.Attributes.Find("at-geo")!.Groups.Count);
        });
    }

    [AvaloniaFact]
    public void Several_groupings_in_the_characters_window_make_a_picture()
    {
        WithMap((session, main) =>
        {
            session.Editor.Execute(new AddFolderCommand(new ListFolder("fd-1", FolderLists.Characters, "Main story"), new[] { "philip", "john" }));
            session.Editor.Execute(new AddFolderCommand(new ListFolder("fd-2", FolderLists.Characters, "Dead before the story") { ParentId = "fd-1" }, new[] { "hugh" }));
            session.Editor.Execute(new AddFolderCommand(new ListFolder("fd-3", FolderLists.Characters, "Side characters"), new string[0]));
            _ = CharactersWindow.ShowAsync(main, session, null, message => { });
            Dispatcher.UIThread.RunJobs();
            Window window = Assert.Single(main.OwnedWindows);
            ObjectBrowser browser = BrowserOf(window);
            Assert.Equal(new[] { "▾Main story (3)", "  ▾Dead before the story (1)", "    Hugh", "  John", "  Philip", "▾Side characters (0)", "Otto" }, Lines(browser));
            SelectHeading(browser, "Main story");
            Save(window, "lists-characters.png");
        });
    }

    // Opens a small map with states, lineages, people, a category and a group family.
    private static void WithMap(Action<EditingSession, MainWindow> test)
    {
        ObjectClipboard.Current = null;
        MainWindow main = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            EditingSession session = main.Session!;
            MapEditor editor = session.Editor;
            LinkKind vassal = new LinkKind("lk-1", "Vassal", false);
            Create(editor, AttributeDefinition.MakeStates("at-s", "States", new[] { vassal }, new[]
            {
                new PoliticalState("st-f", "France", new MapColour(40, 70, 200), null, null),
                new PoliticalState("st-b", "Burgundy", new MapColour(170, 40, 60), "st-f", "lk-1"),
                new PoliticalState("st-d", "Dijon", new MapColour(200, 140, 60), "st-b", "lk-1"),
                new PoliticalState("st-e", "Empire", new MapColour(230, 200, 60), null, null),
            }));
            Create(editor, AttributeDefinition.MakeCategory("at-culture", "Culture", new[] { new CategoryChoice("cc-1", "Breton", new MapColour(1, 2, 3)) }));
            Create(editor, AttributeDefinition.MakeGroups("at-geo", "Geography", new[] { new GroupLevel("lv-area", "Area") }, new[]
            {
                new ProvinceGroup("gr-leon", "Léon", new MapColour(80, 120, 80), "lv-area", null),
                new ProvinceGroup("gr-tregor", "Trégor", new MapColour(120, 80, 80), "lv-area", null),
                new ProvinceGroup("gr-anjou", "Anjou", new MapColour(80, 80, 120), "lv-area", null),
            }));
            Assert.True(editor.Execute(new AddFamilyCommand(
                new[]
                {
                    new Character("philip", "Philip") { LineageId = "ln-valois", FatherId = "hugh" }, new Character("john", "John") { LineageId = "ln-valois" },
                    new Character("hugh", "Hugh") { LineageId = "ln-capet" }, new Character("otto", "Otto") { LineageId = "ln-welf" },
                },
                new Marriage[0], "Add people", new[]
                {
                    new Lineage("ln-capet", "Capet", new MapColour(40, 70, 200)) { Label = "House", Founded = new CharacterDate(987, "") },
                    new Lineage("ln-valois", "Valois", new MapColour(90, 120, 230)) { Label = "House", Founded = new CharacterDate(1328, ""), FirstParentId = "ln-capet" },
                    new Lineage("ln-welf", "Welf", new MapColour(200, 60, 60)) { Label = "House" },
                })).WasDone);
            Dispatcher.UIThread.RunJobs();
            test(session, main);
        }
        finally
        {
            main.Close();
        }
    }

    private static void Create(MapEditor editor, AttributeDefinition attribute)
    {
        Assert.True(editor.Execute(new CreateAttributeCommand(attribute)).WasDone);
    }

    private static ObjectBrowser BrowserOf(Window window)
    {
        return window.GetLogicalDescendants().OfType<ObjectBrowser>().Single();
    }

    private static void GroupBy(ObjectBrowser browser, string name)
    {
        browser.GetLogicalDescendants().OfType<ComboBox>().First().SelectedItem = name;
        Dispatcher.UIThread.RunJobs();
    }

    private static void PressUndo(Window window)
    {
        window.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Z, KeyModifiers = KeyModifiers.Control, Source = window });
        Dispatcher.UIThread.RunJobs();
    }

    private static void Save(Window window, string file)
    {
        Dispatcher.UIThread.RunJobs();
        RenderingTests.MapImages.Save(window.CaptureRenderedFrame()!, file);
    }
}
