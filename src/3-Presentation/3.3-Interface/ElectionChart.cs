// ElectionChart.cs (subset 3.3 Interface)
//
// WHAT: the chart of the Elections window: one line for each party (or each value
// of a trait) over the years, published polls as pale dots, elections as upright
// lines to click on, and the events the user wrote as small triangles. Pointing at a year shows
// its numbers in a small card (ElectionChartWords.cs), and the wheel of the mouse
// zooms on some years (ElectionChartZoom.cs). What to draw is given by ElectionChartContent.cs.
//
// WHY THE NAMES STAND AT THE END OF THE LINES: a separate legend makes the eye
// travel; here each name is where its line ends, and never on another one.

using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Input;
using Avalonia.Media;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The lines over time (see the file header).</summary>
internal sealed partial class ElectionChart : Control
{
    private const double LeftRoom = 38;
    private const double GridOpacity = 0.5;  // the grid stays behind the lines of the parties
    private const double RightRoom = 140;
    private const double TopRoom = 10;
    private const double BottomRoom = 24;
    private const double NameHeight = 15;
    private const double TextSize = 11;
    private ElectionChartContent content = ElectionChartContent.Nothing;
    private int selected = -1;     // the cycle of the election shown under the chart
    private int pointed = -1;      // the cycle under the mouse

    /// <summary>Creates an empty chart.</summary>
    public ElectionChart()
    {
        MinHeight = 180;
        ClipToBounds = true;
        ActualThemeVariantChanged += (sender, e) => InvalidateVisual();  // its colours are read while painting
        PointerMoved += OnMoved;
        PointerExited += (sender, e) => Point(-1);
        PointerPressed += OnPressed;
        PointerReleased += OnReleased;
        PointerWheelChanged += OnWheel;
    }

    /// <summary>Raised with the cycle of the election nearest to a click.</summary>
    public event EventHandler<int>? ElectionClicked;

    /// <summary>What is drawn (for tests).</summary>
    internal ElectionChartContent Shown
    {
        get { return content; }
    }

    /// <summary>Shows other lines.</summary>
    /// <param name="newContent">What to draw.</param>
    /// <param name="electionCycle">The cycle of the election shown under the chart, or -1.</param>
    public void Show(ElectionChartContent newContent, int electionCycle)
    {
        KeepZoom(content, newContent);  // ElectionChartZoom.cs
        content = newContent;
        selected = electionCycle;
        InvalidateVisual();
    }

    /// <summary>Where a cycle is, from the left (tests click there).</summary>
    /// <param name="cycle">The cycle.</param>
    /// <returns>The distance in pixels; outside the chart for a year that is not shown.</returns>
    internal double PlaceOf(double cycle)
    {
        return LeftRoom + (PlotWidth * (cycle - firstShown) / Math.Max(1, lastShown - firstShown));
    }

    private double PlotWidth
    {
        get { return Bounds.Width - LeftRoom - RightRoom; }
    }

    /// <inheritdoc/>
    public override void Render(DrawingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));  // the whole surface feels the mouse
        if (content.Lines.Count == 0)
        {
            return;
        }

        DrawGrid(context);
        using (context.PushClip(new Rect(LeftRoom - 5, 0, Math.Max(0, PlotWidth + 10), Bounds.Height)))  // the years that are not shown stay out
        {
            DrawElections(context);
            DrawDots(context);
            foreach (ChartLine line in content.Lines)
            {
                DrawLine(context, line);
            }

            DrawEndedNames(context);
        }

        DrawNames(context);
        if (pointed >= 0)
        {
            DrawPointed(context);
        }
    }

    private double HeightOf(double value)
    {
        return Bounds.Height - BottomRoom - ((Bounds.Height - BottomRoom - TopRoom) * Math.Min(1, value / content.Top));
    }

    private void DrawGrid(DrawingContext context)
    {
        Pen pen = new Pen(UiColours.BrushOf(this, UiColours.LineBrush), 1);
        IBrush soft = UiColours.BrushOf(this, UiColours.CardSoftTextBrush);
        for (int i = 0; i <= 4; i++)
        {
            double value = content.Top * i / 4;
            double y = Math.Round(HeightOf(value)) + 0.5;
            using (context.PushOpacity(GridOpacity))
            {
                context.DrawLine(pen, new Point(LeftRoom, y), new Point(Bounds.Width - RightRoom, y));
            }

            FormattedText text = Words(content.Write(value), soft);
            context.DrawText(text, new Point(LeftRoom - text.Width - 5, y - (text.Height / 2)));
        }

        // A year about every 70 pixels, always a round number.
        double first = content.YearOf(firstShown);
        double years = content.YearOf(lastShown) - first;
        double step = RoundStep(years * 70 / Math.Max(1, PlotWidth));
        for (double year = Math.Ceiling(first / step) * step; year <= first + years; year += step)
        {
            double x = LeftRoom + (PlotWidth * (year - first) / Math.Max(0.000001, years));
            FormattedText text = Words(NumberField.Write(year), soft);
            context.DrawText(text, new Point(x - (text.Width / 2), Bounds.Height - BottomRoom + 6));
        }
    }

    /// <summary>The nearest round step above a number: 1, 2, 5, 10, 20, 50...</summary>
    /// <param name="atLeast">The number.</param>
    /// <returns>The step.</returns>
    internal static double RoundStep(double atLeast)
    {
        double ten = 0.01;
        while (true)
        {
            foreach (double part in new[] { 1.0, 2.0, 5.0 })
            {
                if (ten * part >= atLeast)
                {
                    return ten * part;
                }
            }

            ten *= 10;
        }
    }

    private void DrawElections(DrawingContext context)
    {
        Pen pen = new Pen(UiColours.BrushOf(this, UiColours.LineBrush), 1, new DashStyle(new double[] { 2, 3 }, 0));
        Pen chosen = new Pen(UiColours.BrushOf(this, UiColours.FocusLineBrush), 2);
        double bottom = Bounds.Height - BottomRoom;
        foreach (int cycle in content.ElectionCycles)
        {
            double x = PlaceOf(cycle);
            using (context.PushOpacity(cycle == selected ? 1 : GridOpacity))
            {
                context.DrawLine(cycle == selected ? chosen : pen, new Point(x, TopRoom), new Point(x, bottom));
            }
        }

        IBrush mark = UiColours.BrushOf(this, UiColours.ProblemTextBrush);
        foreach (int cycle in content.EventCycles)
        {
            double x = PlaceOf(cycle);
            StreamGeometry triangle = new StreamGeometry();
            using (StreamGeometryContext shape = triangle.Open())
            {
                shape.BeginFigure(new Point(x, bottom - 7), true);
                shape.LineTo(new Point(x + 4, bottom));
                shape.LineTo(new Point(x - 4, bottom));
                shape.EndFigure(true);
            }

            context.DrawGeometry(mark, null, triangle);
        }
    }

    private void DrawDots(DrawingContext context)
    {
        IBrush[] pale = new IBrush[content.Lines.Count];
        for (int i = 0; i < pale.Length; i++)
        {
            pale[i] = new SolidColorBrush(content.Lines[i].Colour, 0.45);
        }

        foreach (ChartDot dot in content.Dots)
        {
            context.DrawEllipse(pale[dot.Line], null, new Point(PlaceOf(dot.Cycle), HeightOf(dot.Value)), 1.7, 1.7);
        }
    }

    // A line has holes where its party does not exist.
    private void DrawLine(DrawingContext context, ChartLine line)
    {
        Pen pen = new Pen(new SolidColorBrush(line.Colour), 2, lineJoin: PenLineJoin.Round);
        StreamGeometry path = new StreamGeometry();
        using (StreamGeometryContext shape = path.Open())
        {
            bool drawing = false;
            for (int i = 0; i < line.Points.Count; i++)
            {
                (int cycle, double value) = line.Points[i];
                bool follows = drawing && !double.IsNaN(value);
                if (follows && content.IsSteps)
                {
                    shape.LineTo(new Point(PlaceOf(cycle), HeightOf(line.Points[i - 1].Value)));  // seats stay the same until the next election
                }

                if (follows)
                {
                    shape.LineTo(new Point(PlaceOf(cycle), HeightOf(value)));
                }
                else if (!double.IsNaN(value))
                {
                    shape.BeginFigure(new Point(PlaceOf(cycle), HeightOf(value)), false);
                }

                drawing = !double.IsNaN(value);
            }
        }

        context.DrawGeometry(null, pen, path);
    }

    private int CycleAt(Point at)
    {
        bool outside = content.Lines.Count == 0 || at.X < LeftRoom - 6 || at.X > LeftRoom + PlotWidth + 6;
        return outside ? -1 : Math.Clamp((int)Math.Round(firstShown + ((at.X - LeftRoom) / PlotWidth * (lastShown - firstShown))), firstShown, lastShown);
    }

    private void Point(int cycle)
    {
        if (cycle != pointed)
        {
            pointed = cycle;
            InvalidateVisual();
        }
    }
}
