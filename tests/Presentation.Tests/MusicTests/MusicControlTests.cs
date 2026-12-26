// MusicControlTests.cs
//
// WHAT: tests of the music player's buttons in the main window, with the
// real mouse and keys; and a picture for the project owner
// (artifacts/visual-tests/music-player.png).

using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Music;
using Worldbuilder.Presentation.Tests.RenderingTests;
using Xunit;

namespace Worldbuilder.Presentation.Tests.MusicTests;

public sealed class MusicControlTests
{
    private readonly PretendSound sound = new PretendSound();
    private readonly PretendMusicStore store = new PretendMusicStore();

    private MainWindow OpenWindow(MusicPlayer player)
    {
        MainWindow window = new MainWindow(null, null, music: player);
        window.Show();
        Lay(window);
        return window;
    }

    // Lets the window place its controls.
    private static void Lay(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        window.CaptureRenderedFrame()?.Dispose();
    }

    private static void Click(Control control)
    {
        TopLevel top = TopLevel.GetTopLevel(control)!;
        Point middle = control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), top)!.Value;
        top.MouseDown(middle, MouseButton.Left);
        top.MouseUp(middle, MouseButton.Left);
        Dispatcher.UIThread.RunJobs();
    }

    [AvaloniaFact]
    public void Music_starts_with_the_window_and_one_click_stops_it()
    {
        MusicPlayer player = new MusicPlayer(PretendTracks.All, sound, store);
        MainWindow window = OpenWindow(player);
        try
        {
            MusicControl control = window.FindControl<MusicControl>("MusicButtons")!;
            Assert.True(player.IsPlaying);
            Click(control.PlayButton);
            Assert.False(player.IsPlaying);
            Assert.False(store.Saved.IsOn);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void Without_a_player_the_buttons_are_hidden()
    {
        MainWindow window = new MainWindow();
        Assert.False(window.FindControl<MusicControl>("MusicButtons")!.IsVisible);
    }

    [AvaloniaFact]
    public void The_player_opens_and_its_controls_drive_the_music()
    {
        MusicPlayer player = new MusicPlayer(MusicTracks.All, sound, store);
        MainWindow window = OpenWindow(player);
        try
        {
            MusicControl control = window.FindControl<MusicControl>("MusicButtons")!;
            Click(control.OpenButton);
            MusicPanel panel = control.Panel!;
            Assert.True(panel.IsEffectivelyVisible);
            sound.Position = TimeSpan.FromSeconds(605);
            panel.StartFollowing();
            Lay(window);
            Assert.Equal(605, panel.PositionSlider.Value, 3);
            MapImages.Save(window.CaptureRenderedFrame()!, "music-player.png");

            Click(panel.TrackButtons[1]);
            Assert.Equal("Permafrost", player.Current.Title);
            Assert.Equal(448, panel.PositionSlider.Maximum);
            Click(panel.PreviousButton);
            Assert.Equal("Ethereal Relaxation", player.Current.Title);
            Click(panel.NextButton);
            Assert.Equal("Permafrost", player.Current.Title);
            Click(panel.PlayButton);
            Assert.False(player.IsPlaying);
            Click(panel.ShuffleButton);
            Assert.True(player.Shuffle);
            Click(panel.RepeatButton);
            Assert.True(player.RepeatOne);
            panel.VolumeSlider.Value = 30;
            Assert.Equal(0.3, player.Volume, 6);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void The_list_opens_at_the_track_that_plays()
    {
        MusicPlayer player = new MusicPlayer(MusicTracks.All, sound, store);
        MainWindow window = OpenWindow(player);
        try
        {
            int last = MusicTracks.All.Count - 1;
            player.PlayTrack(MusicTracks.All[last]);
            MusicControl control = window.FindControl<MusicControl>("MusicButtons")!;
            Click(control.OpenButton);
            Lay(window);
            MapImages.Save(window.CaptureRenderedFrame()!, "music-player-end-of-list.png");

            // The click works only if the list has scrolled down to the button.
            player.Previous();
            Assert.NotEqual(MusicTracks.All[last], player.Current);
            Click(control.Panel!.TrackButtons[last]);
            Assert.Equal(MusicTracks.All[last], player.Current);

            // The first track, far above, becomes visible when it plays.
            player.Next();
            Lay(window);
            Assert.Equal(MusicTracks.All[0], player.Current);
            Click(control.Panel!.TrackButtons[1]);
            Assert.Equal(MusicTracks.All[1], player.Current);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void The_credits_name_every_author_and_scroll()
    {
        MainWindow window = OpenWindow(new MusicPlayer(MusicTracks.All, sound, store));
        try
        {
            InterfaceTests.GroupPanelTests.WaitForDemoMap(window);  // a new map closes the open windows, the credits too
            _ = MusicControl.ShowCreditsAsync(window);
            Dispatcher.UIThread.RunJobs();
            Window credits = Assert.Single(window.OwnedWindows);
            Lay(credits);
            MapImages.Save(credits.CaptureRenderedFrame()!, "music-credits.png");
            Assert.True(credits.Bounds.Height < 600, "too tall for a small screen: " + credits.Bounds.Height);

            // The whole text is there, and its end can be reached with the keyboard.
            ScrollViewer area = credits.GetVisualDescendants().OfType<ScrollViewer>().First();
            Assert.Equal(MusicTracks.CreditsText, ((TextBlock)area.Content!).Text);
            Assert.True(area.Extent.Height > area.Viewport.Height);
            Assert.True(area.Focus());
            credits.KeyPressQwerty(PhysicalKey.End, RawInputModifiers.Control);
            credits.KeyPressQwerty(PhysicalKey.PageDown, RawInputModifiers.None);
            Lay(credits);
            Assert.True(area.Offset.Y > 0);
            Assert.All(MusicTracks.All, track => Assert.Contains(track.Credit, MusicTracks.CreditsText));
            credits.Close();
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public async System.Threading.Tasks.Task Dragging_the_position_moves_the_music_once_it_rests()
    {
        MusicPlayer player = new MusicPlayer(PretendTracks.All, sound, store);
        player.Start();
        MusicPanel panel = new MusicPanel(player, () => { }, () => { });
        sound.Requests.Clear();
        panel.PositionSlider.Value = 20;
        panel.PositionSlider.Value = 40;
        Assert.Empty(sound.Requests);
        for (int i = 0; i < 100 && sound.Requests.Count == 0; i++)
        {
            await System.Threading.Tasks.Task.Delay(50, TestContext.Current.CancellationToken);
        }

        Assert.Equal(new[] { "seek 40" }, sound.Requests);
    }

    [AvaloniaFact]
    public async System.Threading.Tasks.Task A_slider_move_is_forgotten_when_the_track_changes()
    {
        MusicPlayer player = new MusicPlayer(PretendTracks.All, sound, store);
        player.Start();
        MusicPanel panel = new MusicPanel(player, () => { }, () => { });
        panel.PositionSlider.Value = 50;
        player.Next();
        await System.Threading.Tasks.Task.Delay(400, TestContext.Current.CancellationToken);
        Assert.DoesNotContain(sound.Requests, request => request.StartsWith("seek"));
    }

    [AvaloniaFact]
    public void Escape_closes_the_player_and_saves_the_volume()
    {
        MusicPlayer player = new MusicPlayer(PretendTracks.All, sound, store);
        MainWindow window = OpenWindow(player);
        try
        {
            MusicControl control = window.FindControl<MusicControl>("MusicButtons")!;
            Click(control.OpenButton);
            MusicPanel panel = control.Panel!;
            panel.VolumeSlider.Value = 80;
            panel.VolumeSlider.Focus();
            TopLevel.GetTopLevel(panel)!.KeyPressQwerty(PhysicalKey.Escape, RawInputModifiers.None);
            Dispatcher.UIThread.RunJobs();
            Assert.False(panel.IsEffectivelyVisible && panel.IsAttachedToVisualTree());
            Assert.Equal(0.8, store.Saved.Volume, 6);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void The_menu_the_key_and_the_settings_page_drive_the_same_player()
    {
        MusicPlayer player = new MusicPlayer(PretendTracks.All, sound, store);
        MainWindow window = new MainWindow(null, null, null, null, null, null, player);
        window.Show();
        try
        {
            Dispatcher.UIThread.RunJobs();
            Assert.True(window.FindControl<MenuItem>("MusicMenuItem")!.IsVisible);
            bool before = player.IsPlaying;
            Assert.True(window.RunCommand("Music"));  // what F8 does
            Assert.Equal(!before, player.IsPlaying);
            Assert.Equal(!before, window.FindControl<CheckBox>("MusicMenuCheck")!.IsChecked);

            SettingsWindow settings = SettingsWindow.Show(window, window.Preferences, "Music", player);
            Dispatcher.UIThread.RunJobs();
            RenderingTests.MapImages.Save(settings.CaptureRenderedFrame()!, "settings-music.png");
            Slider volume = Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(settings).OfType<Slider>().Single();
            volume.Value = 25;
            Assert.Equal(0.25, player.Volume, 2);
            CheckBox on = Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(settings).OfType<CheckBox>().First();
            player.PlayOrPause();
            Dispatcher.UIThread.RunJobs();
            Assert.Equal(before, on.IsChecked);
        }
        finally
        {
            window.Close();
        }
    }

    [AvaloniaFact]
    public void A_window_without_music_has_no_entry_for_it()
    {
        MainWindow window = new MainWindow();
        Assert.False(window.FindControl<MenuItem>("MusicMenuItem")!.IsVisible);
        Assert.False(window.RunCommand("Music"));
    }
}
