// MainWindowModeOrder.cs (subset 3.3 Interface)
//
// WHAT: another part of the MainWindow class ("partial class"): the user's
// own order of the map modes (format 1.21): the View menu item "Order of
// map modes..." opens MapModeOrderWindow, and the "Map mode" list follows
// the order saved in the map's look (MapModeOrder.Apply, in FillMapModes).
//
// WHY: the project owner's request (7 December 2026), with the order kept
// in the map file (his choice), so it travels to friends with the map. The
// order is part of the look: changing it is not an undo step, like the
// rest of the look (MapEditorLook.cs), but it marks the map as changed.

using System;
using System.Collections.Generic;
using Avalonia.Interactivity;
using Worldbuilder.Model.Labels;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The user's order of the map modes in the main window (see the file header).</summary>
public sealed partial class MainWindow
{
    // The order the "Map mode" list was last built with (to rebuild it only when it changes).
    private IReadOnlyList<string> orderShown = MapLook.Default.ModeOrder;

    // The order window, while it is open.
    private MapModeOrderWindow? modeOrderWindow;

    /// <summary>Saves an order of the map modes in the open map (an empty list: the usual order).</summary>
    /// <param name="order">Mode keys (MapLook.ModeKey), first to last.</param>
    public void SetModeOrder(IReadOnlyList<string> order)
    {
        ArgumentNullException.ThrowIfNull(order);
        if (session != null)
        {
            session.Editor.SetLook(session.Editor.Look with { ModeOrder = new List<string>(order) });
        }
    }

    /// <summary>Opens the "Order of map modes" window (what the View menu item does).</summary>
    /// <returns>The window, or null when no map is open.</returns>
    public MapModeOrderWindow? OpenModeOrderWindow()
    {
        if (session == null)
        {
            return null;
        }

        if (modeOrderWindow != null)
        {
            modeOrderWindow.Activate();
            return modeOrderWindow;
        }

        modeOrderWindow = new MapModeOrderWindow(() => modes, AllModes, () => session?.Editor.Look.ModeOrder ?? MapLook.Default.ModeOrder, SetModeOrder);
        modeOrderWindow.Closed += (sender, e) => modeOrderWindow = null;
        modeOrderWindow.Show(this);
        return modeOrderWindow;
    }

    // Every map mode of the open map, with no tag filter and hidden attributes included.
    private IReadOnlyList<MapModeEntry> AllModes()
    {
        if (session == null)
        {
            return new List<MapModeEntry>();
        }

        return MapModeList.Build(session.Editor.Attributes, true, null, DeepestLevel, session.Editor.Characters);
    }

    // Called when another map is opened: the order window belonged to the previous one.
    private void CloseModeOrderWindow()
    {
        modeOrderWindow?.Close();
        modeOrderWindow = null;
    }

    private void OnModeOrderMenuClick(object? sender, RoutedEventArgs e)
    {
        OpenModeOrderWindow();
    }

    // The usual list put in the open map's order (called by FillMapModes).
    private List<MapModeEntry> InUserOrder(List<MapModeEntry> usual)
    {
        orderShown = session?.Editor.Look.ModeOrder ?? MapLook.Default.ModeOrder;
        return orderShown.Count == 0 ? usual : MapModeOrder.Apply(usual, orderShown);
    }

    // After a change of the look: the list is built again only when the order changed.
    private void FollowModeOrder()
    {
        IReadOnlyList<string> order = session?.Editor.Look.ModeOrder ?? MapLook.Default.ModeOrder;
        if (!ReferenceEquals(order, orderShown))
        {
            FillMapModes();
        }
    }
}
