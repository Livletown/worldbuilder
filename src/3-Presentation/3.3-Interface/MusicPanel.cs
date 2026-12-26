// MusicPanel.cs (subset 3.3 Interface)
//
// WHAT: the whole music player, shown in the bubble of MusicControl.cs: the
// title, the place in the track (a slider to move in it), shuffle,
// previous, play or pause, next, repeat, the volume, the list of tracks (a
// click plays one) and the credits.
//
// THE POSITION SLIDER moves for two reasons: the music goes on (the clock
// sets it) or the user drags it (then the music must follow). "isShowing"
// tells them apart. While the user drags, the music moves only once the
// slider has rested a moment, or each small step would be heard as a crackle.

using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Worldbuilder.Presentation.Music;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The music player's controls (see the file header).</summary>
internal sealed class MusicPanel : StackPanel
{
    private static readonly TimeSpan ClockStep = TimeSpan.FromMilliseconds(500);
    private static readonly TimeSpan RestBeforeSeek = TimeSpan.FromMilliseconds(150);

    private readonly MusicPlayer player;
    private readonly Action close;
    private readonly TextBlock title = new TextBlock { FontWeight = FontWeight.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis };
    private readonly TextBlock problem = new TextBlock { TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock elapsed = new TextBlock { VerticalAlignment = VerticalAlignment.Center, MinWidth = 36 };
    private readonly TextBlock total = new TextBlock { VerticalAlignment = VerticalAlignment.Center, MinWidth = 36, TextAlignment = TextAlignment.Right };
    private readonly DispatcherTimer clock = new DispatcherTimer { Interval = ClockStep };
    private readonly DispatcherTimer seekSoon = new DispatcherTimer { Interval = RestBeforeSeek };
    private readonly List<Button> trackButtons = new List<Button>();
    private MusicTrack? shownTrack;
    private bool isShowing;  // true while the panel itself moves the sliders

    /// <summary>Creates the controls.</summary>
    /// <param name="player">The player they drive.</param>
    /// <param name="showCredits">Opens the credits.</param>
    /// <param name="close">Closes the bubble the panel is in.</param>
    public MusicPanel(MusicPlayer player, Action showCredits, Action close)
    {
        this.player = player;
        this.close = close;
        Width = 300;
        Spacing = 8;
        problem.Classes.Add("problem");
        PreviousButton = IconButton(MusicIcons.Previous, "Previous track", player.Previous);
        PlayButton = IconButton(MusicIcons.Play, "Play", player.PlayOrPause);
        NextButton = IconButton(MusicIcons.Next, "Next track", player.Next);
        ShuffleButton = SwitchButton(MusicIcons.Shuffle, "Shuffle", isOn => player.Shuffle = isOn);
        RepeatButton = SwitchButton(MusicIcons.RepeatOne, "Repeat this track", isOn => player.RepeatOne = isOn);
        AutomationProperties.SetName(PositionSlider, "Position");
        AutomationProperties.SetName(VolumeSlider, "Volume");

        Children.Add(title);
        Children.Add(problem);
        Children.Add(BetweenTexts(elapsed, PositionSlider, total));
        Children.Add(ButtonRow());
        Children.Add(BetweenTexts(new TextBlock { Text = "Volume", VerticalAlignment = VerticalAlignment.Center }, VolumeSlider, new TextBlock()));
        Children.Add(new Separator());
        AddTracks();
        Children.Add(new Separator());
        Children.Add(CreditsLine(showCredits));

        player.Changed += ShowState;
        PositionSlider.ValueChanged += OnPositionMoved;
        VolumeSlider.ValueChanged += OnVolumeMoved;
        clock.Tick += (sender, e) => ShowPosition();
        seekSoon.Tick += OnSliderRested;
        ShowState();
    }

    /// <summary>Goes back to the start of the track, or to the one before.</summary>
    public Button PreviousButton { get; }

    /// <summary>Plays or pauses.</summary>
    public Button PlayButton { get; }

    /// <summary>Plays the next track.</summary>
    public Button NextButton { get; }

    /// <summary>On: the next track is picked at random.</summary>
    public ToggleButton ShuffleButton { get; }

    /// <summary>On: the same track plays again and again.</summary>
    public ToggleButton RepeatButton { get; }

    /// <summary>The place in the track, in seconds.</summary>
    public Slider PositionSlider { get; } = new Slider { Minimum = 0, SmallChange = 5, LargeChange = 30 };

    /// <summary>How loud, from 0 to 100.</summary>
    public Slider VolumeSlider { get; } = new Slider { Minimum = 0, Maximum = 100, SmallChange = 5, LargeChange = 10 };

    /// <summary>One button per track, in the order of the player's list.</summary>
    public IReadOnlyList<Button> TrackButtons
    {
        get { return trackButtons; }
    }

    /// <summary>Called when the panel is opened: the time shown follows the music.</summary>
    public void StartFollowing()
    {
        ShowPosition();
        clock.Start();
        PlayButton.Focus();  // so that Space plays and pauses
    }

    /// <summary>Called when the panel is closed: stops the clock and saves the volume.</summary>
    public void StopFollowing()
    {
        clock.Stop();
        player.Save();
    }

    /// <summary>
    /// Keys used in the player stay in it: without this, Delete here would
    /// also erase what is selected on the map. Three kinds go on to the
    /// window: Tab (moves between the controls), the F keys, and shortcuts
    /// with Ctrl or Cmd such as Ctrl+S. Escape closes the player.
    /// </summary>
    /// <param name="e">The key.</param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key == Key.Escape)
        {
            close();
        }

        bool isShortcut = e.KeyModifiers.HasFlag(KeyModifiers.Control) || e.KeyModifiers.HasFlag(KeyModifiers.Meta)
            || (e.Key >= Key.F1 && e.Key <= Key.F12);
        if (e.Key != Key.Tab && !isShortcut)
        {
            e.Handled = true;
        }
    }

    /// <summary>Writes a time as minutes and seconds.</summary>
    /// <param name="time">The time, less than 100 minutes.</param>
    /// <returns>For example "4:05".</returns>
    internal static string Words(TimeSpan time)
    {
        int minutes = (int)time.TotalMinutes;
        return minutes.ToString(CultureInfo.InvariantCulture) + ":" + time.Seconds.ToString("00", CultureInfo.InvariantCulture);
    }

    private static Button IconButton(string icon, string name, Action action)
    {
        Button button = new Button { Content = MusicIcons.Make(icon), Padding = new Thickness(10, 6) };
        button.Click += (sender, e) => action();
        NameIt(button, name);
        return button;
    }

    private static ToggleButton SwitchButton(string icon, string name, Action<bool> turn)
    {
        ToggleButton button = new ToggleButton { Content = MusicIcons.Make(icon), Padding = new Thickness(8, 6) };
        button.Click += (sender, e) => turn(button.IsChecked == true);
        NameIt(button, name);
        return button;
    }

    // The name appears when the mouse rests on the button, and is read aloud by screen readers.
    private static void NameIt(Control control, string name)
    {
        ToolTip.SetTip(control, name);
        AutomationProperties.SetName(control, name);
    }

    // A slider that takes the room left between two texts.
    private static Grid BetweenTexts(TextBlock left, Slider slider, TextBlock right)
    {
        Grid line = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
        slider.Margin = new Thickness(8, 0);
        slider.VerticalAlignment = VerticalAlignment.Center;
        Grid.SetColumn(slider, 1);
        Grid.SetColumn(right, 2);
        line.Children.Add(left);
        line.Children.Add(slider);
        line.Children.Add(right);
        return line;
    }

    private StackPanel ButtonRow()
    {
        StackPanel row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, HorizontalAlignment = HorizontalAlignment.Center };
        row.Children.Add(ShuffleButton);
        row.Children.Add(PreviousButton);
        row.Children.Add(PlayButton);
        row.Children.Add(NextButton);
        row.Children.Add(RepeatButton);
        return row;
    }

    private void AddTracks()
    {
        foreach (MusicTrack track in player.Tracks)
        {
            Grid line = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
            TextBlock length = new TextBlock { Text = Words(track.Length), Opacity = 0.7, Margin = new Thickness(8, 0, 0, 0) };
            Grid.SetColumn(length, 1);
            line.Children.Add(new TextBlock { Text = track.Title, TextTrimming = TextTrimming.CharacterEllipsis });
            line.Children.Add(length);
            Button button = new Button
            {
                Content = line,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                HorizontalContentAlignment = HorizontalAlignment.Stretch,
                Background = Brushes.Transparent,
            };
            AutomationProperties.SetName(button, "Play " + track.Title);
            button.Click += (sender, e) => player.PlayTrack(track);
            trackButtons.Add(button);
            Children.Add(button);
        }
    }

    private static Grid CreditsLine(Action showCredits)
    {
        Grid line = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        Button credits = new Button { Content = "Credits..." };
        credits.Click += (sender, e) => showCredits();
        Grid.SetColumn(credits, 1);
        line.Children.Add(new TextBlock { Text = "Music by Kevin MacLeod", Opacity = 0.7, VerticalAlignment = VerticalAlignment.Center });
        line.Children.Add(credits);
        return line;
    }

    private void ShowState()
    {
        if (shownTrack != player.Current)
        {
            shownTrack = player.Current;
            seekSoon.Stop();  // the slider was moved for the track before
        }

        isShowing = true;
        title.Text = player.Current.Title;
        problem.Text = player.Problem;
        problem.IsVisible = player.Problem != null;
        total.Text = Words(player.Current.Length);
        PositionSlider.Maximum = player.Current.Length.TotalSeconds;
        PositionSlider.IsEnabled = player.CanSeek;
        PlayButton.Content = MusicIcons.Make(player.IsPlaying ? MusicIcons.Pause : MusicIcons.Play);
        NameIt(PlayButton, player.IsPlaying ? "Pause" : "Play");
        ShuffleButton.IsChecked = player.Shuffle;
        RepeatButton.IsChecked = player.RepeatOne;
        VolumeSlider.Value = player.Volume * 100;
        for (int i = 0; i < trackButtons.Count; i++)
        {
            trackButtons[i].FontWeight = player.Tracks[i] == player.Current ? FontWeight.Bold : FontWeight.Normal;
        }

        isShowing = false;
        ShowPosition();
    }

    private void ShowPosition()
    {
        if (seekSoon.IsEnabled)
        {
            return;  // the user is moving the slider
        }

        isShowing = true;
        PositionSlider.Value = player.Position.TotalSeconds;
        elapsed.Text = Words(player.Position);
        isShowing = false;
    }

    private void OnPositionMoved(object? sender, RangeBaseValueChangedEventArgs e)
    {
        if (!isShowing)
        {
            elapsed.Text = Words(TimeSpan.FromSeconds(e.NewValue));
            seekSoon.Stop();
            seekSoon.Start();  // counts from zero again at each step
        }
    }

    private void OnSliderRested(object? sender, EventArgs e)
    {
        seekSoon.Stop();
        player.SeekTo(TimeSpan.FromSeconds(PositionSlider.Value));
    }

    private void OnVolumeMoved(object? sender, RangeBaseValueChangedEventArgs e)
    {
        if (!isShowing)
        {
            player.Volume = e.NewValue / 100;
        }
    }
}
