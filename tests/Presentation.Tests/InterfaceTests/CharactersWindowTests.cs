// CharactersWindowTests.cs
//
// WHAT: the characters' windows in the real main window (format 1.13):
// the Characters window adds a character from its box, shows the details
// with the age at the date shown, "Add child" makes a child of the
// person and their latest spouse, "Remove character" removes them (one
// undo step); the family tree window draws the tree around a person,
// re-centres on a click, "Back" returns, and it follows an undo. Also the
// window-free parts: the list's search (accents and capitals ignored).

using System.Collections.Generic;
using System.Linq;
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

public sealed class CharactersWindowTests
{
    [Fact]
    public void The_list_searches_names_years_and_notes_without_accents()
    {
        CharacterBook book = CharacterBook.Empty
            .WithAdded(new Character("ch-1", "Éloïse") { Birth = new CharacterDate(1100, "") })
            .WithAdded(new Character("ch-2", "adam") { Notes = "Lord of the Isles" })
            .WithAdded(new Character("ch-3", "Bruno") { Birth = new CharacterDate(1090, ""), Death = new CharacterDate(1150, "") });
        List<ObjectRow> rows = CharacterListing.RowsOf(book, 1120);
        Assert.Equal(new[] { "adam", "Bruno", "Éloïse" }, rows.ConvertAll(row => row.Name));
        Assert.Equal("Bruno (1090 – 1150) · alive, 30", rows[1].Shown);
        Assert.Equal(new[] { "ch-1" }, ObjectListing.Matching(rows, "ELOISE").ConvertAll(row => row.Id));
        Assert.Equal(new[] { "ch-2" }, ObjectListing.Matching(rows, "isles").ConvertAll(row => row.Id));
        Assert.Equal(new[] { "ch-3" }, ObjectListing.Matching(rows, "bru 1150").ConvertAll(row => row.Id));
        Assert.Equal(3, ObjectListing.Matching(rows, "  ").Count);
        Assert.Equal("Bruno (1090 – 1150)", CharacterListing.RowsOf(book, null)[1].Shown);
    }

    [AvaloniaFact]
    public void The_characters_window_adds_shows_and_removes_people()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            EditingSession session = window.Session!;
            MapEditor editor = session.Editor;
            editor.Execute(new AddDateCommand(new HistoryDate("dt-1066", "Year 1066", 1066)));
            editor.ShowDate("dt-1066");
            editor.Execute(new AddCharacterCommand(new Character("ch-robert", "Robert") { Sex = Sex.Male, Birth = new CharacterDate(1032, "") }));
            editor.Execute(new AddCharacterCommand(new Character("ch-adela", "Adela") { Sex = Sex.Female }));
            editor.Execute(new AddMarriageCommand(new Marriage("mg-1", "ch-robert", "ch-adela")));

            _ = CharactersWindow.ShowAsync(window, session, "ch-robert", message => { });
            Dispatcher.UIThread.RunJobs();
            CharactersWindow characters = Assert.IsType<CharactersWindow>(Assert.Single(window.OwnedWindows));
            Assert.Equal("ch-robert", characters.SelectedId);
            Assert.Contains("Alive, 34 in Year 1066 (the date shown).", Texts(characters));

            // "Add child": a child of Robert (father) and Adela (mother), selected at once.
            Press(characters, "Add child");
            Character child = editor.Characters.Characters[2];
            Assert.Equal("ch-robert", child.FatherId);
            Assert.Equal("ch-adela", child.MotherId);
            Assert.Equal(child.Id, characters.SelectedId);
            Assert.Equal("Add child", editor.History.UndoCount > 0 ? editor.Undo() : null);
            editor.Redo();

            // A new character typed in the box under the list.
            TextBox newBox = FindBox(characters, "New character: type a name, Enter");
            newBox.Text = "Odo";
            newBox.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Enter });
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("Odo", editor.Characters.Find(characters.SelectedId)!.Name);

            // Remove Robert: his child loses him as father, and Ctrl+Z brings him back.
            characters.Select("ch-robert");
            Press(characters, "Remove character");
            Assert.Null(editor.Characters.Find("ch-robert"));
            Assert.Null(editor.Characters.Find(child.Id)!.FatherId);
            editor.Undo();
            Assert.Equal("ch-robert", editor.Characters.Find(child.Id)!.FatherId);
            characters.Close();
            Dispatcher.UIThread.RunJobs();
        }
        finally
        {
            window.Close();
        }
    }

    [Fact]
    public void A_search_finds_first_name_and_dynasty_around_a_nickname()
    {
        Assert.True(ObjectListing.MatchesWords("Charles “The Bold” Karling", "charles karling"));
        Assert.True(ObjectListing.MatchesWords("Charles “The Bold” Karling", "\"The Bold\""));
        Assert.True(ObjectListing.MatchesWords("Charles", " "));
        Assert.False(ObjectListing.MatchesWords("Charles", "charles karling"));
    }

    [AvaloniaFact]
    public void A_nickname_is_typed_shown_and_found()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            EditingSession session = window.Session!;
            MapEditor editor = session.Editor;
            editor.Execute(new AddLineageCommand(new Lineage("ln-1", "Karling", new MapColour(170, 70, 60))));
            editor.Execute(new AddCharacterCommand(new Character("ch-1", "Charles") { LineageId = "ln-1" }));
            _ = CharactersWindow.ShowAsync(window, session, "ch-1", message => { });
            Dispatcher.UIThread.RunJobs();
            CharactersWindow characters = Assert.IsType<CharactersWindow>(Assert.Single(window.OwnedWindows));
            Assert.Contains("Charles", Texts(characters));

            FindBox(characters, "For example The Bold").Text = "\"The Bold\"";
            Press(characters, "Save changes");
            Assert.Equal("The Bold", editor.Characters.Find("ch-1")!.Nickname);
            Assert.Contains("Charles “The Bold” Karling", Texts(characters));
            Assert.Single(ObjectListing.Matching(CharacterListing.RowsOf(editor.Characters, null), "bold"));
            Assert.Single(ObjectListing.Matching(CharacterListing.RowsOf(editor.Characters, null), "\"The Bold\""));

            // The box of the tree has little room: it leaves the dynasty to its band of colour.
            _ = FamilyTreeWindow.ShowAsync(window, session, "ch-1");
            Dispatcher.UIThread.RunJobs();
            Assert.Contains("Charles “The Bold”", Texts(window.OwnedWindows.OfType<FamilyTreeWindow>().Single()));

            editor.Undo();
            Assert.Equal("", editor.Characters.Find("ch-1")!.Nickname);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void The_family_tree_starts_again_goes_back_and_follows_undo()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            EditingSession session = window.Session!;
            MapEditor editor = session.Editor;
            editor.Execute(new AddCharacterCommand(new Character("ch-robert", "Robert")));
            editor.Execute(new AddCharacterCommand(new Character("ch-hugh", "Hugh") { FatherId = "ch-robert" }));
            editor.Execute(new AddCharacterCommand(new Character("ch-anna", "Anna") { FatherId = "ch-hugh", OutOfWedlock = true }));

            _ = FamilyTreeWindow.ShowAsync(window, session, "ch-hugh");
            Dispatcher.UIThread.RunJobs();
            FamilyTreeWindow tree = Assert.IsType<FamilyTreeWindow>(Assert.Single(window.OwnedWindows));
            Assert.Equal("Family tree: Hugh", tree.Title);
            Assert.Equal(3, tree.Grown.Tree.Boxes.Count);
            Assert.Contains("out of wedlock", Texts(tree));

            // A click only selects Anna; "Start from here" draws the tree around her; Back returns to Hugh's.
            ClickBox(tree, "ch-anna");
            Assert.Equal("ch-anna", tree.SelectedId);
            Assert.Equal("ch-hugh", tree.StartId);
            Press(tree, "Start from here");
            Assert.Equal("ch-anna", tree.StartId);
            Press(tree, "Back");
            Assert.Equal("ch-hugh", tree.StartId);

            // An undo in the main window (Anna is gone) redraws the tree.
            editor.Undo();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(2, tree.Grown.Tree.Boxes.Count);
            tree.Close();
            Dispatcher.UIThread.RunJobs();
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Typed_fields_are_kept_when_another_button_is_used_and_ctrl_z_works_in_the_window()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            EditingSession session = window.Session!;
            MapEditor editor = session.Editor;
            editor.Execute(new AddCharacterCommand(new Character("ch-robert", "Robert")));
            editor.Execute(new AddCharacterCommand(new Character("ch-adela", "Adela") { Sex = Sex.Female }));
            // A divorced wife is not the mother "Add child" picks.
            editor.Execute(new AddMarriageCommand(new Marriage("mg-1", "ch-robert", "ch-adela") { Divorced = new CharacterDate(1060, "") }));

            _ = CharactersWindow.ShowAsync(window, session, "ch-robert", message => { });
            Dispatcher.UIThread.RunJobs();
            CharactersWindow characters = Assert.IsType<CharactersWindow>(Assert.Single(window.OwnedWindows));
            FindBox(characters, "Name").Text = "Robert the Wise";
            Press(characters, "Add child");
            Assert.Equal("Robert the Wise", editor.Characters.Find("ch-robert")!.Name);
            Character child = editor.Characters.Characters[2];
            Assert.Equal("ch-robert", child.FatherId);
            Assert.Null(child.MotherId);

            // Ctrl+Z in the window takes the child back, then the name.
            PressKeys(characters, Key.Z);
            Assert.Null(editor.Characters.Find(child.Id));
            PressKeys(characters, Key.Z);
            Assert.Equal("Robert", editor.Characters.Find("ch-robert")!.Name);
            PressKeys(characters, Key.Y);
            Assert.Equal("Robert the Wise", editor.Characters.Find("ch-robert")!.Name);
            characters.Close();
            Dispatcher.UIThread.RunJobs();
        }
        finally
        {
            window.Close();
        }
    }

    private static void PressKeys(Window target, Key key)
    {
        target.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = key, KeyModifiers = KeyModifiers.Control });
        Dispatcher.UIThread.RunJobs();
    }

    // A picture of the tree for the project owner (artifacts/visual-tests).
    [AvaloniaFact]
    public void A_family_tree_picture_is_saved()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            MapEditor editor = window.Session!.Editor;
            editor.Execute(new AddDateCommand(new HistoryDate("dt-1066", "Year 1066", 1066)));
            editor.ShowDate("dt-1066");
            (string Id, string Name, Sex Sex, double Born, double? Died, string? Father, string? Mother)[] people =
            {
                ("ch-rollo", "Rollo", Sex.Male, 960, 1030, null, null),
                ("ch-gunnor", "Gunnor", Sex.Female, 965, 1031, null, null),
                ("ch-richard", "Richard", Sex.Male, 996, 1035, "ch-rollo", "ch-gunnor"),
                ("ch-herleva", "Herleva", Sex.Female, 1003, 1050, null, null),
                ("ch-william", "William", Sex.Male, 1028, 1087, "ch-richard", "ch-herleva"),
                ("ch-adelaide", "Adelaide", Sex.Female, 1030, 1090, "ch-richard", "ch-herleva"),
                ("ch-matilda", "Matilda", Sex.Female, 1031, 1083, null, null),
                ("ch-robert", "Robert", Sex.Male, 1051, 1134, "ch-william", "ch-matilda"),
                ("ch-cecilia", "Cecilia", Sex.Female, 1054, 1127, "ch-william", "ch-matilda"),
                ("ch-henry", "Henry", Sex.Male, 1068, 1135, "ch-william", "ch-matilda"),
            };
            foreach ((string id, string name, Sex sex, double born, double? died, string? father, string? mother) in people)
            {
                editor.Execute(new AddCharacterCommand(new Character(id, name)
                {
                    Sex = sex,
                    Birth = new CharacterDate(born, ""),
                    Death = new CharacterDate(died, ""),
                    FatherId = father,
                    MotherId = mother,
                }));
            }

            editor.Execute(new AddCharacterCommand(new Character("ch-walter", "Walter") { FatherId = "ch-robert", OutOfWedlock = true }));
            editor.Execute(new AddMarriageCommand(new Marriage("mg-1", "ch-william", "ch-matilda") { Married = new CharacterDate(1051, "") }));
            editor.Execute(new AddMarriageCommand(new Marriage("mg-2", "ch-richard", "ch-herleva")));
            editor.Execute(new AddMarriageCommand(new Marriage("mg-3", "ch-rollo", "ch-gunnor")));

            _ = FamilyTreeWindow.ShowAsync(window, window.Session!, "ch-william");
            Dispatcher.UIThread.RunJobs();
            FamilyTreeWindow tree = Assert.IsType<FamilyTreeWindow>(Assert.Single(window.OwnedWindows));
            Dispatcher.UIThread.RunJobs();
            RenderingTests.MapImages.Save(tree.CaptureRenderedFrame()!, "family-tree-0.22.0.png");
            tree.Close();
            Dispatcher.UIThread.RunJobs();
        }
        finally
        {
            window.Close();
        }
    }

    internal static void ClickBox(Window tree, string characterId)
    {
        foreach (Avalonia.LogicalTree.ILogical item in Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(tree))
        {
            if (item is Border box && box.Tag as string == characterId)
            {
                box.RaiseEvent(new PointerPressedEventArgs(box, new Pointer(0, PointerType.Mouse, true), box, default, 0,
                    new PointerPointProperties(RawInputModifiers.LeftMouseButton, PointerUpdateKind.LeftButtonPressed), KeyModifiers.None));
                Dispatcher.UIThread.RunJobs();
                return;
            }
        }

        throw new Xunit.Sdk.XunitException("No box for '" + characterId + "'.");
    }

    // The box in the same row as a button: several rows of a window can have a "from".
    internal static TextBox FindBoxBeside(Control root, string placeholder, string button)
    {
        return Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(root).OfType<Panel>()
            .Where(row => row.Children.OfType<Button>().Any(item => ButtonWords.Of(item) == button))
            .SelectMany(row => row.Children.OfType<TextBox>())
            .First(box => box.PlaceholderText == placeholder);
    }

    internal static TextBox FindBox(Control root, string placeholder)
    {
        foreach (Avalonia.LogicalTree.ILogical item in Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(root))
        {
            if (item is TextBox box && box.PlaceholderText == placeholder)
            {
                return box;
            }
        }

        throw new Xunit.Sdk.XunitException("No box '" + placeholder + "'.");
    }

    internal static void Press(Control root, string buttonText)
    {
        foreach (Avalonia.LogicalTree.ILogical item in Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(root))
        {
            if (item is Button button && ButtonWords.Of(button) == buttonText)
            {
                button.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
                Dispatcher.UIThread.RunJobs();
                return;
            }
        }

        throw new Xunit.Sdk.XunitException("No button '" + buttonText + "'.");
    }

    internal static List<string> Texts(Control root)
    {
        List<string> texts = new List<string>();
        foreach (Avalonia.LogicalTree.ILogical item in Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(root))
        {
            if (item is TextBlock block && block.Text != null)
            {
                texts.Add(block.Text);
            }
        }

        return texts;
    }
}
