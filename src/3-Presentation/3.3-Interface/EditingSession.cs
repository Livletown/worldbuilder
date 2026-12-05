// EditingSession.cs
//
// WHAT: everything needed to edit one map in the window, connected
// together: the MapEditor (1.5), the tools of 3.2 (pen, selection, eraser,
// province mover, and since step 7b the River and City tools with the
// selected river or city), and the map view (3.1). It switches tools, runs undo and redo, and passes the
// tools' messages on to the window.
//
// WHY: the window's code-behind (MainWindow.axaml.cs) should only react to
// buttons. Keeping the wiring here means "open another map" is one line:
// throw the old session away, make a new one. It also makes the whole chain
// (click -> tool -> command -> redraw) testable without buttons.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.EditingTools;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The tools a user can pick in the toolbar.</summary>
public enum ToolChoice
{
    /// <summary>No editing: every button drags (pans) the view. Called "Move" before step 6b.</summary>
    Pan,

    /// <summary>The pen: draw lines.</summary>
    Draw,

    /// <summary>The selection tool: click provinces, merge them.</summary>
    Select,

    /// <summary>The eraser: click or drag over borders to erase them (step 6b).</summary>
    Erase,

    /// <summary>Drag a province to another place (step 6b).</summary>
    MoveProvince,

    /// <summary>The River tool: draw a river, or click one to select it (step 7b).</summary>
    River,

    /// <summary>The City tool: click to add a city, click or drag one to select or move it (step 7b).</summary>
    City,
}

/// <summary>One map being edited in a map view (see the file header).</summary>
public sealed class EditingSession
{
    private readonly MapView view;

    /// <summary>Shows the editor's map in the view and connects the tools to it.</summary>
    /// <param name="view">The map view.</param>
    /// <param name="editor">The map to edit.</param>
    public EditingSession(MapView view, MapEditor editor)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(editor);
        this.view = view;
        Editor = editor;
        Pen = new PenTool(view, editor);
        Selection = new SelectTool(view, editor);
        Eraser = new EraserTool(view, editor);
        Mover = new MoveProvinceTool(view, editor);
        Features = new FeatureSelection(editor);
        Rivers = new RiverTool(view, editor, Features);
        Cities = new CityTool(view, editor, Features);
        Rivers.StatusMessage += (sender, message) => StatusMessage?.Invoke(this, message);
        Cities.StatusMessage += (sender, message) => StatusMessage?.Invoke(this, message);
        Features.Changed += (sender, e) => view.RedrawOverlay();
        Editor.FeaturesChanged += OnFeaturesChanged;
        Pen.StatusMessage += (sender, message) => StatusMessage?.Invoke(this, message);
        Selection.StatusMessage += (sender, message) => StatusMessage?.Invoke(this, message);
        Eraser.StatusMessage += (sender, message) => StatusMessage?.Invoke(this, message);
        Mover.StatusMessage += (sender, message) => StatusMessage?.Invoke(this, message);
        Editor.Changed += OnMapChanged;
        view.Tool = null;
        view.ShowMap(editor.Map);
        view.ShowFeatures(editor.Features);
    }

    /// <summary>Raised with a short message for the status line.</summary>
    public event EventHandler<string>? StatusMessage;

    /// <summary>Raised after every change of the map (to update the Undo and Redo buttons).</summary>
    public event EventHandler? MapChanged;

    /// <summary>The map being edited.</summary>
    public MapEditor Editor { get; }

    /// <summary>The pen tool.</summary>
    public PenTool Pen { get; }

    /// <summary>The selection tool.</summary>
    public SelectTool Selection { get; }

    /// <summary>The eraser.</summary>
    public EraserTool Eraser { get; }

    /// <summary>The province-moving tool.</summary>
    public MoveProvinceTool Mover { get; }

    /// <summary>The selected river or city (step 7b).</summary>
    public FeatureSelection Features { get; }

    /// <summary>The River tool (step 7b).</summary>
    public RiverTool Rivers { get; }

    /// <summary>The City tool (step 7b).</summary>
    public CityTool Cities { get; }

    /// <summary>The tool in use.</summary>
    public ToolChoice CurrentTool { get; private set; } = ToolChoice.Pan;

    /// <summary>Puts a tool in the map view's hands.</summary>
    /// <param name="choice">The tool.</param>
    public void UseTool(ToolChoice choice)
    {
        CurrentTool = choice;
        // The selected river or city is only shown (and deletable) with the
        // River and City tools: leaving them unselects it.
        if (choice != ToolChoice.River && choice != ToolChoice.City)
        {
            Features.Select(null);
        }

        if (choice == ToolChoice.Draw)
        {
            view.Tool = Pen;
        }
        else if (choice == ToolChoice.Select)
        {
            view.Tool = Selection;
        }
        else if (choice == ToolChoice.Erase)
        {
            view.Tool = Eraser;
        }
        else if (choice == ToolChoice.MoveProvince)
        {
            view.Tool = Mover;
        }
        else if (choice == ToolChoice.River)
        {
            view.Tool = Rivers;
        }
        else if (choice == ToolChoice.City)
        {
            view.Tool = Cities;
        }
        else
        {
            view.Tool = null;
        }
    }

    /// <summary>
    /// Fits each selected province to its neighbours, where it is (closes
    /// thin gaps and overlaps). Each province is one undo step.
    /// </summary>
    public void FitSelected()
    {
        if (Selection.Selected.Count == 0)
        {
            StatusMessage?.Invoke(this, "Select a province first (Select tool), then press Fit selected.");
            return;
        }

        foreach (string provinceId in new List<string>(Selection.Selected))
        {
            if (Editor.Map.HasProvince(provinceId))
            {
                Mover.FitProvince(provinceId);
            }
        }
    }

    /// <summary>Undoes the last change and says so in the status line.</summary>
    public void Undo()
    {
        string? name = Editor.Undo();
        StatusMessage?.Invoke(this, name == null ? "Nothing to undo." : "Undone: " + name + ".");
    }

    /// <summary>Redoes the last undone change and says so in the status line.</summary>
    public void Redo()
    {
        string? name = Editor.Redo();
        StatusMessage?.Invoke(this, name == null ? "Nothing to redo." : "Redone: " + name + ".");
    }

    /// <summary>Stops listening to the editor (call before throwing the session away).</summary>
    public void Close()
    {
        view.Tool = null;
        Editor.Changed -= OnMapChanged;
        Editor.FeaturesChanged -= OnFeaturesChanged;
        Selection.Detach();
        Features.Detach();
    }

    /// <summary>The pen's snap distance at the current zoom, in map units (river commands need it).</summary>
    public double SnapDistance
    {
        get { return ToolSettings.SnapPixels / view.Viewport.Scale; }
    }

    /// <summary>Deletes the selected river or city, if any (Delete key or the panel's button).</summary>
    public void DeleteSelectedFeature()
    {
        string? id = Features.SelectedId;
        if (id == null)
        {
            return;
        }

        CommandResult result;
        string? leftWater = null;
        try
        {
            if (Features.SelectedRiver != null)
            {
                DeleteRiverCommand command = new DeleteRiverCommand(id);
                result = Editor.Execute(command);
                leftWater = command.LeftWater;
            }
            else
            {
                result = Editor.Execute(new DeleteCityCommand(id));
            }
        }
        catch (Exception problem)
        {
            // A hidden fault must not close the app: the editor has put the map back.
            StatusMessage?.Invoke(this, "Not deleted, because of an internal error: " + problem.Message);
            return;
        }

        string message = result.WasDone ? "Deleted." : "Not deleted: " + result.RefusalReason;
        if (leftWater != null)
        {
            message += " The water channel stays: " + leftWater;
        }

        StatusMessage?.Invoke(this, message);
    }

    // Rivers and cities changed (command, undo, redo): redraw them.
    private void OnFeaturesChanged(object? sender, EventArgs e)
    {
        view.ShowFeatures(Editor.Features);
    }

    // Every change (command, undo, redo) is redrawn here, and only here.
    private void OnMapChanged(object? sender, ProvinceChanges changes)
    {
        view.ApplyChanges(changes);
        MapChanged?.Invoke(this, EventArgs.Empty);
    }
}
