// MainWindowToolbar.cs (subset 3.3 Interface)
//
// WHAT: the second half of the MainWindow class ("partial class": one class
// written in several files): what the toolbar buttons and the keyboard
// shortcuts do.
//
// WHY A SEPARATE FILE: MainWindow.axaml.cs keeps start-up and the status
// line; this file keeps the reactions to buttons, so both stay short.
//
// Background image: it is shown only while the app runs, and NOT saved in
// the map file yet: whether it goes inside the file or beside it is an open
// choice of the design document (Alban decides). On loading, the image is
// placed over the part of the map in view, keeping its proportions.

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
using FantasyMap.Model.Geometry;
using FantasyMap.Model.MapDocument;

namespace FantasyMap.Presentation.Interface;

/// <summary>Toolbar and keyboard handling of the main window (see the file header).</summary>
public sealed partial class MainWindow
{
    /// <summary>The drawing area shown for a new empty map, in map units.</summary>
    public static readonly BoundingBox EmptyMapArea = new BoundingBox(0, 0, 1600, 1000);

    /// <summary>Replaces the map being edited by a new empty one (the old one is dropped, with its undo steps).</summary>
    public void StartEmptyMap()
    {
        StartSession(new MapEditor());
        MapArea.FitArea(EmptyMapArea);
        StatusText.Text = "New empty map. Pick Draw and draw closed shapes to make provinces.";
    }

    /// <summary>Shows a background image to trace over, placed over the part of the map in view.</summary>
    /// <param name="image">The image.</param>
    public void ShowBackgroundImage(Bitmap image)
    {
        ArgumentNullException.ThrowIfNull(image);
        BoundingBox visible = MapArea.Viewport.VisibleMapBox(MapArea.Bounds.Width, MapArea.Bounds.Height);
        double width = visible.MaxX - visible.MinX;
        double height = visible.MaxY - visible.MinY;

        if (!(width > 0) || !(height > 0) || !(image.Size.Width > 0) || !(image.Size.Height > 0))
        {
            MessageText.Text = "The image could not be placed (empty image or map view).";
            return;
        }

        // Fit inside the visible box, keeping the image's proportions.
        double scale = Math.Min(width / image.Size.Width, height / image.Size.Height);
        Rect area = new Rect(visible.MinX, visible.MinY, image.Size.Width * scale, image.Size.Height * scale);
        RemoveBackgroundImage();
        MapArea.Painter.BackgroundImage = image;
        MapArea.Painter.BackgroundImageArea = area;
        if (OpacitySlider.Value > 0.6)
        {
            // Make the map see-through at once, or the image stays hidden.
            OpacitySlider.Value = 0.5;
        }

        MapArea.RedrawMap();
        MessageText.Text = "Background image shown (not saved in the map file yet).";
    }

    private void StartSession(MapEditor editor)
    {
        session?.Close();
        session = new EditingSession(MapArea, editor);
        session.StatusMessage += (sender, message) => MessageText.Text = message;
        session.MapChanged += (sender, e) => UpdateButtons();
        session.Selection.SelectionChanged += (sender, e) => UpdateButtons();
        session.UseTool(SelectedTool());
        ApplyStyleChoice();
        UpdateButtons();
    }

    private ToolChoice SelectedTool()
    {
        if (DrawToolButton.IsChecked == true)
        {
            return ToolChoice.Draw;
        }

        return SelectToolButton.IsChecked == true ? ToolChoice.Select : ToolChoice.Move;
    }

    private void UpdateButtons()
    {
        UndoButton.IsEnabled = session != null && session.Editor.History.CanUndo;
        RedoButton.IsEnabled = session != null && session.Editor.History.CanRedo;
        MergeButton.IsEnabled = session != null && session.Selection.Selected.Count >= 2;
        string? undoName = session?.Editor.History.NextUndoName;
        string? redoName = session?.Editor.History.NextRedoName;
        UndoButton.Content = undoName == null ? "Undo" : "Undo " + undoName.ToLowerInvariant();
        RedoButton.Content = redoName == null ? "Redo" : "Redo " + redoName.ToLowerInvariant();
        RemoveImageButton.IsEnabled = MapArea.Painter.BackgroundImage != null;
    }

    private void OnNewMapClick(object? sender, RoutedEventArgs e)
    {
        StartEmptyMap();
        DrawToolButton.IsChecked = true;
        session?.UseTool(ToolChoice.Draw);
    }

    private async void OnDemoMapClick(object? sender, RoutedEventArgs e)
    {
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
            MessageText.Text = "Select: click a province; Shift-click to add more; then Merge selected.";
        }
        else
        {
            MessageText.Text = "Move: drag to move the map.";
        }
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

    private async void OnImageClick(object? sender, RoutedEventArgs e)
    {
        try
        {
            await PickBackgroundImageAsync();
        }
        catch (Exception problem)
        {
            // A damaged or unsupported image must not close the app.
            MessageText.Text = "The image could not be opened: " + problem.Message;
        }
    }

    private async Task PickBackgroundImageAsync()
    {
        FilePickerOpenOptions options = new FilePickerOpenOptions
        {
            Title = "Background image to trace over",
            AllowMultiple = false,
            FileTypeFilter = new List<FilePickerFileType> { FilePickerFileTypes.ImageAll },
        };
        IReadOnlyList<IStorageFile> files = await StorageProvider.OpenFilePickerAsync(options);
        if (files.Count == 0)
        {
            return;  // the user cancelled
        }

        using Stream stream = await files[0].OpenReadAsync();
        ShowBackgroundImage(new Bitmap(stream));
        UpdateButtons();
    }

    // Drops the background image and frees its memory (a bitmap holds
    // memory outside .NET's automatic clean-up until it is disposed).
    private void RemoveBackgroundImage()
    {
        if (MapArea.Painter.BackgroundImage is IDisposable old)
        {
            MapArea.Painter.BackgroundImage = null;
            old.Dispose();
        }

        MapArea.Painter.BackgroundImage = null;
    }

    private void OnRemoveImageClick(object? sender, RoutedEventArgs e)
    {
        RemoveBackgroundImage();
        MapArea.RedrawMap();
        UpdateButtons();
        MessageText.Text = "Background image removed.";
    }

    private void OnOpacityChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.Property == RangeBase.ValueProperty)
        {
            MapArea.Painter.FillOpacity = OpacitySlider.Value;
            MapArea.RedrawMap();
        }
    }

    // Escape: clear the selection. Undo: Ctrl+Z (Cmd+Z on Mac).
    // Redo: Ctrl+Y, or Ctrl+Shift+Z (Cmd+Shift+Z on Mac).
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
        if (!command || session == null)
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
