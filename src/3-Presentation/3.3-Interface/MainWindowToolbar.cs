// MainWindowToolbar.cs (subset 3.3 Interface)
//
// WHAT: another part of the MainWindow class ("partial class": one class
// written in several files): what the toolbar buttons do.
//
// WHY A SEPARATE FILE: MainWindow.axaml.cs keeps start-up and the status
// line; this file keeps the reactions to buttons, so both stay short.
//
// The background image buttons are in MainWindowBackground.cs; Open,
// Save and autosave in MainWindowFiles.cs; the keyboard shortcuts in
// MainWindowShortcuts.cs; the Paint tool's value row in MainWindowPaint.cs.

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
        ApplyToolOptions();
        ConnectPaint(editor);
        ApplyStyleChoice();
        ConnectAttributes(editor);
        ConnectDates(editor);
        ConnectFeatures();
        ConnectCustomStyles(editor);
        ConnectSplit();
        UpdateButtons();
    }

    private ToolChoice SelectedTool()
    {
        if (DrawToolButton.IsChecked == true)
        {
            return ToolChoice.Draw;
        }

        if (StraightToolButton.IsChecked == true)
        {
            return ToolChoice.DrawStraight;
        }

        if (SelectToolButton.IsChecked == true)
        {
            return ToolChoice.Select;
        }

        if (EraseToolButton.IsChecked == true)
        {
            return ToolChoice.Erase;
        }

        if (PaintToolButton.IsChecked == true)
        {
            return ToolChoice.Paint;
        }

        if (TransformToolButton.IsChecked == true)
        {
            return ToolChoice.Transform;
        }

        if (RiverToolButton.IsChecked == true)
        {
            return ToolChoice.River;
        }

        if (CityToolButton.IsChecked == true)
        {
            return ToolChoice.City;
        }

        if (SplitToolButton.IsChecked == true)
        {
            return ToolChoice.Split;
        }

        if (ShapeToolButton.IsChecked == true)
        {
            return ToolChoice.Shape;
        }

        return ToolChoice.Pan;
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
        ExportButton.IsEnabled = exporter != null && session != null;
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
        SplitRow.IsVisible = choice == ToolChoice.Split;
        if (choice == ToolChoice.Draw)
        {
            MessageText.Text = "Draw: hold the left button and draw. A dot or ring shows where the line joins the map.";
        }
        else if (choice == ToolChoice.DrawStraight)
        {
            MessageText.Text = "Draw straight: click nodes; click the last node again (or Enter) to finish, the first one to close. The line style makes the border.";
        }
        else if (choice == ToolChoice.Select)
        {
            MessageText.Text = "Select / move: click a province (Shift: add); drag round provinces to select them; drag a SELECTED province to move the selection.";
        }
        else if (choice == ToolChoice.Paint)
        {
            MessageText.Text = "Paint: sweep over provinces to give them the value chosen in the Paint row (map mode shown). Shift-click picks up a value.";
        }
        else if (choice == ToolChoice.Transform)
        {
            MessageText.Text = "Scale and rotate: drag a corner square to resize the selection, the round handle to turn it (Shift: 15 degree steps).";
        }
        else if (choice == ToolChoice.Erase)
        {
            MessageText.Text = "Erase: click a border, or drag over several. Orange lines belong to no province yet.";
        }
        else if (choice == ToolChoice.River)
        {
            MessageText.Text = "River: draw a river with the left button (effects in the river row); click a river to select it.";
        }
        else if (choice == ToolChoice.Split)
        {
            MessageText.Text = "Split: click a province, set the row below, then Apply. Click inside it to pin a centre; Shift-click a pin removes it.";
        }
        else if (choice == ToolChoice.Shape)
        {
            MessageText.Text = "Edit shape: click a province; drag nodes (box-select several) or segments; double-click a segment adds a node; Delete removes nodes. Dashed orange = route.";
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
        ApplyToolOptions();
    }

    private void OnSelectOptionClick(object? sender, RoutedEventArgs e)
    {
        ApplyToolOptions();
    }

    // The tick boxes of the toolbar, given to the tools of the session.
    private void ApplyToolOptions()
    {
        if (session == null)
        {
            return;
        }

        session.Selection.FitToNeighbours = FitCheckBox.IsChecked == true;
        session.Transformer.FitToNeighbours = FitCheckBox.IsChecked == true;
        session.Selection.Lasso = LassoCheckBox.IsChecked == true;
        session.Transformer.RegenerateStyles = RegenerateCheckBox.IsChecked == true;
        if (session.ShapeEditor.EditRoutes != (RoutesCheckBox.IsChecked == true))
        {
            session.ShapeEditor.EditRoutes = RoutesCheckBox.IsChecked == true;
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
}
