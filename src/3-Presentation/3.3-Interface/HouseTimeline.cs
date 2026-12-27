// HouseTimeline.cs (subset 3.3 Interface)
//
// WHAT: the tree of houses the user defines in "Generate people > Houses", drawn along
// the years, one row for each house:
//   [Alding                                  ]
//        │              o                        a wedding between two houses
//        │   [Beorning  |                    ]
//        └─[Alding of Westhold       ]           a branch
//                 [Carrow            ]            born of a wedding: two lines
//   ──┬────────┬────────┬─────────┬────  years
// A click on a house shows its people. A house that cannot be made is outlined in red.
//
// WHY ALONG THE YEARS and not as boxes one under the other: the years are what the user
// types; here one sees at once that a house ends before the wedding it should have.
//
// IT IS DRAWN FROM THE PLAN, without waiting for the people.

using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Media;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.HouseTrees;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>What the drawing tells of one house besides its plan.</summary>
/// <param name="Name">Its name.</param>
/// <param name="Colour">Its colour, or null while it is not made.</param>
/// <param name="Problem">Why it cannot be made, or "".</param>
internal sealed record HouseLook(string Name, MapColour? Colour, string Problem);

/// <summary>Draws the houses along the years (see the file header).</summary>
internal sealed class HouseTimeline : UserControl
{
    private const double RowHeight = 24;
    private const double RowStep = 32;
    private const double Top = 6;

    private readonly Canvas canvas = new Canvas();
    private readonly Action<string> housePressed;
    private readonly Dictionary<string, int> rows = new Dictionary<string, int>(StringComparer.Ordinal);
    private HouseTreePlan? plan;
    private IReadOnlyDictionary<string, HouseLook> looks = new Dictionary<string, HouseLook>();
    private TimelineView view = new TimelineView(0, 1);

    /// <summary>Creates the drawing, empty.</summary>
    /// <param name="housePressed">Called with the key of a house when its band is clicked.</param>
    public HouseTimeline(Action<string> housePressed)
    {
        this.housePressed = housePressed;
        Content = new ScrollViewer { Content = canvas, MaxHeight = 330 };  // some fifty houses must leave room for the people
        SizeChanged += (sender, e) =>
        {
            if (e.WidthChanged)
            {
                Draw();
            }
        };
    }

    /// <summary>Shows a plan.</summary>
    /// <param name="shown">The plan.</param>
    /// <param name="lookOf">The name, colour and problem of each house, by its key.</param>
    public void Show(HouseTreePlan shown, IReadOnlyDictionary<string, HouseLook> lookOf)
    {
        plan = shown with { Houses = shown.Houses.Where(house => house.DynastyId != null || double.IsFinite(house.From)).ToList() };  // the others have no place yet
        looks = lookOf;
        Draw();
    }

    private void Draw()
    {
        canvas.Children.Clear();
        rows.Clear();
        double width = Bounds.Width - 14;  // the scroll bar
        if (plan == null || plan.Houses.Count == 0 || width < 50)
        {
            canvas.Height = 0;
            return;
        }

        // A house of the map has no years in the plan: its band runs over the whole picture.
        double first = plan.Houses.Where(house => house.DynastyId == null).Select(house => house.From).DefaultIfEmpty(plan.Until - 100).Min();
        first = Math.Min(first, plan.Until - 1);
        view = YearBands.Fitting(first, plan.Until, width);
        List<HousePlan> sorted = plan.Houses.OrderBy(house => house.DynastyId == null ? house.From : double.NegativeInfinity).ToList();
        for (int i = 0; i < sorted.Count; i++)
        {
            rows[sorted[i].Key] = i;
        }

        double axisTop = Top + (sorted.Count * RowStep);
        YearBands.DrawAxis(canvas, view, axisTop, width, Top);
        foreach (HousePlan house in sorted)
        {
            DrawOrigin(house, house.FirstParent, house.SecondParent != null);
            DrawOrigin(house, house.SecondParent, house.SecondParent != null);
        }

        foreach (HousePlan house in sorted)
        {
            DrawHouse(house, first, width);
        }

        foreach (WeddingPlan wedding in plan.Weddings)
        {
            DrawWedding(wedding);
        }

        canvas.Height = axisTop + YearBands.AxisHeight;
        canvas.Width = width;
    }

    private void DrawHouse(HousePlan house, double first, double width)
    {
        HouseLook look = looks.GetValueOrDefault(house.Key) ?? new HouseLook(house.Name, null, "");
        double from = house.DynastyId == null ? house.From : first;
        double until = house.Until < plan!.Until ? house.Until.Value : plan.Until;
        double x = Math.Clamp(view.X(from), 0, width - 10);
        string years = house.DynastyId != null ? "on the map already" : YearBands.Words(from) + (house.Until == null ? ", goes on" : " to " + YearBands.Words(until));
        string tip = look.Name + "\n" + years + (look.Problem.Length == 0 ? "" : "\n" + look.Problem);
        Border band = YearBands.Make(view.X(until) - x, RowHeight, look.Name, look.Colour, tip, () => housePressed(house.Key));
        if (look.Problem.Length > 0)
        {
            band.BorderThickness = new Thickness(2);
            UiColours.Paint(band, Border.BorderBrushProperty, UiColours.ProblemTextBrush);
        }

        YearBands.Put(canvas, band, x, RowTop(house.Key));
    }

    // From the house it comes from, down (or up) to its beginning.
    private void DrawOrigin(HousePlan house, string? parentKey, bool ofWedding)
    {
        if (parentKey == null || !rows.ContainsKey(parentKey))
        {
            return;
        }

        double x = view.X(house.From) + 6;
        AddLine(x, RowMiddle(parentKey), RowMiddle(house.Key), ofWedding ? UiColours.SecondLineBrush : UiColours.TreeLineBrush);
    }

    private void DrawWedding(WeddingPlan wedding)
    {
        if (!rows.ContainsKey(wedding.FirstHouse) || !rows.ContainsKey(wedding.SecondHouse))
        {
            return;
        }

        double x = view.X(wedding.Year);
        double first = RowMiddle(wedding.FirstHouse);
        double second = RowMiddle(wedding.SecondHouse);
        AddLine(x, first, second, UiColours.MarriageBrush);
        foreach (double y in new[] { first, second })
        {
            Ellipse ring = new Ellipse { Width = 9, Height = 9, StrokeThickness = 2 };
            UiColours.Paint(ring, Shape.StrokeProperty, UiColours.MarriageBrush);
            UiColours.Paint(ring, Shape.FillProperty, UiColours.CardBrush);
            ToolTip.SetTip(ring, "Wedding in " + YearBands.Words(wedding.Year));
            YearBands.Put(canvas, ring, x - 4.5, y - 4.5);
        }
    }

    private void AddLine(double x, double y1, double y2, string colour)
    {
        Line line = new Line { StartPoint = new Point(x, y1), EndPoint = new Point(x, y2), StrokeThickness = 2 };
        UiColours.Paint(line, Shape.StrokeProperty, colour);
        canvas.Children.Add(line);
    }

    private double RowTop(string key)
    {
        return Top + (rows[key] * RowStep);
    }

    private double RowMiddle(string key)
    {
        return RowTop(key) + (RowHeight / 2);
    }
}
