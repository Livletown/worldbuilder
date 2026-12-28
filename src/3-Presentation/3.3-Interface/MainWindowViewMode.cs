// MainWindowViewMode.cs
//
// WHAT: another part of the MainWindow class ("partial class"): view mode
// on the screen (0.48.0, format 1.27), called "read-only map" on screen
// since the rework of the interface. File > "Read-only map"
// ticks it on or off; while it is on, a label shows at the
// top right (a click on it unticks it), the window's title says
// so, and (0.48.1, the project owner's wish: "I shouldn't see the
// different tools and the usual UI in view mode") the editing interface is
// HIDDEN: the toolbox, the tool controls bar, the Edit and Tools menus,
// the menu items that change the map, the Attributes tab,
// and the boxes to set values (the side panel shows the selection's values as
// lines to read, AttributePanelReading.cs). The Select tool is used, so a
// click on a province shows its values. Map modes, dates, the legend, the
// history text, the timeline and every window (characters, states,
// lineages, family tree...) still open, so everything can be looked at.
//
// WHY THE MAP EDITOR ALSO REFUSES: greying buttons out is for comfort
// only. The real guarantee is in the map editor (MapEditorViewMode.cs,
// subset 1.5), which refuses every change in view mode, so a button
// forgotten here (or added later) still cannot change the map: it only
// says "the map is read-only" in the status line.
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

    // File > View mode, and the "View mode" label at the top right.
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
            ? "Read-only: the map can be looked at but not changed. Save to keep it so for whoever opens the file."
            : "The map can be changed again.";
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
        UpdateStatePanel();  // with or without its two buttons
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
        HideEditingParts(on);
        foreach (ToggleButton tool in EditingToolButtons())
        {
            tool.IsEnabled = !on;
        }

        if (on && SelectedTool() != ToolChoice.Select)
        {
            // With the toolbox hidden, Select is the tool: a click on a
            // province shows its values (the right button still moves the view).
            PickTool(ToolChoice.Select);
        }

        LockForViewMode();
    }

    // Hides (in view mode) or shows again the parts of the window used only
    // to change the map. They are also greyed out (LockForViewMode). The
    // keyboard shortcuts (Ctrl+Z, Ctrl+V, Delete...) do not look at either:
    // what stops them is the map editor, which refuses every change.
    private void HideEditingParts(bool on)
    {
        Control[] editingParts =
        {
            ToolControlsBar, UndoRedoGroup, NewDateButton, EditMenu, ToolsMenu, AttributesTab, NamesCheck, SubstatesCheck, StateCardCheck, BordersGroup,
            ImportSharedMenuItem,                                                        // File menu
            StatePanelMenuItem, NamesMenuItem, SubstatesMenuItem, StateNamesMenuItem, BordersMenu, LookMenuItem, ModeOrderMenuItem, TagsMenuItem,  // View menu: the saved look
            NewAttributeMenuItem, NewStyleMenuItem, ImageMenuItem, MapDatesSeparator, NewDateMenuItem, ChangeDateMenuItem, DeleteDateMenuItem,  // Map menu
            WorldMakeSeparator, GeneratePeopleMenuItem, LinkPeopleMenuItem, MakeStatesMenuItem, NameListsMenuItem,                   // World menu
        };
        foreach (Control part in editingParts)
        {
            part.IsVisible = !on;
        }

        ShowSidePanels();  // the toolbox (MainWindowMenu.cs)
        if (on && DockTabs.SelectedItem == AttributesTab)
        {
            DockTabs.SelectedItem = SelectionTab;
        }
    }

    // The tools other than Select (0.48.1: Pan too, see ToolAllowedInViewMode).
    private ToggleButton[] EditingToolButtons()
    {
        return new ToggleButton[]
        {
            ShapeToolButton, TransformToolButton, DrawToolButton, StraightToolButton, EraseToolButton, SplitToolButton,
            PaintToolButton, RiverToolButton, CityToolButton, IslandToolButton, CartographyToolButton, BackgroundToolButton,
            PanToolButton,
        };
    }

    // True for the one tool of view mode: Select (a click shows a
    // province's values in the side panel). Pan is not needed (the right
    // button and the wheel move the view with any tool) and, with the
    // toolbox hidden, a reader could not see why clicks stopped selecting.
    // Used by OnToolClick (MainWindowToolbar.cs) for keys and the Tools menu.
    private static bool ToolAllowedInViewMode(ToolChoice tool)
    {
        return tool == ToolChoice.Select;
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
            FreezeMenuItem, NamesMenuItem, SubstatesMenuItem, StateNamesMenuItem, AllBordersMenuItem, FaintBordersMenuItem, ValueBordersMenuItem,
            LookMenuItem, ModeOrderMenuItem, TagsMenuItem,  // View menu: the look is saved with the map
            NewDateButton, MirrorLeftRightButton, MirrorUpDownButton, MirrorLeftRightMenuItem, MirrorUpDownMenuItem,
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
            ImportSharedMenuItem, UndoButton, RedoButton, CutMenuItem, PasteMenuItem, DeleteMenuItem, MergeButton, MergeTinyMenuItem, FitButton,
            NewDateMenuItem, ChangeDateMenuItem, DeleteDateMenuItem, NewStyleMenuItem, MakeStatesMenuItem, ImageMenuItem,
            NewAttributeMenuItem, UndoQuickButton, RedoQuickButton,
            ImageButton, RemoveImageButton, AddImageButton, NextImageButton,
            MergeSelectedButton, FitSelectedButton,
        };
        foreach (Control control in alsoGreyedElsewhere)
        {
            control.IsEnabled = false;
        }
    }
}
