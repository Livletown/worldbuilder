// NameListsWindow.cs (subset 3.3 Interface)
//
// WHAT: the "Name lists" window (spec 5.1 and 5.3), opened by Map > Name
// lists... On the left, the lists of this computer, a box to make a new
// one, Remove, Export... and Import... (NameListsWindowFiles.cs). On the
// right, the selected list: its name and five boxes of names, one name
// per line (male first names, female first names, lineage, state and
// province names). At the bottom, the default list and the share of
// children named after a parent or grandparent.
//
// WHY THE CHANGES ARE SAVED WHEN THE WINDOW CLOSES: the lists are app
// settings, not part of the map, so they are not undone with Ctrl+Z; the
// window works on a copy (working) and saves it once, on Close (or the
// window's own close button). A list's boxes are read back into the copy
// whenever another list is picked, so typing is never lost.
//
// WHERE A LIST IS USED: a value of a category attribute (attribute
// window) or a lineage (Lineages window) names it; the Generate buttons
// then use it (NameGeneration.cs).
//
// WHY BUILT IN CODE (no .axaml file): a list and a few boxes, like StatesWindow.cs.

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Generators;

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
    private readonly ListBox listBox = new ListBox { MinHeight = 200 };
    private readonly StackPanel details = new StackPanel { Spacing = 6 };
    private readonly ComboBox defaultBox = new ComboBox { MinWidth = 200 };
    private readonly NumericUpDown shareBox = new NumericUpDown { Minimum = 0, Maximum = 100, Increment = 5, FormatString = "0", Width = 130 };
    private readonly TextBlock statusText = new TextBlock { Opacity = 0.75, TextWrapping = TextWrapping.Wrap };
    private readonly Dictionary<NameKind, TextBox> boxes = new Dictionary<NameKind, TextBox>();

    private NameLibrary working;
    private string? shownList;  // the list whose boxes are shown, or null
    private bool saved;  // true once the copy was saved (Close, then the window's closing)
    private bool filling;  // true while the lists are refilled: selection changes are not the user's

    private NameListsWindow(NameListKeeper keeper, Action<string> status)
    {
        this.keeper = keeper;
        this.status = status;
        working = keeper.Library;
        Title = "Name lists";
        Width = 860;
        Height = 680;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        listBox.SelectionChanged += (sender, e) =>
        {
            if (!filling)
            {
                ReadBoxes();
                ShowList(listBox.SelectedItem as string);
            }
        };
        Content = MakeLayout();
        Closing += (sender, e) => SaveOnce();
        FillLists(working.Lists.Count > 0 ? working.Lists[0].Name : null);
        statusText.Text = keeper.LoadProblem ?? "Lists are kept on this computer for every map. Give a culture value or a lineage a list in its window.";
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

    /// <summary>Opens the window and waits until it is closed (the lists are saved then).</summary>
    /// <param name="owner">The main window.</param>
    /// <param name="keeper">The name lists of this computer.</param>
    /// <param name="status">Shows a message in the main window's status line.</param>
    /// <returns>A task that ends when the window is closed.</returns>
    public static async Task ShowAsync(Window owner, NameListKeeper keeper, Action<string> status)
    {
        ArgumentNullException.ThrowIfNull(owner);
        ArgumentNullException.ThrowIfNull(keeper);
        ArgumentNullException.ThrowIfNull(status);
        NameListsWindow window = new NameListsWindow(keeper, status);
        await window.ShowDialog(owner);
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

        StackPanel left = new StackPanel { Spacing = 6, Width = 240 };
        left.Children.Add(new TextBlock { Text = "Lists", FontWeight = FontWeight.Bold });
        left.Children.Add(listBox);
        left.Children.Add(newList);
        left.Children.Add(MakeFileButtons());  // NameListsWindowFiles.cs

        DockPanel bottom = new DockPanel { Margin = new Thickness(0, 8, 0, 0) };
        Button close = new Button { Content = "Close", IsDefault = true };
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

    // "Default list" and "Children named after a parent or grandparent".
    private Control MakeSettingsRow()
    {
        shareBox.Value = working.AncestorSharePercent;
        StackPanel row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        row.Children.Add(new TextBlock { Text = "Default list:", VerticalAlignment = VerticalAlignment.Center });
        row.Children.Add(defaultBox);
        TextBlock share = new TextBlock { Text = "Children named after a parent or grandparent (%):", VerticalAlignment = VerticalAlignment.Center };
        ToolTip.SetTip(share, "How often Generate gives a child the first name of a parent or grandparent of the same sex.");
        row.Children.Add(share);
        row.Children.Add(shareBox);
        return row;
    }

    private void AddList(string name)
    {
        ReadBoxes();
        string free = working.FreeName(name);
        working = working.WithList(NameList.Empty(free));
        FillLists(free);
        statusText.Text = free == name ? "List '" + free + "' made: type names in its boxes, one per line." : "A list is already called '" + name + "': the new one is '" + free + "'.";
    }

    // Refills the list of lists and the default box, then shows one list.
    private void FillLists(string? select)
    {
        filling = true;
        List<string> names = working.ListNames();
        listBox.ItemsSource = names;
        listBox.SelectedItem = select != null && names.Contains(select) ? select : null;
        List<string> defaults = new List<string> { FirstListWords };
        defaults.AddRange(names);
        defaultBox.ItemsSource = defaults;
        NameList? chosen = working.Find(working.DefaultListName);
        defaultBox.SelectedItem = chosen != null ? chosen.Name : FirstListWords;
        filling = false;
        ShowList(listBox.SelectedItem as string);
    }

    private const string FirstListWords = "(the first list)";

    // Shows one list's name and boxes (or a hint when none is selected).
    private void ShowList(string? name)
    {
        details.Children.Clear();
        boxes.Clear();
        NameList? list = working.Find(name);
        shownList = list?.Name;
        if (list == null)
        {
            details.Children.Add(new TextBlock { Text = "Make a list on the left (type its name, then Enter), or import one.", TextWrapping = TextWrapping.Wrap });
            return;
        }

        details.Children.Add(MakeNameRow(list));
        foreach ((NameKind kind, string words) in Parts)
        {
            details.Children.Add(new TextBlock { Text = words + " (one per line, " + list.Names(kind).Count + ")", FontWeight = FontWeight.SemiBold });
            TextBox box = new TextBox { Text = NameList.ToLines(list.Names(kind)), PlaceholderText = words, AcceptsReturn = true, TextWrapping = TextWrapping.NoWrap, Height = 96 };
            boxes[kind] = box;
            details.Children.Add(box);
        }

        Button remove = new Button { Content = "Remove list" };
        ToolTip.SetTip(remove, "Maps that name this list keep its name; Generate then uses another list.");
        remove.Click += (sender, e) =>
        {
            working = working.WithoutList(list.Name);
            shownList = null;
            FillLists(working.Lists.Count > 0 ? working.Lists[0].Name : null);
            statusText.Text = "List '" + list.Name + "' removed (it is gone once the window closes).";
        };
        details.Children.Add(remove);
    }

    // The list's name, renamed with Enter or when leaving the box.
    private Control MakeNameRow(NameList list)
    {
        TextBox nameBox = new TextBox { Text = list.Name, PlaceholderText = "List name", FontWeight = FontWeight.Bold };
        void Rename()
        {
            string wanted = (nameBox.Text ?? "").Trim();
            if (wanted == list.Name || shownList != list.Name)
            {
                return;
            }

            ReadBoxes();
            NameLibrary? renamed = working.WithListRenamed(list.Name, wanted);
            if (renamed == null)
            {
                statusText.Text = wanted.Length == 0 ? "A list needs a name." : "Another list is already called '" + wanted + "'.";
                nameBox.Text = list.Name;
                return;
            }

            working = renamed;
            statusText.Text = "Renamed to '" + wanted + "'. Maps naming '" + list.Name + "' must be given the new name in their windows.";
            FillLists(wanted.Trim());
        }

        nameBox.KeyDown += (sender, e) =>
        {
            if (e.Key == Avalonia.Input.Key.Enter)
            {
                e.Handled = true;
                Rename();
            }
        };
        nameBox.LostFocus += (sender, e) => Rename();
        return nameBox;
    }

    // Puts the boxes of the list shown back into the working copy, with the two settings.
    private void ReadBoxes()
    {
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
        working = working.WithAncestorShare((int)Math.Round(shareBox.Value ?? NameLibrary.DefaultAncestorShare));
    }

    // Saves the working copy once (Close, then the closing that follows).
    private void SaveOnce()
    {
        if (saved)
        {
            return;
        }

        saved = true;
        ReadBoxes();
        string? problem = keeper.Replace(working);
        status(problem ?? "Name lists saved (" + working.Lists.Count + (working.Lists.Count == 1 ? " list)." : " lists)."));
    }
}
