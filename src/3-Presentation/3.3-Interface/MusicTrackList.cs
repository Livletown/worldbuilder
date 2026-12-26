// MusicTrackList.cs (subset 3.3 Interface)
//
// WHAT: the list of tracks in the music player: a heading for each mood
// and one button per track (title, author, length). A click plays it.
//
// WHY IT SCROLLS BY ITSELF: with dozens of tracks, the one that plays would
// often be out of sight when the player is opened or the track changes.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Worldbuilder.Presentation.Look;
using Worldbuilder.Presentation.Music;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The tracks, to click on (see the file header).</summary>
internal sealed class MusicTrackList : ScrollViewer
{
    private readonly MusicPlayer player;
    private readonly List<Button> buttons = new List<Button>();
    private readonly StackPanel lines = new StackPanel { Margin = new Thickness(0, 0, 12, 0) };  // room for the scroll bar

    /// <summary>Creates the list.</summary>
    /// <param name="player">Whose tracks are listed.</param>
    public MusicTrackList(MusicPlayer player)
    {
        this.player = player;
        MaxHeight = 300;
        string? mood = null;
        foreach (MusicTrack track in player.Tracks)
        {
            if (track.Mood != mood)
            {
                mood = track.Mood;
                lines.Children.Add(new TextBlock { Text = mood, FontWeight = FontWeight.SemiBold, Margin = new Thickness(8, 8, 0, 2) });
            }

            Button button = MakeButton(track);
            buttons.Add(button);
            lines.Children.Add(button);
        }

        Content = lines;
    }

    /// <summary>One button per track, in the order of the player's list.</summary>
    public IReadOnlyList<Button> Buttons
    {
        get { return buttons; }
    }

    /// <summary>The look of an ordinary scroll area: without this line, Avalonia searches a look made for this class and finds none.</summary>
    protected override Type StyleKeyOverride
    {
        get { return typeof(ScrollViewer); }
    }

    /// <summary>Writes the track that plays in bold.</summary>
    public void ShowCurrent()
    {
        for (int i = 0; i < buttons.Count; i++)
        {
            buttons[i].FontWeight = player.Tracks[i] == player.Current ? FontWeight.Bold : FontWeight.Normal;
        }
    }

    /// <summary>
    /// Scrolls to the track that plays, once the list has been placed on the
    /// screen: just after the bubble opens, no button has a position yet.
    /// </summary>
    public void ScrollToCurrent()
    {
        Dispatcher.UIThread.Post(ScrollNow, DispatcherPriority.Loaded);
    }

    private void ScrollNow()
    {
        for (int i = 0; i < buttons.Count; i++)
        {
            if (player.Tracks[i] == player.Current)
            {
                buttons[i].BringIntoView();
            }
        }
    }

    private Button MakeButton(MusicTrack track)
    {
        TextBlock author = new TextBlock { Text = track.Author.Name, [!TextBlock.FontSizeProperty] = UiColours.Live(UiLetters.SmallSize), Opacity = 0.75, FontWeight = FontWeight.Normal };
        TextBlock length = new TextBlock { Text = MusicPanel.Words(track.Length), Opacity = 0.75, Margin = new Thickness(8, 0, 0, 0) };
        StackPanel names = new StackPanel();
        names.Children.Add(new TextBlock { Text = track.Title, TextTrimming = TextTrimming.CharacterEllipsis });
        names.Children.Add(author);
        Grid line = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        Grid.SetColumn(length, 1);
        line.Children.Add(names);
        line.Children.Add(length);
        Button button = new Button
        {
            Content = line,
            Padding = new Thickness(8, 4),
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Stretch,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),  // a list, not a column of boxes
        };
        AutomationProperties.SetName(button, "Play " + track.Title + " by " + track.Author.Name);
        ToolTip.SetTip(button, track.Title);  // a long title may be cut
        button.Click += (sender, e) => player.PlayTrack(track);
        return button;
    }
}
