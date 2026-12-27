// FamilyTreeDrawingLines.cs (subset 3.3 Interface)
//
// WHAT: the other part of the FamilyTreeDrawing class ("partial class"): the
// lines between the boxes.
//   - parent to child: down, across at the height of the family (its lane,
//     FamilyTreeLanes in subset 1.9), down;
//   - husband and wife: a double line, over the boxes in between when there are some;
//   - the lines of the person selected are stronger.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls.Shapes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The lines of a family tree (see the file header).</summary>
public sealed partial class FamilyTreeDrawing
{
    private const double LineRoom = 48;      // the least height between two rows, for the lines
    private const double LaneHeight = 8;     // the least height between two horizontal lines
    private const double LineThickness = 1.5;
    private readonly Dictionary<int, double> roomAbove = new Dictionary<int, double>();  // row to the height above it

    private int marriagesOver;  // drawn over other boxes so far: they take three heights in turn

    // Each person's lines to their parents and children, made stronger while the person is selected.
    private readonly Dictionary<string, List<Shape>> linesOf = new Dictionary<string, List<Shape>>(StringComparer.Ordinal);

    // In a large tree, the stronger lines show whose child the person selected is, and who their children are.
    private void SetLines(string characterId, bool selected)
    {
        foreach (Shape line in LinesOf(characterId))
        {
            line[!Shape.StrokeProperty] = UiColours.Live(selected ? UiColours.FocusLineBrush : UiColours.TreeLineBrush);
            line.StrokeThickness = selected ? 2 * LineThickness : LineThickness;
            line.ZIndex = selected ? 0 : -1;  // over the other lines, still under the boxes, which are drawn later
        }
    }

    private List<Shape> LinesOf(string characterId)
    {
        if (!linesOf.TryGetValue(characterId, out List<Shape>? lines))
        {
            lines = new List<Shape>();
            linesOf.Add(characterId, lines);
        }

        return lines;
    }

    private void DrawLine(TreeLine line, TreeLane lane)
    {
        if (!topLeft.TryGetValue(line.FromId, out Point from) || !topLeft.TryGetValue(line.ToId, out Point to))
        {
            return;
        }

        if (line.Kind == TreeLineKind.Marriage)
        {
            DrawMarriage(from, to, IsSomeoneBetween(from, to));
            return;
        }

        // Parent (above) to child (below): down, across at the family's height, down.
        Point start = new Point(from.X + BoxWidth / 2, from.Y + BoxHeight);
        Point end = new Point(to.X + BoxWidth / 2, to.Y);
        double middleY = end.Y - Math.Max(LineRoom, LaneHeight * (lane.Count + 1)) * (lane.Count - lane.Lane) / (lane.Count + 1);
        Polyline elbow = new Polyline
        {
            Points = new List<Point> { start, new Point(start.X, middleY), new Point(end.X, middleY), end },
            [!Shape.StrokeProperty] = UiColours.Live(UiColours.TreeLineBrush),
            StrokeThickness = LineThickness,
            ZIndex = -1,
        };
        if (line.Kind == TreeLineKind.Adoptive)
        {
            elbow.StrokeDashArray = new AvaloniaList<double> { 4, 3 };
        }

        Canvas.Children.Add(elbow);
        LinesOf(line.FromId).Add(elbow);
        LinesOf(line.ToId).Add(elbow);
    }

    // True when another box stands between two boxes of the same row.
    private bool IsSomeoneBetween(Point first, Point second)
    {
        foreach (Point place in topLeft.Values)
        {
            if (Math.Abs(place.Y - first.Y) < 1 && Math.Abs(first.Y - second.Y) < 1
                && place.X > Math.Min(first.X, second.X) + 1 && place.X < Math.Max(first.X, second.X) - 1)
            {
                return true;
            }
        }

        return false;
    }

    // Two thin lines between the boxes' facing sides (or centre to centre
    // when on different rows). With someone in between, the lines go over
    // the boxes: behind them, the two in the middle would look married.
    private void DrawMarriage(Point first, Point second, bool over)
    {
        if (over)
        {
            marriagesOver++;
        }

        Point left = first.X <= second.X ? first : second;
        Point right = first.X <= second.X ? second : first;
        bool sameRow = Math.Abs(left.Y - right.Y) < 1;
        Point start = sameRow ? new Point(left.X + BoxWidth, left.Y + BoxHeight / 2) : new Point(left.X + BoxWidth / 2, left.Y + BoxHeight / 2);
        Point end = sameRow ? new Point(right.X, right.Y + BoxHeight / 2) : new Point(right.X + BoxWidth / 2, right.Y + BoxHeight / 2);
        foreach (double offset in new[] { -2.0, 2.0 })
        {
            if (over)
            {
                // Beside the middle of each box, where the line from the parents comes down.
                double height = left.Y - 8 - 6 * (marriagesOver % 3) + offset;
                double startX = left.X + BoxWidth * 0.75 - offset;
                double endX = right.X + BoxWidth * 0.25 + offset;
                Canvas.Children.Add(new Polyline
                {
                    Points = new List<Point> { new Point(startX, left.Y), new Point(startX, height), new Point(endX, height), new Point(endX, right.Y) },
                    [!Shape.StrokeProperty] = UiColours.Live(UiColours.MarriageBrush),
                    StrokeThickness = 1.2,
                });
                continue;
            }

            Canvas.Children.Add(new Line
            {
                StartPoint = new Point(start.X, start.Y + offset),
                EndPoint = new Point(end.X, end.Y + offset),
                [!Shape.StrokeProperty] = UiColours.Live(UiColours.MarriageBrush),
                StrokeThickness = 1.2,
            });
        }
    }
}
