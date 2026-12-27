// ElectionChart.cs (subset 3.3 Interface)
//
// WHAT: the chart of the Elections window: one line for each party (or each value
// of a trait) over the years, published polls as pale dots, elections as upright
// lines to click on, and the events the user wrote as small triangles. Pointing at a year shows
// its numbers in a small card. What to draw is given by ElectionChartContent.cs.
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
internal sealed class ElectionChart : Control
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
        PointerMoved += (sender, e) => Point(CycleAt(e.GetPosition(this)));
        PointerExited += (sender, e) => Point(-1);
        PointerPressed += OnPressed;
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
        content = newContent;
        selected = electionCycle;
        InvalidateVisual();
    }

    /// <summary>Where a cycle is, from the left (tests click there).</summary>
    /// <param name="cycle">The cycle.</param>
    /// <returns>The distance in pixels.</returns>
    internal double PlaceOf(int cycle)
    {
        return LeftRoom + ((Bounds.Width - LeftRoom - RightRoom) * cycle / Math.Max(1, content.LastCycle));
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
        DrawElections(context);
        DrawDots(context);
        foreach (ChartLine line in content.Lines)
        {
            DrawLine(context, line);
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
        double years = content.YearOf(content.LastCycle) - content.YearOf(0);
        double step = RoundStep(years * 70 / Math.Max(1, Bounds.Width - LeftRoom - RightRoom));
        for (double year = Math.Ceiling(content.YearOf(0) / step) * step; year <= content.YearOf(content.LastCycle); year += step)
        {
            double x = LeftRoom + ((Bounds.Width - LeftRoom - RightRoom) * (year - content.YearOf(0)) / Math.Max(0.000001, years));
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

    // The names at the right end, from top to bottom, moved apart when they would touch.
    private void DrawNames(DrawingContext context)
    {
        List<(double Y, ChartLine Line)> names = new List<(double, ChartLine)>();
        foreach (ChartLine line in content.Lines)
        {
            if (line.Points.Count > 0 && !double.IsNaN(line.Points[^1].Value))
            {
                names.Add((HeightOf(line.Points[^1].Value), line));
            }
        }

        names.Sort((a, b) => a.Y.CompareTo(b.Y));
        double lowest = Bounds.Height - BottomRoom + 4;
        for (int i = names.Count - 1; i >= 0; i--)
        {
            // From the bottom up: each name leaves room for those under it.
            double limit = lowest - (NameHeight * (names.Count - 1 - i));
            double below = i == names.Count - 1 ? limit : Math.Min(limit, names[i + 1].Y - NameHeight);
            names[i] = (Math.Min(names[i].Y, below), names[i].Line);
        }

        IBrush ink = UiColours.BrushOf(this, UiColours.CardTextBrush);
        double x = Bounds.Width - RightRoom + 6;
        foreach ((double y, ChartLine line) in names)
        {
            context.DrawEllipse(new SolidColorBrush(line.Colour), null, new Point(x + 3, y), 4, 4);
            FormattedText text = Words(line.Name, ink);
            text.MaxTextWidth = RightRoom - 20;
            text.MaxLineCount = 1;
            text.Trimming = TextTrimming.CharacterEllipsis;
            context.DrawText(text, new Point(x + 11, y - (text.Height / 2)));
        }
    }

    // The year under the mouse: an upright line and a card with every number, the highest first.
    private void DrawPointed(DrawingContext context)
    {
        double x = PlaceOf(pointed);
        context.DrawLine(new Pen(UiColours.BrushOf(this, UiColours.CardSoftTextBrush), 1), new Point(x, TopRoom), new Point(x, Bounds.Height - BottomRoom));
        List<(ChartLine Line, double Value)> values = new List<(ChartLine, double)>();
        foreach (ChartLine line in content.Lines)
        {
            double value = line.ValueAt(pointed, content.IsSteps);
            if (!double.IsNaN(value))
            {
                values.Add((line, value));
                context.DrawEllipse(new SolidColorBrush(line.Colour), new Pen(UiColours.BrushOf(this, UiColours.CardBrush), 2), new Point(x, HeightOf(value)), 5, 5);
            }
        }

        values.Sort((a, b) => b.Value.CompareTo(a.Value));
        IBrush ink = UiColours.BrushOf(this, UiColours.CardTextBrush);
        List<FormattedText> rows = new List<FormattedText> { Words(content.TitleOf(pointed), ink, FontWeight.SemiBold) };
        foreach ((ChartLine line, double value) in values)
        {
            rows.Add(Words(content.Write(value) + "  " + line.Name, ink));
        }

        double width = 0;
        foreach (FormattedText row in rows)
        {
            width = Math.Max(width, row.Width);
        }

        Size size = new Size(width + 30, (rows.Count * NameHeight) + 12);
        double left = x + 12 + size.Width > Bounds.Width ? x - 12 - size.Width : x + 12;
        Rect card = new Rect(new Point(Math.Max(0, left), TopRoom), size);
        context.DrawRectangle(UiColours.BrushOf(this, UiColours.CardBrush), new Pen(UiColours.BrushOf(this, UiColours.CardLineBrush), 1), card, 5, 5);
        for (int i = 0; i < rows.Count; i++)
        {
            double y = card.Top + 6 + (i * NameHeight);
            if (i > 0)
            {
                context.DrawEllipse(new SolidColorBrush(values[i - 1].Line.Colour), null, new Point(card.Left + 12, y + 7), 4, 4);
            }

            context.DrawText(rows[i], new Point(card.Left + (i == 0 ? 8 : 22), y));
        }
    }

    private FormattedText Words(string text, IBrush ink, FontWeight weight = FontWeight.Normal)
    {
        return new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(TextElement.GetFontFamily(this), FontStyle.Normal, weight), TextSize, ink);
    }

    private int CycleAt(Point at)
    {
        double width = Bounds.Width - LeftRoom - RightRoom;
        bool outside = content.Lines.Count == 0 || at.X < LeftRoom - 6 || at.X > LeftRoom + width + 6;
        return outside ? -1 : Math.Clamp((int)Math.Round((at.X - LeftRoom) / width * content.LastCycle), 0, content.LastCycle);
    }

    private void Point(int cycle)
    {
        if (cycle != pointed)
        {
            pointed = cycle;
            InvalidateVisual();
        }
    }

    private void OnPressed(object? sender, PointerPressedEventArgs e)
    {
        int cycle = CycleAt(e.GetPosition(this));
        int nearest = -1;
        foreach (int one in content.ElectionCycles)
        {
            nearest = nearest < 0 || Math.Abs(one - cycle) < Math.Abs(nearest - cycle) ? one : nearest;
        }

        if (cycle >= 0 && nearest >= 0)
        {
            ElectionClicked?.Invoke(this, nearest);
        }
    }
}
