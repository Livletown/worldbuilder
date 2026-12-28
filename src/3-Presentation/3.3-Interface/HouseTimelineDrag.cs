// HouseTimelineDrag.cs (subset 3.3 Interface)
//
// WHAT: another part of the HouseTimeline class ("partial class"): what a drag draws.
//   from an empty place, sideways          a new house between two years
//   an end of a house                      another year of founding, or of its end
//   a house, sideways                      the house moves in time
//   a house, onto another one              a wedding between them, in the year under the mouse
//   a house, down to the empty line        a branch: a younger son founds a house that year
//   a wedding, sideways                    another year
//   a wedding, down to the empty line      the house that this wedding founds
//
// WHILE IT IS DRAGGED only a dashed shape and its years are shown over the picture; the
// tree changes when the button is released, once.
//
// THE YEAR UNDER THE MOUSE is a whole year. The right side of the picture is the last
// year of the tree: a house drawn up to it goes on.

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Media;
using Worldbuilder.Model.HouseTrees;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>What a drag draws (see the file header).</summary>
internal sealed partial class HouseTimeline
{
    // What the drag would do now: words, a dashed shape (a band, or a line when it is only one pixel wide), and the change.
    private sealed record DrawnChange(string Words, Rect Shape, Func<HouseEdit>? Edit);

    private readonly List<Control> dragShapes = new List<Control>();

    // The whole year at a place, inside the picture.
    private double YearAt(double x)
    {
        return Math.Round(view.PositionAt(Math.Clamp(x, 0, view.X(plan!.Until))));
    }

    private DrawnChange DragTo(Under from, Point to)
    {
        return from.Grip switch
        {
            Grip.EmptySpace => DragNewHouse(to),
            Grip.Founding or Grip.End => DragEnd(from.House!, from.Grip == Grip.End, to),
            Grip.Wedding => DragWedding(from.Wedding!, to),
            _ => DragHouse(from.House!, to),
        };
    }

    private DrawnChange DragNewHouse(Point to)
    {
        double one = YearAt(pressedAt.X);
        double other = YearAt(to.X);
        double first = Math.Min(one, other);
        double last = Math.Max(one, other);
        double top = Top + (Math.Clamp((int)Math.Floor((pressedAt.Y - Top) / RowStep), 0, rows.Count) * RowStep);
        return new DrawnChange("New house, " + YearsInWords(first, last >= plan!.Until ? null : last), Band(first, last, top), last - first < 1 ? null : () =>
        {
            string key = actions.NewKey();
            return new HouseEdit(tree => HouseTreeEdits.AddHouse(tree, key, first, last), key, false);
        });
    }

    private DrawnChange DragEnd(string key, bool isEnd, Point to)
    {
        double year = YearAt(to.X);
        HouseTreePlan changed = isEnd ? HouseTreeEdits.SetEnd(plan!, key, year) : HouseTreeEdits.SetFounded(plan!, key, year);
        return Changed(key, changed, tree => isEnd ? HouseTreeEdits.SetEnd(tree, key, year) : HouseTreeEdits.SetFounded(tree, key, year));
    }

    private DrawnChange DragHouse(string key, Point to)
    {
        string? target = HouseAt(to.Y);
        double year = YearAt(to.X);
        if (target != null && target != key)
        {
            return new DrawnChange("Wedding in " + YearBands.Words(year), LineBetween(year, RowMiddle(key), RowMiddle(target)),
                () => new HouseEdit(tree => HouseTreeEdits.AddWedding(tree, key, target, year), null, true));
        }

        if (target == null && to.Y > RowTop(key))
        {
            return new DrawnChange("Branch founded in " + YearBands.Words(year), LineBetween(year, RowMiddle(key), EmptyRowMiddle), () =>
            {
                string made = actions.NewKey();
                return new HouseEdit(tree => HouseTreeEdits.AddBranch(tree, made, key, year), made, false);
            });
        }

        double years = Math.Round((to.X - pressedAt.X) / view.PixelsPerYear);
        HouseTreePlan changed = HouseTreeEdits.MoveHouse(plan!, key, years);
        return Changed(key, changed, tree => HouseTreeEdits.MoveHouse(tree, key, years));
    }

    private DrawnChange DragWedding(WeddingPlan wedding, Point to)
    {
        double first = RowMiddle(wedding.FirstHouse);
        double second = RowMiddle(wedding.SecondHouse);
        if (HouseAt(to.Y) == null && to.Y > Math.Max(first, second))
        {
            return new DrawnChange("The house it founds in " + YearBands.Words(wedding.Year), LineBetween(wedding.Year, Math.Min(first, second), EmptyRowMiddle), () => Founded(wedding));
        }

        double year = YearAt(to.X);
        return new DrawnChange("Wedding in " + YearBands.Words(year), LineBetween(year, first, second), year == wedding.Year ? null :
            () => new HouseEdit(tree => HouseTreeEdits.MoveWedding(tree, wedding, year), null, true));
    }

    private HouseEdit Founded(WeddingPlan wedding)
    {
        string key = actions.NewKey();
        return new HouseEdit(tree => HouseTreeEdits.FoundFromWedding(tree, key, wedding), key, false);
    }

    // The new years of a house that is there already; no change for a dynasty of the map.
    private DrawnChange Changed(string key, HouseTreePlan changed, Func<HouseTreePlan, HouseTreePlan> change)
    {
        HousePlan before = plan!.Houses.First(house => house.Key == key);
        HousePlan after = changed.Houses.First(house => house.Key == key);
        double last = after.Until ?? plan.Until;
        string words = after.DynastyId != null ? "On the map: its years stay" : YearsInWords(after.From, after.Until);
        Rect shape = after.DynastyId != null ? new Rect(bands[key].Left, RowTop(key), bands[key].Right - bands[key].Left, RowHeight) : Band(after.From, last, RowTop(key));
        return new DrawnChange(words, shape, before == after ? null : () => new HouseEdit(change, key, false));
    }

    private static string YearsInWords(double first, double? last)
    {
        return YearBands.Words(first) + (last == null ? ", goes on" : " to " + YearBands.Words(last.Value));
    }

    private double EmptyRowMiddle
    {
        get { return Top + (rows.Count * RowStep) + (RowHeight / 2); }
    }

    private Rect Band(double first, double last, double top)
    {
        return new Rect(view.X(first), top, Math.Max(2, view.X(last) - view.X(first)), RowHeight);
    }

    private Rect LineBetween(double year, double y1, double y2)
    {
        return new Rect(view.X(year), Math.Min(y1, y2), 1, Math.Abs(y2 - y1));
    }

    // The dashed shape, and the words above the mouse.
    private void ShowDrag(DrawnChange change)
    {
        dragShapes.ForEach(shape => canvas.Children.Remove(shape));
        dragShapes.Clear();
        Rectangle dashed = new Rectangle
        {
            Width = Math.Max(2, change.Shape.Width), Height = change.Shape.Height, StrokeThickness = 2, StrokeDashArray = new AvaloniaList<double> { 3, 2 }, RadiusX = 3, RadiusY = 3,
        };
        UiColours.Paint(dashed, Shape.StrokeProperty, UiColours.FocusLineBrush);
        TextBlock text = new TextBlock { Text = change.Words };
        UiColours.Paint(text, TextBlock.ForegroundProperty, UiColours.CardTextBrush);
        Border label = new Border { Child = text, Padding = new Thickness(6, 2), CornerRadius = new CornerRadius(3), BorderThickness = new Thickness(1) };
        UiColours.Paint(label, Border.BackgroundProperty, UiColours.CardBrush);
        UiColours.Paint(label, Border.BorderBrushProperty, UiColours.CardLineBrush);
        label.Measure(Size.Infinity);
        double x = Math.Clamp(change.Shape.X, 0, Math.Max(0, canvas.Width - label.DesiredSize.Width));
        double above = change.Shape.Y - label.DesiredSize.Height - 3;
        double y = above >= 0 ? above : change.Shape.Bottom + 3;
        foreach ((Control shape, double left, double top) in new (Control Shape, double Left, double Top)[] { (dashed, change.Shape.X, change.Shape.Y), (label, x, y) })
        {
            shape.IsHitTestVisible = false;
            dragShapes.Add(shape);
            YearBands.Put(canvas, shape, left, top);
        }
    }

    /// <summary>The words shown while dragging, "" when nothing is dragged (for tests).</summary>
    internal string DragWords
    {
        get { return dragShapes.OfType<Border>().Select(label => ((TextBlock)label.Child!).Text ?? "").FirstOrDefault() ?? ""; }
    }

    /// <summary>A place in the picture (for tests).</summary>
    /// <param name="key">A house, or null for the empty row.</param>
    /// <param name="year">A year.</param>
    /// <returns>The place, from the top left corner of the canvas, and the canvas.</returns>
    internal (Point At, Canvas Of) PlaceOf(string? key, double year)
    {
        return (new Point(view.X(year), key == null ? EmptyRowMiddle : RowMiddle(key)), canvas);
    }
}
