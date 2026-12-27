// NameGeneratorTests.cs
//
// WHAT: the name generator in the real windows (format 1.17):
//   - the Name lists window makes a list, takes names typed one per line,
//     sets the default list and the share, and saves when it closes;
//     Export and Import go through the store, and an import keeps both
//     lists of one name;
//   - Generate in the Characters window puts a first name of the right
//     list and sex in the name box, saved with "Save changes" (one undo
//     step); without lists it says what to do;
//   - the Lineages window offers the lists, keeps the one chosen, and its
//     Generate uses it; the States window's Generate uses the default list;
//   - Generate in the side panel renames the selected province at once;
//   - the attribute window's draft keeps a choice's list.

using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.ObjectLists;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class NameGeneratorTests
{
    private static readonly MapColour Grey = new MapColour(128, 128, 128);

    internal static NameLibrary Lists()
    {
        return NameLibrary.Empty
            .WithList(NameList.Empty("Common names")
                .With(NameKind.StateName, new[] { "Runios" })
                .With(NameKind.ProvinceName, new[] { "Lakeland" }))
            .WithList(NameList.Empty("Runian names")
                .With(NameKind.MaleFirstName, new[] { "Aldric", "Edwin" })
                .With(NameKind.LineageName, new[] { "Edwinings" }));
    }

    // A store "on disk" kept in a dictionary: path -> library.
    private sealed class PretendStore : INameListStore
    {
        public Dictionary<string, NameLibrary> Files { get; } = new Dictionary<string, NameLibrary>();

        public NameLibrary Saved { get; private set; } = NameLibrary.Empty;

        public NameLibrary Load(out string? problem)
        {
            problem = null;
            return Saved;
        }

        public void Save(NameLibrary library)
        {
            Saved = library;
        }

        public void Export(string path, NameLibrary lists)
        {
            Files[path] = lists;
        }

        public NameLibrary Import(string path)
        {
            return Files.TryGetValue(path, out NameLibrary? library) ? library : throw new System.IO.FileNotFoundException("No file " + path);
        }
    }

    [AvaloniaFact]
    public void The_name_lists_window_makes_lists_and_saves_them_when_closed()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            PretendStore store = new PretendStore();
            NameListKeeper keeper = new NameListKeeper(store);
            _ = NameListsWindow.ShowAsync(window, keeper, message => { });
            Dispatcher.UIThread.RunJobs();
            NameListsWindow lists = Assert.IsType<NameListsWindow>(Assert.Single(window.OwnedWindows));

            TextBox newList = CharactersWindowTests.FindBox(lists, "New list: type a name, Enter");
            newList.Text = "Runian names";
            newList.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Enter });
            Dispatcher.UIThread.RunJobs();
            CharactersWindowTests.FindBox(lists, "Male first names").Text = "Aldric\r\n\r\nEdwin\n";
            CharactersWindowTests.FindBox(lists, "State names").Text = "Runios";

            // A second list of the same name is kept beside it.
            newList.Text = "runian names";
            newList.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Enter });
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new[] { "Runian names", "runian names (2)" }, lists.Working.ListNames());
            Assert.Equal(new[] { "Aldric", "Edwin" }, lists.Working.Find("Runian names")!.Names(NameKind.MaleFirstName));

            // Export, then import: both lists come in again, beside the old ones.
            Assert.Equal("2 lists exported.", lists.ExportTo("friend.json"));
            Assert.Equal("2 lists imported.", lists.ImportFrom("friend.json"));
            Assert.Equal(4, lists.Working.Lists.Count);
            Assert.StartsWith("The lists could not be imported", lists.ImportFrom("missing.json"));

            Assert.Empty(store.Saved.Lists);  // nothing saved before closing
            CharactersWindowTests.Press(lists, "Close");
            Assert.Equal(4, store.Saved.Lists.Count);
            Assert.Equal(new[] { "Runios" }, keeper.Library.Find("Runian names")!.Names(NameKind.StateName));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void A_rename_typed_then_another_list_clicked_is_kept()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            NameListKeeper keeper = new NameListKeeper(new NameListsInMemory(Lists()));
            _ = NameListsWindow.ShowAsync(window, keeper, message => { });
            Dispatcher.UIThread.RunJobs();
            NameListsWindow lists = Assert.IsType<NameListsWindow>(Assert.Single(window.OwnedWindows));
            CharactersWindowTests.FindBox(lists, "List name").Text = "Plain names";  // the first list, shown
            CharactersWindowTests.FindBox(lists, "State names").Text = "Runios\nEstval";
            FindBrowser(lists).SelectRows(new HashSet<string> { "Runian names" });  // a click, before the name box loses the focus
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new[] { "Plain names", "Runian names" }, lists.Working.ListNames());
            Assert.Equal(new[] { "Runios", "Estval" }, lists.Working.Find("Plain names")!.Names(NameKind.StateName));
            Assert.Equal("Runian names", CharactersWindowTests.FindBox(lists, "List name").Text);
            lists.Close();
        }
        finally
        {
            window.Close();
        }
    }

    // A store whose saved lists could not be read.
    private sealed class UnreadableStore : INameListStore
    {
        public int Saves { get; private set; }

        public NameLibrary Load(out string? problem)
        {
            problem = "Your saved name lists could not be read.";
            return NameLibrary.Empty;
        }

        public void Save(NameLibrary library)
        {
            Saves++;
        }

        public void Export(string path, NameLibrary lists)
        {
        }

        public NameLibrary Import(string path)
        {
            return NameLibrary.Empty;
        }
    }

    [Fact]
    public void Lists_that_could_not_be_read_are_not_overwritten_by_an_empty_library()
    {
        UnreadableStore store = new UnreadableStore();
        NameListKeeper keeper = new NameListKeeper(store);
        Assert.Equal("Your saved name lists could not be read.", keeper.Replace(NameLibrary.Empty));
        Assert.Equal(0, store.Saves);
        Assert.Null(keeper.Replace(Lists()));  // a list made since: saved
        Assert.Equal(1, store.Saves);
    }

    [AvaloniaFact]
    public void Generate_in_the_characters_window_fills_the_name_box()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            EditingSession session = window.Session!;
            MapEditor editor = session.Editor;
            editor.Execute(new AddLineageCommand(new Lineage("ln-edwin", "Edwinings", Grey) { NameList = "Runian names" }));
            editor.Execute(new AddCharacterCommand(new Character("ch-x", "Nobody") { Sex = Sex.Male, LineageId = "ln-edwin" }));

            // No lists yet: the window says what to do, the box is unchanged.
            _ = CharactersWindow.ShowAsync(window, session, "ch-x", message => { });
            Dispatcher.UIThread.RunJobs();
            CharactersWindow characters = Assert.IsType<CharactersWindow>(Assert.Single(window.OwnedWindows));
            CharactersWindowTests.Press(characters, "Generate");
            Assert.Contains(NameListChoice.NoListYet, CharactersWindowTests.Texts(characters));
            Assert.Equal("Nobody", CharactersWindowTests.FindBox(characters, "Name").Text);
            characters.Close();
            Dispatcher.UIThread.RunJobs();

            Assert.Null(session.Names.Replace(Lists()));
            _ = CharactersWindow.ShowAsync(window, session, "ch-x", message => { });
            Dispatcher.UIThread.RunJobs();
            characters = Assert.IsType<CharactersWindow>(Assert.Single(window.OwnedWindows));
            CharactersWindowTests.Press(characters, "Generate");
            string name = CharactersWindowTests.FindBox(characters, "Name").Text!;
            Assert.Contains(name, new[] { "Aldric", "Edwin" });  // the lineage's list, male names
            Assert.Contains("Name '" + name + "': 'Runian names', from dynasty Edwinings.", CharactersWindowTests.Texts(characters));
            Assert.Equal("Nobody", editor.Characters.Find("ch-x")!.Name);  // not saved yet

            int steps = editor.History.UndoCount;
            CharactersWindowTests.Press(characters, "Save changes");
            Assert.Equal(name, editor.Characters.Find("ch-x")!.Name);
            Assert.Equal(steps + 1, editor.History.UndoCount);
            characters.Close();
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void The_lineages_window_keeps_the_list_chosen_and_generates_from_it()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            EditingSession session = window.Session!;
            MapEditor editor = session.Editor;
            Assert.Null(session.Names.Replace(Lists()));
            editor.Execute(new AddLineageCommand(new Lineage("ln-a", "Old", Grey) { NameList = "Lost names" }));
            _ = LineagesWindow.ShowAsync(window, session, "ln-a", message => { });
            Dispatcher.UIThread.RunJobs();
            LineagesWindow lineages = Assert.IsType<LineagesWindow>(Assert.Single(window.OwnedWindows));

            // The list named by the map but missing here is shown, and kept when saving.
            ComboBox listBox = FindNameListBox(lineages);
            Assert.Equal("Lost names (not on this computer)", listBox.SelectedItem!.ToString());
            CharactersWindowTests.FindBox(lineages, "Name, for example Capet").Text = "Older";
            CharactersWindowTests.Press(lineages, "Save changes");
            Assert.Equal("Lost names", editor.Characters.FindLineage("ln-a")!.NameList);

            // The Runian list picked: Generate uses it at once (before saving), and saving keeps it.
            listBox = FindNameListBox(lineages);
            listBox.SelectedIndex = 2;  // (no list), Common names, Runian names, ...
            CharactersWindowTests.Press(lineages, "Generate");
            Assert.Equal("Edwinings", CharactersWindowTests.FindBox(lineages, "Name, for example Capet").Text);
            CharactersWindowTests.Press(lineages, "Save changes");
            Assert.Equal("Runian names", editor.Characters.FindLineage("ln-a")!.NameList);
            Assert.Equal("Edwinings", editor.Characters.FindLineage("ln-a")!.Name);
            lineages.Close();
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Generate_names_a_province_at_once_and_a_state_in_its_box()
    {
        MainWindow window = AttributePanelTests.OpenWithOneSelectedProvince();
        try
        {
            EditingSession session = window.Session!;
            MapEditor editor = session.Editor;
            Assert.Null(window.Names.Replace(Lists()));
            AttributePanel panel = window.FindControl<AttributePanel>("AttributeSidePanel")!;
            string province = session.Selection.Selected[0];

            // The side panel: the name is saved at once, one undo step.
            int steps = editor.History.UndoCount;
            CharactersWindowTests.Press(panel, "Generate");
            Assert.Equal("Lakeland", editor.Map.GetProvince(province).Name);
            Assert.Equal(steps + 1, editor.History.UndoCount);

            // A state: the default list's state names, in the box until saved.
            AttributeDraft draft = new AttributeDraft { Name = "States", Kind = AttributeKind.States };
            Assert.True(panel.CreateAttribute(draft)!.WasDone);
            Assert.True(panel.PlaceSelectionInNewState(draft.Id, "Old name")!.WasDone);
            string state = editor.Attributes.Find(draft.Id)!.States[0].Id;
            _ = StatesWindow.ShowAsync(window, session, draft.Id, state, message => { });
            Dispatcher.UIThread.RunJobs();
            Window states = Assert.Single(window.OwnedWindows);
            CharactersWindowTests.Press(states, "Generate");
            Assert.Equal("Runios", CharactersWindowTests.FindBox(states, "France, or USSR").Text);
            Assert.Contains("Name 'Runios': 'Common names', from the default list.", CharactersWindowTests.Texts(states));
            states.Close();
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void A_choice_keeps_its_list_through_the_attribute_window()
    {
        AttributeDefinition culture = AttributeDefinition.MakeCategory("at-c", "Culture", new[]
        {
            new CategoryChoice("cu-r", "Runian", Grey, nameList: "Runian names"),
        });
        AttributeDraft draft = AttributeDraft.From(culture);
        Assert.Equal("Runian names", draft.Choices[0].NameList);
        draft.Choices[0].NameList = "Common names";
        Assert.Equal("Common names", draft.Build(culture).Choices[0].NameList);

        List<NameListChoices.Item> items = NameListChoices.Items(new[] { "Common names" }, "Lost");
        Assert.Equal(new[] { "(no list)", "Common names", "Lost (not on this computer)" }, items.ConvertAll(item => item.ToString()));
        Assert.Equal(2, NameListChoices.IndexOf(items, "lost"));
        Assert.Equal(0, NameListChoices.IndexOf(items, "Other"));
        Assert.Equal("", NameListChoices.ListOf(null));
    }

    private static ObjectBrowser FindBrowser(Control root)
    {
        foreach (Avalonia.LogicalTree.ILogical item in Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(root))
        {
            if (item is ObjectBrowser browser)
            {
                return browser;
            }
        }

        throw new Xunit.Sdk.XunitException("No list.");
    }

    private static ComboBox FindNameListBox(Control root)
    {
        foreach (Avalonia.LogicalTree.ILogical item in Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(root))
        {
            if (item is ComboBox box && box.ItemsSource is List<NameListChoices.Item> && box.Parent is not NameListChooser)
            {
                return box;
            }
        }

        throw new Xunit.Sdk.XunitException("No name list box.");
    }
}
