// MainWindowViewMode.cs
//
// WHAT: another part of the MainWindow class ("partial class"): view mode
// on the screen (0.48.0, format 1.27). File > "View mode (no changes)"
// ticks it on or off; while it is on, a "View mode" label shows in the
// status bar (a click on it unticks view mode), the window's title says
// so, only the Select and Pan tools can be picked, and every menu item
// and button that changes the map is greyed out. Map modes, dates, the
// legend, the history text, the timeline and every window (characters,
// states, lineages, family tree...) still open, so everything can be
// looked at.
//
// WHY THE MAP EDITOR ALSO REFUSES: greying buttons out is for comfort
// only. The real guarantee is in the map editor (MapEditorViewMode.cs,
// subset 1.5), which refuses every change in view mode, so a button
// forgotten here (or added later) still cannot change the map: it only
// says "the map is in view mode" in the status line.
//
// WHY THE SELECT TOOL STAYS: clicking a province selects it, and the side
// panel then shows its name and values, its state and its history. That is
// how the map is "navigated". Dragging selected provinces is refused by the
// editor like any other change.

using System;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Presentation.Interface;

/// <summary>View mode on the screen (see the file header).</summary>
public sealed partial class MainWindow
{
    private MapEditor? viewModeEditor;

    /// <summary>True when the open map is in view mode (it can be looked at but not changed).</summary>
    public bool InViewMode
    {
        get { return session != null && session.Editor.ViewMode; }
    }

    // Called when a map is opened: the screen follows its view mode.
    private void ConnectViewMode(MapEditor editor)
    {
        if (viewModeEditor != null)
        {
            viewModeEditor.ViewModeChanged -= OnViewModeChanged;
            viewModeEditor.EditRefused -= OnEditRefused;
        }

        viewModeEditor = editor;
        editor.ViewModeChanged += OnViewModeChanged;
        editor.EditRefused += OnEditRefused;
        ShowViewMode();
    }

    // File > View mode, and the "View mode" label of the status bar.
    private void OnViewModeMenuClick(object? sender, RoutedEventArgs e)
    {
        if (session == null)
        {
            return;
        }

        // Typing still in the history panel and in the windows beside the
        // map goes in first, while the map can still take it (ticking view
        // mode on would refuse it).
        bool turningOn = !session.Editor.ViewMode;
        if (turningOn)
        {
            HistoryPane.SaveTypedText();
            ToolWindows.SaveTypedText(this);
        }

        session.Editor.SetViewMode(turningOn);
        MessageText.Text = session.Editor.ViewMode
            ? "View mode: the map can be looked at but not changed. Save to keep it so for whoever opens the file."
            : "View mode is off: the map can be changed again.";
    }

    private void OnViewModeChanged(object? sender, EventArgs e)
    {
        if (InViewMode)
        {
            // These two windows change the look at every click, so they
            // close rather than show changes that would all be refused.
            lookWindow?.Close();
            CloseModeOrderWindow();
        }

        ShowViewMode();
        UpdateButtons();  // the title shows the unsaved change; buttons greyed or not
        FillDates();      // the date buttons (MainWindowDates.cs)
    }

    // A change was refused because of view mode. The tool or window that
    // asked usually says so itself, right after; this covers those that
    // say nothing (the look, the background image).
    private void OnEditRefused(object? sender, EventArgs e)
    {
        MessageText.Text = "Not changed: " + MapEditor.ViewModeRefusal;
    }

    // Shows the view mode of the open map: the tick, the label, the tools.
    private void ShowViewMode()
    {
        bool on = InViewMode;
        ViewModeMenuCheck.IsChecked = on;
        ViewModeBadge.IsVisible = on;
        foreach (ToggleButton tool in EditingToolButtons())
        {
            tool.IsEnabled = !on;
        }

        if (on && !ToolAllowedInViewMode(SelectedTool()))
        {
            PickTool(ToolChoice.Select);
        }

        LockForViewMode();
    }

    // The tools that change the map (all but Select and Pan).
    private ToggleButton[] EditingToolButtons()
    {
        return new ToggleButton[]
        {
            ShapeToolButton, TransformToolButton, DrawToolButton, StraightToolButton, EraseToolButton, SplitToolButton,
            PaintToolButton, RiverToolButton, CityToolButton, IslandToolButton, BackgroundToolButton,
        };
    }

    // True for the tools that only look: Select (to see a province's
    // values in the side panel) and Pan.
    private static bool ToolAllowedInViewMode(ToolChoice tool)
    {
        return tool == ToolChoice.Select || tool == ToolChoice.Pan;
    }

    // Greys out every menu item and button that changes the map, while the
    // map is in view mode. Called last by UpdateButtons and FillDates.
    // RULE for a control added to "alsoGreyedElsewhere": UpdateButtons or
    // FillDates must set its IsEnabled every time, or it stays grey after
    // view mode ends (the window test checks a few of them).
    // Two lists: those that nothing else greys out are turned back on here
    // when view mode ends; the others are set as usual by UpdateButtons and
    // FillDates (a date button stays grey with no date shown, for example),
    // so here they are only turned off.
    private void LockForViewMode()
    {
        bool on = InViewMode;
        Control[] onlyGreyedHere =
        {
            FreezeMenuItem, NamesMenuItem, AllBordersMenuItem, FaintBordersMenuItem, ValueBordersMenuItem,
            LookMenuItem, ModeOrderMenuItem, TagsMenuItem,  // View menu: the look is saved with the map
            NewDateButton, MirrorLeftRightButton, MirrorUpDownButton,
        };
        foreach (Control control in onlyGreyedHere)
        {
            control.IsEnabled = !on;
        }

        if (!on)
        {
            return;
        }

        Control[] alsoGreyedElsewhere =
        {
            ImportSharedMenuItem, UndoButton, RedoButton, CutMenuItem, PasteMenuItem, DeleteMenuItem, MergeButton, FitButton,
            NewDateMenuItem, ChangeDateMenuItem, DeleteDateMenuItem, NewStyleMenuItem, MakeStatesMenuItem, ImageMenuItem,
            ChangeDateButton, DeleteDateButton,
            ImageButton, MoveImageButton, RemoveImageButton, AddImageButton, NextImageButton,
            MergeSelectedButton, FitSelectedButton,
        };
        foreach (Control control in alsoGreyedElsewhere)
        {
            control.IsEnabled = false;
        }
    }
}
