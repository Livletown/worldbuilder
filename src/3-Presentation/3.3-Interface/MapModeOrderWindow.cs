// MapModeOrderWindow.cs (subset 3.3 Interface)
//
// WHAT: the "Order of map modes" window (View menu, format 1.21): the map
// modes as the "Map mode" list shows them, with buttons to move the chosen
// one up or down, and "Usual order" to go back to the order the app makes
// by itself. Every move is saved in the map's look at once (MapLook.ModeOrder),
// so the "Map mode" list, the keys 1 to 9 and 0, and Ctrl+click follow it.
//
// WHY: the project owner's request (7 December 2026): the user can
// rearrange the map modes; he chose to keep the order in the map file.
// Like the look window, it is not modal: the map stays usable beside it.
// Built in code (no .axaml file) because it is only a list and four buttons.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The window that rearranges the map modes (see the file header).</summary>
public sealed class MapModeOrderWindow : Window
{
    private readonly ListBox list = new ListBox { Height = 360, MinWidth = 320 };
    private readonly Func<IReadOnlyList<MapModeEntry>> currentModes;
    private readonly Func<IReadOnlyList<MapModeEntry>> allModes;
    private readonly Func<IReadOnlyList<string>> currentOrder;
    private readonly Action<IReadOnlyList<string>> setOrder;

    // The keys of the modes in the list, in the same order (to find the chosen one again).
    private readonly List<string> shownKeys = new List<string>();

    /// <summary>Makes the window (call Show to show it).</summary>
    /// <param name="currentModes">The map modes as the main window shows them now.</param>
    /// <param name="allModes">Every map mode of the map, even those the tag filter or "Show hidden" leaves out.</param>
    /// <param name="currentOrder">The order saved in the map now (MapLook.ModeOrder).</param>
    /// <param name="setOrder">Saves a new order (an empty list: the usual order).</param>
    public MapModeOrderWindow(Func<IReadOnlyList<MapModeEntry>> currentModes, Func<IReadOnlyList<MapModeEntry>> allModes,
        Func<IReadOnlyList<string>> currentOrder, Action<IReadOnlyList<string>> setOrder)
    {
        ArgumentNullException.ThrowIfNull(currentModes);
        ArgumentNullException.ThrowIfNull(allModes);
        ArgumentNullException.ThrowIfNull(currentOrder);
        ArgumentNullException.ThrowIfNull(setOrder);
        this.currentModes = currentModes;
        this.allModes = allModes;
        this.currentOrder = currentOrder;
        this.setOrder = setOrder;
        Title = "Order of map modes";
        SizeToContent = SizeToContent.WidthAndHeight;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        Button up = new Button { Content = "Move up" };
        up.Click += (sender, e) => Move(true);
        Button down = new Button { Content = "Move down" };
        down.Click += (sender, e) => Move(false);
        Button usual = new Button { Content = "Usual order" };
        usual.Click += (sender, e) => UseUsualOrder();
        Button close = new Button { Content = "Close", IsCancel = true };
        close.Click += (sender, e) => Close();

        StackPanel buttons = new StackPanel { Spacing = 8, Width = 110 };
        buttons.Children.Add(up);
        buttons.Children.Add(down);
        buttons.Children.Add(usual);
        buttons.Children.Add(close);
        StackPanel row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12 };
        row.Children.Add(list);
        row.Children.Add(buttons);
        StackPanel content = new StackPanel { Margin = new Thickness(16), Spacing = 10 };
        content.Children.Add(new TextBlock
        {
            Text = "The keys 1 to 9 and 0, and Ctrl+click with the Select tool, follow this order. It is saved in the map.",
            TextWrapping = Avalonia.Media.TextWrapping.Wrap,
            MaxWidth = 460,
        });
        content.Children.Add(row);
        Content = content;
        Refill(0);
    }

    /// <summary>The list shown (for tests).</summary>
    internal ListBox List
    {
        get { return list; }
    }

    /// <summary>Moves the chosen mode one place up or down (what the buttons do).</summary>
    /// <param name="up">True for up (earlier in the list).</param>
    /// <returns>True when it moved.</returns>
    public bool Move(bool up)
    {
        int position = list.SelectedIndex;
        List<string>? order = MapModeOrder.Moved(currentModes(), position, up, allModes(), currentOrder());
        if (order == null)
        {
            return false;
        }

        setOrder(order);
        Refill(up ? position - 1 : position + 1);
        return true;
    }

    /// <summary>Goes back to the usual order (what "Usual order" does).</summary>
    public void UseUsualOrder()
    {
        setOrder(new List<string>());
        Refill(0);
    }

    /// <summary>Shows the modes again (the main window calls this when the modes change); the chosen mode stays chosen.</summary>
    public void Refresh()
    {
        // Remember the chosen mode by its key, not its place: the list may have changed.
        IReadOnlyList<MapModeEntry> modes = currentModes();
        int chosen = list.SelectedIndex;
        string? chosenKey = shownKeys.Count > chosen && chosen >= 0 ? shownKeys[chosen] : null;
        int found = 0;
        for (int i = 0; i < modes.Count; i++)
        {
            if (MapModeOrder.KeyOf(modes[i]) == chosenKey)
            {
                found = i;
            }
        }

        Refill(found);
    }

    // Fills the list with the modes' names and chooses one.
    private void Refill(int chosen)
    {
        List<string> names = new List<string>();
        shownKeys.Clear();
        foreach (MapModeEntry mode in currentModes())
        {
            names.Add(mode.KeyLabel.Length > 0 ? mode.KeyLabel + "  " + mode.Name : mode.Name);
            shownKeys.Add(MapModeOrder.KeyOf(mode));
        }

        list.ItemsSource = names;
        list.SelectedIndex = names.Count == 0 ? -1 : Math.Min(chosen, names.Count - 1);
    }
}
