// FrontDrawing.cs
//
// WHAT: turns the fronts of the Conquests view (subset 1.27) into a list of
// simple marks, in screen pixels and in drawing order: lines and filled shapes
// with their colours. From the bottom to the top:
//   1. the front before the war, dashed; fronts between, thin and dashed;
//   2. the arrows, in a darker shade of the colour of the state that advanced;
//   3. the front reached: a thick dark line on a white one, so that it is seen
//      on any colour, with teeth pointing where the attacker went.
//
// WHY A LIST OF MARKS: the screen and the PNG draw it with Avalonia
// (MapPainterFronts.cs), the SVG export writes it as text (SvgFrontWriter.cs).
// Both follow the same list, so they show the same fronts.

using System;
using System.Collections.Generic;
using Avalonia.Media;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Conquests;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Presentation.Rendering;

/// <summary>One line or shape of a front (see the file header).</summary>
/// <param name="Points">Its positions, in screen pixels.</param>
/// <param name="Closed">True for a closed shape, false for a line.</param>
/// <param name="Fill">The colour inside, or null for none.</param>
/// <param name="Stroke">The colour of its line.</param>
/// <param name="Width">The width of its line, in screen pixels.</param>
/// <param name="Dashed">True for a dashed line.</param>
public sealed record FrontMark(IReadOnlyList<Position> Points, bool Closed, Color? Fill, Color Stroke, double Width, bool Dashed);

/// <summary>Makes the marks of the fronts (see the file header).</summary>
public static class FrontDrawing
{
    /// <summary>The length of a dash and of the gap after it, in widths of the line.</summary>
    public static readonly IReadOnlyList<double> Dashes = new double[] { 3, 2 };

    private const double ReachedWidth = 3.2;
    private const double HaloWidth = 6.5;
    private const double BeforeWidth = 2.4;
    private const double BetweenWidth = 1.4;
    private const double ToothSize = 9;
    private const double ToothSpacing = 28;

    // An arrow shorter than this, in pixels, is only a blot: it is left out.
    private const double ShortestArrow = 16;

    private static readonly Color Ink = Color.FromRgb(70, 16, 20);
    private static readonly Color Halo = Color.FromArgb(215, 255, 255, 255);

    /// <summary>The marks of a view.</summary>
    /// <param name="view">The Conquests view.</param>
    /// <param name="viewport">The pan and zoom.</param>
    /// <returns>The marks, the lowest first.</returns>
    public static List<FrontMark> MarksOf(ConquestView view, Viewport viewport)
    {
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(viewport);
        List<FrontMark> marks = new List<FrontMark>();
        if (view.Choices.ShowFronts)
        {
            foreach (FrontLine front in view.Fronts)
            {
                AddEarlierSteps(marks, front, view.Choices.ShowSteps, viewport);
            }
        }

        if (view.Choices.ShowArrows)
        {
            foreach (FrontLine front in view.Fronts)
            {
                AddArrows(marks, front, view, viewport);
            }
        }

        if (view.Choices.ShowFronts)
        {
            foreach (FrontLine front in view.Fronts)
            {
                AddFrontReached(marks, front, view, viewport);
            }
        }

        return marks;
    }

    private static void AddEarlierSteps(List<FrontMark> marks, FrontLine front, bool withSteps, Viewport viewport)
    {
        for (int i = 0; i < front.Steps.Count - 1; i++)
        {
            if (i > 0 && !withSteps)
            {
                continue;
            }

            foreach (FrontPiece piece in front.Steps[i].Pieces)
            {
                marks.Add(new FrontMark(OnScreen(piece.Line, viewport), false, null, Ink, i == 0 ? BeforeWidth : BetweenWidth, true));
            }
        }
    }

    private static void AddArrows(List<FrontMark> marks, FrontLine front, ConquestView view, Viewport viewport)
    {
        foreach (FrontArrow arrow in front.Arrows)
        {
            Position start = viewport.ToScreen(arrow.Start);
            Position tip = viewport.ToScreen(arrow.Tip);
            double length = SegmentMath.Distance(start, tip);
            if (length < ShortestArrow)
            {
                continue;
            }

            double width = Math.Clamp(length * 0.14, 4, 20);
            IReadOnlyList<Position> outline = FrontShapes.ArrowOutline(start, viewport.ToScreen(arrow.Bend), tip, width);
            marks.Add(new FrontMark(outline, true, DarkOf(view, arrow.StateId), Colors.White, 1.5, false));
        }
    }

    private static void AddFrontReached(List<FrontMark> marks, FrontLine front, ConquestView view, Viewport viewport)
    {
        IReadOnlyList<FrontPiece> pieces = front.Steps[front.Steps.Count - 1].Pieces;
        List<IReadOnlyList<Position>> lines = new List<IReadOnlyList<Position>>();
        foreach (FrontPiece piece in pieces)
        {
            lines.Add(OnScreen(piece.Line, viewport));
            marks.Add(new FrontMark(lines[lines.Count - 1], false, null, Halo, HaloWidth, false));
        }

        for (int i = 0; i < pieces.Count; i++)
        {
            string? attacker = pieces[i].AdvancedId;
            if (attacker != null)
            {
                // The attacker stands on one side; the teeth point to the other one.
                bool onLeft = attacker == pieces[i].RightStateId;
                foreach (IReadOnlyList<Position> tooth in FrontShapes.Teeth(lines[i], onLeft, ToothSize, ToothSpacing))
                {
                    marks.Add(new FrontMark(tooth, true, DarkOf(view, attacker), Colors.White, 1, false));
                }
            }

            marks.Add(new FrontMark(lines[i], false, null, Ink, ReachedWidth, false));
        }
    }

    // A darker shade: the land taken already has the state's own colour, on which it would not be seen.
    private static Color DarkOf(ConquestView view, string stateId)
    {
        MapColour colour = MapColour.Blend(ConquestPalette.StateColour(view, stateId), new MapColour(0, 0, 0), 0.4);
        return Color.FromRgb(colour.Red, colour.Green, colour.Blue);
    }

    // A line in pixels, without the details too small to be seen.
    private static List<Position> OnScreen(IReadOnlyList<Position> line, Viewport viewport)
    {
        List<Position> points = new List<Position>(line.Count);
        foreach (Position position in line)
        {
            points.Add(viewport.ToScreen(position));
        }

        return LineSimplifier.Simplify(points, 0.4);
    }
}
