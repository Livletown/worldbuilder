// ObjectBrowserTests.cs
//
// WHAT: tests of the common list control (subset 3.5) in a window without a
// screen, on the list of characters of a small map: folders, hiding,
// folding, copy, cut, paste, tags, removing, the keys, and dragging with
// the mouse.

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
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.ObjectLists;
using Worldbuilder.Presentation.Tests.InterfaceTests;
using Worldbuilder.Presentation.Tests.LookTests;
using Xunit;

namespace Worldbuilder.Presentation.Tests.ObjectListTests;

public sealed class ObjectBrowserTests
{
    [AvaloniaFact]
    public void Folders_are_made_nested_hidden_and_removed()
    {
        WithList((session, browser, window) =>
        {
            Select(browser, "hugh", "odo");
            Do(browser, "New folder with the selection...");
            TypeName(browser, "France");
            Assert.Equal(new[] { "▾France (2)", "  Hugh", "  Odo", "Anna", "Berta" }, Lines(browser));

            SelectHeading(browser, "France");
            Assert.Equal(new[] { "hugh", "odo" }, browser.SelectedIds);  // a heading stands for all under it
            Do(browser, "New folder inside...");
            TypeName(browser, "Exiled");
            Select(browser, "hugh");
            Do(browser, "Put in folder", "    Exiled");
            Assert.Equal(new[] { "▾France (2)", "  ▾Exiled (1)", "    Hugh", "  Odo", "Anna", "Berta" }, Lines(browser));

            // Hidden: gone from the list, back (and marked) with "Show hidden".
            SelectHeading(browser, "Exiled");
            Do(browser, "Hide folder");
            Assert.Equal(new[] { "▾France (1)", "  Odo", "Anna", "Berta" }, Lines(browser));
            CheckBox showHidden = browser.GetLogicalDescendants().OfType<CheckBox>().Single(box => box.Content as string == "Show hidden");
            Assert.True(showHidden.IsVisible);
            showHidden.IsChecked = true;
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(6, Lines(browser).Length);

            // Removing a folder keeps what is in it, one level up. Each step is undone alone.
            SelectHeading(browser, "Exiled");
            Press(browser, Key.Delete);
            Assert.Equal(4, session.Editor.Characters.Characters.Count);
            Assert.Equal(new[] { "▾France (2)", "  Hugh", "  Odo", "Anna", "Berta" }, Lines(browser));
            session.Editor.Undo();
            session.Editor.Undo();
            browser.Reload();
            Assert.Contains("  ▾Exiled (1)", Lines(browser));
        });
    }

    [AvaloniaFact]
    public void Headings_fold_and_someone_folded_away_is_shown_when_asked_for()
    {
        WithList((session, browser, window) =>
        {
            MakeFolder(session, "fd-1", "France", null, "hugh", "odo");
            browser.Reload();
            SelectHeading(browser, "France");
            Press(browser, Key.Left);
            Assert.Equal(new[] { "▸France (2)", "Anna", "Berta" }, Lines(browser));
            Assert.Equal(2, browser.SelectedIds.Count);  // folded, but still selected through the heading

            browser.SearchText = "hugh";  // a search unfolds
            Assert.Equal(new[] { "▾France (1)", "  Hugh" }, Lines(browser));
            browser.SearchText = "";
            Assert.Equal(3, Lines(browser).Length);

            browser.SelectRows(new HashSet<string> { "odo" });
            Assert.Equal(new[] { "odo" }, browser.SelectedIds);
            Assert.Contains("  Odo", Lines(browser));
        });
    }

    [AvaloniaFact]
    public void Copies_go_in_the_folder_and_cutting_moves()
    {
        WithList((session, browser, window) =>
        {
            MakeFolder(session, "fd-1", "France", null, "hugh");
            browser.Reload();
            Select(browser, "odo", "berta");
            Press(browser, Key.C, KeyModifiers.Control);
            SelectHeading(browser, "France");
            Press(browser, Key.V, KeyModifiers.Control);
            Assert.Equal(6, session.Editor.Characters.Characters.Count);
            Assert.Equal(3, browser.ShownEntries[0].IdsInside.Count);
            Assert.Equal(2, browser.SelectedIds.Count);  // the copies
            Assert.DoesNotContain("odo", browser.SelectedIds);
            session.Editor.Undo();  // the copies and their places: one step
            browser.Reload();
            Assert.Equal(new[] { "▾France (1)", "  Hugh", "Anna", "Berta", "Odo" }, Lines(browser));

            Select(browser, "odo", "berta");
            Press(browser, Key.X, KeyModifiers.Control);
            SelectHeading(browser, "France");
            Press(browser, Key.V, KeyModifiers.Control);
            Assert.Equal(new[] { "▾France (3)", "  Berta", "  Hugh", "  Odo", "Anna" }, Lines(browser));
            Assert.Equal(4, session.Editor.Characters.Characters.Count);
            Assert.DoesNotContain(browser.AvailableActions(), action => action.Text.StartsWith("Paste", StringComparison.Ordinal));
        });
    }

    [AvaloniaFact]
    public void What_is_copied_on_one_map_is_pasted_on_another()
    {
        WithList((session, browser, window) =>
        {
            byte[] picture = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==");
            string portrait = session.ImportPortrait(picture, ".png")!;
            session.Editor.Execute(new ChangeCharacterCommand(session.Editor.Characters.Find("hugh")! with { PortraitFileName = portrait }));
            Select(browser, "odo", "hugh");
            Press(browser, Key.X, KeyModifiers.Control);  // cut: on another map, a copy
            WithList((other, otherBrowser, otherWindow) =>
            {
                other.Editor.Execute(new RemoveCharactersCommand(new[] { "odo", "hugh", "anna", "berta" }));
                otherBrowser.Reload();
                Press(otherBrowser, Key.V, KeyModifiers.Control);
                Assert.Equal(2, other.Editor.Characters.Characters.Count);
                Character hugh = other.Editor.Characters.Characters.Single(person => person.Name == "Hugh");
                Assert.Equal("Odo", other.Editor.Characters.Find(hugh.FatherId!)!.Name);  // their link is kept
                Assert.NotNull(other.PortraitOf(hugh.Id));  // the picture came along
            }, false);
            Assert.Equal(4, session.Editor.Characters.Characters.Count);
        });
    }

    [AvaloniaFact]
    public void Tags_and_removing_apply_to_every_selected_object()
    {
        WithList((session, browser, window) =>
        {
            Select(browser, "odo", "hugh", "anna");
            Do(browser, "Add tag...");
            TypeName(browser, "Exiled");
            Assert.Equal(3, session.Editor.Characters.Characters.Count(person => TagList.Has(person.Tags, "Exiled")));
            browser.Reload();
            Select(browser, "anna");
            Do(browser, "Take tag away", "Exiled");
            browser.Reload();

            ComboBox groupBy = browser.GetLogicalDescendants().OfType<ComboBox>().First();
            groupBy.SelectedItem = "Tag";
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new[] { "▾Exiled (2)", "  Hugh", "  Odo", "Anna", "Berta" }, Lines(browser));
            SelectHeading(browser, "Exiled");
            Press(browser, Key.Delete);
            browser.Reload();
            Assert.Equal(new[] { "Anna", "Berta" }, Lines(browser));
            session.Editor.Undo();
            Assert.Equal(4, session.Editor.Characters.Characters.Count);
        });
    }

    [AvaloniaFact]
    public void Dragging_with_the_mouse_puts_the_selected_objects_in_a_folder()
    {
        WithList((session, browser, window) =>
        {
            MakeFolder(session, "fd-1", "France", null);
            MakeFolder(session, "fd-2", "Exiled", null);
            browser.Reload();
            Dispatcher.UIThread.RunJobs();
            Select(browser, "odo", "berta");
            Drag(window, browser, "Odo", "France");
            Assert.Equal("fd-1", session.Editor.Folders.PlaceOf("odo"));
            Assert.Equal("fd-1", session.Editor.Folders.PlaceOf("berta"));

            // A folder onto another; one person onto someone in no folder: out of theirs.
            Drag(window, browser, "Exiled", "France");
            Assert.Equal("fd-1", session.Editor.Folders.Find("fd-2")!.ParentId);
            Drag(window, browser, "Odo", "Anna");
            Assert.Null(session.Editor.Folders.PlaceOf("odo"));
            Assert.Equal("fd-1", session.Editor.Folders.PlaceOf("berta"));

            // A plain click on one of several selected selects that one.
            Select(browser, "odo", "anna");
            Point at = PointOf(window, browser, "Odo");
            window.MouseDown(at, MouseButton.Left);
            window.MouseUp(at, MouseButton.Left);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(new[] { "odo" }, browser.SelectedIds);
        });
    }

    [AvaloniaFact]
    public void Five_thousand_objects_in_two_groupings_are_shown_quickly()
    {
        List<ObjectRow> rows = Enumerable.Range(0, 5000).Select(i => new ObjectRow("ch-" + i, "Person " + i, "", "", "") { Tags = new[] { "t" + (i % 50) } }).ToList();
        ObjectListKind kind = new ObjectListKind("character", () => rows)
        {
            Several = true,
            Groupings = () => new[] { ObjectTree.ByTag(), new ListGrouping("Last digit", row => new[] { new[] { new ListStep(row.Id[^1..], row.Id[^1..]) } }) },
            Memory = new ListMemory { FirstGrouping = "Tag", SecondGrouping = "Last digit" },
        };
        ObjectBrowser browser = new ObjectBrowser(kind);
        Window window = new Window { Content = browser, Width = 400, Height = 600 };
        window.Show();
        System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
        browser.Reload();
        CharactersWindowTests.Press(window, "Select all shown");
        browser.Reload();
        watch.Stop();
        Assert.Equal(5000, browser.SelectedIds.Count);
        Assert.True(watch.ElapsedMilliseconds < 4000, "It took " + watch.ElapsedMilliseconds + " ms.");
        window.Close();
    }

    // Opens the list of four characters (Odo and Berta, their children Hugh and Anna) in a window of its own.
    private static void WithList(Action<EditingSession, ObjectBrowser, Window> test, bool clearClipboard = true)
    {
        if (clearClipboard)
        {
            ObjectClipboard.Current = null;
        }

        MainWindow main = GroupPanelTests.OpenWithTwoProvinces();
        EditingSession session = main.Session!;
        session.Editor.Execute(new AddFamilyCommand(
            new[]
            {
                new Character("odo", "Odo"), new Character("berta", "Berta"),
                new Character("hugh", "Hugh") { FatherId = "odo", MotherId = "berta" }, new Character("anna", "Anna") { FatherId = "odo", MotherId = "berta" },
            },
            new[] { new Marriage("mg-1", "odo", "berta") }));
        ObjectFilterPanel filter = new ObjectFilterPanel(session, new CharacterFilterSubject(session));
        ObjectBrowser browser = CharacterList.Make(session, filter, message => { }, () => { }, () => { });
        Window window = new Window { Content = browser, Width = 700, Height = 600 };
        try
        {
            window.Show();
            browser.Reload();
            Dispatcher.UIThread.RunJobs();
            test(session, browser, window);
        }
        finally
        {
            window.Close();
            main.Close();
        }
    }

    private static void MakeFolder(EditingSession session, string id, string name, string? parentId, params string[] objects)
    {
        Assert.True(session.Editor.Execute(new AddFolderCommand(new ListFolder(id, FolderLists.Characters, name) { ParentId = parentId }, objects)).WasDone);
    }

    // The lines as text: "▾France (2)", "  Hugh".
    internal static string[] Lines(ObjectBrowser browser)
    {
        return browser.ShownEntries.Select(entry => new string(' ', entry.Depth * 2)
            + (entry.Row != null ? entry.Row.Name : (entry.IsFolded ? "▸" : "▾") + entry.Name + " (" + entry.IdsInside.Count + ")")).ToArray();
    }

    internal static void Select(ObjectBrowser browser, params string[] ids)
    {
        browser.SelectRows(ids.ToHashSet());
        Dispatcher.UIThread.RunJobs();
    }

    internal static void SelectHeading(ObjectBrowser browser, string name)
    {
        ListBox list = browser.GetLogicalDescendants().OfType<ListBox>().Single();
        list.SelectedItem = browser.ShownEntries.Single(entry => entry.Row == null && entry.Name == name);
        Dispatcher.UIThread.RunJobs();
    }

    // Chooses a line of the menu, then a line of its smaller menu.
    internal static void Do(ObjectBrowser browser, string action, string? smaller = null)
    {
        ListAction line = browser.AvailableActions().Single(known => known.Text == action);
        line = smaller == null ? line : line.Smaller.Single(known => known.Text == smaller);
        line.Run!();
        Dispatcher.UIThread.RunJobs();
    }

    // Types a name in the line that asks for one, and presses OK.
    internal static void TypeName(ObjectBrowser browser, string name)
    {
        Button ok = browser.GetLogicalDescendants().OfType<Button>().Single(button => ButtonWords.Of(button) == "OK");
        ((Panel)ok.Parent!).Children.OfType<TextBox>().Single().Text = name;
        CharactersWindowTests.Press(browser, "OK");
    }

    internal static void Press(ObjectBrowser browser, Key key, KeyModifiers modifiers = KeyModifiers.None)
    {
        ListBox list = browser.GetLogicalDescendants().OfType<ListBox>().Single();
        list.Focus();
        list.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = key, KeyModifiers = modifiers, Source = list });
        Dispatcher.UIThread.RunJobs();
    }

    private static void Drag(Window window, ObjectBrowser browser, string from, string to)
    {
        Dispatcher.UIThread.RunJobs();
        Point start = PointOf(window, browser, from);
        Point end = PointOf(window, browser, to);
        window.MouseDown(start, MouseButton.Left);
        window.MouseMove(start + new Point(0, 10), RawInputModifiers.LeftMouseButton);
        window.MouseMove(end, RawInputModifiers.LeftMouseButton);
        window.MouseUp(end, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    // The middle of the line showing a name.
    internal static Point PointOf(Window window, ObjectBrowser browser, string name)
    {
        window.CaptureRenderedFrame()?.Dispose();  // lays the lines out
        ListBoxItem item = browser.GetVisualDescendants().OfType<ListBoxItem>().Single(line => line.DataContext is ListEntry entry && (entry.Row?.Name ?? entry.Name) == name);
        item.BringIntoView();  // a click only reaches what is on screen (the fonts of Windows push the list lower)
        window.CaptureRenderedFrame()?.Dispose();
        return item.TranslatePoint(new Point(60, item.Bounds.Height / 2), window)!.Value;
    }
}
