// EditingSession.cs
//
// WHAT: everything needed to edit one map in the window, connected
// together: the MapEditor (1.5), the tools of 3.2 (pen, selection, eraser,
// province mover), and the map view (3.1). It switches tools, runs undo and redo, and passes the
// tools' messages on to the window.
//
// WHY: the window's code-behind (MainWindow.axaml.cs) should only react to
// buttons. Keeping the wiring here means "open another map" is one line:
// throw the old session away, make a new one. It also makes the whole chain
// (click -> tool -> command -> redraw) testable without buttons.

using System;
using System.Collections.Generic;
using FantasyMap.Model.Geometry;
using FantasyMap.Model.MapDocument;
using FantasyMap.Presentation.EditingTools;
using FantasyMap.Presentation.Rendering;

namespace FantasyMap.Presentation.Interface;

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
        Pen.StatusMessage += (sender, message) => StatusMessage?.Invoke(this, message);
        Selection.StatusMessage += (sender, message) => StatusMessage?.Invoke(this, message);
        Eraser.StatusMessage += (sender, message) => StatusMessage?.Invoke(this, message);
        Mover.StatusMessage += (sender, message) => StatusMessage?.Invoke(this, message);
        Editor.Changed += OnMapChanged;
        view.Tool = null;
        view.ShowMap(editor.Map);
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

    /// <summary>The tool in use.</summary>
    public ToolChoice CurrentTool { get; private set; } = ToolChoice.Pan;

    /// <summary>Puts a tool in the map view's hands.</summary>
    /// <param name="choice">The tool.</param>
    public void UseTool(ToolChoice choice)
    {
        CurrentTool = choice;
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
        Selection.Detach();
    }

    // Every change (command, undo, redo) is redrawn here, and only here.
    private void OnMapChanged(object? sender, ProvinceChanges changes)
    {
        view.ApplyChanges(changes);
        MapChanged?.Invoke(this, EventArgs.Empty);
    }
}
