// NameListsWindow.cs (subset 3.3 Interface)
//
// WHAT: the "Name lists" window (spec 5.1 and 5.3), opened by Map > Name
// lists... On the left, the lists of this computer in the common list
// (NameListsWindowList.cs, 0.59.0: search, folders, several at once), a box
// to make a new one, Export... and Import... (NameListsWindowFiles.cs). On the
// right, the selected list: its name (NameListsWindowRename.cs), five
// boxes of names, one name per line (male first names, female first names,
// lineage, state and province names), and "Paste a list..." to add names
// from a CSV text (NameListsWindowPaste.cs). At the bottom, the default
// list and the shares of children named after a parent and after a
// grandparent (NameListsWindowShares.cs).
//
// WHY THE CHANGES ARE SAVED WHEN THE WINDOW CLOSES OR IS LEFT: the lists
// are app settings, not part of the map, so the map's Ctrl+Z does not undo
// them (the window has a small one of its own, NameListsWindowList.cs). The
// window works on a copy (working) and saves it on Close (or the window's
// own close button), and also whenever another window is clicked: it does not block the main window (ToolWindows.cs), so
// a Generate button there must already use the lists as typed. A list's
// boxes are read back into the copy whenever another list is picked, so
// typing is never lost. There is one Name lists window at a time, and it
// stays open when another map is opened (the lists belong to the app).
//
// WHERE A LIST IS USED: a value of a category attribute (attribute
// window) or a lineage (Lineages window) names it; the Generate buttons
// then use it (NameGeneration.cs).
//
// WHY BUILT IN CODE (no .axaml file): a list and a few boxes, like StatesWindow.cs.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Generators;
using Worldbuilder.Presentation.ObjectLists;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The Name lists window (see the file header).</summary>
public sealed partial class NameListsWindow : Window
{
    // The five parts of a list, with the words shown above their boxes.
    private static readonly (NameKind Kind, string Words)[] Parts =
    {
        (NameKind.MaleFirstName, "Male first names"),
        (NameKind.FemaleFirstName, "Female first names"),
        (NameKind.LineageName, "Lineage names (dynasties, houses)"),
        (NameKind.StateName, "State names"),
        (NameKind.ProvinceName, "Province and city names"),
    };

    private readonly NameListKeeper keeper;
    private readonly Action<string> status;
    private readonly ObjectBrowser browser;
    private readonly StackPanel details = new StackPanel { Spacing = 6 };
    private readonly ComboBox defaultBox = new ComboBox { MinWidth = 200 };
    private readonly TextBlock statusText = new TextBlock { Opacity = 0.75, TextWrapping = TextWrapping.Wrap };
    private readonly Dictionary<NameKind, TextBox> boxes = new Dictionary<NameKind, TextBox>();

    private NameLibrary working;
    private string? shownList;  // the list whose boxes are shown, or null
    private TextBox? shownNameBox;  // the box of the shown list's name, or null
    private bool saved;  // true once the window is closed and the copy saved a last time
    private string? toldProblem;  // the saving problem told last, so leaving the window does not repeat it
    private bool filling;  // true while the lists are refilled: selection changes are not the user's

    private NameListsWindow(NameListKeeper keeper, Action<string> status)
    {
        this.keeper = keeper;
        this.status = status;
        working = keeper.Library;
        Title = "Name lists";
        Width = 1000;
        Height = 680;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        browser = NameListBrowser.Make(this, Parts, message => statusText.Text = message);
        browser.SelectionChanged += (sender, e) => OnListsSelected();  // NameListsWindowList.cs
        KeyDown += OnUndoKey;
        defaultBox.SelectionChanged += (sender, e) =>
        {
            if (!filling)
            {
                ReadBoxes();
                browser.Reload();  // the word "default" moves to the list chosen
            }
        };
        Content = MakeLayout();
        // Closed, not Closing: when the main window is closed, this window
        // hears "closing" first, and the main window may still be kept open
        // (Cancel on "Save changes?"); then nothing must count as saved.
        Closed += (sender, e) => SaveOnce();
        Deactivated += (sender, e) => SaveWhenLeft();
        FillLists(working.Lists.Count > 0 ? working.Lists[0].Name : null);
        statusText.Text = keeper.LoadProblem ?? "";
    }

    /// <summary>The library as it is in the window now (boxes included); used by tests.</summary>
    public NameLibrary Working
    {
        get
        {
            ReadBoxes();
            return working;
        }
    }

    private Control MakeLayout()
    {
        TextBox newList = new TextBox { PlaceholderText = "New list: type a name, Enter", Margin = new Thickness(0, 6, 0, 0) };
        newList.KeyDown += (sender, e) =>
        {
            string name = (newList.Text ?? "").Trim();
            if (e.Key == Avalonia.Input.Key.Enter && name.Length > 0)
            {
                e.Handled = true;
                AddList(name);
                newList.Text = "";
            }
        };

        DockPanel left = new DockPanel { Width = 360 };
        Control title = InfoButton.Beside(new TextBlock { Text = "Lists", FontWeight = FontWeight.Bold },
            "Lists are kept on this computer for every map. Give a culture value or a lineage a list in its window. One name per line in the boxes on the right.");
        title.Margin = new Thickness(0, 0, 0, 6);
        DockPanel.SetDock(title, Dock.Top);
        left.Children.Add(title);
        Control files = MakeFileButtons();  // NameListsWindowFiles.cs
        files.Margin = new Thickness(0, 6, 0, 0);
        DockPanel.SetDock(files, Dock.Bottom);
        left.Children.Add(files);
        DockPanel.SetDock(newList, Dock.Bottom);
        left.Children.Add(newList);
        left.Children.Add(browser);

        DockPanel bottom = new DockPanel { Margin = new Thickness(0, 8, 0, 0) };
        Button close = new Button { Content = "Close" };
        close.Click += (sender, e) => Close();
        DockPanel.SetDock(close, Dock.Right);
        bottom.Children.Add(close);
        bottom.Children.Add(MakeSettingsRow());

        DockPanel all = new DockPanel { Margin = new Thickness(12) };
        DockPanel.SetDock(bottom, Dock.Bottom);
        all.Children.Add(bottom);
        DockPanel.SetDock(statusText, Dock.Bottom);
        all.Children.Add(statusText);
        DockPanel.SetDock(left, Dock.Left);
        all.Children.Add(left);
        all.Children.Add(new ScrollViewer { Content = details, Margin = new Thickness(12, 0, 0, 0) });
        return all;
    }

    // "Default list", and under it the two shares (NameListsWindowShares.cs).
    private Control MakeSettingsRow()
    {
        StackPanel row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        row.Children.Add(new TextBlock { Text = "Default list:", VerticalAlignment = VerticalAlignment.Center });
        row.Children.Add(defaultBox);
        StackPanel rows = new StackPanel { Spacing = 6 };
        rows.Children.Add(row);
        rows.Children.Add(MakeSharesRow());
        return rows;
    }

    private void AddList(string name)
    {
        ReadBoxes();
        string free = working.FreeName(name);
        working = working.WithList(NameList.Empty(free));
        FillLists(free);
        statusText.Text = free == name ? "List '" + free + "' made: type names in its boxes, one per line." : "A list is already called '" + name + "': the new one is '" + free + "'.";
    }

    // Refills the list of lists and the default box, then shows what is
    // selected: "select", or for null what was selected before.
    private void FillLists(string? select)
    {
        filling = true;
        browser.Reload(select);
        filling = false;
        FillDefaults();
        ShowSelected();  // NameListsWindowList.cs
    }

    // Fills the "Default list" box.
    private void FillDefaults()
    {
        filling = true;
        List<string> defaults = new List<string> { FirstListWords };
        defaults.AddRange(working.ListNames());
        defaultBox.ItemsSource = defaults;
        NameList? chosen = working.Find(working.DefaultListName);
        defaultBox.SelectedItem = chosen != null ? chosen.Name : FirstListWords;
        filling = false;
    }

    private const string FirstListWords = "(the first list)";

    // Shows one list's name and boxes (or a hint when none is selected).
    private void ShowList(string? name)
    {
        details.Children.Clear();
        boxes.Clear();
        shownNameBox = null;
        NameList? list = working.Find(name);
        shownList = list?.Name;
        if (list == null)
        {
            details.Children.Add(new TextBlock { Text = (working.Lists.Count > 0 ? "Pick a list on the left, or make one" : "Make a list on the left") + " (type its name, then Enter), or import one.", TextWrapping = TextWrapping.Wrap });
            return;
        }

        details.Children.Add(MakeNameRow(list));
        foreach ((NameKind kind, string words) in Parts)
        {
            details.Children.Add(new TextBlock { Text = words + " (" + list.Names(kind).Count + ")", FontWeight = FontWeight.SemiBold });
            TextBox box = new TextBox { Text = NameList.ToLines(list.Names(kind)), PlaceholderText = words, AcceptsReturn = true, TextWrapping = TextWrapping.NoWrap, Height = 96 };
            boxes[kind] = box;
            details.Children.Add(box);
        }

        Button remove = new Button { Content = "Remove list" };
        ToolTip.SetTip(remove, "Maps that name this list keep its name; Generate then uses another list.");
        remove.Click += (sender, e) => ((IObjectActions)this).Remove(new[] { shownList ?? list.Name });
        StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        buttons.Children.Add(MakePasteButton());  // NameListsWindowPaste.cs
        buttons.Children.Add(remove);
        details.Children.Add(buttons);
    }

    // Puts the boxes of the list shown back into the working copy, with the two settings.
    private void ReadBoxes()
    {
        RenameShown();
        NameList? list = working.Find(shownList);
        if (list != null && boxes.Count == Parts.Length)
        {
            foreach ((NameKind kind, string words) in Parts)
            {
                list = list.With(kind, NameList.FromLines(boxes[kind].Text));
            }

            working = working.WithList(list);
        }

        string chosenDefault = defaultBox.SelectedItem as string ?? FirstListWords;
        working = working.WithDefaultList(chosenDefault == FirstListWords ? "" : chosenDefault);
        working = ReadShares(working);  // NameListsWindowShares.cs
    }
}
