// MainWindowToolbar.cs (subset 3.3 Interface)
//
// WHAT: the second half of the MainWindow class ("partial class": one class
// written in several files): what the toolbar buttons and the keyboard
// shortcuts do.
//
// WHY A SEPARATE FILE: MainWindow.axaml.cs keeps start-up and the status
// line; this file keeps the reactions to buttons, so both stay short.
//
// The background image buttons are in MainWindowBackground.cs; Open,
// Save and autosave in MainWindowFiles.cs.

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Toolbar and keyboard handling of the main window (see the file header).</summary>
public sealed partial class MainWindow
{
    /// <summary>The drawing area shown for a new empty map, in map units.</summary>
    public static readonly BoundingBox EmptyMapArea = new BoundingBox(0, 0, 1600, 1000);

    /// <summary>
    /// Replaces the map being edited by a new empty one (the old one is dropped,
    /// with its undo steps, without asking: the buttons ask first).
    /// </summary>
    public void StartEmptyMap()
    {
        StartSession(new MapEditor(), null);
        MapArea.FitArea(EmptyMapArea);
        StatusText.Text = "New empty map. Pick Draw and draw closed shapes to make provinces.";
    }

    // Starts editing a map: a new session, its background image (or none),
    // and "no unsaved changes, no file yet" (the caller sets the file).
    private void StartSession(MapEditor editor, byte[]? imageBytes)
    {
        session?.Close();
        session = new EditingSession(MapArea, editor);
        session.StatusMessage += (sender, message) => MessageText.Text = message;
        session.MapChanged += (sender, e) => UpdateButtons();
        editor.BackgroundChanged += (sender, e) => UpdateButtons();
        // The bytes are kept only when they really are a picture: a map file
        // from someone else could name any file in its folder, and keeping
        // non-image bytes would copy that file on the next save.
        Bitmap? picture = MakePicture(imageBytes);
        backgroundBytes = picture == null ? null : imageBytes;
        ShowPicture(editor.Background, picture);
        ForgetFile();
        session.Selection.SelectionChanged += (sender, e) => UpdateButtons();
        session.UseTool(SelectedTool());
        session.Mover.FitToNeighbours = FitCheckBox.IsChecked == true;
        ApplyStyleChoice();
        ConnectAttributes(editor);
        ConnectDates(editor);
        ConnectFeatures();
        ConnectCustomStyles(editor);
        UpdateButtons();
    }

    private ToolChoice SelectedTool()
    {
        if (DrawToolButton.IsChecked == true)
        {
            return ToolChoice.Draw;
        }

        if (SelectToolButton.IsChecked == true)
        {
            return ToolChoice.Select;
        }

        if (EraseToolButton.IsChecked == true)
        {
            return ToolChoice.Erase;
        }

        if (RiverToolButton.IsChecked == true)
        {
            return ToolChoice.River;
        }

        if (CityToolButton.IsChecked == true)
        {
            return ToolChoice.City;
        }

        return MoveProvinceToolButton.IsChecked == true ? ToolChoice.MoveProvince : ToolChoice.Pan;
    }

    private void UpdateButtons()
    {
        UndoButton.IsEnabled = session != null && session.Editor.History.CanUndo;
        RedoButton.IsEnabled = session != null && session.Editor.History.CanRedo;
        MergeButton.IsEnabled = session != null && session.Selection.Selected.Count >= 2;
        FitButton.IsEnabled = session != null && session.Selection.Selected.Count >= 1;
        string? undoName = session?.Editor.History.NextUndoName;
        string? redoName = session?.Editor.History.NextRedoName;
        UndoButton.Content = undoName == null ? "Undo" : "Undo " + undoName.ToLowerInvariant();
        RedoButton.Content = redoName == null ? "Redo" : "Redo " + redoName.ToLowerInvariant();
        RemoveImageButton.IsEnabled = MapArea.Painter.BackgroundImage != null;
        SaveButton.IsEnabled = files != null && session != null;
        SaveAsButton.IsEnabled = files != null && session != null;
        OpenButton.IsEnabled = files != null;
        UpdateTitle();
    }

    private async void OnNewMapClick(object? sender, RoutedEventArgs e)
    {
        if (!await ConfirmDropChangesAsync())
        {
            return;
        }

        StartEmptyMap();
        DrawToolButton.IsChecked = true;
        session?.UseTool(ToolChoice.Draw);
    }

    private async void OnDemoMapClick(object? sender, RoutedEventArgs e)
    {
        if (!await ConfirmDropChangesAsync())
        {
            return;
        }

        StatusText.Text = "Preparing the demo map...";
        DemoMapShown = ShowDemoMapAsync();
        await DemoMapShown;
    }

    private void OnToolClick(object? sender, RoutedEventArgs e)
    {
        ToolChoice choice = SelectedTool();
        session?.UseTool(choice);
        if (choice == ToolChoice.Draw)
        {
            MessageText.Text = "Draw: hold the left button and draw. A dot or ring shows where the line joins the map.";
        }
        else if (choice == ToolChoice.Select)
        {
            MessageText.Text = "Select: click a province; Shift-click to add more; then Merge selected or Fit selected.";
        }
        else if (choice == ToolChoice.Erase)
        {
            MessageText.Text = "Erase: click a border, or drag over several. Orange lines belong to no province yet.";
        }
        else if (choice == ToolChoice.MoveProvince)
        {
            MessageText.Text = "Move province: drag a province. With Fit to neighbours, it closes thin gaps against them.";
        }
        else if (choice == ToolChoice.River)
        {
            MessageText.Text = "River: draw a river with the left button (effects in the river row); click a river to select it.";
        }
        else if (choice == ToolChoice.City)
        {
            MessageText.Text = "City: click to add a city; click or drag a city to select or move it. Delete removes the selected one.";
        }
        else
        {
            MessageText.Text = "Pan: drag to move the view.";
        }
    }

    private void OnFitCheckClick(object? sender, RoutedEventArgs e)
    {
        if (session != null)
        {
            session.Mover.FitToNeighbours = FitCheckBox.IsChecked == true;
        }
    }

    private void OnFitSelectedClick(object? sender, RoutedEventArgs e)
    {
        session?.FitSelected();
    }

    private void OnMergeClick(object? sender, RoutedEventArgs e)
    {
        session?.Selection.MergeSelected();
    }

    private void OnUndoClick(object? sender, RoutedEventArgs e)
    {
        session?.Undo();
    }

    private void OnRedoClick(object? sender, RoutedEventArgs e)
    {
        session?.Redo();
    }

    private void OnOpacityChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == RangeBase.ValueProperty)
        {
            MapArea.Painter.FillOpacity = OpacitySlider.Value;
            MapArea.RedrawMap();
        }
    }

    // Escape: clear the selection. Delete: delete the selected river or city.
    // 1 to 9 and 0: map modes (MainWindowMapModes.cs).
    // Page Up / Page Down: previous / next date (MainWindowDates.cs).
    // Undo: Ctrl+Z (Cmd+Z on Mac).
    // Redo: Ctrl+Y, or Ctrl+Shift+Z (Cmd+Shift+Z on Mac).
    // Open: Ctrl+O. Save: Ctrl+S. Save as: Ctrl+Shift+S (Cmd on Mac).
    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && session != null)
        {
            // Escape: the pen drops its stroke (the map view handles that);
            // here, the selection is cleared.
            session.Selection.ClearSelection();
            return;
        }

        bool command = (e.KeyModifiers & (KeyModifiers.Control | KeyModifiers.Meta)) != 0;
        bool shift = (e.KeyModifiers & KeyModifiers.Shift) != 0;
        if (!command)
        {
            // Delete (or Backspace, the Mac's delete key): removes the
            // selected river or city, unless the key is typing in a box.
            bool featureTool = session != null && (session.CurrentTool == ToolChoice.River || session.CurrentTool == ToolChoice.City);
            if ((e.Key == Key.Delete || e.Key == Key.Back) && featureTool && e.Source is not TextBox)
            {
                session!.DeleteSelectedFeature();
                e.Handled = true;
            }
            else if (TryMapModeKey(e) || TryDateKey(e))
            {
                e.Handled = true;
            }

            return;
        }

        if (e.Key == Key.O || e.Key == Key.S)
        {
            e.Handled = true;
            RunFileShortcut(e.Key == Key.O, shift);
            return;
        }

        if (session == null)
        {
            return;
        }

        if (e.Key == Key.Z && !shift)
        {
            session.Undo();
            e.Handled = true;
        }
        else if (e.Key == Key.Y || (e.Key == Key.Z && shift))
        {
            session.Redo();
            e.Handled = true;
        }
    }
}
