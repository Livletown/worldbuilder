// PenTool.cs
//
// WHAT: the pen: press the left button, draw a line, release. The line
// becomes a DrawLineCommand (subset 1.5): crossing a province splits it, a
// closed loop makes a new province. Before and while drawing, a marker shows
// where the line will join the existing map ("snapping feedback"):
//   - a filled dot: an existing junction will be reused;
//   - a ring: the line will join an existing border at that place;
//   - nothing: the line starts or ends freely.
// A stroke that ends near its own start is closed exactly.
//
// RIVER MAGNET (step 7b): parts of the line passing near a river whose
// magnet is on are pulled onto it and follow it (RiverMagnet.cs in 1.5).
//
// WHY: design document, step 4: "Pen tool, snapping feedback". The marker
// uses the very same rule as the map (ProvinceMap.FindSnapTarget), so what
// is shown is what happens.
//
// STRAIGHT SEGMENTS (step 10c): the same pen can instead build a line
// node by node, click after click (PenToolNodes.cs).
//
// Speed: while drawing, only the stroke and the marker are redrawn (the top
// sheet of MapView); the map changes once, on release.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.TerrainStyles;
using Worldbuilder.Presentation.Look;
using Worldbuilder.Presentation.Rendering;

namespace Worldbuilder.Presentation.EditingTools;

/// <summary>The pen tool (see the file header).</summary>
public sealed partial class PenTool : IMapTool, INodeTool, IUndoesOwnSteps
{
    private readonly MapView view;
    private readonly MapEditor editor;

    // The stroke being drawn, in MAP units (so it stays in place if the view moves).
    private readonly List<Position> stroke = new List<Position>();
    private bool drawing;
    private SnapTarget? snap;

    /// <summary>Creates a pen for one map view and one editor.</summary>
    /// <param name="view">The view the pen draws in.</param>
    /// <param name="editor">The editor that receives the commands.</param>
    public PenTool(MapView view, MapEditor editor)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(editor);
        this.view = view;
        this.editor = editor;
    }

    /// <summary>Raised with a short message for the status line (for example why a line was refused).</summary>
    public event EventHandler<string>? StatusMessage;

    /// <summary>True while a stroke is being drawn.</summary>
    public bool IsDrawing
    {
        get { return drawing; }
    }

    /// <summary>
    /// The terrain style for new lines (step 5), or null to keep lines
    /// exactly as drawn. Each line gets a new random seed.
    /// </summary>
    public TerrainStyle? Style { get; set; }

    /// <summary>The roughness for styled lines, from 0 to 1 (0.5 is the typical look).</summary>
    public double Roughness { get; set; } = 0.5;

    /// <summary>What the cursor would snap to now, or null when unknown (no cursor yet).</summary>
    public SnapTarget? CurrentSnap
    {
        get { return snap; }
    }

    /// <inheritdoc/>
    public void Pressed(Position screen, bool extend)
    {
        if (StraightSegments)
        {
            PressedWithNodes(screen);
            return;
        }

        stroke.Clear();
        stroke.Add(view.Viewport.ToMap(screen));
        drawing = true;
        UpdateSnap(screen);
        view.RedrawOverlay();
    }

    /// <inheritdoc/>
    public void Moved(Position screen, bool buttonDown)
    {
        if (StraightSegments)
        {
            cursor = view.Viewport.ToMap(screen);
        }
        else if (drawing && buttonDown)
        {
            // Keep a position only once the cursor has moved a little:
            // fewer positions, same line.
            Position last = view.Viewport.ToScreen(stroke[stroke.Count - 1]);
            if (SegmentMath.Distance(last, screen) >= ToolSettings.StrokeStepPixels)
            {
                stroke.Add(view.Viewport.ToMap(screen));
            }
        }

        UpdateSnap(screen);
        view.RedrawOverlay();
    }

    /// <inheritdoc/>
    public void Released(Position screen)
    {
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

        // A styled stroke is only a guide: it is simplified more, so hand
        // tremor does not count as deliberate bends (GuideFrame.Bends: the
        // fitted styles add big shapes to guides with few bends).
        double simplify = Style == null ? ToolSettings.SimplifyPixels : ToolSettings.GuideSimplifyPixels;
        List<Position> line = PrepareLine(stroke, view.Viewport.Scale, simplify);
        stroke.Clear();
        view.RedrawOverlay();
        if (line.Count < 2)
        {
            return;  // a click without a line: nothing to draw
        }

        Draw(line);
    }

    // Turns a finished line (a freehand stroke, or the nodes of a straight
    // route) into one DrawLineCommand, and says how it went.
    private void Draw(List<Position> line)
    {
        double snapDistance = ToolSettings.SnapPixels / view.Viewport.Scale;
        CommandResult result;
        DrawLineCommand command;
        bool pulled;
        try
        {
            // The river magnet (step 7b): parts of the line near a magnet
            // river follow it exactly. Such a line keeps its shape (no style).
            double magnet = ToolSettings.MagnetPixels / view.Viewport.Scale;
            line = RiverMagnet.Pull(line, editor.Features, magnet, out pulled);

            // A fresh seed for every styled line: two coasts drawn alike
            // still get different fjords. The seed is kept in the recipe.
            BorderStyleChoice? choice = Style == null || pulled
                ? null
                : new BorderStyleChoice(Style, Math.Clamp(Roughness, 0, 1), Random.Shared.Next());
            command = new DrawLineCommand(line, snapDistance, choice);
            result = editor.Execute(command);
        }
        catch (Exception problem)
        {
            // A hidden fault in the geometry must not close the app and lose
            // the map: the editor has already put the map back as it was.
            StatusMessage?.Invoke(this, "Line not drawn, because of an internal error: " + problem.Message);
            return;
        }

        string calmer = pulled ? " It follows the river (magnet)." : "";
        if (result.WasDone && command.UsedRoughness != null && Style != null && command.UsedRoughness < Roughness)
        {
            calmer = " Roughness lowered to " + command.UsedRoughness.Value.ToString("0.00")
                + " so the line does not cut through other borders.";
        }

        StatusMessage?.Invoke(this, result.WasDone
            ? "Line drawn. " + CountWords.Of(editor.Map.ProvinceCount, "province") + "." + calmer
            : "Line not drawn: " + result.RefusalReason);
    }

    /// <inheritdoc/>
    public void Cancel()
    {
        drawing = false;
        stroke.Clear();
        nodes.Clear();
        takenBack.Clear();
        snap = null;
        view.RedrawOverlay();
    }

    /// <inheritdoc/>
    public void PaintOverlay(DrawingContext context, Viewport viewport)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(viewport);
        IBrush brush = new SolidColorBrush(ToolSettings.StrokeColour);
        Pen pen = new Pen(brush, 2);
        for (int i = 0; i + 1 < stroke.Count; i++)
        {
            Position a = viewport.ToScreen(stroke[i]);
            Position b = viewport.ToScreen(stroke[i + 1]);
            context.DrawLine(pen, new Point(a.X, a.Y), new Point(b.X, b.Y));
        }

        PaintNodes(context, viewport, brush, pen);

        if (snap != null && snap.Value.Kind != SnapKind.None)
        {
            Position at = viewport.ToScreen(snap.Value.Where);
            Point centre = new Point(at.X, at.Y);
            if (snap.Value.Kind == SnapKind.Point)
            {
                context.DrawEllipse(brush, null, centre, 5, 5);
            }
            else
            {
                context.DrawEllipse(null, pen, centre, 6, 6);
            }
        }
    }

    /// <summary>
    /// Turns a raw stroke (map units) into the line to draw: closed exactly
    /// when it ends near its start, then simplified (fewer positions, every
    /// one dropped within half a pixel of the line kept).
    /// </summary>
    /// <param name="raw">The positions of the stroke, in map units.</param>
    /// <param name="scale">The zoom (pixels per map unit) when it was drawn.</param>
    /// <param name="simplifyPixels">The simplifying tolerance in pixels: ToolSettings.SimplifyPixels for a
    /// plain line, ToolSettings.GuideSimplifyPixels for a styled line's guide.</param>
    /// <returns>The line; fewer than 2 positions when the stroke was only a click.</returns>
    public static List<Position> PrepareLine(IReadOnlyList<Position> raw, double scale, double simplifyPixels = ToolSettings.SimplifyPixels)
    {
        ArgumentNullException.ThrowIfNull(raw);
        List<Position> line = new List<Position>(raw);
        if (line.Count < 2)
        {
            return line;
        }

        // Closing: the end comes back near the start, and the stroke went
        // somewhere in between (otherwise it is just a short dash).
        double snapDistance = ToolSettings.SnapPixels / scale;
        double farthest = 0;
        foreach (Position position in line)
        {
            farthest = Math.Max(farthest, SegmentMath.Distance(line[0], position));
        }

        bool endsAtStart = SegmentMath.Distance(line[0], line[line.Count - 1]) <= snapDistance;
        if (endsAtStart && farthest > 3 * snapDistance)
        {
            line[line.Count - 1] = line[0];
        }

        List<Position> simple = LineSimplifier.Simplify(line, simplifyPixels / scale);

        // A stroke that never left its starting pixel is a click.
        if (simple.Count == 2 && SegmentMath.Distance(simple[0], simple[1]) * scale < 1)
        {
            simple.RemoveAt(1);
        }

        return simple;
    }

    private void UpdateSnap(Position screen)
    {
        double snapDistance = ToolSettings.SnapPixels / view.Viewport.Scale;
        snap = editor.Map.FindSnapTarget(view.Viewport.ToMap(screen), snapDistance);
    }
}
