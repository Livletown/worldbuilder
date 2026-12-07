// RiverTool.cs
//
// WHAT: the River tool (step 7b):
//   - hold the left button and draw: the stroke becomes a new river, with
//     the line style and roughness chosen for the pen (pick "River" for
//     meanders) and the effects ticked in the river row (magnet, split,
//     water channel, width);
//   - a click (no drawing) near a river selects it, so the side panel can
//     rename it, change its effects, edit its shape or delete it; a click
//     elsewhere selects nothing;
//   - the selected river has a small square handle halfway along it:
//     dragging it moves the river (December 2026, RiverToolMove.cs);
//   - "Stick to borders" (on by default, December 2026): the parts of the
//     stroke drawn along province borders or other rivers are put exactly
//     on them, through their nodes, and an end drawn near a coast or a
//     junction lands on it (RiverSticking.cs, subset 1.5). NOT for a river
//     with "Split" on: switching Split off after the map was opened again
//     erases every border lying exactly along the river (RiverShaper.cs),
//     so a split river stuck on existing borders would erase them too.
//
// WHY LIKE THE PEN: drawing a river should feel like drawing a border. The
// map changes only through one AddRiverCommand per stroke (subset 1.5).

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.TerrainStyles;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.EditingTools;

/// <summary>Draws and selects rivers (see the file header).</summary>
public sealed partial class RiverTool : IMapTool
{
    private readonly MapView view;
    private readonly MapEditor editor;
    private readonly FeatureSelection selection;

    // The stroke being drawn, in MAP units.
    private readonly List<Position> stroke = new List<Position>();
    private bool drawing;

    /// <summary>Creates the tool.</summary>
    /// <param name="view">The map view.</param>
    /// <param name="editor">The map's editor.</param>
    /// <param name="selection">The selected river or city, shared with the City tool and the panel.</param>
    public RiverTool(MapView view, MapEditor editor, FeatureSelection selection)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(editor);
        ArgumentNullException.ThrowIfNull(selection);
        this.view = view;
        this.editor = editor;
        this.selection = selection;
    }

    /// <summary>A message for the status line (why a river was refused, for example).</summary>
    public event EventHandler<string>? StatusMessage;

    /// <summary>The terrain style of new rivers, or null to keep strokes exactly.</summary>
    public TerrainStyle? Style { get; set; }

    /// <summary>The roughness of new rivers, from 0 to 1.</summary>
    public double Roughness { get; set; } = 0.5;

    /// <summary>The effects of new rivers (their channel width is set from <see cref="ChannelWidthPixels"/>).</summary>
    public RiverEffects Effects { get; set; } = RiverEffects.None;

    /// <summary>
    /// The channel width of new rivers, in screen pixels at the zoom of the
    /// moment they are drawn (the river keeps it in map units). Above 0.
    /// </summary>
    public double ChannelWidthPixels { get; set; } = 12;

    /// <summary>
    /// True (the default): parts of new rivers drawn along province borders
    /// or other rivers stick exactly to them (see the file header).
    /// </summary>
    public bool StickToBorders { get; set; } = true;

    /// <inheritdoc/>
    public void Pressed(Position screen, bool extend)
    {
        if (TryStartMove(screen))
        {
            return;
        }

        stroke.Clear();
        stroke.Add(view.Viewport.ToMap(screen));
        drawing = true;
        view.RedrawOverlay();
    }

    /// <inheritdoc/>
    public void Moved(Position screen, bool buttonDown)
    {
        if (moving && buttonDown)
        {
            DragMove(screen);
        }
        else if (drawing && buttonDown)
        {
            Position last = view.Viewport.ToScreen(stroke[stroke.Count - 1]);
            if (SegmentMath.Distance(last, screen) >= ToolSettings.StrokeStepPixels)
            {
                stroke.Add(view.Viewport.ToMap(screen));
                view.RedrawOverlay();
            }
        }
    }

    /// <inheritdoc/>
    public void Released(Position screen)
    {
        if (moving)
        {
            FinishMove(screen);
            return;
        }

        if (!drawing)
        {
            return;
        }

        drawing = false;
        Position end = view.Viewport.ToMap(screen);
        if (stroke[stroke.Count - 1] != end)
        {
            stroke.Add(end);
        }

        // As for the pen: a styled river's stroke is a guide, simplified more.
        double simplify = Style == null ? ToolSettings.SimplifyPixels : ToolSettings.GuideSimplifyPixels;
        List<Position> line = PenTool.PrepareLine(stroke, view.Viewport.Scale, simplify);
        stroke.Clear();
        view.RedrawOverlay();
        if (line.Count < 2)
        {
            // A click: select the river under it, or nothing.
            double pick = ToolSettings.PickFeaturePixels / view.Viewport.Scale;
            selection.Select(FeaturePicker.NearestRiver(editor.Features, end, pick));
            if (selection.SelectedRiver != null)
            {
                StatusMessage?.Invoke(this, selection.SelectedRiver.Name + " selected. Drag its square handle to move it; Edit shape (in the panel) moves its nodes; Delete erases it.");
            }

            return;
        }

        AddRiver(line);
    }

    /// <inheritdoc/>
    public void Cancel()
    {
        drawing = false;
        moving = false;
        moveOffset = new Position(0, 0);
        stroke.Clear();
        view.RedrawOverlay();
    }

    /// <inheritdoc/>
    public void PaintOverlay(DrawingContext context, Viewport viewport)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(viewport);
        FeaturePainter.DrawSelected(context, editor.Features, selection.SelectedId, viewport, ToolSettings.SelectionColour);
        PaintMove(context, viewport);
        Pen pen = new Pen(new SolidColorBrush(FeaturePainter.RiverColour), 2);
        for (int i = 0; i + 1 < stroke.Count; i++)
        {
            Position a = viewport.ToScreen(stroke[i]);
            Position b = viewport.ToScreen(stroke[i + 1]);
            context.DrawLine(pen, new Point(a.X, a.Y), new Point(b.X, b.Y));
        }
    }

    private void AddRiver(List<Position> line)
    {
        double snapDistance = ToolSettings.SnapPixels / view.Viewport.Scale;
        string id = StableIds.NewRiverId();
        string name = "River " + (editor.Features.Rivers.Count + 1);
        try
        {
            BorderStyleChoice? choice = Style == null
                ? null
                : new BorderStyleChoice(Style, Math.Clamp(Roughness, 0, 1), Random.Shared.Next());
            double width = Math.Max(ChannelWidthPixels, 1) / view.Viewport.Scale;
            RiverEffects effects = Effects with { ChannelWidth = width };
            River river;
            bool stuck = false;
            if (StickToBorders && !Effects.Split)
            {
                double magnet = ToolSettings.MagnetPixels / view.Viewport.Scale;
                List<MagnetPosition> pulled = RiverSticking.Stick(line, editor.Map, editor.Features, magnet);
                stuck = RiverSticking.AnyStuck(pulled);
                river = RiverSticking.Make(id, name, pulled, choice, effects);
            }
            else
            {
                river = RiverMaker.Make(id, name, line, choice, effects);
            }

            CommandResult result = editor.Execute(new AddRiverCommand(river, snapDistance));
            if (result.WasDone)
            {
                selection.Select(id);
                string sticks = stuck ? " It follows the borders it was drawn along." : "";
                StatusMessage?.Invoke(this, name + " drawn." + sticks + " Drag its square handle to move it; its settings and Edit shape are in the panel on the right.");
            }
            else
            {
                StatusMessage?.Invoke(this, "River not drawn: " + result.RefusalReason);
            }
        }
        catch (Exception problem)
        {
            // A hidden fault in the geometry must not close the app and lose
            // the map: the editor has already put the map back as it was.
            StatusMessage?.Invoke(this, "River not drawn, because of an internal error: " + problem.Message);
        }
    }
}
