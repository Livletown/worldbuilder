// LineageTreeDrawing.cs (subset 3.3 Interface)
//
// WHAT: draws a laid-out house view (LineageTree, subset 1.9) on a canvas:
// one box per lineage, with a band of the lineage's colour on its left,
// its label and name ("House Valois"), when it was founded and how many
// members it has; and the lines from older lineages down to younger ones:
//   - a branch (one older lineage): a plain grey line;
//   - a house born of two lineages: a line from EACH parent, in purple, so
//     the two meet on the house.
// The lineage in the middle has a thicker frame; a "partner" (the other
// parent of a younger house, whose own family is not followed) is paler.
// A click on a box calls back with that lineage.
// Known limit: a line spanning several rows can pass behind a box of a row
// in between (boxes are drawn over lines); rare with tens of lineages.
//
// WHY LIKE FamilyTreeDrawing.cs: the same slots-to-pixels idea and the same
// "a box is a control, so it can be clicked" approach, so both views feel alike.
//
// WHY THE COLOURS OF CARDS (UiColours.Card...): a box and its text change
// together with the theme, so the text is always readable on its box.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Worldbuilder.Model.Characters;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Draws a house view on a canvas (see the file header).</summary>
public sealed class LineageTreeDrawing
{
    /// <summary>Width of a box, in pixels.</summary>
    public const double BoxWidth = 190;

    /// <summary>Height of a box, in pixels.</summary>
    public const double BoxHeight = 72;

    private const double SlotWidth = 215;    // box width plus the gap between boxes
    private const double RowHeight = 128;    // box height plus the room for lines
    private const double Margin = 30;

    private readonly Dictionary<string, Point> topLeft = new Dictionary<string, Point>(StringComparer.Ordinal);

    /// <summary>Draws the house view.</summary>
    /// <param name="book">The characters and lineages (for names and member counts).</param>
    /// <param name="tree">The laid-out view.</param>
    /// <param name="clicked">Called with a lineage's ID when its box is clicked.</param>
    public LineageTreeDrawing(CharacterBook book, LineageTree tree, Action<string> clicked)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(tree);
        ArgumentNullException.ThrowIfNull(clicked);
        PlaceBoxes(tree);
        foreach (LineageLine line in tree.Lines)
        {
            DrawLine(line);  // first, so the boxes cover the line ends
        }

        foreach (LineageBox box in tree.Boxes)
        {
            Lineage? lineage = book.FindLineage(box.LineageId);
            if (lineage != null)
            {
                DrawBox(box, lineage, book.MembersOf(lineage.Id).Count, clicked);
            }
        }
    }

    /// <summary>The canvas with the whole view, sized to hold it.</summary>
    public Canvas Canvas { get; } = new Canvas();

    /// <summary>The centre of the middle lineage's box, in canvas pixels (to scroll to it).</summary>
    public Point FocusCentre { get; private set; }

    // Slots to pixels: the leftmost box and the top row start at the margin.
    private void PlaceBoxes(LineageTree tree)
    {
        if (tree.Boxes.Count == 0)
        {
            return;
        }

        double minX = double.MaxValue;
        double maxX = double.MinValue;
        int minRow = int.MaxValue;
        int maxRow = int.MinValue;
        foreach (LineageBox box in tree.Boxes)
        {
            minX = Math.Min(minX, box.X);
            maxX = Math.Max(maxX, box.X);
            minRow = Math.Min(minRow, box.Row);
            maxRow = Math.Max(maxRow, box.Row);
        }

        foreach (LineageBox box in tree.Boxes)
        {
            topLeft[box.LineageId] = new Point(Margin + (box.X - minX) * SlotWidth, Margin + (box.Row - minRow) * RowHeight);
        }

        Canvas.Width = 2 * Margin + (maxX - minX) * SlotWidth + BoxWidth;
        Canvas.Height = 2 * Margin + (maxRow - minRow) * RowHeight + BoxHeight;
        Point focus = topLeft[tree.Boxes[0].LineageId];
        FocusCentre = new Point(focus.X + BoxWidth / 2, focus.Y + BoxHeight / 2);
    }

    private void DrawBox(LineageBox box, Lineage lineage, int members, Action<string> clicked)
    {
        StackPanel text = new StackPanel { Spacing = 1, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 4, 0) };
        text.Children.Add(new TextBlock { [!TextBlock.ForegroundProperty] = UiColours.Live(UiColours.CardTextBrush), Text = lineage.FullName, FontWeight = FontWeight.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis });
        if (!lineage.Founded.IsUnknown)
        {
            text.Children.Add(new TextBlock { [!TextBlock.ForegroundProperty] = UiColours.Live(UiColours.CardTextBrush), Text = "founded " + lineage.Founded.Shown, [!TextBlock.FontSizeProperty] = UiColours.Live(UiLetters.TinySize), Opacity = 0.75 });
        }

        text.Children.Add(new TextBlock { [!TextBlock.ForegroundProperty] = UiColours.Live(UiColours.CardTextBrush), Text = members == 1 ? "1 member" : members + " members", [!TextBlock.FontSizeProperty] = UiColours.Live(UiLetters.TinySize), Opacity = 0.75 });
        Border band = new Border
        {
            Width = 10,
            Background = new SolidColorBrush(Color.FromRgb(lineage.Colour.Red, lineage.Colour.Green, lineage.Colour.Blue)),
            CornerRadius = new CornerRadius(5, 0, 0, 5),
        };
        DockPanel inside = new DockPanel();
        DockPanel.SetDock(band, Dock.Left);
        inside.Children.Add(band);
        inside.Children.Add(text);

        Border frame = new Border
        {
            Width = BoxWidth,
            Height = BoxHeight,
            [!Border.BackgroundProperty] = UiColours.Live(UiColours.CardBrush),
            [!Border.BorderBrushProperty] = UiColours.Live(box.Role == LineageRole.Focus ? UiColours.FocusLineBrush : UiColours.TreeLineBrush),
            BorderThickness = new Thickness(box.Role == LineageRole.Focus ? 3 : 1),
            CornerRadius = new CornerRadius(6),
            Opacity = box.Role == LineageRole.Partner ? 0.75 : 1,
            Child = inside,
            Cursor = new Cursor(StandardCursorType.Hand),
            Tag = lineage.Id,
        };
        ToolTip.SetTip(frame, box.Role == LineageRole.Partner
            ? "The other dynasty this one comes from. Click to draw the view around " + lineage.FullName
            : "Click to draw the view around " + lineage.FullName);

        // After the click: the view (this box included) is replaced, which
        // must not happen while the box is still handling the press.
        frame.PointerPressed += (sender, e) =>
        {
            e.Handled = true;  // else the press would also start moving the view (FamilyTreeWindowMove.cs)
            Dispatcher.UIThread.Post(() => clicked(lineage.Id));
        };
        Point place = topLeft[box.LineageId];
        Canvas.SetLeft(frame, place.X);
        Canvas.SetTop(frame, place.Y);
        Canvas.Children.Add(frame);
    }

    // Older (above) to younger (below): down, across at mid-gap, down.
    private void DrawLine(LineageLine line)
    {
        if (!topLeft.TryGetValue(line.OlderId, out Point from) || !topLeft.TryGetValue(line.YoungerId, out Point to))
        {
            return;
        }

        Point start = new Point(from.X + BoxWidth / 2, from.Y + BoxHeight);
        Point end = new Point(to.X + BoxWidth / 2, to.Y);
        double middleY = end.Y - (RowHeight - BoxHeight) / 2;
        Polyline elbow = new Polyline
        {
            Points = new List<Point> { start, new Point(start.X, middleY), new Point(end.X, middleY), end },
            [!Shape.StrokeProperty] = UiColours.Live(line.FromTwo ? UiColours.SecondLineBrush : UiColours.TreeLineBrush),
            StrokeThickness = line.FromTwo ? 2 : 1.5,
        };
        if (line.FromTwo)
        {
            elbow.StrokeDashArray = new AvaloniaList<double> { 6, 2 };
        }

        Canvas.Children.Add(elbow);
    }
}
