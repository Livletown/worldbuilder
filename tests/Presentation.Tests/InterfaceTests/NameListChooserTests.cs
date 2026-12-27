// NameListChooserTests.cs
//
// WHAT: choosing how Generate names people (0.52.0), in the real windows:
//   - "Names from" picks the list by hand, for every Generate button and the
//     Generate families window, follows the lists, and goes back to Automatic
//     when its list is removed;
//   - the pick follows a list renamed in the Name lists window;
//   - a chooser no longer shown stops following, and catches up when shown;
//   - the two shares of the Name lists window never pass 100 % together.

using System.Collections.Generic;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Interface;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class NameListChooserTests
{
    [AvaloniaFact]
    public void Names_from_picks_the_list_of_every_generate_button()
    {
        MainWindow window = AttributePanelTests.OpenWithOneSelectedProvince();
        try
        {
            EditingSession session = window.Session!;
            MapEditor editor = session.Editor;
            NameLibrary lists = NameGeneratorTests.Lists().WithList(NameList.Empty("Elven names")
                .With(NameKind.MaleFirstName, new[] { "Elrian" })
                .With(NameKind.FemaleFirstName, new[] { "Elwen" })
                .With(NameKind.ProvinceName, new[] { "Elvendale" }));
            Assert.Null(window.Names.Replace(lists));
            editor.Execute(new AddCharacterCommand(new Character("ch-x", "Nobody") { Sex = Sex.Male, Birth = new CharacterDate(1000, "") }));
            AttributePanel panel = window.FindControl<AttributePanel>("AttributeSidePanel")!;
            _ = CharactersWindow.ShowAsync(window, session, "ch-x", message => { });
            Dispatcher.UIThread.RunJobs();
            CharactersWindow characters = Assert.IsType<CharactersWindow>(Assert.Single(window.OwnedWindows));

            // Automatic at first; the default list has no first names.
            ComboBox from = FindChooser(characters);
            Assert.Equal("Automatic", from.SelectedItem!.ToString());
            CharactersWindowTests.Press(characters, "Generate");
            Assert.Equal("Nobody", CharactersWindowTests.FindBox(characters, "Name").Text);

            // Picked in one place: both windows show it and use it.
            from.SelectedIndex = 3;  // Automatic, Common names, Runian names, Elven names
            Assert.Equal("Elven names", FindChooser(panel).SelectedItem!.ToString());
            CharactersWindowTests.Press(characters, "Generate");
            Assert.Equal("Elrian", CharactersWindowTests.FindBox(characters, "Name").Text);
            Assert.Contains("Name 'Elrian': 'Elven names', picked by you.", CharactersWindowTests.Texts(characters));
            CharactersWindowTests.Press(panel, "Generate");
            Assert.Equal("Elvendale", editor.Map.GetProvince(session.Selection.Selected[0]).Name);

            // A whole family takes its names from it too.
            CharactersWindowTests.Press(characters, "Generate descendants...");
            GenerateFamiliesWindow generator = Assert.IsType<GenerateFamiliesWindow>(Assert.Single(characters.OwnedWindows));
            Assert.Equal("Elven names", FindChooser(generator).SelectedItem!.ToString());
            Assert.All(generator.Family!.People, person => Assert.Contains(person.Name, new[] { "Elrian", "Elwen", "Nobody" }));  // "Nobody": after the founder
            generator.Close();

            // The list is removed: automatic again, everywhere.
            Assert.Null(window.Names.Replace(lists.WithoutList("Elven names")));
            Assert.Null(window.Names.PickedList);
            Assert.Equal("Automatic", FindChooser(panel).SelectedItem!.ToString());
            Assert.Equal(3, FindChooser(panel).ItemCount);
            characters.Close();
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void The_two_shares_of_the_name_lists_window_never_pass_100_together()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            NameListKeeper keeper = new NameListKeeper(new NameListsInMemory(NameGeneratorTests.Lists()));
            _ = NameListsWindow.ShowAsync(window, keeper, message => { });
            Dispatcher.UIThread.RunJobs();
            NameListsWindow lists = Assert.IsType<NameListsWindow>(Assert.Single(window.OwnedWindows));
            List<NumericUpDown> shares = new List<NumericUpDown>();
            foreach (Avalonia.LogicalTree.ILogical item in Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(lists))
            {
                if (item is NumericUpDown share)
                {
                    shares.Add(share);
                }
            }

            Assert.Equal(new decimal?[] { 10, 20 }, shares.ConvertAll(share => share.Value));
            shares[1].Value = 40;
            shares[0].Value = 85;  // the grandparents' share follows
            Assert.Equal(15, shares[1].Value);

            // A slip (100 typed for 10) takes nothing away once corrected; an emptied box changes nothing.
            shares[0].Value = 100;
            Assert.Equal(0, shares[1].Value);
            shares[0].Value = 10;
            Assert.Equal(40, shares[1].Value);
            shares[0].Value = null;
            Assert.Equal((10, 40), (lists.Working.ParentSharePercent, lists.Working.GrandparentSharePercent));
            shares[0].Value = 85;
            CharactersWindowTests.Press(lists, "Close");
            Assert.Equal(85, keeper.Library.ParentSharePercent);
            Assert.Equal(15, keeper.Library.GrandparentSharePercent);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void The_pick_follows_a_list_renamed_in_the_name_lists_window()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            NameListKeeper keeper = new NameListKeeper(new NameListsInMemory(NameGeneratorTests.Lists()));
            keeper.Pick("Common names");
            _ = NameListsWindow.ShowAsync(window, keeper, message => { });
            Dispatcher.UIThread.RunJobs();
            NameListsWindow lists = Assert.IsType<NameListsWindow>(Assert.Single(window.OwnedWindows));
            TextBox name = CharactersWindowTests.FindBox(lists, "List name");  // the first list, shown
            name.Text = "Plain names";
            name.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Enter });
            CharactersWindowTests.Press(lists, "Close");
            Assert.Equal("Plain names", keeper.PickedList!.Name);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void A_chooser_not_shown_stops_following_and_catches_up_when_shown()
    {
        NameListKeeper keeper = new NameListKeeper(new NameListsInMemory(NameGeneratorTests.Lists()));
        NameListChooser chooser = new NameListChooser(keeper);
        Window window = new Window { Content = chooser };
        window.Show();
        try
        {
            keeper.Pick("Runian names");
            Assert.Equal("Runian names", chooser.Box.SelectedItem!.ToString());
            window.Content = null;
            Dispatcher.UIThread.RunJobs();
            keeper.Pick("Common names");
            Assert.Equal("Runian names", chooser.Box.SelectedItem!.ToString());
            window.Content = chooser;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("Common names", chooser.Box.SelectedItem!.ToString());
        }
        finally
        {
            window.Close();
        }
    }

    private static ComboBox FindChooser(Control root)
    {
        foreach (Avalonia.LogicalTree.ILogical item in Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(root))
        {
            if (item is NameListChooser chooser)
            {
                return chooser.Box;
            }
        }

        throw new Xunit.Sdk.XunitException("No 'Names from' box.");
    }
}
