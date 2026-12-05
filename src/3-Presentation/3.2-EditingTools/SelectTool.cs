// SelectTool.cs
//
// WHAT: the selection tool: a click selects the province under the cursor
// (and only it); Shift-click (or Ctrl/Cmd-click) adds it to the selection
// or takes it out; a click outside every province, or Escape, clears the
// selection.
// MergeSelected turns the selection into one MergeProvincesCommand: the
// first province clicked keeps its ID and name.
//
// WHY: design document, step 4: "selection", and "merge two by selecting
// both". The selection is kept here, in the tool, not in the map: selecting
// is not a change of the map, so it is not a command and is not undone.
//
// After any change of the map (a command, undo, redo), provinces that no
// longer exist leave the selection.
//
// WHOLE GROUPS (step 7 part B, Alban's choice "nested groups plus
// selecting"): when the window shows a group level's map mode, it sets
// GroupOf; a click then selects every province of the clicked group at
// once (Shift-click adds or removes the whole group).

using System;
using System.Collections.Generic;
using Avalonia.Media;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.EditingTools;

/// <summary>The selection tool (see the file header).</summary>
public sealed class SelectTool : IMapTool
{
    /// <summary>Width of the outline round selected provinces, in pixels.</summary>
    public const double SelectionPixels = 3.0;

    private readonly MapView view;
    private readonly MapEditor editor;

    // Selected province IDs, in the order they were clicked.
    private readonly List<string> selected = new List<string>();

    /// <summary>Creates a selection tool for one map view and one editor.</summary>
    /// <param name="view">The view clicked in.</param>
    /// <param name="editor">The editor that receives the merge command.</param>
    public SelectTool(MapView view, MapEditor editor)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(editor);
        this.view = view;
        this.editor = editor;
        editor.Changed += OnMapChanged;
    }

    /// <summary>
    /// When set, a click selects a whole group: given a province's ID, it
    /// returns every province of the same group (or that province alone when
    /// it is in no group). Null: one province per click.
    /// </summary>
    public Func<string, IReadOnlyList<string>>? GroupOf { get; set; }

    /// <summary>Raised when the selection changes.</summary>
    public event EventHandler? SelectionChanged;

    /// <summary>Raised with a short message for the status line.</summary>
    public event EventHandler<string>? StatusMessage;

    /// <summary>The selected province IDs, in the order they were clicked.</summary>
    public IReadOnlyList<string> Selected
    {
        get { return selected; }
    }

    /// <inheritdoc/>
    public void Pressed(Position screen, bool extend)
    {
        string? under = editor.Map.FindProvinceAt(view.Viewport.ToMap(screen));
        if (!extend)
        {
            selected.Clear();
        }

        if (under != null)
        {
            // The clicked province first, so it is the one kept by a merge.
            List<string> clicked = new List<string> { under };
            if (GroupOf != null)
            {
                foreach (string member in GroupOf(under))
                {
                    if (member != under)
                    {
                        clicked.Add(member);
                    }
                }
            }

            // With Shift, a second click on a selected province (or group) takes it out.
            if (extend && selected.Contains(under))
            {
                selected.RemoveAll(clicked.Contains);
            }
            else
            {
                foreach (string provinceId in clicked)
                {
                    if (!selected.Contains(provinceId))
                    {
                        selected.Add(provinceId);
                    }
                }
            }
        }

        SelectionWasChanged();
    }

    /// <inheritdoc/>
    public void Moved(Position screen, bool buttonDown)
    {
        // Nothing: the selection only reacts to clicks.
    }

    /// <inheritdoc/>
    public void Released(Position screen)
    {
        // Nothing: the click was handled when the button went down.
    }

    /// <inheritdoc/>
    public void Cancel()
    {
        // Nothing to stop: a click is finished as soon as it happens. The
        // selection is kept, so switching to the pen and back keeps it.
    }

    /// <summary>Clears the selection (the window calls this on Escape).</summary>
    public void ClearSelection()
    {
        if (selected.Count > 0)
        {
            selected.Clear();
            SelectionWasChanged();
        }
    }

    /// <summary>
    /// Merges the selected provinces into the first one selected, as one
    /// undoable command. Needs at least two selected provinces.
    /// </summary>
    /// <returns>What happened (also sent as a status message).</returns>
    public CommandResult MergeSelected()
    {
        CommandResult result;
        if (selected.Count < 2)
        {
            result = CommandResult.Refused("Merge provinces", "Select at least two provinces (Shift-click to add one).");
        }
        else
        {
            string kept = selected[0];
            MergeProvincesCommand command = new MergeProvincesCommand(kept, selected.GetRange(1, selected.Count - 1));
            try
            {
                result = editor.Execute(command);
            }
            catch (Exception problem)
            {
                // Same as the pen: report, never close the app; the map is unchanged.
                result = CommandResult.Refused(command.Name, "internal error: " + problem.Message);
            }

            if (result.WasDone)
            {
                selected.Clear();
                selected.Add(kept);
                SelectionWasChanged();
            }
        }

        StatusMessage?.Invoke(this, result.WasDone ? "Provinces merged." : "Not merged: " + result.RefusalReason);
        return result;
    }

    /// <inheritdoc/>
    public void PaintOverlay(DrawingContext context, Viewport viewport)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(viewport);
        ProvinceShapes? shapes = view.Shapes;
        if (shapes == null)
        {
            return;
        }

        // The overlay is drawn in screen pixels; province shapes are in map
        // units, so they are drawn through the viewport's transform, with a
        // pen width divided by the zoom to stay 3 pixels wide.
        Pen pen = new Pen(new SolidColorBrush(ToolSettings.SelectionColour), SelectionPixels / viewport.Scale);
        int level = DetailLevels.LevelFor(viewport.Scale);
        Avalonia.Matrix toScreen = new Avalonia.Matrix(viewport.Scale, 0, 0, viewport.Scale, viewport.OffsetX, viewport.OffsetY);
        using (context.PushTransform(toScreen))
        {
            foreach (string provinceId in selected)
            {
                if (shapes.Has(provinceId))
                {
                    context.DrawGeometry(null, pen, shapes.GeometryAt(provinceId, level));
                }
            }
        }
    }

    /// <summary>Stops listening to the editor (call when the tool is thrown away).</summary>
    public void Detach()
    {
        editor.Changed -= OnMapChanged;
    }

    private void OnMapChanged(object? sender, ProvinceChanges changes)
    {
        int before = selected.Count;
        selected.RemoveAll(id => !editor.Map.HasProvince(id));
        if (selected.Count != before)
        {
            SelectionWasChanged();
        }
    }

    private void SelectionWasChanged()
    {
        view.RedrawOverlay();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }
}
