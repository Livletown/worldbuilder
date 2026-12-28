// UpdateWindowTests.cs
//
// WHAT: updating the app from the window, with a pretend new version: the
// button in the menu bar, the setting, skipping a version, one click from the
// download to the installer, and everything that must stop it: Cancel,
// unsaved changes, another open copy, a problem.

using System;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Interface;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class UpdateWindowTests
{
    private readonly PretendFiles files = new PretendFiles();
    private readonly PretendUpdates updates = new PretendUpdates();
    private bool closed;

    [AvaloniaFact]
    public void A_new_version_shows_a_button_until_it_is_skipped()
    {
        MainWindow window = OpenWindow();
        Button badge = window.FindControl<Button>("UpdateBadge")!;
        Assert.True(badge.IsVisible);
        Assert.Equal("Version 0.999.0 available", badge.Content);

        Click(badge);
        Click(ButtonOf(window, "Skip this version"));
        Assert.False(badge.IsVisible);
        Assert.Equal("0.999.0", window.Preferences.Current.SkippedVersion);

        // Asked for by hand, a skipped version can still be installed.
        Look(window);
        Assert.False(badge.IsVisible);
        Assert.True(ButtonOf(window, "Update now").IsVisible);
        window.Close();
    }

    [AvaloniaFact]
    public void Nothing_is_asked_at_start_when_the_setting_is_off()
    {
        PreferenceKeeper keeper = new PreferenceKeeper();
        keeper.Change(now => now with { LookForUpdates = false });
        MainWindow window = OpenWindow(keeper);
        Assert.Equal(0, updates.Asked);
        Look(window);
        Assert.Equal(1, updates.Asked);
        window.Close();
    }

    [AvaloniaFact]
    public void Without_internet_the_start_is_silent_and_the_window_says_why()
    {
        updates.Offline = true;
        MainWindow window = OpenWindow();
        Assert.False(window.FindControl<Button>("UpdateBadge")!.IsVisible);
        Assert.DoesNotContain("internet", window.FindControl<TextBlock>("MessageText")!.Text ?? "");
        Look(window);
        Assert.Contains("No internet.", window.Updates!.Problem);
        Assert.True(ButtonOf(window, "Look again").IsVisible);
        window.Close();
    }

    [AvaloniaFact]
    public void One_click_downloads_starts_the_installer_with_the_map_and_closes_the_app()
    {
        MainWindow window = OpenWindow();
        Assert.True(Wait(window.SaveToFileAsync("/maps/Europe.worldmap")));
        Look(window);
        Click(ButtonOf(window, "Update now"));
        Assert.Equal("/maps/Europe.worldmap", Assert.Single(updates.Started));
        Assert.True(closed);
    }

    [AvaloniaFact]
    public void Unsaved_changes_are_asked_about_and_Cancel_keeps_the_app_open()
    {
        MainWindow window = OpenWindow();
        Draw(window);
        window.AskToSaveChanges = name => Task.FromResult(UnsavedChoice.Cancel);
        Look(window);
        Click(ButtonOf(window, "Update now"));
        Assert.Empty(updates.Started);
        Assert.False(closed);

        window.AskToSaveChanges = name => Task.FromResult(UnsavedChoice.DontSave);
        int forgotten = files.Forgotten;
        Click(ButtonOf(window, "Install"));
        Assert.Null(Assert.Single(updates.Started));
        Assert.True(closed);
        Assert.True(files.Forgotten > forgotten);  // else the next start would offer the changes not wanted
    }

    [AvaloniaFact]
    public void Closing_the_window_stops_the_download()
    {
        updates.SlowDownload = new TaskCompletionSource();
        MainWindow window = OpenWindow();
        Look(window);
        Click(ButtonOf(window, "Update now"));
        Assert.Equal(UpdateStep.Downloading, window.Updates!.Step);
        ToolWindows.FindOpen<UpdateWindow>(window, w => true)!.Close();
        Settle();
        Assert.Equal(UpdateStep.Found, window.Updates.Step);
        Assert.Null(window.Updates.Problem);
        Assert.Empty(updates.Started);
        window.Close();
    }

    [AvaloniaFact]
    public void A_download_stopped_at_its_very_end_installs_nothing()
    {
        updates.SlowDownload = new TaskCompletionSource();
        updates.IgnoresCancel = true;
        MainWindow window = OpenWindow();
        Look(window);
        Click(ButtonOf(window, "Update now"));
        Click(ButtonOf(window, "Cancel"));
        updates.SlowDownload.SetResult();
        Settle();
        Assert.Equal(UpdateStep.Found, window.Updates!.Step);
        Assert.Empty(updates.Started);
        window.Close();
    }

    [AvaloniaFact]
    public void The_update_waits_when_the_user_went_back_to_the_map()
    {
        updates.SlowDownload = new TaskCompletionSource();
        MainWindow window = OpenWindow();
        Look(window);
        Click(ButtonOf(window, "Update now"));
        ToolWindows.FindOpen<UpdateWindow>(window, w => true)!.IsInFront = () => false;
        updates.SlowDownload.SetResult();
        Settle();
        Assert.Empty(updates.Started);
        Assert.Equal("Version 0.999.0 ready to install", window.FindControl<Button>("UpdateBadge")!.Content);
        Click(ButtonOf(window, "Install"));
        Assert.True(closed);
    }

    [AvaloniaFact]
    public void What_is_drawn_while_the_map_is_saved_is_asked_about_too()
    {
        MainWindow window = OpenWindow();
        Draw(window);
        int questions = 0;
        window.AskToSaveChanges = name =>
        {
            questions++;
            return Task.FromResult(questions == 1 ? UnsavedChoice.Save : UnsavedChoice.Cancel);
        };

        // A map with a file already: "Save" then asks for no name.
        Assert.True(Wait(window.SaveToFileAsync("/maps/Europe.worldmap")));
        window.Session!.Editor.Undo();
        TaskCompletionSource disk = new TaskCompletionSource();
        files.SlowDisk = disk.Task;
        Look(window);
        Click(ButtonOf(window, "Update now"));
        window.Session.Editor.Redo();  // drawn while the disk works
        disk.SetResult();
        Settle();
        Assert.Equal(2, questions);
        Assert.Empty(updates.Started);
        Assert.False(closed);
    }

    [AvaloniaFact]
    public void Another_open_copy_or_a_blocked_installer_keeps_the_app_open()
    {
        updates.OtherCopiesOpen = true;
        MainWindow window = OpenWindow();
        Look(window);
        Click(ButtonOf(window, "Update now"));
        Assert.Contains("open more than once", window.Updates!.Problem);
        Assert.Empty(updates.Started);

        updates.OtherCopiesOpen = false;
        updates.Blocked = true;
        Click(ButtonOf(window, "Install"));
        Assert.Contains("antivirus", window.Updates.Problem);
        Assert.False(closed);
        Assert.True(ButtonOf(window, "Update now").IsVisible);
        Assert.True(ButtonOf(window, "Open the download page").IsVisible);
        window.Close();
    }

    [AvaloniaFact]
    public void A_copy_that_cannot_replace_itself_gets_the_page()
    {
        updates.Answer = PretendUpdates.Newer with { File = null };
        MainWindow window = OpenWindow();
        Look(window);
        Assert.True(ButtonOf(window, "Open the download page").IsVisible);
        Assert.False(ButtonOf(window, "Update now").IsVisible);
        window.Close();
    }

    [AvaloniaFact]
    public void What_is_new_is_listed_and_hidden_when_it_is_not_known()
    {
        MainWindow window = OpenWindow();
        Look(window);
        UpdateWindow opened = ToolWindows.FindOpen<UpdateWindow>(window, w => true)!;
        ScrollViewer list = opened.GetLogicalDescendants().OfType<ScrollViewer>().First();
        Assert.True(list.IsVisible);
        string words = string.Join("|", list.GetLogicalDescendants().OfType<TextBlock>().Select(text => text.Text));
        Assert.Contains("New in 0.999.0", words);
        Assert.Contains("Dates can be dragged along the timeline", words);
        Assert.Contains("New in 0.998.0", words);

        updates.Answer = PretendUpdates.Newer with { News = Array.Empty<VersionNews>() };
        Look(window);
        Assert.False(list.IsVisible);
        window.Close();
    }

    [AvaloniaFact]
    public void The_newest_version_says_so()
    {
        updates.Answer = null;
        MainWindow window = OpenWindow();
        Look(window);
        Assert.Equal(UpdateStep.UpToDate, window.Updates!.Step);
        Assert.False(ButtonOf(window, "Update now").IsVisible);
        window.Close();
    }

    [Fact]
    public void The_settings_of_updates_come_back()
    {
        AppPreferences changed = AppPreferences.Default with { LookForUpdates = false, SkippedVersion = "0.97.0" };
        AppPreferences read = AppPreferencesText.Read(AppPreferencesText.Write(changed));
        Assert.False(read.LookForUpdates);
        Assert.Equal("0.97.0", read.SkippedVersion);
        Assert.True(AppPreferencesText.Read("{ \"format\": \"worldbuilder-settings\", \"formatVersion\": \"1.0\" }").LookForUpdates);
    }

    [Fact]
    public void Sizes_are_whole_megabytes()
    {
        Assert.Equal("55 MB", UpdateWindow.DescribeSize(57671680));
        Assert.Equal("1 MB", UpdateWindow.DescribeSize(10));
    }

    private MainWindow OpenWindow(PreferenceKeeper? keeper = null)
    {
        MainWindow window = new MainWindow(files, null, preferences: keeper, updates: updates);
        window.Closed += (sender, e) => closed = true;
        window.Show();
        Wait(window.DemoMapShown);
        window.StartEmptyMap();
        Settle();
        return window;
    }

    // Help > Check for updates...
    private static void Look(MainWindow window)
    {
        window.FindControl<MenuItem>("UpdatesMenuItem")!.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
        Settle();
    }

    private static Button ButtonOf(MainWindow window, string words)
    {
        UpdateWindow opened = ToolWindows.FindOpen<UpdateWindow>(window, w => true)!;
        return opened.GetLogicalDescendants().OfType<Button>().Single(button => words.Equals(button.Content));
    }

    private static void Click(Button button)
    {
        Assert.True(button.IsVisible);
        button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Settle();
    }

    private static void Draw(MainWindow window)
    {
        Position[] square = { new Position(400, 300), new Position(1200, 300), new Position(1200, 700), new Position(400, 700), new Position(400, 300) };
        window.Session!.Editor.Execute(new DrawLineCommand(square, 5));
    }

    // Lets the window finish what a click began, also what runs beside it (the recovery copy).
    private static void Settle()
    {
        for (int i = 0; i < 20; i++)
        {
            Dispatcher.UIThread.RunJobs();
            System.Threading.Thread.Sleep(5);
        }
    }

    private static void Wait(Task task)
    {
        while (!task.IsCompleted)
        {
            Dispatcher.UIThread.RunJobs();
            System.Threading.Thread.Sleep(5);
        }

        task.GetAwaiter().GetResult();
    }

    private static T Wait<T>(Task<T> task)
    {
        Wait((Task)task);
        return task.Result;
    }
}
