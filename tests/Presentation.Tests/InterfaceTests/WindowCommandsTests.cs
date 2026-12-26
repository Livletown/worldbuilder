// WindowCommandsTests.cs
//
// WHAT: tests of the main window's commands that depend on something else
// than the map: the tab shown beside it, a read-only map, the user's own
// keys, the windows left open.
// WHY: each of these failed once, silently: the command did nothing, or did
// something nobody had asked for.

using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Worldbuilder.Presentation.Interface;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class WindowCommandsTests
{
    [AvaloniaFact]
    public void A_new_attribute_can_be_made_while_another_tab_is_shown()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            window.FindControl<TabItem>("DisplayTab")!.IsSelected = true;
            Dispatcher.UIThread.RunJobs();
            window.FindControl<MenuItem>("NewAttributeMenuItem")!.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Dispatcher.UIThread.RunJobs();
            Window dialog = Assert.Single(window.OwnedWindows);
            Assert.IsType<AttributeDialog>(dialog);
            dialog.Close();
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Looking_at_another_part_of_a_window_is_not_an_edit()
    {
        SectionTabs tabs = new SectionTabs(new SectionChoice());
        TextBox box = new TextBox();
        tabs.Add("First", box);
        tabs.Add("Second", new TextBlock { Text = "second" });
        StackPanel area = new StackPanel();
        area.Children.Add(tabs);
        int edits = 0;
        ToolWindows.WatchEdits(area, () => edits++);
        Window window = new Window { Content = area };
        window.Show();
        try
        {
            Dispatcher.UIThread.RunJobs();
            edits = 0;
            tabs.Select("Second");
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(0, edits);
            box.Text = "typed";
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(1, edits);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void A_read_only_map_keeps_the_settings_and_hides_the_switch_of_the_state_card()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            window.Session!.Editor.SetViewMode(true);
            Dispatcher.UIThread.RunJobs();
            Assert.False(window.FindControl<Control>("StateCardCheck")!.IsVisible);
            Assert.False(window.FindControl<Control>("StatePanelMenuItem")!.IsVisible);
            Menu menu = window.FindControl<Menu>("MainMenu")!;
            Assert.Contains(FindCommandWindow.CommandsOf(menu), found => found.Name == "Settings");
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Another_map_leaves_the_windows_of_the_app_open()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            SettingsWindow settings = SettingsWindow.Show(window, window.Preferences);
            ToolWindows.CloseMapWindows(window);
            Assert.Contains(settings, window.OwnedWindows);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Full_screen_comes_back_to_a_window_that_filled_the_screen()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            window.WindowState = WindowState.Maximized;
            Assert.True(window.RunCommand("FullScreen"));
            Assert.Equal(WindowState.FullScreen, window.WindowState);
            Assert.True(window.FindControl<CheckBox>("FullScreenMenuCheck")!.IsChecked);
            Assert.True(window.RunCommand("FullScreen"));
            Assert.Equal(WindowState.Maximized, window.WindowState);
            Assert.False(window.FindControl<CheckBox>("FullScreenMenuCheck")!.IsChecked);
        }
        finally
        {
            window.Close();
        }
    }

    [Fact]
    public void The_other_keys_of_a_command_work_until_the_user_chooses_keys()
    {
        ShortcutKeys usual = new ShortcutKeys(new Dictionary<string, string>());
        Assert.Equal("Delete", usual.CommandOf(Key.Back, KeyModifiers.None)?.Id);
        Assert.Equal("ZoomIn", usual.CommandOf(Key.OemPlus, KeyModifiers.Control)?.Id);
        Assert.Equal("ZoomIn", usual.CommandOf(Key.OemPlus, KeyModifiers.Shift)?.Id);

        // Ctrl and + chosen for Timeline in an older app, where it was only a second key of Zoom in.
        ShortcutKeys older = new ShortcutKeys(new Dictionary<string, string> { ["Timeline"] = "Ctrl+OemPlus" });
        Assert.Equal("Timeline", older.CommandOf(Key.OemPlus, KeyModifiers.Control)?.Id);

        ShortcutKeys chosen = new ShortcutKeys(new Dictionary<string, string> { ["Delete"] = "" });
        Assert.Null(chosen.CommandOf(Key.Back, KeyModifiers.None));
        Assert.Null(chosen.CommandOf(Key.Delete, KeyModifiers.None));
    }

    [AvaloniaFact]
    public void Keys_every_window_needs_are_refused_as_shortcuts()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            SettingsWindow settings = SettingsWindow.Show(window, window.Preferences, "Shortcuts");
            Dispatcher.UIThread.RunJobs();
            settings.WaitForKeys("Save");
            settings.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = Key.Space });
            Assert.Contains("cannot be a shortcut", settings.ShortcutNote);
            Assert.Empty(window.Preferences.Current.Keys);
        }
        finally
        {
            window.Close();
        }
    }
}
