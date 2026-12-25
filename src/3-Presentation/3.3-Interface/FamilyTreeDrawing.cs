// FamilyTreeDrawing.cs (subset 3.3 Interface)
//
// WHAT: draws a laid-out family tree (FamilyTree, subset 1.9) on a canvas:
// one box per person (name, years, "out of wedlock", and how they are at
// the date shown: "alive, 34"), and the lines:
//   - parent to child: down from the parent, across, down to the child;
//   - adoptive parent to child: the same, dashed;
//   - spouses: a double line between the two boxes.
// The person in the middle has a thicker frame; people not alive at the
// date shown are paler. A thin band at the top of a box has the colour of
// the person's lineage (format 1.14), and their portrait (format 1.29) is on
// the left of the box when they have one, so houses can be told apart at a
// glance. A click on a box calls back with that person.
//
// WHY SHAPES ON A CANVAS (not one big picture): each box is a control, so
// it can be clicked, and the canvas grows with the tree inside a scroller.
//
// WHY FIXED COLOURS (not the theme's): the boxes are white in every theme,
// so their text is always dark (LegendBox.TextColour). Left to the theme,
// it turned white in dark mode and the boxes looked empty. The lines are a
// middle grey that shows both on a white and on a black window.

using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Draws a family tree on a canvas (see the file header).</summary>
public sealed class FamilyTreeDrawing
{
    /// <summary>Width of a box, in pixels.</summary>
    public const double BoxWidth = 160;

    /// <summary>Height of a box, in pixels.</summary>
    public const double BoxHeight = 62;

    /// <summary>Width of a portrait in a box, in pixels.</summary>
    public const double PortraitWidth = 42;

    private const double SlotWidth = 180;    // box width plus the gap between boxes
    private const double RowHeight = 110;    // box height plus the room for lines
    private const double Margin = 30;

    /// <summary>The colour of all text in the boxes: dark, whatever the theme (see the file header).</summary>
    public static readonly IBrush TextBrush = new SolidColorBrush(LegendBox.TextColour);

    private static readonly IBrush LineBrush = new SolidColorBrush(Color.FromRgb(0x80, 0x80, 0x88));
    private static readonly IBrush MarriageBrush = new SolidColorBrush(Color.FromRgb(0xB0, 0x40, 0x40));

    private readonly Dictionary<string, Point> topLeft = new Dictionary<string, Point>(StringComparer.Ordinal);

    /// <summary>Draws the tree.</summary>
    /// <param name="book">The characters (for names and dates).</param>
    /// <param name="tree">The laid-out tree.</param>
    /// <param name="shownNumber">The number of the date shown (ages, paler boxes), or null for none.</param>
    /// <param name="clicked">Called with a person's ID when their box is clicked.</param>
    /// <param name="portraitOf">Gives the portrait of a character's ID (null for none).</param>
    public FamilyTreeDrawing(CharacterBook book, FamilyTree tree, double? shownNumber, Action<string> clicked, Func<string, Bitmap?> portraitOf)
    {
        ArgumentNullException.ThrowIfNull(portraitOf);
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(tree);
        ArgumentNullException.ThrowIfNull(clicked);
        PlaceBoxes(tree);
        foreach (TreeLine line in tree.Lines)
        {
            DrawLine(line);  // first, so the boxes cover the line ends
        }

        foreach (TreeBox box in tree.Boxes)
        {
            Character? person = book.Find(box.CharacterId);
            if (person != null)
            {
                DrawBox(box, person, book.FindLineage(person.LineageId), shownNumber, clicked, portraitOf(person.Id));
            }
        }
    }

    /// <summary>The canvas with the whole tree, sized to hold it.</summary>
    public Canvas Canvas { get; } = new Canvas();

    /// <summary>The centre of the middle person's box, in canvas pixels (to scroll to it).</summary>
    public Point FocusCentre { get; private set; }

    // Slots to pixels: the leftmost box and the top row start at the margin.
    private void PlaceBoxes(FamilyTree tree)
    {
        if (tree.Boxes.Count == 0)
        {
            return;
        }

        double minX = double.MaxValue;
        double maxX = double.MinValue;
        int minRow = int.MaxValue;
        int maxRow = int.MinValue;
        foreach (TreeBox box in tree.Boxes)
        {
            minX = Math.Min(minX, box.X);
            maxX = Math.Max(maxX, box.X);
            minRow = Math.Min(minRow, box.Row);
            maxRow = Math.Max(maxRow, box.Row);
        }

        foreach (TreeBox box in tree.Boxes)
        {
            topLeft[box.CharacterId] = new Point(Margin + (box.X - minX) * SlotWidth, Margin + (box.Row - minRow) * RowHeight);
        }

        Canvas.Width = 2 * Margin + (maxX - minX) * SlotWidth + BoxWidth;
        Canvas.Height = 2 * Margin + (maxRow - minRow) * RowHeight + BoxHeight;
        Point focus = topLeft[tree.Boxes[0].CharacterId];
        FocusCentre = new Point(focus.X + BoxWidth / 2, focus.Y + BoxHeight / 2);
    }

    private void DrawBox(TreeBox box, Character person, Lineage? lineage, double? shownNumber, Action<string> clicked, Bitmap? portrait)
    {
        StackPanel text = new StackPanel { Spacing = 1, HorizontalAlignment = HorizontalAlignment.Center };
        text.Children.Add(new TextBlock { Foreground = TextBrush, Text = person.ShownName, FontWeight = FontWeight.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis, HorizontalAlignment = HorizontalAlignment.Center });
        string years = person.YearsText + (person.OutOfWedlock ? (person.YearsText.Length > 0 ? " · " : "") + "out of wedlock" : "");
        if (years.Length > 0)
        {
            text.Children.Add(new TextBlock { Foreground = TextBrush, Text = years, FontSize = 11, Opacity = 0.75, HorizontalAlignment = HorizontalAlignment.Center });
        }

        bool alive = shownNumber == null || LifeSpan.IsAliveAt(person, shownNumber.Value);
        if (shownNumber != null)
        {
            text.Children.Add(new TextBlock { Foreground = TextBrush, Text = LifeSpan.InWords(person, shownNumber.Value), FontSize = 11, Opacity = 0.75, HorizontalAlignment = HorizontalAlignment.Center });
        }

        Border frame = new Border
        {
            Width = BoxWidth,
            Height = BoxHeight,
            Background = Brushes.White,
            BorderBrush = box.Role == TreeRole.Focus ? Brushes.DarkGoldenrod : LineBrush,
            BorderThickness = new Thickness(box.Role == TreeRole.Focus ? 3 : 1),
            CornerRadius = new CornerRadius(6),
            Opacity = alive ? 1 : 0.55,
            Child = WithLineageBand(text, lineage, portrait),
            Cursor = new Cursor(StandardCursorType.Hand),
            Tag = person.Id,
        };
        ToolTip.SetTip(frame, (lineage == null ? "" : lineage.FullName + ". ") + "Click to draw the tree around " + person.ShownName);
        // After the click: the tree (this box included) is replaced, which
        // must not happen while the box is still handling the press.
        frame.PointerPressed += (sender, e) => Dispatcher.UIThread.Post(() => clicked(person.Id));
        Point place = topLeft[box.CharacterId];
        Canvas.SetLeft(frame, place.X);
        Canvas.SetTop(frame, place.Y);
        Canvas.Children.Add(frame);
    }

    // The box's text under a thin band of the lineage's colour (no band without a lineage), with the portrait on the left (when there is one).
    private static Control WithLineageBand(Control text, Lineage? lineage, Bitmap? portrait)
    {
        DockPanel inside = new DockPanel { Margin = new Thickness(0) };
        Border band = new Border
        {
            Height = 5,
            CornerRadius = new CornerRadius(5, 5, 0, 0),
            Background = lineage == null
                ? Brushes.Transparent
                : new SolidColorBrush(Color.FromRgb(lineage.Colour.Red, lineage.Colour.Green, lineage.Colour.Blue)),
        };
        DockPanel.SetDock(band, Dock.Top);
        inside.Children.Add(band);
        if (portrait != null)
        {
            Border picture = new Border
            {
                Width = PortraitWidth,
                Margin = new Thickness(3, 2, 0, 3),
                CornerRadius = new CornerRadius(3),
                Background = PortraitBrush(portrait),
            };
            DockPanel.SetDock(picture, Dock.Left);
            inside.Children.Add(picture);
        }

        Border padded = new Border { Padding = new Thickness(4, 0, 4, 4), Child = text };
        inside.Children.Add(padded);
        return inside;
    }

    /// <summary>
    /// A brush that fills a shape with a portrait: the picture covers the
    /// whole shape and what is too much is cut, at the bottom rather than at
    /// the top, where the head usually is.
    /// </summary>
    /// <param name="portrait">The portrait.</param>
    /// <returns>The brush.</returns>
    public static IBrush PortraitBrush(Bitmap portrait)
    {
        return new ImageBrush(portrait) { Stretch = Stretch.UniformToFill, AlignmentX = AlignmentX.Center, AlignmentY = AlignmentY.Top };
    }

    private void DrawLine(TreeLine line)
    {
        if (!topLeft.TryGetValue(line.FromId, out Point from) || !topLeft.TryGetValue(line.ToId, out Point to))
        {
            return;
        }

        if (line.Kind == TreeLineKind.Marriage)
        {
            DrawMarriage(from, to);
            return;
        }

        // Parent (above) to child (below): down, across at mid-gap, down.
        Point start = new Point(from.X + BoxWidth / 2, from.Y + BoxHeight);
        Point end = new Point(to.X + BoxWidth / 2, to.Y);
        double middleY = end.Y - (RowHeight - BoxHeight) / 2;
        Polyline elbow = new Polyline
        {
            Points = new List<Point> { start, new Point(start.X, middleY), new Point(end.X, middleY), end },
            Stroke = LineBrush,
            StrokeThickness = 1.5,
        };
        if (line.Kind == TreeLineKind.Adoptive)
        {
            elbow.StrokeDashArray = new AvaloniaList<double> { 4, 3 };
        }

        Canvas.Children.Add(elbow);
    }

    // Two thin lines between the boxes' facing sides (or centre to centre when on different rows).
    private void DrawMarriage(Point first, Point second)
    {
        Point left = first.X <= second.X ? first : second;
        Point right = first.X <= second.X ? second : first;
        bool sameRow = Math.Abs(left.Y - right.Y) < 1;
        Point start = sameRow ? new Point(left.X + BoxWidth, left.Y + BoxHeight / 2) : new Point(left.X + BoxWidth / 2, left.Y + BoxHeight / 2);
        Point end = sameRow ? new Point(right.X, right.Y + BoxHeight / 2) : new Point(right.X + BoxWidth / 2, right.Y + BoxHeight / 2);
        foreach (double offset in new[] { -2.0, 2.0 })
        {
            Canvas.Children.Add(new Line
            {
                StartPoint = new Point(start.X, start.Y + offset),
                EndPoint = new Point(end.X, end.Y + offset),
                Stroke = MarriageBrush,
                StrokeThickness = 1.2,
            });
        }
    }
}
