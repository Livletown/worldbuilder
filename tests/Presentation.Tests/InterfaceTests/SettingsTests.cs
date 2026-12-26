// SettingsTests.cs
//
// WHAT: tests of the app's settings: their text on disk, the shortcut
// table, the settings window (theme, tool names, new keys for a command),
// "Find a command", and the pages of the side panel.
// WHY: a settings file that cannot be read must never stop the app, and two
// commands with the same keys would make one of them unreachable.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Media;
using Avalonia.Styling;
using Avalonia.Threading;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Look;
using Worldbuilder.Presentation.Rendering;
using Worldbuilder.Presentation.Tests.RenderingTests;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class SettingsTests
{
    [Fact]
    public void Settings_come_back_as_they_were_written()
    {
        AppPreferences changed = AppPreferences.Default with
        {
            Theme = "dark", ToolNames = false, Splash = false, StartWith = StartMap.EmptyMap, AutosaveMinutes = 7,
            RecentMaps = new[] { "/maps/a.map.json", "/maps/b.map.json" },
            Keys = new Dictionary<string, string> { ["Tool.Select"] = "Ctrl+J", ["Save"] = "" },
        };
        AppPreferences read = AppPreferencesText.Read(AppPreferencesText.Write(changed));
        Assert.Equal("dark", read.Theme);
        Assert.False(read.ToolNames);
        Assert.False(read.Splash);
        Assert.Equal(StartMap.EmptyMap, read.StartWith);
        Assert.Equal(7, read.AutosaveMinutes);
        Assert.Equal(changed.RecentMaps, read.RecentMaps);
        Assert.Equal(changed.Keys, read.Keys);
    }

    [Fact]
    public void A_text_that_is_no_settings_file_is_refused_and_missing_settings_are_the_usual_ones()
    {
        Assert.Throws<InvalidDataException>(() => AppPreferencesText.Read("not json"));
        Assert.Throws<InvalidDataException>(() => AppPreferencesText.Read("[1]"));
        AppPreferences read = AppPreferencesText.Read("{ \"format\": \"worldbuilder-settings\", \"formatVersion\": \"1.0\", \"startWith\": \"somewhere\" }");
        Assert.Equal(AppPreferences.Default.StartWith, read.StartWith);
        Assert.Equal(AppPreferences.Default.AutosaveMinutes, read.AutosaveMinutes);
        Assert.Empty(read.Keys);
    }

    [Fact]
    public void The_last_maps_are_kept_newest_first_without_repeats()
    {
        AppPreferences now = AppPreferences.Default;
        for (int i = 0; i < 12; i++)
        {
            now = now.WithRecentMap("/maps/" + i);
        }

        now = now.WithRecentMap("/maps/8");
        Assert.Equal(AppPreferences.MostRecentMaps, now.RecentMaps.Count);
        Assert.Equal("/maps/8", now.RecentMaps[0]);
        Assert.Equal("/maps/11", now.RecentMaps[1]);
        Assert.Equal(now.RecentMaps.Count, now.RecentMaps.Distinct().Count());
    }

    [Fact]
    public void No_two_commands_share_their_keys_or_their_id()
    {
        List<string> keys = new List<string>();
        foreach (ShortcutCommand command in Shortcuts.All)
        {
            keys.AddRange((command.Keys + " " + command.Second).Split(' ', StringSplitOptions.RemoveEmptyEntries));
        }

        foreach (string text in keys)
        {
            Assert.NotNull(KeyText.Read(text));
        }

        Assert.Equal(keys.Count, keys.Distinct().Count());
        Assert.Equal(Shortcuts.All.Count, Shortcuts.All.Select(command => command.Id).Distinct().Count());
    }

    [AvaloniaFact]
    public void New_keys_work_at_once_and_are_taken_from_the_command_that_had_them()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            SettingsWindow settings = SettingsWindow.Show(window, window.Preferences, "Shortcuts");
            Dispatcher.UIThread.RunJobs();
            MapImages.Save(settings.CaptureRenderedFrame()!, "settings-shortcuts.png");
            settings.WaitForKeys(Shortcuts.IdOf(ToolChoice.River));
            settings.KeyPressQwerty(PhysicalKey.P, RawInputModifiers.None);  // Split had it
            Dispatcher.UIThread.RunJobs();
            Assert.Contains("Split", settings.ShortcutNote);

            window.Activate();
            window.FindControl<MapView>("MapArea")!.Focus();
            window.KeyPressQwerty(PhysicalKey.P, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(ToolChoice.River, window.Session!.CurrentTool);

            // A digit always shows a map mode; Esc leaves the keys as they are.
            settings.Activate();
            settings.WaitForKeys(Shortcuts.IdOf(ToolChoice.City));
            settings.KeyPressQwerty(PhysicalKey.Digit1, RawInputModifiers.None);
            Assert.Contains("digits", settings.ShortcutNote);
            settings.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
            Assert.False(window.Preferences.Current.Keys.ContainsKey(Shortcuts.IdOf(ToolChoice.City)));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void The_appearance_page_hides_the_tool_names_and_changes_the_theme()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            SettingsWindow settings = SettingsWindow.Show(window, window.Preferences);
            Dispatcher.UIThread.RunJobs();
            MapImages.Save(settings.CaptureRenderedFrame()!, "settings-appearance.png");
            CheckBox names = settings.GetLogicalDescendants().OfType<CheckBox>().First(box => box.Content as string == "Tool names beside the icons");
            names.IsChecked = false;
            Dispatcher.UIThread.RunJobs();
            Assert.False(window.Preferences.Current.ToolNames);
            TextBlock name = window.FindControl<RadioButton>("SelectToolButton")!.GetLogicalDescendants().OfType<TextBlock>().First();
            Assert.False(name.IsVisible);

            // The same window comes back when asked for twice.
            Assert.Same(settings, SettingsWindow.Show(window, window.Preferences));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Every_theme_paints_a_readable_window()
    {
        foreach (UiTheme theme in UiThemes.All)
        {
            UiThemes.Apply(Application.Current!, theme.Id);
            MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
            try
            {
                window.Width = 1280;
                window.Height = 800;
                Dispatcher.UIThread.RunJobs();
                MapImages.Save(window.CaptureRenderedFrame()!, "theme-" + theme.Id + ".png");
                Assert.True(LookTests.Contrast.Between(UiColours.BrushOf(window, UiColours.CardTextBrush), UiColours.BrushOf(window, UiColours.CardBrush)) > LookTests.Contrast.Readable);
                Assert.True(LookTests.Contrast.Between(UiColours.BrushOf(window, UiColours.CardSoftTextBrush), UiColours.BrushOf(window, UiColours.CardBrush)) > LookTests.Contrast.Readable);
                Assert.True(LookTests.Contrast.Between(UiColours.BrushOf(window, UiColours.LinkBrush), UiColours.BrushOf(window, UiColours.PanelBrush)) > LookTests.Contrast.Readable);
                Assert.True(LookTests.Contrast.Between(UiColours.BrushOf(window, UiColours.ProblemTextBrush), UiColours.BrushOf(window, UiColours.PanelBrush)) > LookTests.Contrast.Readable);
            }
            finally
            {
                window.Close();
                Application.Current!.RequestedThemeVariant = ThemeVariant.Default;
            }
        }
    }

    [AvaloniaFact]
    public void A_command_is_found_by_part_of_its_name()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            List<FoundCommand> all = FindCommandWindow.CommandsOf(window.GetLogicalDescendants().OfType<Menu>().First());
            Assert.True(all.Count > 50, "Only " + all.Count + " commands were found in the menus.");
            Assert.Contains(FindCommandWindow.Matches(all, "dynas"), found => found.Name == "Dynasties");
            Assert.Contains(FindCommandWindow.Matches(all, "MIRROR left"), found => found.Place.StartsWith("Edit", StringComparison.Ordinal));
            Assert.Empty(FindCommandWindow.Matches(all, "zzz"));
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void The_display_page_and_the_View_menu_say_the_same()
    {
        MainWindow window = GroupPanelTests.OpenWithTwoProvinces();
        try
        {
            window.FindControl<TabItem>("DisplayTab")!.IsSelected = true;
            Dispatcher.UIThread.RunJobs();
            MapImages.Save(window.CaptureRenderedFrame()!, "display-page.png");
            CheckBox names = window.FindControl<CheckBox>("NamesCheck")!;
            names.IsChecked = true;
            names.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Dispatcher.UIThread.RunJobs();
            Assert.True(window.Session!.Editor.Look.ShowNames);
            Assert.True(window.FindControl<CheckBox>("NamesMenuCheck")!.IsChecked);
            Assert.True(names.IsChecked);
        }
        finally
        {
            window.Close();
        }
    }
}
