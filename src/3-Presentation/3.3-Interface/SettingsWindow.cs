// SettingsWindow.cs (subset 3.3 Interface)
//
// WHAT: File > "Settings..." (Ctrl+,): the app's settings on this computer,
// one page per subject: the pages on the left, the page open on the right,
// as in Inkscape's preferences. Each change counts at once and is kept.
//   - Appearance: theme, tool names, welcome picture;
//   - Start and saving: what is open at start, automatic recovery copies, new versions;
//   - Shortcuts: the keys of every command (SettingsWindowShortcuts.cs).
//
// WHAT IS NOT HERE: what belongs to one map (its look, its order of map
// modes, read-only): that is saved in the map, and is in the View and File menus.
//
// TO ADD A PAGE: one line in the list "pages" below.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Worldbuilder.Presentation.Look;
using Worldbuilder.Presentation.Music;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The app's settings (see the file header).</summary>
public sealed partial class SettingsWindow : Window
{
    private readonly PreferenceKeeper keeper;
    private readonly MusicPlayer? music;
    private readonly ListBox pageList = new ListBox { Width = 170 };
    private readonly ContentControl pageArea = new ContentControl { Margin = new Thickness(18, 12) };

    private SettingsWindow(PreferenceKeeper keeper, MusicPlayer? music)
    {
        this.keeper = keeper;
        this.music = music;
        Title = "Settings";
        Width = 700;
        Height = 520;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        List<(string Name, Func<Control> Make)> pages = new List<(string Name, Func<Control> Make)>
        {
            ("Appearance", MakeAppearancePage),
            ("Start and saving", MakeStartPage),
            ("Shortcuts", MakeShortcutsPage),
        };
        if (music != null)
        {
            pages.Insert(2, ("Music", MakeMusicPage));  // SettingsWindowMusic.cs
        }

        List<string> names = new List<string>();
        foreach ((string Name, Func<Control> Make) page in pages)
        {
            names.Add(page.Name);
        }

        pageList.ItemsSource = names;
        pageList.SelectionChanged += (sender, e) =>
        {
            if (pageList.SelectedIndex >= 0)
            {
                waitingFor = null;  // SettingsWindowShortcuts.cs: leaving the page drops a change of keys not finished
                pageArea.Content = pages[pageList.SelectedIndex].Make();
            }
        };
        pageList.SelectedIndex = 0;
        AddHandler(KeyDownEvent, OnKeyForShortcut, Avalonia.Interactivity.RoutingStrategies.Tunnel);  // SettingsWindowShortcuts.cs

        Border left = new Border { Child = pageList, BorderThickness = new Thickness(0, 0, 1, 0), Padding = new Thickness(4) };
        left.Classes.Add("bar");
        DockPanel.SetDock(left, Dock.Left);
        TextBlock version = new TextBlock { Text = "Worldbuilder " + MainWindow.DescribeVersion(), Opacity = 0.75, Margin = new Thickness(18, 6), HorizontalAlignment = HorizontalAlignment.Right };
        DockPanel.SetDock(version, Dock.Bottom);
        DockPanel content = new DockPanel();
        content.Children.Add(left);
        content.Children.Add(version);
        content.Children.Add(pageArea);
        Content = content;
    }

    /// <summary>Opens the window beside the map, or brings the open one to the front.</summary>
    /// <param name="main">The main window.</param>
    /// <param name="keeper">The settings.</param>
    /// <param name="page">The page shown first, by its name; null for the first page.</param>
    /// <param name="music">The music player, or null for no page about music.</param>
    /// <returns>The window.</returns>
    public static SettingsWindow Show(Window main, PreferenceKeeper keeper, string? page = null, MusicPlayer? music = null)
    {
        SettingsWindow? window = ToolWindows.FindOpen<SettingsWindow>(main, w => true);
        if (window == null)
        {
            window = new SettingsWindow(keeper, music);
            _ = ToolWindows.ShowBeside(window, main);  // not awaited: the main window goes on
        }

        if (page != null)
        {
            window.pageList.SelectedItem = page;
        }

        window.Activate();
        return window;
    }

    private Control MakeAppearancePage()
    {
        StackPanel page = MakePage("Appearance");
        ComboBox themes = new ComboBox { Width = 220 };
        List<string> names = new List<string>();
        int chosen = 0;
        for (int i = 0; i < UiThemes.All.Count; i++)
        {
            names.Add(UiThemes.All[i].Name);
            chosen = UiThemes.All[i].Id == UiThemes.Find(keeper.Current.Theme).Id ? i : chosen;
        }

        themes.ItemsSource = names;
        themes.SelectedIndex = chosen;
        themes.SelectionChanged += (sender, e) => keeper.Change(now => now with { Theme = UiThemes.All[Math.Max(0, themes.SelectedIndex)].Id });
        page.Children.Add(Field("Theme", themes));
        page.Children.Add(Tick("Tool names beside the icons", keeper.Current.ToolNames, on => keeper.Change(now => now with { ToolNames = on })));
        page.Children.Add(Tick("Welcome picture at start", keeper.Current.Splash, on => keeper.Change(now => now with { Splash = on })));
        return page;
    }

    private Control MakeStartPage()
    {
        StackPanel page = MakePage("Start and saving");
        ComboBox start = new ComboBox { Width = 220, ItemsSource = new List<string> { "The last map", "The demo map", "An empty map" } };
        start.SelectedIndex = (int)keeper.Current.StartWith;  // the list follows the order of StartMap
        start.SelectionChanged += (sender, e) => keeper.Change(now => now with { StartWith = (StartMap)Math.Max(0, start.SelectedIndex) });
        page.Children.Add(Field("Open at start", start));

        NumericUpDown minutes = new NumericUpDown { Minimum = 1, Maximum = 60, Increment = 1, FormatString = "0", Width = 120, Value = keeper.Current.AutosaveMinutes };
        minutes.ValueChanged += (sender, e) => keeper.Change(now => now with { AutosaveMinutes = (int)(minutes.Value ?? 2) });
        StackPanel every = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        every.Children.Add(minutes);
        every.Children.Add(new TextBlock { Text = "minutes", VerticalAlignment = VerticalAlignment.Center });
        every.Children.Add(new InfoButton("A copy of a map with unsaved changes is kept apart, never in place of your file. If the app stops by accident, it offers the copy at the next start."));
        page.Children.Add(Field("Recovery copy every", every));

        StackPanel updates = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8 };
        updates.Children.Add(Tick("Look for new versions at start", keeper.Current.LookForUpdates, on => keeper.Change(now => now with { LookForUpdates = on })));
        updates.Children.Add(new InfoButton("At each start, the app asks GitHub, where it is published, for the list of its versions. GitHub sees your internet address, as with any web page; nothing about you or your maps is sent. Nothing is downloaded before you ask."));
        page.Children.Add(updates);
        return page;
    }

    // An empty page with its title.
    private static StackPanel MakePage(string title)
    {
        StackPanel page = new StackPanel { Spacing = 10 };
        page.Children.Add(new TextBlock { Text = title, Classes = { "title" }, Margin = new Thickness(0, 0, 0, 6) });
        return page;
    }

    // A setting's name and its control on one line.
    private static Control Field(string name, Control control)
    {
        Grid line = new Grid { ColumnDefinitions = new ColumnDefinitions("170,*") };
        line.Children.Add(new TextBlock { Text = name, VerticalAlignment = VerticalAlignment.Center });
        control.HorizontalAlignment = HorizontalAlignment.Left;
        Grid.SetColumn(control, 1);
        line.Children.Add(control);
        return line;
    }

    private static CheckBox Tick(string words, bool ticked, Action<bool> changed)
    {
        CheckBox box = new CheckBox { Content = words, IsChecked = ticked };
        box.IsCheckedChanged += (sender, e) => changed(box.IsChecked == true);
        return box;
    }
}
