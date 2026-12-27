// LineagesWindowTests.cs
//
// WHAT: lineages in the real main window (format 1.14): the Lineages
// window adds a lineage from its box, saves typed fields, founds a new
// house of two lineages with a founder and his descendants (one undo
// step), and removes a lineage; the descendants of someone who joins
// follow; "Add child" in the Characters window gives
// the child the lineage of the rule; the family tree window switches to
// the house view, re-centres on a click and goes back. Also the
// window-free rows of the lineage lists, and a picture of the house view.

using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Interface;
using Xunit;
using Worldbuilder.Presentation.ObjectLists;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class LineagesWindowTests
{
    private static readonly MapColour Blue = new MapColour(21, 101, 192);
    private static readonly MapColour Green = new MapColour(46, 125, 50);

    [Fact]
    public void Lineage_rows_show_label_founding_and_members()
    {
        CharacterBook book = new CharacterBook(
            new[] { new Character("ch-1", "Hugh") { LineageId = "ln-capet" } },
            new List<Marriage>(),
            new[] { new Lineage("ln-capet", "Capet", Blue) { Label = "Dynasty", Founded = new CharacterDate(987, "c. 987") }, new Lineage("ln-anjou", "Anjou", Green) { FirstParentId = "ln-capet" } });
        List<ObjectRow> rows = LineageListing.RowsOf(book);
        Assert.Equal(new[] { "Anjou", "Dynasty Capet" }, rows.ConvertAll(row => row.Name));
        Assert.Equal("Dynasty Capet (founded c. 987) · 1 member", rows[1].Shown);
        Assert.Equal("Anjou · 0 members", rows[0].Shown);
        Assert.Equal(new[] { "ln-anjou" }, ObjectListing.Matching(rows, "capet anjou").ConvertAll(row => row.Id));  // found by its older lineage's name
        Assert.Single(LineageListing.RowsWithout(book, "ln-capet"));
    }

    [AvaloniaFact]
    public void The_lineages_window_adds_edits_founds_and_removes_lineages()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            EditingSession session = window.Session!;
            MapEditor editor = session.Editor;
            editor.Execute(new AddLineageCommand(new Lineage("ln-iso", "Iso", Green) { Rule = LineageRule.Mother }));
            editor.Execute(new AddCharacterCommand(new Character("ch-robert", "Robert")));
            editor.Execute(new AddCharacterCommand(new Character("ch-hugh", "Hugh") { FatherId = "ch-robert" }));
            editor.Execute(new AddCharacterCommand(new Character("ch-anna", "Anna") { FatherId = "ch-hugh" }));
            // A grandchild through Anna who belongs to her husband's lineage stays out of the new house.
            editor.Execute(new AddCharacterCommand(new Character("ch-odo", "Odo") { MotherId = "ch-anna", LineageId = "ln-iso" }));

            _ = LineagesWindow.ShowAsync(window, session, null, message => { });
            Dispatcher.UIThread.RunJobs();
            LineagesWindow lineages = Assert.IsType<LineagesWindow>(Assert.Single(window.OwnedWindows));

            // A new lineage typed in the box under the list: a "Dynasty", selected at once.
            TextBox newBox = CharactersWindowTests.FindBox(lineages, "New dynasty: type a name, Enter");
            newBox.Text = "Capet";
            newBox.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Enter });
            Dispatcher.UIThread.RunJobs();
            Lineage capet = editor.Characters.FindLineage(lineages.SelectedId)!;
            Assert.Equal("Dynasty Capet", capet.FullName);

            // Picking another lineage without typing anything writes no "Nothing changed." step.
            int steps = editor.History.UndoCount;
            lineages.Select("ln-iso");
            lineages.Select(capet.Id);
            Assert.Equal(steps, editor.History.UndoCount);
            Assert.DoesNotContain(CharactersWindowTests.Texts(lineages), text => text.Contains("Nothing changed"));

            // Typed fields are saved by "Save changes".
            CharactersWindowTests.FindBox(lineages, "Dynasty, House, Clan...").Text = "Royal house";
            CharactersWindowTests.Press(lineages, "Save changes");
            Assert.Equal("Royal house", editor.Characters.FindLineage(capet.Id)!.Label);

            // Found a house of Capet and Iso, with Hugh and his descendants.
            CharactersWindowTests.Press(lineages, "Found a new dynasty...");
            FoundLineageWindow found = Assert.IsType<FoundLineageWindow>(Assert.Single(lineages.OwnedWindows));
            found.SetSecond("ln-iso");
            found.AddPeople("ch-hugh", DescendantsChoice.Follow);
            Assert.Equal(new[] { "ch-hugh", "ch-anna" }, found.MemberIds);   // not Odo
            CharactersWindowTests.Press(found, "Remove all");
            Assert.Empty(found.MemberIds);
            found.AddPeople("ch-hugh", DescendantsChoice.Follow);
            found.Found("Capet-Iso");
            Dispatcher.UIThread.RunJobs();
            Lineage house = editor.Characters.FindLineage(lineages.SelectedId)!;
            Assert.Equal("House Capet-Iso", house.FullName);
            Assert.Equal(capet.Id, house.FirstParentId);
            Assert.Equal("ln-iso", house.SecondParentId);
            Assert.Equal(house.Id, editor.Characters.Find("ch-anna")!.LineageId);
            Assert.Null(editor.Characters.Find("ch-robert")!.LineageId);

            // Remove the house: its members belong to none; Ctrl+Z in the window brings it back.
            CharactersWindowTests.Press(lineages, "Remove dynasty");
            Assert.Null(editor.Characters.FindLineage(house.Id));
            Assert.Null(editor.Characters.Find("ch-anna")!.LineageId);
            lineages.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Z, KeyModifiers = KeyModifiers.Control });
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(house.Id, editor.Characters.Find("ch-anna")!.LineageId);
            lineages.Close();
            Dispatcher.UIThread.RunJobs();
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Add_child_follows_the_lineage_rule_and_by_rule_sets_it_again()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            EditingSession session = window.Session!;
            MapEditor editor = session.Editor;
            editor.Execute(new AddLineageCommand(new Lineage("ln-f", "Capet", Blue)));
            editor.Execute(new AddLineageCommand(new Lineage("ln-m", "Iso", Green) { Rule = LineageRule.Mother }));
            editor.Execute(new AddCharacterCommand(new Character("ch-robert", "Robert") { Sex = Sex.Male, LineageId = "ln-f" }));
            editor.Execute(new AddCharacterCommand(new Character("ch-adela", "Adela") { Sex = Sex.Female, LineageId = "ln-m" }));
            editor.Execute(new AddMarriageCommand(new Marriage("mg-1", "ch-robert", "ch-adela")));

            _ = CharactersWindow.ShowAsync(window, session, "ch-adela", message => { });
            Dispatcher.UIThread.RunJobs();
            CharactersWindow characters = Assert.IsType<CharactersWindow>(Assert.Single(window.OwnedWindows));
            Assert.Contains("Iso", CharactersWindowTests.Texts(characters));

            // Both lineages claim the child: the higher-ranked parent's (the father's) wins.
            CharactersWindowTests.Press(characters, "Add child");
            Character child = editor.Characters.Find(characters.SelectedId)!;
            Assert.Equal("ln-f", child.LineageId);

            // Changed by hand, then "From parents" gives it back.
            editor.Execute(new ChangeCharacterCommand(child with { LineageId = "ln-m" }));
            characters.Select(child.Id);
            CharactersWindowTests.Press(characters, "From parents");
            Assert.Equal("ln-f", editor.Characters.Find(child.Id)!.LineageId);
            characters.Close();
            Dispatcher.UIThread.RunJobs();
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Descendants_follow_into_a_dynasty_unless_the_list_says_otherwise()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            EditingSession session = window.Session!;
            MapEditor editor = session.Editor;
            editor.Execute(new AddLineageCommand(new Lineage("ln-capet", "Capet", Blue)));
            editor.Execute(new AddLineageCommand(new Lineage("ln-iso", "Iso", Green)));
            editor.Execute(new AddCharacterCommand(new Character("ch-robert", "Robert") { LineageId = "ln-capet" }));
            editor.Execute(new AddCharacterCommand(new Character("ch-hugh", "Hugh") { FatherId = "ch-robert" }));
            editor.Execute(new AddCharacterCommand(new Character("ch-anna", "Anna") { FatherId = "ch-hugh" }));
            editor.Execute(new AddCharacterCommand(new Character("ch-odo", "Odo") { FatherId = "ch-hugh", LineageId = "ln-iso" }));

            // "From parents" in the Characters window: Anna follows her father, Odo stays in Iso.
            string told = "";
            _ = CharactersWindow.ShowAsync(window, session, "ch-hugh", message => told = message);
            Dispatcher.UIThread.RunJobs();
            CharactersWindow characters = Assert.IsType<CharactersWindow>(Assert.Single(window.OwnedWindows));
            CharactersWindowTests.Press(characters, "From parents");
            Assert.Equal("ln-capet", editor.Characters.Find("ch-hugh")!.LineageId);
            Assert.Equal("ln-capet", editor.Characters.Find("ch-anna")!.LineageId);
            Assert.Equal("ln-iso", editor.Characters.Find("ch-odo")!.LineageId);
            Assert.Equal("Dynasty from parents: done, with 1 descendant; 1 descendant stays in another dynasty or in none (Ctrl+Z to undo).", told);

            // Nobody asks about the descendants of someone without children.
            Assert.NotEmpty(BoxesIn(characters));
            characters.Select("ch-anna");
            Dispatcher.UIThread.RunJobs();
            Assert.Empty(BoxesIn(characters));
            characters.Close();
            Dispatcher.UIThread.RunJobs();

            // The Dynasties window, with "Descendants stay" picked: Hugh joins Iso alone.
            _ = LineagesWindow.ShowAsync(window, session, "ln-iso", message => { });
            Dispatcher.UIThread.RunJobs();
            LineagesWindow lineages = Assert.IsType<LineagesWindow>(Assert.Single(window.OwnedWindows));
            PickInList(lineages, 2);
            lineages.AddMember("ch-hugh", "ln-iso");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("ln-iso", editor.Characters.Find("ch-hugh")!.LineageId);
            Assert.Equal("ln-capet", editor.Characters.Find("ch-anna")!.LineageId);

            // The choice is kept in the window; "of any dynasty" takes them all back to Capet.
            Assert.Equal(DescendantsChoice.Stay, Assert.Single(BoxesIn(lineages)).Choice);
            PickInList(lineages, 1);
            lineages.AddMember("ch-hugh", "ln-capet");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("ln-capet", editor.Characters.Find("ch-odo")!.LineageId);
            lineages.Close();
            Dispatcher.UIThread.RunJobs();
        }
        finally
        {
            window.Close();
        }
    }

    // The lists that ask about the descendants, in a window.
    private static List<DescendantsBox> BoxesIn(Window window)
    {
        List<DescendantsBox> found = new List<DescendantsBox>();
        foreach (Visual visual in window.GetVisualDescendants())
        {
            if (visual is DescendantsBox box)
            {
                found.Add(box);
            }
        }

        return found;
    }

    private static void PickInList(Window window, int index)
    {
        ComboBox list = Assert.IsType<ComboBox>(Assert.Single(BoxesIn(window)).Children[0]);
        list.SelectedIndex = index;
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void The_family_tree_window_shows_the_house_view_and_a_picture_is_saved()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            EditingSession session = window.Session!;
            MapEditor editor = session.Editor;
            (string Id, string Name, string Label, string? First, string? Second, double? Founded)[] houses =
            {
                ("ln-capet", "Capet", "Dynasty", null, null, 987),
                ("ln-valois", "Valois", "House", "ln-capet", null, 1328),
                ("ln-bourbon", "Bourbon", "House", "ln-capet", null, 1268),
                ("ln-anjou", "Anjou", "House", "ln-valois", null, 1360),
                ("ln-iso", "Iso", "Clan", null, null, null),
                ("ln-anjou-iso", "Anjou-Iso", "House", "ln-anjou", "ln-iso", 1420),
                ("ln-orleans", "Orléans", "House", "ln-valois", null, 1392),
            };
            int index = 0;
            foreach ((string id, string name, string label, string? first, string? second, double? founded) in houses)
            {
                MapColour.TryParse(AttributeDraft.PaletteColour(index++), out MapColour colour);
                editor.Execute(new AddLineageCommand(new Lineage(id, name, colour)
                {
                    Label = label,
                    FirstParentId = first,
                    SecondParentId = second,
                    Founded = new CharacterDate(founded, ""),
                }));
            }

            editor.Execute(new AddCharacterCommand(new Character("ch-philip", "Philip") { LineageId = "ln-valois" }));
            _ = FamilyTreeWindow.ShowAsync(window, session, "ch-philip");
            Dispatcher.UIThread.RunJobs();
            FamilyTreeWindow tree = Assert.IsType<FamilyTreeWindow>(Assert.Single(window.OwnedWindows));

            // "Dynasties": the view around Philip's lineage, Valois.
            CharactersWindowTests.Press(tree, "Dynasties");
            Assert.True(tree.ShowingHouses);
            Assert.Equal("ln-valois", tree.HouseFocusId);
            Assert.Equal("Dynasty tree: House Valois", tree.Title);
            Assert.Equal(6, tree.HouseTree.Boxes.Count);   // all but Bourbon, a cousin
            Dispatcher.UIThread.RunJobs();
            RenderingTests.MapImages.Save(tree.CaptureRenderedFrame()!, "house-view-0.23.0.png");

            // A click on Capet re-centres (Bourbon appears); Back returns; "People" goes back to Philip.
            CharactersWindowTests.ClickBox(tree, "ln-capet");
            Assert.Equal("ln-capet", tree.HouseFocusId);
            Assert.Equal(7, tree.HouseTree.Boxes.Count);
            CharactersWindowTests.Press(tree, "Back");
            Assert.Equal("ln-valois", tree.HouseFocusId);
            CharactersWindowTests.Press(tree, "People");
            Assert.False(tree.ShowingHouses);
            Assert.Equal("ch-philip", tree.SelectedId);
            tree.Close();
            Dispatcher.UIThread.RunJobs();
        }
        finally
        {
            window.Close();
        }
    }
}
