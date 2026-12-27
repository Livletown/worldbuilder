// DynastyFilterTests.cs
//
// WHAT: the filter of the Characters window by several dynasties
// (DynastyFilterButton), in the real window, on the small family of
// CharacterSelectionTests. A picture is saved for the project owner. The
// ages are tested in AgeFilterTests.cs.

using System.Collections.Generic;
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
using Worldbuilder.Presentation.Interface;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class DynastyFilterTests
{
    [AvaloniaFact]
    public void Several_dynasties_are_ticked_with_the_mouse()
    {
        CharacterSelectionTests.WithWindow(null, (editor, characters) =>
        {
            AddValoisAndBourbon(editor);
            Assert.Equal("Everyone", Words(characters));
            ClickLine(characters, "Capet (3 members)");
            Assert.Equal("Capet", Words(characters));
            ClickLine(characters, "Valois (1 member)");
            Assert.Equal("2 dynasties", Words(characters));

            // Emil (Valois) has a father on the map, Berta has no family of her own: both come, she as a spouse.
            Assert.Equal(new[] { "anna", "berta", "emil", "hugh", "odo" }, CharacterSelectionTests.Shown(characters));
            CheckBox spouses = characters.GetLogicalDescendants().OfType<CheckBox>().Single(box => box.Content as string == "With spouses");
            spouses.IsChecked = false;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new[] { "anna", "emil", "hugh", "odo" }, CharacterSelectionTests.Shown(characters));

            ClickLine(characters, "No dynasty");
            Assert.Equal("2 dynasties + no dynasty", Words(characters));
            Assert.Equal(new[] { "anna", "berta", "emil", "hugh", "karl", "odo" }, CharacterSelectionTests.Shown(characters));
            ClickLine(characters, "Capet (3 members)");
            Assert.Equal("Valois + no dynasty", Words(characters));
            Assert.Equal(new[] { "berta", "emil", "karl" }, CharacterSelectionTests.Shown(characters));

            // A dynasty chosen is removed from the map: its tick goes too.
            editor.Execute(new RemoveLineageCommand("ln-valois"));
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("No dynasty", Words(characters));
            CharactersWindowTests.Press(characters, "Clear");
            Assert.Equal("Everyone", Words(characters));
            Assert.Equal(6, CharacterSelectionTests.Shown(characters).Length);
        });
    }

    [AvaloniaFact]
    public void The_search_among_dynasties_keeps_the_ticks_of_the_others()
    {
        CharacterSelectionTests.WithWindow(null, (editor, characters) =>
        {
            AddValoisAndBourbon(editor);
            Tick(characters, "Capet (3 members)");
            Control box = OpenBox(characters);
            TextBox search = box.GetLogicalDescendants().OfType<TextBox>().Single();
            search.Text = "VAL";
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new[] { "No dynasty", "Valois (1 member)" }, Lines(box).Select(NameOf));
            Lines(box)[1].IsChecked = true;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new[] { "ln-capet", "ln-valois" }, Chooser(characters).LineageIds);
            search.Text = "zzz";
            Dispatcher.UIThread.RunJobs();
            Assert.Contains(box.GetVisualDescendants().OfType<TextBlock>(), text => text.Text == "No dynasty has this name." && text.IsVisible);

            // Closed and opened again: every dynasty is there, with its tick.
            CloseBox(characters);
            box = OpenBox(characters);
            Assert.Equal("", search.Text);
            Assert.Equal(new[] { "Capet (3 members)", "Valois (1 member)" }, Lines(box).Where(line => line.IsChecked == true).Select(NameOf));

            Button untick = box.GetLogicalDescendants().OfType<Button>().Single(button => button.Content as string == "Untick all");
            untick.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            Dispatcher.UIThread.RunJobs();
            Assert.False(Chooser(characters).IsUsed);
            Assert.DoesNotContain(Lines(box), line => line.IsChecked == true);
            Assert.Equal(6, CharacterSelectionTests.Shown(characters).Length);
        });
    }

    [AvaloniaFact]
    public void Hundreds_of_dynasties_keep_their_ticks_while_the_list_scrolls()
    {
        CharacterSelectionTests.WithWindow(null, (editor, characters) =>
        {
            for (int i = 100; i < 400; i++)
            {
                editor.Execute(new AddLineageCommand(new Lineage("ln-" + i, "House " + i, new MapColour(1, 2, 3))));
            }

            Dispatcher.UIThread.RunJobs();
            Tick(characters, "House 100 (0 members)");
            Control box = OpenBox(characters);
            Assert.True(Lines(box).Count < 50, "Only the lines in sight are made.");
            ScrollViewer scroll = box.GetVisualDescendants().OfType<ScrollViewer>().Single(found => found.Content is ItemsControl);
            scroll.ScrollToEnd();
            Dispatcher.UIThread.RunJobs();
            Assert.Contains(Lines(box), line => NameOf(line) == "House 399 (0 members)");
            Assert.DoesNotContain(Lines(box), line => line.IsChecked == true);
            scroll.ScrollToHome();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("House 100 (0 members)", NameOf(Lines(box).Single(line => line.IsChecked == true)));
        });
    }

    // A picture for the project owner (artifacts/visual-tests).
    [AvaloniaFact]
    public void A_picture_of_the_filter_is_saved()
    {
        CharacterSelectionTests.WithWindow(null, (editor, characters) =>
        {
            AddValoisAndBourbon(editor);
            editor.Execute(new ChangeCharacterCommand(editor.Characters.Find("emil")! with { Birth = new CharacterDate(1038, "") }));
            CharacterSelectionTests.Browser(characters).GetLogicalDescendants().OfType<Expander>().First().IsExpanded = true;
            CharacterSelectionTests.AliveBox(characters).SelectedIndex = 2;
            AgeFilterTests.Type(characters, "a year, such as 1066", "1066");
            AgeFilterTests.Type(characters, "youngest", "18");
            AgeFilterTests.Type(characters, "oldest", "60");
            Tick(characters, "Capet (3 members)");
            Tick(characters, "Valois (1 member)");
            OpenBox(characters);
            Dispatcher.UIThread.RunJobs();
            RenderingTests.MapImages.Save(characters.CaptureRenderedFrame()!, "dynasty-and-age-filter.png");
        });
    }

    internal static DynastyFilterButton Chooser(Window window)
    {
        return window.GetLogicalDescendants().OfType<DynastyFilterButton>().Single();
    }

    /// <summary>Ticks one line of the dynasties' box, "Capet (3 members)" for example.</summary>
    internal static void Tick(Window window, string name)
    {
        SetTick(window, name, true);
    }

    /// <summary>Unticks one line of the dynasties' box.</summary>
    internal static void Untick(Window window, string name)
    {
        SetTick(window, name, false);
    }

    private static void SetTick(Window window, string name, bool ticked)
    {
        Lines(OpenBox(window)).Single(line => NameOf(line) == name).IsChecked = ticked;
        Dispatcher.UIThread.RunJobs();
        CloseBox(window);  // else the next click would only close the box, as in the real app
    }

    // Emil becomes a Valois; the Bourbons have nobody.
    private static void AddValoisAndBourbon(MapEditor editor)
    {
        editor.Execute(new AddLineageCommand(new Lineage("ln-valois", "Valois", new MapColour(30, 30, 200))));
        editor.Execute(new AddLineageCommand(new Lineage("ln-bourbon", "Bourbon", new MapColour(30, 200, 30))));
        editor.Execute(new ChangeCharacterCommand(editor.Characters.Find("emil")! with { LineageId = "ln-valois" }));
        Dispatcher.UIThread.RunJobs();
    }

    // Opens the box under the button (it stays open) and returns what is in it.
    private static Control OpenBox(Window window)
    {
        foreach (Expander folded in window.GetLogicalDescendants().OfType<Expander>())
        {
            folded.IsExpanded = true;
        }

        Dispatcher.UIThread.RunJobs();
        DropDownButton button = Chooser(window).GetLogicalDescendants().OfType<DropDownButton>().Single();
        Flyout flyout = Assert.IsType<Flyout>(button.Flyout);
        if (!flyout.IsOpen)
        {
            flyout.ShowAt(button);
            Dispatcher.UIThread.RunJobs();
        }

        return Assert.IsAssignableFrom<Control>(flyout.Content);
    }

    private static void CloseBox(Window window)
    {
        Chooser(window).GetLogicalDescendants().OfType<DropDownButton>().Single().Flyout!.Hide();
        Dispatcher.UIThread.RunJobs();
    }

    private static List<CheckBox> Lines(Control box)
    {
        return box.GetVisualDescendants().OfType<CheckBox>().Where(line => line.IsEffectivelyVisible).ToList();
    }

    private static string NameOf(CheckBox line)
    {
        return line.Content as string ?? ((TextBlock)line.Content!).Text!;
    }

    // A real mouse click on a line of the box.
    private static void ClickLine(Window window, string name)
    {
        CheckBox line = Lines(OpenBox(window)).Single(found => NameOf(found) == name);
        TopLevel top = TopLevel.GetTopLevel(line)!;
        Point middle = line.TranslatePoint(new Point(12, line.Bounds.Height / 2), top)!.Value;
        top.MouseDown(middle, MouseButton.Left);
        top.MouseUp(middle, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    private static string Words(Window window)
    {
        return ((TextBlock)Chooser(window).GetLogicalDescendants().OfType<DropDownButton>().Single().Content!).Text!;
    }
}
