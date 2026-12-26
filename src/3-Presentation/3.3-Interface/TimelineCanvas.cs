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
using Avalonia.Controls.Documents;
using Avalonia.Media;
using Avalonia.Styling;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Chronicle;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>A history date of the map, as the axis marks it.</summary>
/// <param name="Id">The date's ID.</param>
/// <param name="Label">Its label, such as "Year 1066".</param>
/// <param name="Position">Its number (the order of dates), used as its place on the axis.</param>
public sealed record TimelineMapDate(string Id, string Label, double Position);

/// <summary>The painted timeline (see the file header).</summary>
public sealed partial class TimelineCanvas : Control
{
    private TimelineBook timeline = TimelineBook.Empty;
    private IReadOnlyList<Reign> reigns = new List<Reign>();
    private IReadOnlyList<TimelineMapDate> mapDates = new List<TimelineMapDate>();
    private TimelineLayout? layout;

    /// <summary>Creates an empty timeline, showing the years 0 to 100 until it is fitted.</summary>
    public TimelineCanvas()
    {
        Focusable = true;
        ClipToBounds = true;
        ActualThemeVariantChanged += (sender, e) => Redraw();  // its colours are read while painting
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
    public double Measure(string text)
    {
        return Words(text, LetterSize, FontWeight.Normal, UiColours.DarkInk).Width;
    }

    // The size of the letters in the theme in use.
    private double LetterSize
    {
        get { return UiLetters.SizeOf(this, UiLetters.SmallSize); }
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
        IBrush ink = UiColours.BrushOf(this, UiColours.CardTextBrush);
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
        Color colour = TimelineColours.Of(box.Colour);
        IBrush fill = new SolidColorBrush(colour, box.Kind == TimelinePart.Reign ? 0.75 : 1);
        bool selected = box.Id == SelectedId;
        IPen outline = selected ? new Pen(UiColours.BrushOf(this, UiColours.ChosenLineBrush), 3) : new Pen(new SolidColorBrush(TimelineColours.Darker(colour)), 1);
        context.DrawRectangle(fill, outline, box.Area, 3, 3);
        IBrush textBrush = TimelineColours.IsLight(colour) ? UiColours.DarkInk : UiColours.LightInk;
        using (context.PushClip(box.Area.Deflate(2)))
        {
            bool tall = box.Area.Height >= TimelineLayout.MainRowHeight;
            FormattedText name = Words(box.Title, LetterSize, FontWeight.SemiBold, textBrush);
            double left = Math.Max(box.Area.Left, 0) + 6;  // the name stays in sight when the band starts off the left edge
            context.DrawText(name, new Point(left, box.Area.Top + 4));
            if (box.Text.Length > 0)
            {
                FormattedText words = Words(box.Text, LetterSize - 1, FontWeight.Normal, textBrush);
                Point place = tall ? new Point(left, box.Area.Top + 23) : new Point(left + name.Width + 10, box.Area.Top + 5);
                context.DrawText(words, place);
            }
        }
    }

    private void DrawEvent(DrawingContext context, TimelineBox box, IBrush ink)
    {
        Color colour = TimelineColours.Of(box.Colour);
        Color paper = (UiColours.BrushOf(this, UiColours.CardBrush) as ISolidColorBrush)?.Color ?? Colors.White;
        IPen link = new Pen(new SolidColorBrush(colour), 1.5);
        if (box.AxisTo != null)
        {
            // The span on the axis: a thick bar from its start to its end.
            context.DrawLine(new Pen(new SolidColorBrush(colour), 5), new Point(box.AxisFrom, layout!.AxisY), new Point(box.AxisTo.Value, layout.AxisY));
        }

        context.DrawLine(link, new Point(box.AxisFrom, layout!.AxisY), new Point(box.AxisFrom, box.Area.Top));
        context.DrawEllipse(new SolidColorBrush(colour), null, new Point(box.AxisFrom, layout.AxisY), 3.5, 3.5);
        bool selected = box.Id == SelectedId;
        IPen outline = selected ? new Pen(UiColours.BrushOf(this, UiColours.ChosenLineBrush), 3) : new Pen(new SolidColorBrush(colour), 1.5);
        context.DrawRectangle(new SolidColorBrush(TimelineColours.Lighter(colour, paper)), outline, box.Area, 3, 3);
        using (context.PushClip(box.Area.Deflate(1)))
        {
            context.DrawText(Words(box.Title, LetterSize, FontWeight.Normal, UiColours.DarkInk), new Point(box.Area.Left + 6, box.Area.Top + 3));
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
            FormattedText number = Words(year.ToString(CultureInfo.InvariantCulture), LetterSize - 1, FontWeight.Normal, ink);
            context.DrawText(number, new Point(x - number.Width / 2, y + 6));
        }

        if (View.ShowsMonths)
        {
            IPen thin = new Pen(ink, 0.7);
            // Counted in whole months (not by adding 1/12 again and again, which drifts).
            for (long month = (long)Math.Floor(firstShown * 12); View.X(month / 12.0) <= width; month++)
            {
                double x = View.X(month / 12.0);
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
            IBrush brush = shown ? UiColours.BrushOf(this, UiColours.ChosenLineBrush) : ink;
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
                IPen across = new Pen(UiColours.BrushOf(this, UiColours.ChosenLineBrush), 1.2, new DashStyle(new double[] { 4, 3 }, 0));
                context.DrawLine(across, new Point(x, 0), new Point(x, Math.Max(Bounds.Height, layout!.Height)));
                FormattedText label = Words(date.Label, LetterSize - 1, FontWeight.SemiBold, UiColours.BrushOf(this, UiColours.ChosenLineBrush));
                Point corner = new Point(x + 4, y - 9 - label.Height);
                // On paper, not on the bars above the axis: the words stay readable.
                context.DrawRectangle(UiColours.BrushOf(this, UiColours.CardBrush), null, new Rect(corner, new Size(label.Width + 6, label.Height)).Inflate(new Thickness(2, 0)), 3, 3);
                context.DrawText(label, corner);
            }
        }
    }

    private FormattedText Words(string text, double size, FontWeight weight, IBrush brush)
    {
        Typeface face = new Typeface(TextElement.GetFontFamily(this), FontStyle.Normal, weight);
        return new FormattedText(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, face, size, brush);
    }
}
