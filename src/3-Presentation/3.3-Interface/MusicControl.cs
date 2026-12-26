// MusicControl.cs (subset 3.3 Interface)
//
// WHAT: the music player in the main window: a play/pause button, and a
// "Music" button that opens the whole player (MusicPanel.cs) in a bubble.
//
// WHY TWO BUTTONS: silence must be one click away, without opening
// anything; the rest is used now and then.
//
// WHY SELF-CONTAINED: it needs only its Player, so it can be placed
// anywhere in the window. Without a player (tests, design tools) it hides.

using System.Threading.Tasks;
using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Layout;
using Worldbuilder.Presentation.Music;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The buttons of the ambient music player (see the file header).</summary>
public sealed class MusicControl : UserControl
{
    // Not reachable with Tab, like the buttons of the history panel: the
    // keyboard stays on the map, where Space and the letters have a use.
    private readonly Button playButton = new Button { Focusable = false, Padding = new Thickness(6, 3) };
    private readonly Button openButton = new Button { Focusable = false, Padding = new Thickness(6, 3) };
    private readonly Flyout bubble = new Flyout { Placement = PlacementMode.BottomEdgeAlignedRight };
    private MusicPlayer? player;
    private MusicPanel? panel;

    /// <summary>Creates the buttons, hidden until there is a <see cref="Player"/>.</summary>
    public MusicControl()
    {
        StackPanel openContent = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 5 };
        openContent.Children.Add(MusicIcons.Make(MusicIcons.Notes));
        openContent.Children.Add(new TextBlock { Text = "Music" });
        openButton.Content = openContent;
        openButton.Flyout = bubble;
        playButton.Click += (sender, e) => player?.PlayOrPause();

        // The clock of the panel runs only while it can be seen.
        bubble.Opened += (sender, e) => panel?.StartFollowing();
        bubble.Closed += (sender, e) => panel?.StopFollowing();

        StackPanel row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 2 };
        row.Children.Add(playButton);
        row.Children.Add(openButton);
        Content = row;
        VerticalAlignment = VerticalAlignment.Center;
        IsVisible = false;
    }

    /// <summary>The player these buttons drive; null hides them.</summary>
    public MusicPlayer? Player
    {
        get
        {
            return player;
        }

        set
        {
            if (player != null)
            {
                player.Changed -= ShowState;
            }

            player = value;
            panel = value == null ? null : new MusicPanel(value, ShowCredits, bubble.Hide);
            bubble.Content = panel;
            IsVisible = value != null;
            if (value != null)
            {
                value.Changed += ShowState;
                ShowState();
            }
        }
    }

    /// <summary>The whole player, for tests; null without a <see cref="Player"/>.</summary>
    internal MusicPanel? Panel
    {
        get { return panel; }
    }

    /// <summary>The play/pause button, for tests.</summary>
    internal Button PlayButton
    {
        get { return playButton; }
    }

    /// <summary>The button that opens the player, for tests.</summary>
    internal Button OpenButton
    {
        get { return openButton; }
    }

    /// <summary>Shows who made the music and its licence, which asks for it (also in the Help menu).</summary>
    /// <param name="owner">The window it belongs to.</param>
    /// <returns>A task that ends when the window of the credits is closed.</returns>
    public static Task ShowCreditsAsync(Window owner)
    {
        return ChoiceDialog.AskAsync(owner, "Music credits", MusicTracks.CreditsText, "Close");
    }

    private void ShowCredits()
    {
        bubble.Hide();
        if (TopLevel.GetTopLevel(this) is Window owner)
        {
            _ = ShowCreditsAsync(owner);  // nobody waits for the credits to be read
        }
    }

    private void ShowState()
    {
        if (player == null)
        {
            return;
        }

        string action = player.IsPlaying ? "Pause the music" : "Play music";
        playButton.Content = MusicIcons.Make(player.IsPlaying ? MusicIcons.Pause : MusicIcons.Play);
        AutomationProperties.SetName(playButton, action);  // read aloud by screen readers
        ToolTip.SetTip(playButton, action);
        ToolTip.SetTip(openButton, player.Problem ?? player.Current.Title);
    }
}
