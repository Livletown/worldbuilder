// PickList.cs (subset 3.3 Interface)
//
// WHAT: a short list in a bubble, to pick one thing or to tick several: the
// traits and the values of the blocks of "who can vote". With many entries, a box
// at the top finds them by a few letters.
//
// WHY NOT A ComboBox: it cannot tick several entries, and with sixty of them one
// scrolls for a long time.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Model.Attributes;

namespace Worldbuilder.Presentation.Interface;

/// <summary>One entry of a <see cref="PickList"/>.</summary>
/// <param name="Id">What it stands for.</param>
/// <param name="Name">Its name.</param>
/// <param name="Colour">Its colour, or null.</param>
internal sealed record PickEntry(string Id, string Name, MapColour? Colour = null);

/// <summary>A list to pick from (see the file header).</summary>
internal sealed class PickList : UserControl
{
    private const int FewEntries = 10;  // up to that many are seen at once, without a search box
    private readonly StackPanel rows = new StackPanel();
    private readonly List<(PickEntry Entry, Control Row)> all = new List<(PickEntry, Control)>();

    private readonly Flyout bubble = new Flyout { Placement = PlacementMode.BottomEdgeAlignedLeft };

    private PickList(IReadOnlyList<PickEntry> entries, string whyEmpty, Func<PickEntry, Action, Control> makeRow)
    {
        foreach (PickEntry entry in entries)
        {
            Control row = makeRow(entry, Close);
            rows.Children.Add(row);
            all.Add((entry, row));
        }

        if (entries.Count == 0)
        {
            rows.Children.Add(new TextBlock { Text = whyEmpty });
        }

        DockPanel content = new DockPanel { MinWidth = 150 };
        if (entries.Count > FewEntries)
        {
            TextBox search = new TextBox { Name = "PickSearch", PlaceholderText = "Find", MinHeight = 28, Margin = new Thickness(0, 0, 0, 4) };
            search.TextChanged += (sender, e) => Find(search.Text ?? "");
            search.AttachedToVisualTree += (sender, e) => search.Focus();
            DockPanel.SetDock(search, Dock.Top);
            content.Children.Add(search);
        }

        content.Children.Add(new ScrollViewer { Content = new Border { Child = rows, Padding = new Thickness(0, 0, 14, 0) }, MaxHeight = 300 });
        Content = content;
        bubble.Content = this;
    }

    /// <summary>Closes the list; the entries ticked are then given.</summary>
    public void Close()
    {
        bubble.Hide();
    }

    /// <summary>Opens a list to pick one entry.</summary>
    /// <param name="over">The control under which it opens.</param>
    /// <param name="entries">The entries.</param>
    /// <param name="whyEmpty">What is written when there is no entry.</param>
    /// <param name="picked">Called with the ID of the entry clicked.</param>
    /// <returns>The list, open.</returns>
    public static PickList ShowOne(Control over, IReadOnlyList<PickEntry> entries, string whyEmpty, Action<string> picked)
    {
        PickList list = new PickList(entries, whyEmpty, (entry, close) =>
        {
            Button row = new Button { Name = "Pick:" + entry.Id, Content = Words(entry), Classes = { "icon" }, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left, Padding = new Thickness(6, 3) };
            row.Click += (sender, e) =>
            {
                close();
                picked(entry.Id);
            };
            return row;
        });
        list.bubble.ShowAt(over);
        return list;
    }

    /// <summary>Opens a list to tick entries. The choice is given once, when the bubble closes: one undo step.</summary>
    /// <param name="over">The control under which it opens.</param>
    /// <param name="entries">The entries.</param>
    /// <param name="ticked">The IDs ticked at first.</param>
    /// <param name="whyEmpty">What is written when there is no entry.</param>
    /// <param name="chosen">Called with the IDs ticked, in the order of the entries, when they are not the same as before.</param>
    /// <returns>The list, open.</returns>
    public static PickList ShowSeveral(Control over, IReadOnlyList<PickEntry> entries, IReadOnlyList<string> ticked, string whyEmpty, Action<List<string>> chosen)
    {
        HashSet<string> now = new HashSet<string>(ticked, StringComparer.Ordinal);
        PickList list = new PickList(entries, whyEmpty, (entry, close) =>
        {
            CheckBox row = new CheckBox { Name = "Pick:" + entry.Id, Content = Words(entry), IsChecked = now.Contains(entry.Id), MinHeight = 26, Padding = new Thickness(6, 0) };
            row.IsCheckedChanged += (sender, e) => _ = row.IsChecked == true ? now.Add(entry.Id) : now.Remove(entry.Id);
            return row;
        });
        list.KeyDown += (sender, e) =>
        {
            // Ctrl+Z here undoes the ticks not given yet; the undo of the window does not hear the keys of a bubble.
            if (e.Key == Key.Z && (e.KeyModifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0)
            {
                e.Handled = true;
                foreach ((PickEntry entry, Control row) in list.all)
                {
                    ((CheckBox)row).IsChecked = new List<string>(ticked).Contains(entry.Id);
                }
            }
        };
        list.bubble.Closed += (sender, e) =>
        {
            if (!now.SetEquals(ticked))
            {
                List<string> inOrder = new List<PickEntry>(entries).FindAll(entry => now.Contains(entry.Id)).ConvertAll(entry => entry.Id);
                chosen(inOrder);
            }
        };
        list.bubble.ShowAt(over);
        return list;
    }

    private static StackPanel Words(PickEntry entry)
    {
        StackPanel words = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        if (entry.Colour is MapColour colour)
        {
            words.Children.Add(ColourButton.Square(colour, 10));
        }

        words.Children.Add(new TextBlock { Text = entry.Name, MaxWidth = 260, TextTrimming = TextTrimming.CharacterEllipsis });
        return words;
    }

    private void Find(string letters)
    {
        foreach ((PickEntry entry, Control row) in all)
        {
            row.IsVisible = entry.Name.Contains(letters.Trim(), StringComparison.CurrentCultureIgnoreCase);
        }
    }
}
