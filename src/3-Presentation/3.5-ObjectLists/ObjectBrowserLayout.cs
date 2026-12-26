// ObjectBrowserLayout.cs (subset 3.5 Object lists)
//
// WHAT: another part of the ObjectBrowser class ("partial class"): its
// controls, and how one line looks:
//   ▾ France (12)                      a heading: click ▾ to fold it
//       ☆ ■ Brittany  in France        an object: star, colour, words
// The grouping, the order and the filter stand under one line, "Group, sort
// and filter", to unfold: most of the time only the list is wanted. That line
// says when a filter or "Hide" leaves rows out, so that nobody looks for a hidden row.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.ObjectLists;

/// <summary>The controls of the list (see the file header).</summary>
public sealed partial class ObjectBrowser
{
    // How far each level of headings is moved to the right.
    private const double IndentWidth = 18;

    // The highest the lines get in a narrow place: other things stand under the list there.
    private const double CompactHeight = 220;

    private readonly TextBox searchBox = new TextBox { MinWidth = 160 };
    private readonly ListBox list = new ListBox();
    private readonly ComboBox firstBox = new ComboBox { MinWidth = 120, MaxWidth = 180 };
    private readonly ComboBox secondBox = new ComboBox { MinWidth = 100, MaxWidth = 180 };
    private readonly ComboBox orderBox = new ComboBox { MinWidth = 120, MaxWidth = 180 };
    private readonly CheckBox showHidden = new CheckBox { Content = "Show hidden" };
    private readonly TextBlock countText = new TextBlock { Opacity = 0.75, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
    private readonly StackPanel nameLine = new StackPanel { IsVisible = false, Spacing = 4, Margin = new Thickness(0, 4, 0, 0) };  // ObjectBrowserFolders.cs

    private readonly Expander choicesPart = new Expander { HorizontalAlignment = HorizontalAlignment.Stretch, Margin = new Thickness(0, 4) };

    // Makes the controls and connects them.
    private void MakeControls()
    {
        searchBox.PlaceholderText = "Search...";
        ToolTip.SetTip(searchBox, kind.SearchHint);
        searchBox.TextChanged += (sender, e) => Show();
        searchBox.KeyDown += OnSearchKey;
        list.MaxHeight = kind.Compact ? CompactHeight : double.PositiveInfinity;
        list.SelectionMode = kind.Several ? SelectionMode.Multiple : SelectionMode.Single;

        // "false": no recycling. Each line's buttons remember their own line
        // (MakeLine), so a line's controls must never be reused for another.
        list.ItemTemplate = new FuncDataTemplate<ListEntry>((entry, scope) => entry == null ? new TextBlock() : MakeLine(entry), false);
        list.SelectionChanged += (sender, e) => OnSelectionChangedByUser();
        list.DoubleTapped += OnDoubleTapped;
        list.ContextRequested += (sender, e) =>
        {
            e.Handled = true;
            OpenMenu(list);  // ObjectBrowserActions.cs
        };
        list.Focusable = true;
        AddHandler(KeyDownEvent, OnListKey, RoutingStrategies.Tunnel);  // ObjectBrowserKeys.cs; before the list's own keys
        ConnectDrag();  // ObjectBrowserDrag.cs

        List<string> orders = new List<string>();
        foreach (ListOrder order in kind.Orders)
        {
            orders.Add(order.Name);
        }

        orderBox.ItemsSource = orders;
        orderBox.SelectedItem = CurrentOrder().Name;
        orderBox.SelectionChanged += (sender, e) => OnArrangementChosen();
        firstBox.SelectionChanged += (sender, e) => OnArrangementChosen();
        secondBox.SelectionChanged += (sender, e) => OnArrangementChosen();
        showHidden.IsChecked = kind.Memory.ShowHidden;
        showHidden.IsCheckedChanged += (sender, e) => OnArrangementChosen();
        ToolTip.SetTip(showHidden, "Some folders or objects of this list are hidden.");
        if (filter != null)
        {
            filter.Changed += (sender, e) =>
            {
                ReadRows();
                Show();
            };
        }

        Content = MakeLayout();
    }

    // The search on top, then the choices, the lines, and the bottom line.
    private DockPanel MakeLayout()
    {
        DockPanel layout = new DockPanel();
        DockPanel.SetDock(searchBox, Dock.Top);
        layout.Children.Add(searchBox);

        StackPanel choices = new StackPanel();
        choices.Children.Add(MakeArrangementLine());
        if (filter is Control filterControl)
        {
            choices.Children.Add(filterControl);
        }

        choicesPart.Content = choices;
        choicesPart.IsExpanded = kind.Memory.ShowChoices || filter?.IsUsed == true;
        choicesPart.PropertyChanged += (sender, e) =>
        {
            if (e.Property == Expander.IsExpandedProperty)
            {
                kind.Memory.ShowChoices = choicesPart.IsExpanded;
            }
        };
        DockPanel.SetDock(choicesPart, Dock.Top);
        layout.Children.Add(choicesPart);

        StackPanel bottom = new StackPanel();
        bottom.Children.Add(nameLine);
        bottom.Children.Add(MakeBottomLine());
        DockPanel.SetDock(bottom, Dock.Bottom);
        layout.Children.Add(bottom);
        layout.Children.Add(list);
        return layout;
    }

    // "Group by [My folders v] then by [Nothing v]  Sort by [Name v]  [ ] Show hidden".
    private WrapPanel MakeArrangementLine()
    {
        WrapPanel line = new WrapPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 6, 0, 0) };
        line.Children.Add(Pair("Group by", firstBox));
        line.Children.Add(Pair("then by", secondBox));
        line.Children.Add(Pair("Sort by", orderBox));
        line.Children.Add(showHidden);
        return line;
    }

    // A label and its box, kept together when the line wraps.
    private static StackPanel Pair(string label, Control control)
    {
        StackPanel pair = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Margin = new Thickness(0, 0, 10, 4) };
        pair.Children.Add(new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center });
        pair.Children.Add(control);
        return pair;
    }

    // "12 of 300 character(s), 5 selected"  [Select all shown] [Actions ▾]
    private DockPanel MakeBottomLine()
    {
        DockPanel line = new DockPanel { Margin = new Thickness(0, 4, 0, 0) };
        StackPanel buttons = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        DockPanel.SetDock(buttons, Dock.Right);
        if (kind.Several)
        {
            Button selectAll = new Button { Content = kind.Compact ? "Select all" : "Select all shown" };
            ToolTip.SetTip(selectAll, "Selects everything the search and the filter leave. Ctrl+click adds or takes out one line, Shift+click selects a range.");
            selectAll.Click += (sender, e) =>
            {
                SelectAllShown();
                list.Focus();  // Delete or Ctrl+C is then about the list
            };
            buttons.Children.Add(selectAll);
        }

        Button actions = new Button { Content = UiIcon.WordsWithArrow("Actions") };
        ToolTip.SetTip(actions, "Folders, copy, paste, remove... Also with a right-click on the list.");
        actions.Click += (sender, e) => OpenMenu(actions);  // ObjectBrowserActions.cs
        buttons.Children.Add(actions);
        line.Children.Add(buttons);
        line.Children.Add(countText);
        return line;
    }

    // One line of the list (see the file header).
    private Control MakeLine(ListEntry entry)
    {
        StackPanel line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Margin = new Thickness(entry.Depth * IndentWidth, 0, 0, 0) };
        if (entry.Row == null)
        {
            Button fold = UiIcon.ButtonWith(entry.IsFolded ? "Next" : "Down", entry.IsFolded ? "Unfold" : "Fold", 10);
            fold.Click += (sender, e) => AfterClick(() => SetFolded(entry, !entry.IsFolded));
            line.Children.Add(fold);
            string hidden = entry.Folder?.Hidden == true ? " (hidden)" : "";
            line.Children.Add(Words(entry.Name + " (" + entry.IdsInside.Count + ")" + hidden, 1, FontWeight.SemiBold));
            return line;
        }

        ObjectRow row = entry.Row;
        if (kind.HasStars)
        {
            Button star = UiIcon.StarButton(row.Favourite);
            star.Click += (sender, e) => StarClicked?.Invoke(this, row);
            line.Children.Add(star);
        }

        if (MapColour.TryParse(row.ColourText, out MapColour colour))
        {
            line.Children.Add(new Border
            {
                Width = 14, Height = 14, [!Border.BorderBrushProperty] = UiColours.Live(UiColours.SwatchLineBrush), BorderThickness = new Thickness(1),
                Background = new SolidColorBrush(Color.FromRgb(colour.Red, colour.Green, colour.Blue)),
            });
        }

        line.Children.Add(Words(row.Shown, 1, FontWeight.Normal));
        if (row.LargerName.Length > 0)
        {
            line.Children.Add(Words("in " + row.LargerName, 0.6, FontWeight.Normal));
        }

        return line;
    }

    private static TextBlock Words(string text, double opacity, FontWeight weight)
    {
        return new TextBlock { Text = text, Opacity = opacity, FontWeight = weight, VerticalAlignment = VerticalAlignment.Center };
    }

    // Runs something once the current click is over: a control must not be removed while it handles its click.
    private static void AfterClick(Action action)
    {
        Dispatcher.UIThread.Post(action);
    }

    // Puts the groupings that exist now in the two lists, keeping the choice.
    private void FillGroupings()
    {
        List<ListGrouping> now = new List<ListGrouping>();
        if (kind.Folders != null)
        {
            now.Add(ObjectTree.ByFolder(kind.Folders.Folders, kind.FolderKey));
        }

        now.AddRange(kind.Groupings());
        groupings = now;
        List<string> names = new List<string> { ObjectListKind.NoGrouping };
        foreach (ListGrouping grouping in now)
        {
            names.Add(grouping.Name);
        }

        showing = true;
        FillBox(firstBox, names, kind.Memory.FirstGrouping);
        FillBox(secondBox, names, kind.Memory.SecondGrouping);
        showing = false;
    }

    // Fills a drop-down list only when its lines changed: filling it again would close it under the user's mouse.
    private static void FillBox(ComboBox box, List<string> names, string chosen)
    {
        if (box.ItemsSource is not List<string> before || !before.TrueForAll(names.Contains) || before.Count != names.Count)
        {
            box.ItemsSource = names;
        }

        box.SelectedItem = names.Contains(chosen) ? chosen : ObjectListKind.NoGrouping;
    }

    // The user chose another grouping, order, or "Show hidden".
    private void OnArrangementChosen()
    {
        if (showing || firstBox.SelectedItem == null || secondBox.SelectedItem == null || orderBox.SelectedItem == null)
        {
            return;
        }

        kind.Memory.FirstGrouping = (string)firstBox.SelectedItem;
        kind.Memory.SecondGrouping = (string)secondBox.SelectedItem;
        kind.Memory.Order = (string)orderBox.SelectedItem;
        kind.Memory.ShowHidden = showHidden.IsChecked == true;
        Show();
    }

    // "Show hidden" only where it has an effect (or is ticked).
    private void ShowWhatApplies()
    {
        bool anyHidden = allRows.Exists(IsHidden) || kind.Folders?.Folders.FoldersOf(kind.FolderKey).Exists(folder => folder.Hidden) == true;
        showHidden.IsVisible = !kind.AppShowsHidden() && (anyHidden || kind.Memory.ShowHidden);
        string state = filter?.IsUsed == true ? " (filter on)" : showHidden.IsVisible && !kind.Memory.ShowHidden ? " (some hidden)" : "";
        choicesPart.Header = "Group, sort and filter" + state;
        secondBox.IsEnabled = firstBox.SelectedItem as string != ObjectListKind.NoGrouping;
    }
}
