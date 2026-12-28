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
using Worldbuilder.Presentation.EditingTools;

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
        StatusText.Text = EmptyMapHint;
    }

    // Shown until the map has its first province.
    private const string EmptyMapHint = "New map: draw closed shapes to make provinces.";

    // Starts editing a map: a new session, its background image (or none),
    // and "no unsaved changes, no file yet" (the caller sets the file; tests call it too).
    internal void StartSession(MapEditor editor, byte[]? imageBytes, IReadOnlyList<byte[]?>? otherImageBytes = null)
    {
        ToolWindows.CloseMapWindows(this);  // the open Characters, States... windows show the map that goes
        session?.Close();
        session = new EditingSession(MapArea, editor) { Names = names, Presets = presets };  // the app's name lists and presets (MainWindowNames.cs)
        session.StatusMessage += (sender, message) => MessageText.Text = message;
        session.MapChanged += (sender, e) =>
        {
            UpdateButtons();
            if (StatusText.Text == EmptyMapHint && editor.Map.ProvinceCount > 0)
            {
                StatusText.Text = "";  // the first province is there: the hint has done its work
            }
        };
        editor.BackgroundChanged += (sender, e) => OnBackgroundChanged(editor);
        // The bytes are kept only when they really are a picture: a map file
        // from someone else could name any file in its folder, and keeping
        // non-image bytes would copy that file on the next save.
        Bitmap? picture = MakePicture(imageBytes);
        backgroundBytes = picture == null ? null : imageBytes;
        KeepOtherImages(editor, otherImageBytes);
        ShowImage(true);  // a map always opens with its image shown
        ShowPicture(editor.Background, picture);
        ForgetFile();
        session.Selection.SelectionChanged += (sender, e) => UpdateButtons();
        if (SelectedTool() == ToolChoice.Cartography)
        {
            // This tool switches its layer on, which would change a map just opened.
            PickTool(ToolChoice.Select);
        }

        session.UseTool(SelectedTool());
        ApplyToolOptions();
        ConnectPaint(editor);
        ApplyNumberMode();
        ApplyStyleChoice();
        Legend.FlagOfState = session.FlagOfState;  // flags beside the states' lines (format 1.20)
        ShowFlags = true;  // a map always opens with its flags shown (MainWindowFlags.cs)
        ConnectRelations(session);  // before ConnectAttributes, which draws the first map mode (MainWindowRelations.cs)
        ConnectLevelClicks(session);  // MainWindowLevelClicks.cs
        ConnectAttributes(editor);
        ConnectLook(editor);
        ConnectViewMode(editor);  // MainWindowViewMode.cs
        ConnectStatePanel(session);  // MainWindowStatePanel.cs
        ConnectDates(editor);
        HistoryPane.Connect(editor);  // the history panel under the map (0.46.0)
        TimelinePane.Connect(editor);  // the timeline panel under it (0.47.0)
        ConnectFeatures();
        ConnectCustomStyles(editor);
        ConnectSplit();
        ConnectIslands();
        ConnectCartography(session);  // MainWindowCartography.cs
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

        if (IslandToolButton.IsChecked == true)
        {
            return ToolChoice.Island;
        }

        if (CartographyToolButton.IsChecked == true)
        {
            return ToolChoice.Cartography;
        }

        if (BackgroundToolButton.IsChecked == true)
        {
            return ToolChoice.Background;
        }

        return ToolChoice.Pan;
    }

    private void UpdateButtons()
    {
        UndoButton.IsEnabled = session != null && session.Editor.History.CanUndo;
        RedoButton.IsEnabled = session != null && session.Editor.History.CanRedo;
        MergeButton.IsEnabled = session != null && session.Selection.Selected.Count >= 2;
        FitButton.IsEnabled = session != null && session.Selection.Selected.Count >= 1;
        MergeSelectedButton.IsEnabled = MergeButton.IsEnabled;
        FitSelectedButton.IsEnabled = FitButton.IsEnabled;
        string? undoName = session?.Editor.History.NextUndoName;
        string? redoName = session?.Editor.History.NextRedoName;
        UndoQuickButton.IsEnabled = UndoButton.IsEnabled;
        RedoQuickButton.IsEnabled = RedoButton.IsEnabled;
        UndoButton.Header = undoName == null ? "_Undo" : "_Undo " + undoName.ToLowerInvariant();
        RedoButton.Header = redoName == null ? "_Redo" : "_Redo " + redoName.ToLowerInvariant();
        RemoveImageButton.IsEnabled = MapArea.Painter.BackgroundImage != null;
        AddImageButton.IsEnabled = session != null;
        UpdateImageList();
        ImageButton.IsEnabled = session != null;
        ImageMenuItem.IsEnabled = session != null;
        NewStyleMenuItem.IsEnabled = session != null;
        NewDateMenuItem.IsEnabled = session != null;
        foreach (MenuItem item in new[] { SelectAllMenuItem, SelectNoneMenuItem, CopyMenuItem, CutMenuItem, PasteMenuItem, DeleteMenuItem })
        {
            item.IsEnabled = session != null;
        }
        SaveButton.IsEnabled = files != null && session != null;
        SaveQuickButton.IsEnabled = SaveButton.IsEnabled;
        SaveAsButton.IsEnabled = files != null && session != null;
        ExportButton.IsEnabled = exporter != null && session != null;
        ExportSharedMenuItem.IsEnabled = files != null && session != null;
        ImportSharedMenuItem.IsEnabled = files != null && session != null;
        MakeStatesMenuItem.IsEnabled = session != null;
        GeneratePeopleMenuItem.IsEnabled = session != null;
        LinkPeopleMenuItem.IsEnabled = session != null;
        MergeTinyMenuItem.IsEnabled = session != null;
        OpenButton.IsEnabled = files != null;
        OpenQuickButton.IsEnabled = files != null;
        NewAttributeMenuItem.IsEnabled = session != null;
        LockForViewMode();  // MainWindowViewMode.cs: last, so it wins in view mode
        UpdateTitle();
    }

    private async void OnNewMapClick(object? sender, RoutedEventArgs e)
    {
        if (!await ConfirmDropChangesAsync())
        {
            return;
        }

        StartEmptyMap();
        PickTool(ToolChoice.Draw);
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
        if (InViewMode && !ToolAllowedInViewMode(choice))
        {
            // A key or the Tools menu asked for a tool that changes the map:
            // in view mode the Select tool is used instead (MainWindowViewMode.cs).
            choice = ToolChoice.Select;
            SelectToolButton.IsChecked = true;
        }

        session?.UseTool(choice);
        ShowToolControls(choice);
        UpdateStatePanel();  // the Cartography tool hides it
        MessageText.Text = ToolHelp.Find(choice).Hint;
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
        session.Eraser.Mode = EraserRectangleRadio.IsChecked == true ? EraserMode.Rectangle
            : EraserLassoRadio.IsChecked == true ? EraserMode.Lasso
            : EraserBrushRadio.IsChecked == true ? EraserMode.Brush
            : EraserMode.Lines;
        session.Eraser.BrushPixels = EraserBrushSlider.Value;
        session.Painter.BrushPixels = PaintBrushSlider.Value;
        if (session.ShapeEditor.EditRoutes != (RoutesCheckBox.IsChecked == true))
        {
            session.ShapeEditor.EditRoutes = RoutesCheckBox.IsChecked == true;
        }
    }

    private void OnFitSelectedClick(object? sender, RoutedEventArgs e)
    {
        session?.FitSelected();
    }

    // The Reshape tool's buttons (0.18.0).
    private void OnRestyleClick(object? sender, RoutedEventArgs e)
    {
        session?.RestyleShapeBorders();
    }

    // "Reset sketch" (Edit menu and the Reshape tool's bar).
    private void OnFreezeClick(object? sender, RoutedEventArgs e)
    {
        session?.FreezeRoutes();
    }

    private void OnAddNodesClick(object? sender, RoutedEventArgs e)
    {
        session?.ShapeEditor.InsertNodesInSelectedSegments();
    }

    private void OnDeleteNodesClick(object? sender, RoutedEventArgs e)
    {
        session?.ShapeEditor.DeleteSelectedNodes();
    }

    private void OnMergeClick(object? sender, RoutedEventArgs e)
    {
        if (session?.CurrentTool == ToolChoice.Cartography)
        {
            return;  // the selected provinces are not shown with that tool
        }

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
