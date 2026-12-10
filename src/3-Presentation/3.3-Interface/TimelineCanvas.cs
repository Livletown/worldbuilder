// TimelineCanvas.cs (subset 3.3 Interface)
//
// WHAT: the drawing of the timeline panel (0.47.0): the periods as
// coloured bands, the rulers row, the year axis with the map's dates
// (the date the map shows marked by a line across), and the events as
// boxes joined to their date or span on the axis. Where each thing goes
// is worked out by TimelineLayout.cs; this file only paints it.
// The mouse (zoom, pan, select, drag, double-click) is in
// TimelineCanvasPointer.cs, the other part of this class.
//
// WHY ONE CONTROL THAT PAINTS EVERYTHING (instead of one control per box):
// a timeline can hold hundreds of events and reigns; painting them in one
// pass is fast and keeps the layout in one place.

using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Styling;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Chronicle;

namespace Worldbuilder.Presentation.Interface;

/// <summary>A history date of the map, as the axis marks it.</summary>
/// <param name="Id">The date's ID.</param>
/// <param name="Label">Its label, such as "Year 1066".</param>
/// <param name="Position">Its number (the order of dates), used as its place on the axis.</param>
public sealed record TimelineMapDate(string Id, string Label, double Position);

/// <summary>The painted timeline (see the file header).</summary>
public sealed partial class TimelineCanvas : Control
{
    private const double FontSize = 12;
    private static readonly IBrush SelectedBrush = new SolidColorBrush(Color.FromRgb(30, 120, 255));

    private TimelineBook timeline = TimelineBook.Empty;
    private IReadOnlyList<Reign> reigns = new List<Reign>();
    private IReadOnlyList<TimelineMapDate> mapDates = new List<TimelineMapDate>();
    private TimelineLayout? layout;

    /// <summary>Creates an empty timeline, showing the years 0 to 100 until it is fitted.</summary>
    public TimelineCanvas()
    {
        Focusable = true;
        ClipToBounds = true;
    }

    /// <summary>Which years are shown.</summary>
    public TimelineView View { get; private set; } = new TimelineView(0, 8);

    /// <summary>True when the rulers row is drawn.</summary>
    public bool ShowsRulersRow { get; private set; }

    /// <summary>The ID of the selected period or event, or null.</summary>
    public string? SelectedId { get; private set; }

    /// <summary>The ID of the date the map shows, or null for "before the first date".</summary>
    public string? ShownDateId { get; private set; }

    /// <summary>The layout of the last drawing (for tests); null before the first one.</summary>
    public TimelineLayout? Layout => layout;

    /// <summary>The periods and events drawn (with a dragged one at its new place while the mouse is down).</summary>
    public TimelineBook Shown => dragged == null ? timeline : WithDragged(timeline);

    /// <summary>Shows other periods, events, reigns or map dates.</summary>
    /// <param name="book">The periods and events.</param>
    /// <param name="rulers">The rulers row's reigns.</param>
    /// <param name="showRulersRow">True to draw a rulers row.</param>
    /// <param name="dates">The map's history dates.</param>
    /// <param name="shownDateId">The date the map shows.</param>
    public void Show(TimelineBook book, IReadOnlyList<Reign> rulers, bool showRulersRow, IReadOnlyList<TimelineMapDate> dates, string? shownDateId)
    {
        timeline = book ?? throw new ArgumentNullException(nameof(book));
        reigns = rulers ?? throw new ArgumentNullException(nameof(rulers));
        mapDates = dates ?? throw new ArgumentNullException(nameof(dates));
        ShowsRulersRow = showRulersRow;
        ShownDateId = shownDateId;
        if (SelectedId != null && book.FindPeriod(SelectedId) == null && book.FindEvent(SelectedId) == null)
        {
            SelectedId = null;  // removed (by undo, say)
        }

        Redraw();
    }

    /// <summary>Shows other years.</summary>
    /// <param name="view">The years to show.</param>
    public void ShowYears(TimelineView view)
    {
        View = view ?? throw new ArgumentNullException(nameof(view));
        Redraw();
    }

    /// <summary>Shows every period, event, reign and map date (the "Fit" button).</summary>
    public void FitAll()
    {
        List<double> positions = new List<double>();
        foreach (TimelinePeriod period in timeline.Periods)
        {
            positions.Add(period.Start.Position);
            positions.Add(period.End.Position);
        }

        foreach (TimelineEvent item in timeline.Events)
        {
            positions.Add(item.At.Position);
            positions.Add((item.Until ?? item.At).Position);
        }

        foreach (Reign reign in reigns)
        {
            positions.Add(reign.Start);
        }

        foreach (TimelineMapDate date in mapDates)
        {
            positions.Add(date.Position);
        }

        ShowYears(TimelineView.Fit(positions, Bounds.Width > 0 ? Bounds.Width : 800));
    }

    /// <summary>Selects a period or event (or nothing).</summary>
    /// <param name="id">Its ID, or null.</param>
    public void Select(string? id)
    {
        SelectedId = id;
        InvalidateVisual();
    }

    /// <summary>The width of a text in the timeline's font.</summary>
    /// <param name="text">The text.</param>
    /// <returns>Its width in pixels.</returns>
    public static double Measure(string text)
    {
        return Words(text, FontSize, FontWeight.Normal, Brushes.Black).Width;
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        double width = double.IsInfinity(availableSize.Width) ? 800 : availableSize.Width;
        TimelineLayout made = MakeLayout(width);
        return new Size(width, made.Height);
    }

    /// <inheritdoc />
    public override void Render(DrawingContext context)
    {
        layout = MakeLayout(Bounds.Width);
        context.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));  // the empty parts take clicks too
        bool dark = ActualThemeVariant == ThemeVariant.Dark;
        IBrush ink = dark ? new SolidColorBrush(Color.FromRgb(220, 220, 220)) : new SolidColorBrush(Color.FromRgb(50, 50, 50));
        foreach (TimelineBox box in layout.Boxes)
        {
            if (box.Kind != TimelinePart.Event)
            {
                DrawBand(context, box);
            }
        }

        DrawAxis(context, ink);
        foreach (TimelineBox box in layout.Boxes)
        {
            if (box.Kind == TimelinePart.Event)
            {
                DrawEvent(context, box, ink);
            }
        }
    }

    private TimelineLayout MakeLayout(double width)
    {
        return TimelineLayout.Make(Shown, reigns, ShowsRulersRow, View, width, Measure);
    }

    // Called after any change: the height may change too (more lanes or rows).
    private void Redraw()
    {
        InvalidateMeasure();
        InvalidateVisual();
    }

    private void DrawBand(DrawingContext context, TimelineBox box)
    {
        Color colour = ColourOf(box.Colour);
        IBrush fill = new SolidColorBrush(colour, box.Kind == TimelinePart.Reign ? 0.75 : 1);
        bool selected = box.Id == SelectedId;
        IPen outline = selected ? new Pen(SelectedBrush, 2.5) : new Pen(new SolidColorBrush(Darker(colour)), 1);
        context.DrawRectangle(fill, outline, box.Area, 3, 3);
        IBrush textBrush = IsLight(colour) ? Brushes.Black : Brushes.White;
        using (context.PushClip(box.Area.Deflate(2)))
        {
            bool tall = box.Area.Height >= TimelineLayout.MainRowHeight;
            FormattedText name = Words(box.Title, FontSize, FontWeight.SemiBold, textBrush);
            double left = Math.Max(box.Area.Left, 0) + 6;  // the name stays in sight when the band starts off the left edge
            context.DrawText(name, new Point(left, box.Area.Top + 4));
            if (box.Text.Length > 0)
            {
                FormattedText words = Words(box.Text, FontSize - 1, FontWeight.Normal, textBrush);
                Point place = tall ? new Point(left, box.Area.Top + 23) : new Point(left + name.Width + 10, box.Area.Top + 5);
                context.DrawText(words, place);
            }
        }
    }

    private void DrawEvent(DrawingContext context, TimelineBox box, IBrush ink)
    {
        Color colour = ColourOf(box.Colour);
        IPen link = new Pen(new SolidColorBrush(colour), 1.5);
        if (box.AxisTo != null)
        {
            // The span on the axis: a thick bar from its start to its end.
            context.DrawLine(new Pen(new SolidColorBrush(colour), 5), new Point(box.AxisFrom, layout!.AxisY), new Point(box.AxisTo.Value, layout.AxisY));
        }

        context.DrawLine(link, new Point(box.AxisFrom, layout!.AxisY), new Point(box.AxisFrom, box.Area.Top));
        context.DrawEllipse(new SolidColorBrush(colour), null, new Point(box.AxisFrom, layout.AxisY), 3.5, 3.5);
        bool selected = box.Id == SelectedId;
        IPen outline = selected ? new Pen(SelectedBrush, 2.5) : new Pen(new SolidColorBrush(colour), 1.5);
        context.DrawRectangle(new SolidColorBrush(Lighter(colour)), outline, box.Area, 3, 3);
        using (context.PushClip(box.Area.Deflate(1)))
        {
            context.DrawText(Words(box.Title, FontSize, FontWeight.Normal, Brushes.Black), new Point(box.Area.Left + 6, box.Area.Top + 3));
        }
    }

    // The year axis, its numbers, the month marks when wide enough, and the map's dates.
    private void DrawAxis(DrawingContext context, IBrush ink)
    {
        double y = layout!.AxisY;
        double width = Bounds.Width;
        IPen line = new Pen(ink, 1.5);
        context.DrawLine(line, new Point(0, y), new Point(width, y));
        long step = View.YearStep();
        double firstShown = View.PositionAt(0);
        long year = (long)Math.Floor(firstShown / step) * step;
        for (; View.X(year) <= width; year += step)
        {
            double x = View.X(year);
            context.DrawLine(line, new Point(x, y - 4), new Point(x, y + 4));
            FormattedText number = Words(year.ToString(CultureInfo.InvariantCulture), FontSize - 1, FontWeight.Normal, ink);
            context.DrawText(number, new Point(x - number.Width / 2, y + 6));
        }

        if (View.ShowsMonths)
        {
            IPen thin = new Pen(ink, 0.7);
            for (double month = Math.Floor(firstShown * 12) / 12; View.X(month) <= width; month += 1.0 / 12)
            {
                double x = View.X(month);
                context.DrawLine(thin, new Point(x, y - 2), new Point(x, y + 2));
            }
        }

        DrawMapDates(context, ink, y);
    }

    // The map's dates: a small mark on the axis; the date the map shows has a line across the panel.
    private void DrawMapDates(DrawingContext context, IBrush ink, double y)
    {
        foreach (TimelineMapDate date in mapDates)
        {
            double x = View.X(date.Position);
            bool shown = date.Id == ShownDateId;
            IBrush brush = shown ? SelectedBrush : ink;
            StreamGeometry mark = new StreamGeometry();
            using (StreamGeometryContext pen = mark.Open())
            {
                pen.BeginFigure(new Point(x, y - 1), true);
                pen.LineTo(new Point(x - 5, y - 9));
                pen.LineTo(new Point(x + 5, y - 9));
                pen.EndFigure(true);
            }

            context.DrawGeometry(brush, null, mark);
            if (shown)
            {
                IPen across = new Pen(SelectedBrush, 1.2, new DashStyle(new double[] { 4, 3 }, 0));
                context.DrawLine(across, new Point(x, 0), new Point(x, Math.Max(Bounds.Height, layout!.Height)));
                FormattedText label = Words(date.Label, FontSize - 1, FontWeight.SemiBold, SelectedBrush);
                context.DrawText(label, new Point(x + 4, y - 9 - label.Height));
            }
        }
    }

    private static FormattedText Words(string text, double size, FontWeight weight, IBrush brush)
    {
        Typeface face = new Typeface(FontFamily.Default, FontStyle.Normal, weight);
        return new FormattedText(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, face, size, brush);
    }

    private static Color ColourOf(MapColour colour)
    {
        return Color.FromRgb(colour.Red, colour.Green, colour.Blue);
    }

    // Light colours get black writing, dark ones white (the usual luminance weights of ITU-R BT.601).
    private static bool IsLight(Color colour)
    {
        return 0.299 * colour.R + 0.587 * colour.G + 0.114 * colour.B > 140;
    }

    private static Color Darker(Color colour)
    {
        return Color.FromRgb((byte)(colour.R * 0.6), (byte)(colour.G * 0.6), (byte)(colour.B * 0.6));
    }

    // An event box is a pale shade of its colour, so its black title stays readable.
    private static Color Lighter(Color colour)
    {
        return Color.FromRgb((byte)(colour.R + (255 - colour.R) * 0.7), (byte)(colour.G + (255 - colour.G) * 0.7), (byte)(colour.B + (255 - colour.B) * 0.7));
    }
}
