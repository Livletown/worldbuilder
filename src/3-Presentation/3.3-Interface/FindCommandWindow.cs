// FindCommandWindow.cs (subset 3.3 Interface)
//
// WHAT: Help > "Find a command..." (Ctrl+F): type a word, see every menu
// entry that has it with its place in the menus and its keys, and run it
// with Enter or a click.
//
// WHY: a new user knows what they want ("mirror", "flag"), not where it
// is. The list is read from the menus themselves each time, so a new menu
// entry is found without more code, and each line teaches its place.

using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace Worldbuilder.Presentation.Interface;

/// <summary>One menu entry that can be found.</summary>
/// <param name="Item">The menu entry.</param>
/// <param name="Name">Its words. Example: "Mirror left-right".</param>
/// <param name="Place">The menus it is in. Example: "Edit".</param>
/// <param name="Hint">Its hover text, searched too; "" for none.</param>
public sealed record FoundCommand(MenuItem Item, string Name, string Place, string Hint);

/// <summary>Finds a command by a word (see the file header).</summary>
public sealed class FindCommandWindow : Window
{
    private readonly List<FoundCommand> all;
    private readonly TextBox searchBox = new TextBox { PlaceholderText = "What do you want to do?" };
    private readonly ListBox list = new ListBox { Height = 330 };
    private List<FoundCommand> shown = new List<FoundCommand>();

    private FindCommandWindow(Menu menu)
    {
        Title = "Find a command";
        Width = 460;
        SizeToContent = SizeToContent.Height;
        CanResize = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        all = CommandsOf(menu);
        StackPanel content = new StackPanel { Margin = new Thickness(12), Spacing = 8 };
        content.Children.Add(searchBox);
        content.Children.Add(list);
        Content = content;
        searchBox.TextChanged += (sender, e) => ShowMatches();
        list.Tapped += (sender, e) =>
        {
            // Only on an entry: a click on the scroll bar or under the last entry runs nothing.
            if (e.Source is Visual clicked && clicked.FindAncestorOfType<ListBoxItem>(true) != null)
            {
                Choose();
            }
        };
        AddHandler(KeyDownEvent, OnKey, Avalonia.Interactivity.RoutingStrategies.Tunnel);  // before the box, which would keep the arrows
        Opened += (sender, e) => searchBox.Focus();
        ShowMatches();
    }

    /// <summary>Opens the window and waits.</summary>
    /// <param name="owner">The main window.</param>
    /// <param name="menu">Its menu bar.</param>
    /// <returns>The menu entry to run, or null when closed without choosing.</returns>
    public static async Task<MenuItem?> AskAsync(Window owner, Menu menu)
    {
        ArgumentNullException.ThrowIfNull(menu);
        return await ToolWindows.AskAsync<MenuItem?>(new FindCommandWindow(menu), owner);
    }

    /// <summary>Every entry of a menu bar that can be run now (greyed out and hidden ones are left out).</summary>
    /// <param name="menu">The menu bar.</param>
    /// <returns>The entries, in the order of the menus.</returns>
    public static List<FoundCommand> CommandsOf(Menu menu)
    {
        ArgumentNullException.ThrowIfNull(menu);
        List<FoundCommand> found = new List<FoundCommand>();
        foreach (object? item in menu.Items)
        {
            AddCommands(item as MenuItem, "", found);
        }

        return found;
    }

    /// <summary>The entries that have every word typed, in their name, their place or their hover text; those with the words in their name first.</summary>
    /// <param name="commands">Every entry.</param>
    /// <param name="typed">What was typed.</param>
    /// <returns>The entries that fit.</returns>
    public static List<FoundCommand> Matches(IReadOnlyList<FoundCommand> commands, string typed)
    {
        ArgumentNullException.ThrowIfNull(commands);
        string[] words = (typed ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
        List<FoundCommand> byName = new List<FoundCommand>();
        List<FoundCommand> others = new List<FoundCommand>();
        foreach (FoundCommand command in commands)
        {
            if (HasAll(command.Name, words))
            {
                byName.Add(command);
            }
            else if (HasAll(command.Name + " " + command.Place + " " + command.Hint, words))
            {
                others.Add(command);
            }
        }

        byName.AddRange(others);
        return byName;
    }

    // Goes down one menu entry: a submenu's name joins the place of what is in it.
    private static void AddCommands(MenuItem? item, string place, List<FoundCommand> found)
    {
        if (item == null || !item.IsVisible || !item.IsEnabled)
        {
            return;
        }

        string name = NameOf(item);
        if (item.Items.Count == 0)
        {
            found.Add(new FoundCommand(item, name, place, ToolTip.GetTip(item) as string ?? ""));
            return;
        }

        foreach (object? inside in item.Items)
        {
            AddCommands(inside as MenuItem, place.Length == 0 ? name : place + " > " + name, found);
        }
    }

    // The words of an entry, without the "_" that marks its keyboard letter and without the final dots.
    private static string NameOf(MenuItem item)
    {
        string name = item.Header is TextBlock block ? block.Text ?? "" : (item.Header as string ?? "").Replace("_", "", StringComparison.Ordinal);
        return name.TrimEnd('.');
    }

    private static bool HasAll(string text, string[] words)
    {
        foreach (string word in words)
        {
            if (!text.Contains(word, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }
        }

        return true;
    }

    private void ShowMatches()
    {
        shown = Matches(all, searchBox.Text ?? "");
        List<Control> lines = new List<Control>();
        foreach (FoundCommand command in shown)
        {
            lines.Add(LineOf(command));
        }

        list.ItemsSource = lines;
        list.SelectedIndex = lines.Count > 0 ? 0 : -1;
    }

    private static Control LineOf(FoundCommand command)
    {
        DockPanel line = new DockPanel();
        string keys = command.Item.InputGesture == null ? "" : KeyText.Describe(KeyText.Write(command.Item.InputGesture));
        TextBlock keyText = new TextBlock { Text = keys, Opacity = 0.75, Margin = new Thickness(12, 0, 0, 0) };
        DockPanel.SetDock(keyText, Dock.Right);
        line.Children.Add(keyText);
        StackPanel words = new StackPanel { Orientation = Avalonia.Layout.Orientation.Horizontal, Spacing = 8 };
        words.Children.Add(new TextBlock { Text = command.Name });
        words.Children.Add(new TextBlock { Text = command.Place, Opacity = 0.75, TextTrimming = TextTrimming.CharacterEllipsis });
        line.Children.Add(words);
        return line;
    }

    private void OnKey(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            Choose();
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            Close(null);
            e.Handled = true;
        }
        else if ((e.Key == Key.Down || e.Key == Key.Up) && shown.Count > 0)
        {
            int step = e.Key == Key.Down ? 1 : -1;
            list.SelectedIndex = Math.Clamp(list.SelectedIndex + step, 0, shown.Count - 1);
            list.ScrollIntoView(list.SelectedIndex);
            e.Handled = true;
        }
    }

    private void Choose()
    {
        if (list.SelectedIndex >= 0 && list.SelectedIndex < shown.Count)
        {
            Close(shown[list.SelectedIndex].Item);
        }
    }
}
