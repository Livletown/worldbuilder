// MainWindowLook.cs (subset 3.3 Interface)
//
// WHAT: another part of the MainWindow class ("partial class"): the map's
// look (0.19.0): names of regions written on the map, and which borders
// are drawn. In the View menu:
//   - "Show names on the map" (key K): names on or off;
//   - "Borders": every province border, faint province borders with strong
//     borders between values, or only borders between values;
//   - "Names and borders look...": the window with every setting (LookWindow.cs).
// The look belongs to the map (MapEditor.Look) and is saved with it (format
// 1.10, the project owner's choice of 6 December 2026); this file hands it
// to the painter whenever it changes, and keeps the menu's ticks right.
//
// WHY THE EDITOR HOLDS IT: so that opening a map shows it as it was saved,
// a change marks the map as unsaved, and the export uses the same look.

using System;
using Avalonia.Input;
using Avalonia.Interactivity;
using Worldbuilder.Model.Labels;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The map's look in the main window (see the file header).</summary>
public sealed partial class MainWindow
{
    // The editor whose look is followed (the open map's).
    private MapEditor? lookEditor;

    // The look window, while it is open.
    private LookWindow? lookWindow;

    /// <summary>Changes the open map's look (what the menu items and the look window do).</summary>
    /// <param name="look">The new look.</param>
    public void SetLook(MapLook look)
    {
        ArgumentNullException.ThrowIfNull(look);
        session?.Editor.SetLook(look);
    }

    // Called when a map is opened: the painter and the menu follow its look.
    private void ConnectLook(MapEditor editor)
    {
        if (lookEditor != null)
        {
            lookEditor.LookChanged -= OnLookChanged;
        }

        lookEditor = editor;
        editor.LookChanged += OnLookChanged;
        ShowLook();
    }

    private void OnLookChanged(object? sender, EventArgs e)
    {
        FollowModeOrder();  // the order of map modes is part of the look (format 1.21); first, so the look window lists the modes in the new order
        ShowLook();
    }

    // Gives the look to the painter, ticks the menu, and redraws.
    private void ShowLook()
    {
        MapLook look = session?.Editor.Look ?? MapLook.Default;
        MapArea.Painter.Look = look;
        NamesMenuCheck.IsChecked = look.ShowNames;
        AllBordersMenuCheck.IsChecked = look.Borders == BorderDisplay.AllProvinces;
        FaintBordersMenuCheck.IsChecked = look.Borders == BorderDisplay.FaintProvinces;
        ValueBordersMenuCheck.IsChecked = look.Borders == BorderDisplay.ValuesOnly;
        if (lookWindow != null && !lookWindow.Look.SameAs(look))
        {
            lookWindow.ShowLook(look);
        }

        ApplySubstates();  // their choices are part of the look; this redraws the map (MainWindowSubstates.cs)
    }

    // K shows or hides the names (called by OnKeyDown, MainWindowShortcuts.cs; not with Ctrl, Alt or Shift).
    private bool TryNamesKey(KeyEventArgs e)
    {
        if (e.Key != Key.K || e.KeyModifiers != KeyModifiers.None || session == null)
        {
            return false;
        }

        SetLook(session.Editor.Look with { ShowNames = !session.Editor.Look.ShowNames });
        return true;
    }

    private void OnNamesMenuClick(object? sender, RoutedEventArgs e)
    {
        if (session != null)
        {
            SetLook(session.Editor.Look with { ShowNames = !session.Editor.Look.ShowNames });
        }
    }

    private void OnBordersMenuClick(object? sender, RoutedEventArgs e)
    {
        if (session == null)
        {
            return;
        }

        BorderDisplay display = BorderDisplay.AllProvinces;
        if (ReferenceEquals(sender, FaintBordersMenuItem))
        {
            display = BorderDisplay.FaintProvinces;
        }
        else if (ReferenceEquals(sender, ValueBordersMenuItem))
        {
            display = BorderDisplay.ValuesOnly;
        }

        SetLook(session.Editor.Look with { Borders = display });
    }

    private void OnLookMenuClick(object? sender, RoutedEventArgs e)
    {
        if (session == null)
        {
            return;
        }

        if (lookWindow != null)
        {
            lookWindow.Activate();
            return;
        }

        lookWindow = new LookWindow(session.Editor.Look, () => modes, SetLook);
        lookWindow.Closed += (closedSender, closedArgs) => lookWindow = null;
        lookWindow.Show(this);
    }
}
