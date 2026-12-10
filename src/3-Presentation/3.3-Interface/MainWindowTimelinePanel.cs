// MainWindowTimelinePanel.cs (subset 3.3 Interface)
//
// WHAT: another part of the MainWindow class ("partial class"): showing
// and hiding the timeline panel under the map (0.47.0, TimelinePanel.cs),
// with View > "Show the timeline", the "Timeline" button beside the date
// list, the F5 key (the project owner's suggestion: "another panel (f5?)"),
// or the panel's own "×". The panel starts hidden, like the history panel.
//
// WHY ITS OWN GRID ROW: the timeline sits under the map AND the history
// panel (both in the grid "MapAndHistory"), so it can be shown with or
// without the history text. When shown, it takes a third of the height
// at first; a height dragged with its splitter is kept while it is hidden.

using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The timeline panel under the map (see the file header).</summary>
public sealed partial class MainWindow
{
    // The heights of the upper row (map and history) and the timeline's row while the timeline was last shown.
    private GridLength upperRowHeight = new GridLength(2, GridUnitType.Star);
    private GridLength timelineRowHeight = new GridLength(1, GridUnitType.Star);
    private bool timelinePanelConnected;

    /// <summary>True while the timeline panel is shown under the map.</summary>
    public bool TimelinePanelShown => TimelinePane.IsVisible;

    /// <summary>Shows or hides the timeline panel under the map.</summary>
    /// <param name="show">True to show it.</param>
    public void ShowTimelinePanel(bool show)
    {
        if (!timelinePanelConnected)
        {
            timelinePanelConnected = true;
            TimelinePane.CloseRequested += (sender, e) => ShowTimelinePanel(false);
        }

        if (show != TimelinePane.IsVisible)
        {
            RowDefinitions rows = MapHistoryAndTimeline.RowDefinitions;
            if (show)
            {
                rows[0].Height = upperRowHeight;
                rows[2].Height = timelineRowHeight;
            }
            else
            {
                upperRowHeight = rows[0].Height;
                timelineRowHeight = rows[2].Height;
                rows[0].Height = new GridLength(1, GridUnitType.Star);
                rows[2].Height = GridLength.Auto;
            }

            TimelinePane.IsVisible = show;
            TimelineSplitter.IsVisible = show;
        }

        TimelinePanelMenuCheck.IsChecked = TimelinePane.IsVisible;
        TimelinePanelButton.IsChecked = TimelinePane.IsVisible;
    }

    private void OnTimelinePanelMenuClick(object? sender, RoutedEventArgs e)
    {
        ShowTimelinePanel(!TimelinePane.IsVisible);
    }

    private void OnTimelinePanelButtonClick(object? sender, RoutedEventArgs e)
    {
        ShowTimelinePanel(!TimelinePane.IsVisible);
    }

    // F5 shows or hides the panel (called by OnKeyDown, MainWindowShortcuts.cs; also while typing).
    private bool TryTimelinePanelKey(KeyEventArgs e)
    {
        if (e.Key != Key.F5 || e.KeyModifiers != KeyModifiers.None)
        {
            return false;
        }

        ShowTimelinePanel(!TimelinePane.IsVisible);
        return true;
    }
}
