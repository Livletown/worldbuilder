// RealInputTests.cs
//
// WHAT: tests of the lists with the mouse and the keys going through the
// WINDOW, as a person's do, and tests that what is typed in a window's
// boxes survives the actions of the list.
//
// WHY BESIDE ObjectBrowserTests.cs: those tests speak to the control
// directly, which hid real mistakes (found by the review of 0.58.0): a
// star that a real click did not reach, and a Delete key that reached the
// provinces of the map instead of the attributes.

using System;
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
using Worldbuilder.Model.ListFolders;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.EditingTools;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.ObjectLists;
using Worldbuilder.Presentation.Tests.InterfaceTests;
using Worldbuilder.Presentation.Tests.LookTests;
using Xunit;
using static Worldbuilder.Presentation.Tests.ObjectListTests.ObjectBrowserTests;

namespace Worldbuilder.Presentation.Tests.ObjectListTests;

public sealed class RealInputTests
{
    [AvaloniaFact]
    public void The_star_and_the_folding_sign_answer_a_real_click()
    {
        List<ObjectRow> rows = new List<ObjectRow> { new ObjectRow("a", "Anna", "", "", "") { Tags = new[] { "north" } } };
        ObjectListKind kind = new ObjectListKind("state", () => rows)
        {
            Several = true, HasStars = true, Groupings = () => new[] { ObjectTree.ByTag() }, Memory = new ListMemory { FirstGrouping = "Tag" },
        };
        ObjectBrowser browser = new ObjectBrowser(kind);
        Window window = new Window { Content = browser, Width = 400, Height = 400 };
        window.Show();
        browser.Reload();
        List<string> stars = new List<string>();
        browser.StarClicked += (sender, row) => stars.Add(row.Id);
        Click(window, ButtonOf(window, browser, "Star"));
        Assert.Equal(new[] { "a" }, stars);
        Click(window, ButtonOf(window, browser, "Down"));
        Assert.Equal(new[] { "▸north (1)" }, Lines(browser));

        // The keyboard goes on from the heading: Right unfolds, Left folds again.
        Click(window, PointOf(window, browser, "north"));
        window.KeyPressQwerty(PhysicalKey.ArrowRight, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        Assert.Equal(2, Lines(browser).Length);
        window.KeyPressQwerty(PhysicalKey.ArrowLeft, RawInputModifiers.None);
        Dispatcher.UIThread.RunJobs();
        Assert.Single(Lines(browser));
        window.Close();
    }

    [AvaloniaTheory]
    [InlineData("paste", PhysicalKey.Delete)]
    [InlineData("select all", PhysicalKey.Delete)]
    [InlineData("click", PhysicalKey.Backspace)]
    public void Deleting_in_the_side_panel_never_touches_the_provinces(string way, PhysicalKey key)
    {
        ObjectClipboard.Current = null;
        MainWindow main = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            EditingSession session = main.Session!;
            foreach (string name in new[] { "Culture", "Religion" })
            {
                session.Editor.Execute(new CreateAttributeCommand(AttributeDefinition.MakeCategory("at-" + name, name, new[] { new CategoryChoice("cc-" + name, "One", new MapColour(1, 2, 3)) })));
            }

            session.UseTool(ToolChoice.Select);
            session.SelectAll();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(2, session.Selection.Selected.Count);
            ObjectBrowser browser = main.FindControl<AttributePanel>("AttributeSidePanel")!.ListPart.GetLogicalDescendants().OfType<ObjectBrowser>().Single();
            main.FindControl<TabItem>("AttributesTab")!.IsSelected = true;
            Dispatcher.UIThread.RunJobs();
            Click(main, PointOf(main, browser, "Culture"));
            int left = 1;
            if (way == "paste")
            {
                main.KeyPressQwerty(PhysicalKey.C, RawInputModifiers.Control);
                main.KeyPressQwerty(PhysicalKey.V, RawInputModifiers.Control);
                Dispatcher.UIThread.RunJobs();
                Assert.Equal(3, session.Editor.Attributes.Attributes.Count);
                left = 2;
            }
            else if (way == "select all")
            {
                Click(main, ButtonOf(main, browser, "Select all"));
                left = 0;
            }

            main.KeyPressQwerty(key, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(left, session.Editor.Attributes.Attributes.Count);
            Assert.Equal(2, session.Editor.Map.Provinces.Count);
        }
        finally
        {
            main.Close();
        }
    }

    [AvaloniaFact]
    public void The_side_panel_follows_the_undo_of_a_folder()
    {
        MainWindow main = GroupPanelTests.OpenWithTwoProvinces();
        MapEditor editor = main.Session!.Editor;
        ObjectBrowser browser = main.FindControl<AttributePanel>("AttributeSidePanel")!.ListPart.GetLogicalDescendants().OfType<ObjectBrowser>().Single();
        editor.Execute(new AddFolderCommand(new ListFolder("fd-1", FolderLists.ProvinceAttributes, "Economy"), new List<string>()));
        Assert.Equal(new[] { "▾Economy (0)" }, Lines(browser));
        editor.Undo();
        Assert.Empty(Lines(browser));
        editor.Redo();
        Assert.Equal(new[] { "▾Economy (0)" }, Lines(browser));
        main.Close();
    }

    [AvaloniaFact]
    public void Someone_with_a_tag_who_is_only_looked_at_is_not_saved_again()
    {
        WithCharacters((editor, window, browser) =>
        {
            Select(browser, "philip");
            editor.Execute(new TagInCharacterBookCommand(new[] { "philip" }, "exiled", true));  // from elsewhere
            Dispatcher.UIThread.RunJobs();
            string? last = editor.History.NextUndoName;
            Assert.Contains(window.GetLogicalDescendants().OfType<TextBox>(), box => box.Text == "noble, exiled");
            Select(browser, "john");
            Assert.Equal(last, editor.History.NextUndoName);
            Assert.Equal(new[] { "noble", "exiled" }, editor.Characters.Find("philip")!.Tags);
        });
    }

    [AvaloniaFact]
    public void What_is_typed_after_an_action_of_the_list_is_still_saved()
    {
        WithCharacters((editor, window, browser) =>
        {
            Select(browser, "philip");
            CharactersWindowTests.FindBox(window, "Name").Text = "Philippe";
            Do(browser, "Add tag...");
            TypeName(browser, "exiled, poor");  // two tags, as in the Tags box
            Assert.Equal("Philippe", editor.Characters.Find("philip")!.Name);
            Assert.Equal(new[] { "noble", "exiled", "poor" }, editor.Characters.Find("philip")!.Tags);
            Do(browser, "Add tag...");
            TypeName(browser, "noble");  // refused: he has it
            CharactersWindowTests.FindBox(window, "Notes").Text = "Came back in 1080";
            Select(browser, "john");
            Assert.Equal("Came back in 1080", editor.Characters.Find("philip")!.Notes);
        });
    }

    [AvaloniaFact]
    public void Cut_waits_for_a_folder_and_dragging_needs_the_folders_to_be_shown()
    {
        WithCharacters((editor, window, browser) =>
        {
            editor.Execute(new AddFolderCommand(new ListFolder("fd-1", FolderLists.Characters, "France"), new[] { "john" }));
            Dispatcher.UIThread.RunJobs();
            Select(browser, "philip");
            Press(browser, Key.X, KeyModifiers.Control);
            Press(browser, Key.V, KeyModifiers.Control);  // too early: nothing changes, and he stays cut
            SelectHeading(browser, "France");
            Press(browser, Key.V, KeyModifiers.Control);
            Assert.Equal("fd-1", editor.Folders.PlaceOf("philip"));

            browser.GetLogicalDescendants().OfType<ComboBox>().First().SelectedItem = "Tag";
            Dispatcher.UIThread.RunJobs();
            Point from = PointOf(window, browser, "John");
            window.MouseDown(from, MouseButton.Left);
            window.MouseMove(from + new Point(0, -8), RawInputModifiers.LeftMouseButton);
            window.MouseMove(PointOf(window, browser, "Otto"), RawInputModifiers.LeftMouseButton);
            window.MouseUp(PointOf(window, browser, "Otto"), MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal("fd-1", editor.Folders.PlaceOf("john"));
        });
    }

    // Opens the Characters window on Philip (tag "noble"), John and Otto.
    private static void WithCharacters(Action<MapEditor, Window, ObjectBrowser> test)
    {
        ObjectClipboard.Current = null;
        MainWindow main = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            MapEditor editor = main.Session!.Editor;
            editor.Execute(new AddFamilyCommand(
                new[] { new Character("philip", "Philip") { Tags = new[] { "noble" } }, new Character("john", "John"), new Character("otto", "Otto") }, new Marriage[0]));
            _ = CharactersWindow.ShowAsync(main, main.Session!, null, message => { });
            Dispatcher.UIThread.RunJobs();
            Window window = Assert.Single(main.OwnedWindows);
            test(editor, window, window.GetLogicalDescendants().OfType<ObjectBrowser>().Single());
            window.Close();
            Dispatcher.UIThread.RunJobs();
        }
        finally
        {
            main.Close();
        }
    }

    private static void Click(Window window, Point at)
    {
        window.MouseDown(at, MouseButton.Left);
        window.MouseUp(at, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    private static Point ButtonOf(Window window, ObjectBrowser browser, string content)
    {
        window.CaptureRenderedFrame()?.Dispose();  // lays the lines out
        Button button = browser.GetVisualDescendants().OfType<Button>().First(one => ButtonWords.Of(one) == content);
        return button.TranslatePoint(new Point(button.Bounds.Width / 2, button.Bounds.Height / 2), window)!.Value;
    }
}
