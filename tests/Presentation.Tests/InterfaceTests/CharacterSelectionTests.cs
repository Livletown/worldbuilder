// CharacterSelectionTests.cs
//
// WHAT: selecting and filtering several people in the real Characters
// window: Ctrl+click and "Select all shown", the filter by family (with
// spouses) and by attributes, "Select family", removing everyone selected
// as one undo step, and which rows stay selected when the filter or the
// map changes. A picture is saved for the project owner.

using System;
using System.Collections.Generic;
using System.Diagnostics;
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
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Time;
using Worldbuilder.Presentation.Interface;
using Xunit;
using Worldbuilder.Presentation.ObjectLists;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class CharacterSelectionTests
{
    [AvaloniaFact]
    public void A_whole_family_is_selected_and_removed_in_one_step()
    {
        WithWindow("odo", (editor, characters) =>
        {
            CharacterBook before = editor.Characters;
            CharactersWindowTests.Press(characters, "Select family");
            Assert.Equal(new[] { "anna", "berta", "hugh", "odo" }, Browser(characters).SelectedIds);
            List<string> texts = CharactersWindowTests.Texts(characters);
            Assert.Contains("4 characters selected", texts);
            Assert.Contains("6 characters, 4 selected", texts);
            Assert.Contains(texts, text => text.Contains("marriages lost with people who stay: 1"));

            CheckBox withLineage = characters.GetLogicalDescendants().OfType<CheckBox>()
                .Single(box => box.Content is TextBlock words && words.Text == "Also remove the dynasties left without members: Capet");
            withLineage.IsChecked = true;
            editor.Execute(new ChangeCharacterCommand(editor.Characters.Find("karl")! with { Notes = "x" }));
            Dispatcher.UIThread.RunJobs();  // the details are made again: the tick stays
            before = editor.Characters;
            CharactersWindowTests.Press(characters, "Remove these 4 characters");
            Assert.Equal(new[] { "karl", "emil" }, editor.Characters.Characters.Select(person => person.Id));
            Assert.Empty(editor.Characters.Lineages);
            Assert.Empty(Browser(characters).SelectedIds);
            Assert.Equal("Remove 4 characters", editor.Undo());
            Assert.Same(before, editor.Characters);
        });
    }

    [AvaloniaFact]
    public void Ctrl_click_adds_and_takes_out_one_person_and_a_plain_click_selects_one()
    {
        WithWindow("anna", (editor, characters) =>
        {
            Click(characters, "karl", RawInputModifiers.Control);
            Click(characters, "hugh", RawInputModifiers.Control);
            Assert.Equal(new[] { "anna", "hugh", "karl" }, Browser(characters).SelectedIds);
            Click(characters, "hugh", RawInputModifiers.Control);
            Assert.Equal(new[] { "anna", "karl" }, Browser(characters).SelectedIds);
            Click(characters, "hugh", RawInputModifiers.Shift);
            Click(characters, "odo", RawInputModifiers.None);
            Assert.Equal(new[] { "odo" }, Browser(characters).SelectedIds);
            Assert.Equal("Odo", CharactersWindowTests.FindBox(characters, "Name").Text);
        });
    }

    [AvaloniaFact]
    public void Text_typed_for_one_person_is_saved_when_several_are_selected()
    {
        WithWindow("anna", (editor, characters) =>
        {
            CharactersWindowTests.FindBox(characters, "Name").Text = "Anna the Bold";
            Click(characters, "karl", RawInputModifiers.Control);
            Assert.Equal("Anna the Bold", editor.Characters.Find("anna")!.Name);
            Assert.Equal(new[] { "anna", "karl" }, Browser(characters).SelectedIds);
        });
    }

    [AvaloniaFact]
    public void The_filter_by_family_and_attribute_narrows_the_list()
    {
        WithWindow("karl", (editor, characters) =>
        {
            ComboBox family = Boxes(characters)[0];
            Assert.Equal(new[] { "Everyone", "No dynasty", "Capet (3 members)" }, family.ItemsSource!.Cast<string>());
            family.SelectedIndex = 2;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new[] { "anna", "berta", "hugh", "odo" }, Shown(characters));  // Berta: a spouse
            Assert.Empty(Browser(characters).SelectedIds);  // Karl is hidden, so no longer selected

            CheckBox spouses = characters.GetLogicalDescendants().OfType<CheckBox>().Single(box => box.Content as string == "With spouses");
            spouses.IsChecked = false;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new[] { "anna", "hugh", "odo" }, Shown(characters));

            // "+ Attribute": Faith is anything, then Catholic.
            CharactersWindowTests.Press(characters, "+ Attribute");
            Assert.Equal(new[] { "hugh", "odo" }, Shown(characters));
            ComboBox value = Boxes(characters)[2];
            Assert.Equal(new[] { "any value", "no value", "Pagan", "Catholic" }, value.ItemsSource!.Cast<string>());
            value.SelectedIndex = 3;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new[] { "hugh" }, Shown(characters));
            CharactersWindowTests.Press(characters, "Select all shown");
            Assert.Equal(new[] { "hugh" }, Browser(characters).SelectedIds);

            CharactersWindowTests.Press(characters, "Clear");
            Assert.Equal(6, Shown(characters).Length);
            CharactersWindowTests.Press(characters, "Select all shown");
            Assert.Equal(6, Browser(characters).SelectedIds.Count);
            CharactersWindowTests.FindBox(characters, "Search...").Text = "o";
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new[] { "odo" }, Browser(characters).SelectedIds);
        });
    }

    [AvaloniaFact]
    public void The_filter_follows_the_map_and_keeps_the_person_being_edited_listed()
    {
        WithWindow(null, (editor, characters) =>
        {
            ComboBox family = Boxes(characters)[0];
            family.SelectedIndex = 1;  // no lineage
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new[] { "berta", "emil", "karl" }, Shown(characters));
            CheckBox spouses = characters.GetLogicalDescendants().OfType<CheckBox>().Single(box => box.Content as string == "With spouses");
            Assert.False(spouses.IsEnabled);
            Click(characters, "karl", RawInputModifiers.None);

            // Karl gets a lineage: he stays listed while selected, and leaves with the next change once he is not.
            editor.Execute(new ChangeCharacterCommand(editor.Characters.Find("karl")! with { LineageId = "ln-capet" }));
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new[] { "berta", "emil", "karl" }, Shown(characters));
            Assert.Equal("karl", characters.SelectedId);
            Click(characters, "emil", RawInputModifiers.None);
            editor.Execute(new ChangeCharacterCommand(editor.Characters.Find("emil")! with { Notes = "x" }));
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new[] { "berta", "emil" }, Shown(characters));

            // The chosen lineage is removed: everyone is shown again. A removed attribute's condition goes.
            family.SelectedIndex = 2;
            CharactersWindowTests.Press(characters, "+ Attribute");
            editor.Execute(new RemoveLineageCommand("ln-capet"));
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(0, family.SelectedIndex);
            Assert.Equal(new[] { "hugh", "odo" }, Shown(characters));
            editor.Execute(new RemoveCharacterAttributeCommand("at-faith"));
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(6, Shown(characters).Length);

            // Someone hidden is asked for (a click on a parent's name, for example): the filter is cleared.
            CharactersWindowTests.FindBox(characters, "Search...").Text = "emil";
            Dispatcher.UIThread.RunJobs();
            characters.Select("odo");
            Assert.Equal("odo", characters.SelectedId);
            Assert.Equal(6, Shown(characters).Length);
        });
    }

    [AvaloniaFact]
    public void People_who_no_longer_match_are_never_selected_with_the_others()
    {
        WithWindow(null, (editor, characters) =>
        {
            Boxes(characters)[0].SelectedIndex = 1;  // no lineage: Berta, Emil, Karl
            Dispatcher.UIThread.RunJobs();
            Click(characters, "karl", RawInputModifiers.None);
            editor.Execute(new ChangeCharacterCommand(editor.Characters.Find("karl")! with { LineageId = "ln-capet" }));
            Dispatcher.UIThread.RunJobs();
            CharactersWindowTests.Press(characters, "Select all shown");
            Assert.Equal(new[] { "berta", "emil" }, Browser(characters).SelectedIds);

            // Several are selected and one stops matching: that one is dropped.
            editor.Execute(new ChangeCharacterCommand(editor.Characters.Find("emil")! with { LineageId = "ln-capet" }));
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new[] { "berta" }, Browser(characters).SelectedIds);
        });
    }

    [AvaloniaFact]
    public void Asking_for_one_person_while_several_are_selected_shows_that_person()
    {
        WithWindow("anna", (editor, characters) =>
        {
            Click(characters, "karl", RawInputModifiers.Control);
            _ = CharactersWindow.ShowAsync((Window)characters.Owner!, OpenSession(characters), "anna", message => { });
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new[] { "anna" }, Browser(characters).SelectedIds);
            Assert.Equal("Anna", CharactersWindowTests.FindBox(characters, "Name").Text);
        });
    }

    [AvaloniaFact]
    public void Shift_click_still_starts_from_the_row_clicked_last_after_a_change_of_the_map()
    {
        WithWindow(null, (editor, characters) =>
        {
            Click(characters, "berta", RawInputModifiers.None);
            Click(characters, "karl", RawInputModifiers.Shift);
            Assert.Equal(new[] { "berta", "emil", "hugh", "karl" }, Browser(characters).SelectedIds);
            editor.Execute(new ChangeCharacterCommand(editor.Characters.Find("odo")! with { Notes = "x" }));
            Dispatcher.UIThread.RunJobs();
            Click(characters, "emil", RawInputModifiers.Shift);
            Assert.Equal(new[] { "berta", "emil" }, Browser(characters).SelectedIds);
        });
    }

    [AvaloniaFact]
    public void Number_and_text_conditions_and_the_date_shown_work_in_the_window()
    {
        WithWindow(null, (editor, characters) =>
        {
            editor.Execute(new AddCharacterAttributeCommand(AttributeDefinition.MakeNumber("at-wealth", "Wealth",
                new NumberScale(0, 100, new MapColour(0, 0, 0), new MapColour(9, 9, 9)))));
            editor.Execute(new AddCharacterAttributeCommand(AttributeDefinition.MakeText("at-nick", "Nickname")));
            editor.Execute(new SetCharacterValueCommand("odo", "at-wealth", null, AttributeValue.FromNumber(10)));
            editor.Execute(new SetCharacterValueCommand("karl", "at-wealth", null, AttributeValue.FromNumber(50)));
            editor.Execute(new SetCharacterValueCommand("karl", "at-nick", null, AttributeValue.FromText("The Wise")));
            editor.Execute(new AddDateCommand(new HistoryDate("dt-1066", "Year 1066", 1066)));
            editor.Execute(new AddDateCommand(new HistoryDate("dt-1090", "Year 1090", 1090)));
            Dispatcher.UIThread.RunJobs();

            // The first list of the line switches the attribute: Faith, Wealth, Nickname.
            CharactersWindowTests.Press(characters, "+ Attribute");
            Boxes(characters)[1].SelectedIndex = 1;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new[] { "karl", "odo" }, Shown(characters));
            CharactersWindowTests.FindBox(characters, "from").Text = "20";
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new[] { "karl" }, Shown(characters));
            CharactersWindowTests.FindBox(characters, "from").Text = "";
            CharactersWindowTests.FindBox(characters, "to").Text = "20";
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new[] { "odo" }, Shown(characters));
            Boxes(characters)[1].SelectedIndex = 2;
            Dispatcher.UIThread.RunJobs();
            CharactersWindowTests.FindBox(characters, "contains...").Text = "wise";
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new[] { "karl" }, Shown(characters));

            // Hugh is Catholic from 1080 only.
            Boxes(characters)[1].SelectedIndex = 0;
            Dispatcher.UIThread.RunJobs();
            Boxes(characters)[2].SelectedIndex = 3;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new[] { "hugh" }, Shown(characters));
            editor.ShowDate("dt-1066");
            Dispatcher.UIThread.RunJobs();
            CheckBox atDate = characters.GetLogicalDescendants().OfType<CheckBox>().Single(box => box.Content as string == "Only values at the date shown");
            Assert.True(atDate.IsVisible);
            atDate.IsChecked = true;
            Dispatcher.UIThread.RunJobs();
            Assert.Empty(Shown(characters));
            editor.ShowDate("dt-1090");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new[] { "hugh" }, Shown(characters));

            // The choice filtered on is removed: the condition becomes "any value".
            AttributeDefinition onlyPagan = AttributeDefinition.MakeCategory("at-faith", "Faith", new[] { new CategoryChoice("cc-pagan", "Pagan", new MapColour(1, 2, 3)) });
            Assert.True(editor.Execute(new ChangeCharacterAttributeCommand(onlyPagan)).WasDone);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(0, Boxes(characters)[2].SelectedIndex);
            Assert.Equal(new[] { "odo" }, Shown(characters));
        });
    }

    [AvaloniaFact]
    public void People_alive_at_any_date_are_listed_and_selected()
    {
        WithWindow(null, (editor, characters) =>
        {
            editor.Execute(new ChangeCharacterCommand(editor.Characters.Find("odo")! with { Death = new CharacterDate(1070, "") }));
            editor.Execute(new ChangeCharacterCommand(editor.Characters.Find("hugh")! with { Birth = new CharacterDate(1040, "") }));
            foreach (string id in new[] { "anna", "berta", "emil", "karl" })
            {
                editor.Execute(new ChangeCharacterCommand(editor.Characters.Find(id)! with { Birth = new CharacterDate(1200, "") }));
            }

            editor.Execute(new AddDateCommand(new HistoryDate("dt-1020", "The Long Winter", 1020)));
            editor.Execute(new AddDateCommand(new HistoryDate("dt-1090", "Year 1090", 1090)));
            Dispatcher.UIThread.RunJobs();
            ComboBox alive = AliveBox(characters);
            Assert.Equal(new[] { "at any time", "at the date shown", "at a number...", "at The Long Winter", "at Year 1090" }, alive.ItemsSource!.Cast<string>());

            // A date of the map, by its name; the list tells the ages at that date.
            Choose(alive, 3);
            Assert.Equal(new[] { "odo" }, Shown(characters));
            Assert.Equal("alive, 10", Browser(characters).ShownRows[0].Note);
            Choose(alive, 4);
            Assert.Equal(new[] { "hugh" }, Shown(characters));

            // Any number typed; a mistake keeps everyone and says so.
            Choose(alive, 2);
            Assert.Equal(6, Shown(characters).Length);
            Assert.Contains("Type a number: nothing is left out until then.", CharactersWindowTests.Texts(characters));
            TextBox number = CharactersWindowTests.FindBox(characters, "a year, such as 1066");
            Assert.True(number.IsVisible);
            number.Text = "1050";
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new[] { "hugh", "odo" }, Shown(characters));
            CharactersWindowTests.Press(characters, "Select all shown");
            Assert.Equal(new[] { "hugh", "odo" }, Browser(characters).SelectedIds);
            number.Text = "105o";
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(6, Shown(characters).Length);
            Assert.Contains("Not a number: nothing is left out.", CharactersWindowTests.Texts(characters));

            // The date shown is followed when it changes.
            Choose(alive, 1);
            Assert.Contains("No date is shown on the map: nothing is left out.", CharactersWindowTests.Texts(characters));
            editor.ShowDate("dt-1020");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new[] { "odo" }, Shown(characters));
            editor.ShowDate("dt-1090");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new[] { "hugh" }, Shown(characters));

            // The chosen date is deleted: no limit any more. "Clear" does the same.
            Choose(alive, 3);
            editor.Execute(new DeleteDateCommand("dt-1020"));
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(0, alive.SelectedIndex);
            Assert.Equal(6, Shown(characters).Length);
            Choose(alive, 3);
            Assert.Equal(new[] { "hugh" }, Shown(characters));
            CharactersWindowTests.Press(characters, "Clear");
            Assert.Equal(0, alive.SelectedIndex);
            Assert.Equal(6, Shown(characters).Length);
        });
    }

    [AvaloniaFact]
    public void Typing_is_kept_when_the_date_moves_and_ages_follow_a_cleared_filter()
    {
        WithWindow(null, (editor, characters) =>
        {
            editor.Execute(new ChangeCharacterCommand(editor.Characters.Find("odo")! with { Death = new CharacterDate(1070, "") }));
            editor.Execute(new AddDateCommand(new HistoryDate("dt-1020", "Year 1020", 1020)));
            editor.Execute(new AddDateCommand(new HistoryDate("dt-1090", "Year 1090", 1090)));
            editor.ShowDate("dt-1020");
            Dispatcher.UIThread.RunJobs();
            Choose(AliveBox(characters), 1);  // at the date shown
            Click(characters, "odo", RawInputModifiers.None);
            CharactersWindowTests.FindBox(characters, "Notes").Text = "A long note";
            int steps = editor.History.UndoCount;
            editor.ShowDate("dt-1090");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new[] { "odo" }, Browser(characters).SelectedIds);  // dead by then, but being edited
            Assert.Equal("A long note", CharactersWindowTests.FindBox(characters, "Notes").Text);
            Assert.Equal(steps, editor.History.UndoCount);

            // Someone hidden is asked for: the filter is cleared, and the ages are those of the date shown again.
            Choose(AliveBox(characters), 4);  // at Year 1090
            Assert.DoesNotContain("odo", Shown(characters));
            editor.ShowDate("dt-1020");
            Dispatcher.UIThread.RunJobs();
            characters.Select("odo");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(0, AliveBox(characters).SelectedIndex);
            Assert.Equal("alive, 10", Browser(characters).ShownRows.Single(row => row.Id == "odo").Note);
        });
    }

    [AvaloniaFact]
    public void The_person_selected_comes_back_while_a_year_is_typed_digit_by_digit()
    {
        WithWindow("odo", (editor, characters) =>
        {
            Choose(AliveBox(characters), 2);
            TextBox number = CharactersWindowTests.FindBox(characters, "a year, such as 1066");
            foreach (string typed in new[] { "1", "10", "105", "1050" })
            {
                number.Text = typed;
                Dispatcher.UIThread.RunJobs();
            }

            Assert.Equal(new[] { "odo" }, Browser(characters).SelectedIds);  // born in 1010: hidden until "1050"
            Assert.Equal("Odo", CharactersWindowTests.FindBox(characters, "Name").Text);

            // Someone else chosen meanwhile: Odo does not come back.
            number.Text = "900";
            Dispatcher.UIThread.RunJobs();
            Click(characters, "karl", RawInputModifiers.None);
            number.Text = "1050";
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new[] { "karl" }, Browser(characters).SelectedIds);
        });
    }

    [AvaloniaFact]
    public void The_chosen_date_is_followed_and_attribute_values_can_be_read_at_it()
    {
        WithWindow(null, (editor, characters) =>
        {
            HistoryDate late = new HistoryDate("dt-1090", "Year 1090", 1090);
            editor.Execute(new AddDateCommand(late));
            Dispatcher.UIThread.RunJobs();
            Choose(AliveBox(characters), 3);
            editor.Execute(new AddDateCommand(new HistoryDate("dt-1020", "Year 1020", 1020)));
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("at Year 1090", AliveBox(characters).SelectedItem);
            Assert.Contains(CharactersWindowTests.Texts(characters), text => text.EndsWith("ages at 1090"));

            // Hugh is Catholic from 1080: yes in 1090, no once the date is moved to 1010 (and renamed).
            CharactersWindowTests.Press(characters, "+ Attribute");
            Boxes(characters)[2].SelectedIndex = 3;
            CheckBox atDate = characters.GetLogicalDescendants().OfType<CheckBox>().Single(box => box.Content as string == "Only values at 1090");
            atDate.IsChecked = true;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new[] { "hugh" }, Shown(characters));
            Assert.True(editor.Execute(new ChangeDateCommand(late.With("The Founding", 1010))).WasDone);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("at The Founding", AliveBox(characters).SelectedItem);
            Assert.Equal("Only values at 1010", atDate.Content);
            Assert.Empty(Shown(characters));
        });
    }

    private static void Choose(ComboBox box, int index)
    {
        box.SelectedIndex = index;
        Dispatcher.UIThread.RunJobs();
    }

    // Selecting and refreshing 5,000 people stays quick (each refresh once
    // searched the whole list for each selected person).
    [AvaloniaFact]
    public void Five_thousand_selected_people_refresh_quickly()
    {
        List<ObjectRow> rows = Enumerable.Range(0, 5000)
            .Select(i => new ObjectRow("ch-" + i, "Person " + i, "", "alive, 1", "")).ToList();
        WithWindow(null, (editor, characters) =>
        {
            ObjectBrowser browser = new ObjectBrowser(new ObjectListKind("character", () => rows) { Several = true }, new ObjectFilterPanel(OpenSession(characters), new CharacterFilterSubject(OpenSession(characters))));
            Window host = new Window { Content = browser, Width = 400, Height = 500 };
            host.Show();
            browser.Reload();
            CharactersWindowTests.Press(host, "Select all shown");
            rows = rows.ConvertAll(row => row with { Note = "alive, 2" });
            Stopwatch watch = Stopwatch.StartNew();
            browser.Reload();
            watch.Stop();
            Assert.Equal(5000, browser.SelectedIds.Count);
            Assert.True(watch.ElapsedMilliseconds < 3000, "The refresh took " + watch.ElapsedMilliseconds + " ms.");
            TestContext.Current.TestOutputHelper?.WriteLine("Refresh: " + watch.ElapsedMilliseconds + " ms");
            host.Close();
        });
    }

    // A picture of the window for the project owner (artifacts/visual-tests).
    [AvaloniaFact]
    public void A_picture_of_the_selection_is_saved()
    {
        WithWindow("odo", (editor, characters) =>
        {
            Boxes(characters)[0].SelectedIndex = 2;
            Choose(AliveBox(characters), 2);
            CharactersWindowTests.FindBox(characters, "a year, such as 1066").Text = "1066";
            CharactersWindowTests.Press(characters, "+ Attribute");
            CharactersWindowTests.Press(characters, "Select all shown");
            Dispatcher.UIThread.RunJobs();
            RenderingTests.MapImages.Save(characters.CaptureRenderedFrame()!, "character-selection.png");
        });
    }

    // Opens the Characters window on a small map: Odo and Berta, their
    // children Hugh and Anna, Anna's husband Emil, and his father Karl.
    private static void WithWindow(string? startId, Action<MapEditor, CharactersWindow> test)
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            MapEditor editor = window.Session!.Editor;
            editor.Execute(new AddLineageCommand(new Lineage("ln-capet", "Capet", new MapColour(200, 30, 30))));
            editor.Execute(new AddCharacterAttributeCommand(AttributeDefinition.MakeCategory("at-faith", "Faith", new[]
            {
                new CategoryChoice("cc-pagan", "Pagan", new MapColour(1, 2, 3)),
                new CategoryChoice("cc-catholic", "Catholic", new MapColour(4, 5, 6)),
            })));
            editor.Execute(new AddFamilyCommand(
                new[]
                {
                    new Character("odo", "Odo") { LineageId = "ln-capet", Birth = new CharacterDate(1010, "") },
                    new Character("berta", "Berta"),
                    new Character("hugh", "Hugh") { FatherId = "odo", MotherId = "berta", LineageId = "ln-capet" },
                    new Character("anna", "Anna") { FatherId = "odo", MotherId = "berta", LineageId = "ln-capet" },
                    new Character("karl", "Karl"),
                    new Character("emil", "Emil") { FatherId = "karl" },
                },
                new[] { new Marriage("mg-1", "odo", "berta"), new Marriage("mg-2", "emil", "anna") }));
            editor.Execute(new SetCharacterValueCommand("odo", "at-faith", null, AttributeValue.FromChoice("cc-pagan")));
            editor.Execute(new SetCharacterValueCommand("hugh", "at-faith", 1080, AttributeValue.FromChoice("cc-catholic")));

            _ = CharactersWindow.ShowAsync(window, window.Session!, startId, message => { });
            Dispatcher.UIThread.RunJobs();
            CharactersWindow characters = Assert.IsType<CharactersWindow>(Assert.Single(window.OwnedWindows));
            test(editor, characters);
            characters.Close();
            Dispatcher.UIThread.RunJobs();
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void The_folded_choices_say_when_a_filter_is_on_and_stay_as_left()
    {
        WithWindow("odo", (editor, characters) =>
        {
            Expander choices = Browser(characters).GetLogicalDescendants().OfType<Expander>().First();
            Assert.False(choices.IsExpanded);
            Assert.Equal("Group, sort and filter", choices.Header);
            choices.IsExpanded = true;
            Boxes(characters)[0].SelectedIndex = 2;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("Group, sort and filter (filter on)", choices.Header);

            // Opened again, the window has the part unfolded as it was left.
            MainWindow owner = (MainWindow)characters.Owner!;
            characters.Close();
            _ = CharactersWindow.ShowAsync(owner, owner.Session!, "odo", message => { });
            Dispatcher.UIThread.RunJobs();
            CharactersWindow again = Assert.IsType<CharactersWindow>(Assert.Single(owner.OwnedWindows));
            Assert.True(Browser(again).GetLogicalDescendants().OfType<Expander>().First().IsExpanded);
            again.Close();
        });
    }

    private static EditingSession OpenSession(CharactersWindow characters)
    {
        return ((MainWindow)characters.Owner!).Session!;
    }

    private static ObjectBrowser Browser(CharactersWindow characters)
    {
        return characters.GetLogicalDescendants().OfType<ObjectBrowser>().Single();
    }

    private static string[] Shown(CharactersWindow characters)
    {
        return Browser(characters).ShownRows.Select(row => row.Id).ToArray();
    }

    // The filter's drop-down lists: the family, then two per attribute line ("Alive" and the tags apart).
    private static List<ComboBox> Boxes(CharactersWindow characters)
    {
        return characters.GetLogicalDescendants().OfType<ObjectFilterPanel>().Single().GetLogicalDescendants().OfType<ComboBox>()
            .Where(box => box != AliveBox(characters) && box.ItemsSource?.Cast<string>().First() != "(all)").ToList();
    }

    private static ComboBox AliveBox(CharactersWindow characters)
    {
        return characters.GetLogicalDescendants().OfType<DateFilterLine>().Single().GetLogicalDescendants().OfType<ComboBox>().Single();
    }

    // A real mouse click on a person's row.
    private static void Click(CharactersWindow characters, string id, RawInputModifiers keys)
    {
        ListBoxItem row = characters.GetVisualDescendants().OfType<ListBoxItem>().Single(item => (item.DataContext as ListEntry)?.Row?.Id == id);
        Point middle = row.TranslatePoint(new Point(20, row.Bounds.Height / 2), characters)!.Value;
        characters.MouseDown(middle, MouseButton.Left, keys);
        characters.MouseUp(middle, MouseButton.Left, keys);
        Dispatcher.UIThread.RunJobs();
    }
}
