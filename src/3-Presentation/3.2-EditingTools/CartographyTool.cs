// CartographyTool.cs
//
// WHAT: the Cartography tool (key A): draws on the Cartography layer. This
// file passes the mouse on to the action chosen in the panel and shows what
// is being done; drawing is in CartographyToolDraw.cs, selecting and erasing
// in CartographyToolSelect.cs, the free pen in CartographyToolPen.cs.
//
// THE MAP IS NEVER TOUCHED: every change is one ChangeDrawingsCommand, which
// can only reach the layer. Until the button is released nothing is changed
// at all: the new drawings are only shown on the top sheet, so a stroke of
// the brush redraws neither the map nor the layer, and is one undo step.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Media;
using Worldbuilder.Model.Cartography;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.InkDrawings;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Rendering;
using Drawing = Worldbuilder.Model.Cartography.Drawing;

namespace Worldbuilder.Presentation.EditingTools;

/// <summary>Draws on the Cartography layer (see the file header).</summary>
public sealed partial class CartographyTool : IMapTool
{
    private readonly MapView view;
    private readonly MapEditor editor;
    private readonly Random random = new Random();

    // Where the button went down, and where the cursor is, in map units.
    private Position? pressedAt;
    private Position cursor;
    private bool cursorKnown;

    // The drawings being made while the button is down.
    private readonly List<Drawing> unfinished = new List<Drawing>();

    /// <summary>Creates the tool.</summary>
    /// <param name="view">The map view.</param>
    /// <param name="editor">The map's editor.</param>
    public CartographyTool(MapView view, MapEditor editor)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(editor);
        this.view = view;
        this.editor = editor;
    }

    /// <summary>A message for the status line.</summary>
    public event EventHandler<string>? StatusMessage;

    /// <summary>Raised when other drawings are selected.</summary>
    public event EventHandler? SelectionChanged;

    /// <summary>What the tool is set to. After changing it, call <see cref="OptionsChanged"/>.</summary>
    public CartographyOptions Options { get; } = new CartographyOptions();

    /// <summary>Only Fill acts on a province.</summary>
    public bool OutlinesProvince
    {
        get { return Options.Action == CartographyAction.Fill; }
    }

    /// <summary>The usual width of a mountain on this map, in map units.</summary>
    public double Unit
    {
        get { return view.CartographySheet().Unit; }
    }

    /// <summary>The width a mountain has when no size was chosen: it follows the size of the land.</summary>
    public double UsualUnit
    {
        get { return view.CartographySheet().UsualUnit; }
    }

    /// <summary>Redraws the tool's marks after its options changed; another action drops the selection.</summary>
    public void OptionsChanged()
    {
        if (Options.Action != CartographyAction.Select)
        {
            Select(Array.Empty<string>());
        }

        nextStamp = null;
        view.RedrawOverlay();
    }

    /// <inheritdoc/>
    public void Pressed(Position screen, bool extend)
    {
        Position where = view.Viewport.ToMap(screen);
        if (Options.Kinds.Count == 0 && Options.Action is CartographyAction.Stamp or CartographyAction.Brush or CartographyAction.Fill)
        {
            StatusMessage?.Invoke(this, "Add a picture first.");
            return;
        }

        pressedAt = where;
        cursor = where;
        cursorKnown = true;
        unfinished.Clear();
        switch (Options.Action)
        {
            case CartographyAction.Stamp:
                unfinished.Add(StampAt(where));
                break;
            case CartographyAction.Brush:
                StartBrush(where);
                break;
            case CartographyAction.Line:
            case CartographyAction.Pen:
                stroke.Clear();
                stroke.Add(where);
                break;
            case CartographyAction.Select:
                PressSelect(where, extend);
                break;
            case CartographyAction.Erase:
                erased.Clear();
                EraseAt(where);
                break;
            default:
                shiftHeld = extend;
                break;
        }

        view.RedrawOverlay();
    }

    /// <inheritdoc/>
    public void Moved(Position screen, bool buttonDown)
    {
        cursor = view.Viewport.ToMap(screen);
        cursorKnown = true;
        if (buttonDown && pressedAt != null)
        {
            switch (Options.Action)
            {
                case CartographyAction.Stamp:
                    // The symbol follows the cursor until the button is released.
                    unfinished[0] = StampAt(cursor);
                    break;
                case CartographyAction.Brush:
                    ContinueBrush(cursor);
                    break;
                case CartographyAction.Line:
                case CartographyAction.Pen:
                    AddToStroke(cursor);
                    break;
                case CartographyAction.Erase:
                    EraseAt(cursor);
                    break;
                default:
                    break;
            }
        }

        view.RedrawOverlay();
    }

    /// <inheritdoc/>
    public void Released(Position screen)
    {
        if (pressedAt == null)
        {
            return;
        }

        Position start = pressedAt.Value;
        Position end = view.Viewport.ToMap(screen);
        bool dragged = SegmentMath.Distance(view.Viewport.ToScreen(start), screen) >= 3;
        pressedAt = null;
        switch (Options.Action)
        {
            case CartographyAction.Stamp:
                nextStamp = null;
                FinishDrawing("Draw " + Options.Kinds[0].Name.ToLowerInvariant());
                break;
            case CartographyAction.Brush:
                FinishDrawing("Draw " + Options.Kinds[0].Name.ToLowerInvariant());
                break;
            case CartographyAction.Fill:
                FillAt(end, shiftHeld);
                break;
            case CartographyAction.Line:
                FinishLine();
                break;
            case CartographyAction.Pen:
                FinishPen();
                break;
            case CartographyAction.Text:
                PlaceText(end);
                break;
            case CartographyAction.Select:
                ReleaseSelect(start, end, dragged);
                break;
            default:
                FinishErasing();
                break;
        }

        unfinished.Clear();
        view.RedrawOverlay();
    }

    /// <inheritdoc/>
    public void Cancel()
    {
        pressedAt = null;
        cursorKnown = false;
        moving = false;
        unfinished.Clear();
        stroke.Clear();
        erased.Clear();
        Select(Array.Empty<string>());
        view.RedrawOverlay();
    }

    /// <inheritdoc/>
    public void PaintOverlay(DrawingContext context, Viewport viewport)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(viewport);
        if (!view.ShowsCartography)
        {
            return;
        }

        using (context.PushTransform(new Matrix(viewport.Scale, 0, 0, viewport.Scale, viewport.OffsetX, viewport.OffsetY)))
        {
            foreach (Drawing drawing in unfinished)
            {
                PaintOne(context, drawing, viewport);
            }

            PaintStroke(context, viewport);
            if (pressedAt == null && cursorKnown)
            {
                // What a click would put here, see-through.
                using (context.PushOpacity(0.55))
                {
                    PaintNext(context, viewport);
                }
            }

            PaintMovedSelection(context, viewport);
        }

        if (cursorKnown && (Options.Action == CartographyAction.Brush || Options.Action == CartographyAction.Erase))
        {
            BrushCircle.DrawOutline(context, viewport.ToScreen(cursor), Options.BrushPixels);
        }

        PaintSelectionMarks(context, viewport);
    }

    private void PaintNext(DrawingContext context, Viewport viewport)
    {
        if (Options.Action == CartographyAction.Stamp && Options.Kinds.Count > 0)
        {
            PaintOne(context, StampAt(cursor), viewport);
        }
        else if (Options.Action == CartographyAction.Text)
        {
            PaintOne(context, TextAt(cursor), viewport);
        }
    }

    private void PaintOne(DrawingContext context, Drawing drawing, Viewport viewport)
    {
        BoundingBox visible = viewport.VisibleMapBox(view.Bounds.Width, view.Bounds.Height);
        switch (drawing)
        {
            case DrawnSymbol symbol:
                view.CartographyPainter.PaintSymbol(context, symbol, viewport, visible);
                break;
            case DrawnLine line:
                view.CartographyPainter.PaintLine(context, line, viewport, visible);
                break;
            case DrawnText text:
                view.CartographyPainter.PaintText(context, text, viewport);
                break;
            default:
                break;
        }
    }

    // Sends the change to the map's editor and says what happened. The first
    // drawing also fixes the usual size of symbols, so that later ones match
    // it even when the map has grown.
    private bool Change(string name, IEnumerable<Drawing>? put, IEnumerable<string>? removed, string done)
    {
        if (put != null && editor.Cartography.Look.UnitSize <= 0)
        {
            editor.SetCartographyLook(editor.Cartography.Look with { UnitSize = Unit });
        }

        CommandResult result = editor.Execute(new ChangeDrawingsCommand(name, put, removed));
        StatusMessage?.Invoke(this, result.WasDone ? done : "Not done: " + result.RefusalReason);
        return result.WasDone;
    }
}
