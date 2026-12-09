// MainWindowHistoryPanel.cs (subset 3.3 Interface)
//
// WHAT: another part of the MainWindow class ("partial class"): showing
// and hiding the history panel under the map (0.46.0, HistoryPanel.cs),
// with View > "Show the history text", the "History text" button beside
// the date list, the F4 key, or the panel's own "×". The panel starts
// hidden (the project owner's choice: "toggled off by default").
//
// WHY THE MAP AND THE PANEL SHARE THE HEIGHT: the owner asked for the
// panel under the map, "fifty fifty of the screen with the map". The map
// and the panel are two rows of one grid, both "*" (an equal share), with
// a splitter between them; a height dragged with the splitter is kept
// when the panel is hidden and shown again.
//
// Typing in the panel goes into the map before it is saved or dropped
// (SaveAllTypedText), like typing in the Characters window.

using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using AvaloniaEdit.Editing;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The history panel under the map (see the file header).</summary>
public sealed partial class MainWindow
{
    // The heights of the map's row and the panel's row while the panel was
    // last shown (an equal share at first).
    private GridLength mapRowHeight = new GridLength(1, GridUnitType.Star);
    private GridLength historyRowHeight = new GridLength(1, GridUnitType.Star);
    private bool historyPanelConnected;

    /// <summary>True while the history panel is shown under the map.</summary>
    public bool HistoryPanelShown => HistoryPane.IsVisible;

    /// <summary>Shows or hides the history panel under the map.</summary>
    /// <param name="show">True to show it.</param>
    public void ShowHistoryPanel(bool show)
    {
        if (!historyPanelConnected)
        {
            historyPanelConnected = true;
            HistoryPane.CloseRequested += (sender, e) => ShowHistoryPanel(false);
        }

        if (show == HistoryPane.IsVisible)
        {
            UpdateHistoryPanelTicks();
            return;
        }

        RowDefinitions rows = MapAndHistory.RowDefinitions;
        if (show)
        {
            rows[0].Height = mapRowHeight;
            rows[2].Height = historyRowHeight;
        }
        else
        {
            HistoryPane.SaveTypedText();  // the typing is part of the map before the panel goes
            mapRowHeight = rows[0].Height;
            historyRowHeight = rows[2].Height;
            rows[0].Height = new GridLength(1, GridUnitType.Star);
            rows[2].Height = GridLength.Auto;
        }

        HistoryPane.IsVisible = show;
        HistorySplitter.IsVisible = show;
        UpdateHistoryPanelTicks();
        if (show && !HistoryPane.ShowsAllDates)
        {
            // Ready to type, once the panel is laid out (before that it cannot take the focus).
            Dispatcher.UIThread.Post(() => HistoryPane.Box.Editor.TextArea.Focus(), DispatcherPriority.Loaded);
        }
    }

    /// <summary>Hands the typing of every place that holds some (the history panel, the Characters and Lineages windows) to the map.</summary>
    public void SaveAllTypedText()
    {
        HistoryPane.SaveTypedText();
        ToolWindows.SaveTypedText(this);
    }

    /// <summary>True when keys pressed in this element are typing (a text box, a list, or the history text), so they must not pick tools or map modes.</summary>
    /// <param name="source">The element the key was pressed in.</param>
    /// <returns>True for typing.</returns>
    public static bool IsTypingIn(object? source)
    {
        return IsWritingIn(source) || source is ComboBox || source is ComboBoxItem;
    }

    /// <summary>True when keys pressed in this element write text: a text box, or the history text (AvaloniaEdit's TextArea).</summary>
    /// <param name="source">The element the key was pressed in.</param>
    /// <returns>True for a place where text is written.</returns>
    public static bool IsWritingIn(object? source)
    {
        return source is TextBox || source is TextArea;
    }

    private void OnHistoryPanelMenuClick(object? sender, RoutedEventArgs e)
    {
        ShowHistoryPanel(!HistoryPane.IsVisible);
    }

    private void OnHistoryPanelButtonClick(object? sender, RoutedEventArgs e)
    {
        ShowHistoryPanel(!HistoryPane.IsVisible);
    }

    // F4 shows or hides the panel (called by OnKeyDown, MainWindowShortcuts.cs; also while typing in it).
    private bool TryHistoryPanelKey(KeyEventArgs e)
    {
        if (e.Key != Key.F4 || e.KeyModifiers != KeyModifiers.None)
        {
            return false;
        }

        ShowHistoryPanel(!HistoryPane.IsVisible);
        return true;
    }

    // The View menu's tick and the button follow the panel.
    private void UpdateHistoryPanelTicks()
    {
        HistoryPanelMenuCheck.IsChecked = HistoryPane.IsVisible;
        HistoryPanelButton.IsChecked = HistoryPane.IsVisible;
    }
}
