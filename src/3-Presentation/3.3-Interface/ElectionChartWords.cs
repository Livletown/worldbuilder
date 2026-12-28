// ElectionChartWords.cs (subset 3.3 Interface)
//
// WHAT: what is written on the chart of the Elections window: the names at the
// end of the lines, and the card with the numbers of the year under the mouse.
// WHY APART: the other file draws the lines; each stays short enough to read.
//
// WHY SOME ENDED LINES HAVE NO NAME: a long history has hundreds of parties that
// came and went. A name is written where a line stops only if it covers no other
// name, the parties that lived longest first. Zooming on some years shows the
// others, and the card of the mouse names them all.

using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia;
using Avalonia.Controls.Documents;
using Avalonia.Media;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The words of the chart (see the file header).</summary>
internal sealed partial class ElectionChart
{
    // The names at the right end, from top to bottom, moved apart when they would touch.
    private void DrawNames(DrawingContext context)
    {
        List<(double Y, ChartLine Line)> names = new List<(double, ChartLine)>();
        foreach (ChartLine line in content.Lines)
        {
            double last = line.ValueAt(lastShown, content.IsSteps);
            if (!double.IsNaN(last))
            {
                names.Add((HeightOf(last), line));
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

    // The names of the lines that stop before the end (parties that are gone), each where its line stops.
    private void DrawEndedNames(DrawingContext context)
    {
        List<(ChartLine Line, int Last, double Long)> ended = new List<(ChartLine, int, double)>();
        foreach (ChartLine line in content.Lines)
        {
            List<(int Cycle, double Value)> there = new List<(int Cycle, double Value)>(line.Points).FindAll(one => !double.IsNaN(one.Value));
            if (there.Count > 0 && there[^1].Cycle >= firstShown && double.IsNaN(line.ValueAt(lastShown, content.IsSteps)) && there[0].Cycle < lastShown)
            {
                ended.Add((line, there[^1].Cycle, PlaceOf(there[^1].Cycle) - PlaceOf(Math.Max(firstShown, there[0].Cycle))));
            }
        }

        ended.Sort((a, b) => b.Long.CompareTo(a.Long));
        IBrush ink = UiColours.BrushOf(this, UiColours.CardTextBrush);
        List<Rect> written = new List<Rect>();
        foreach ((ChartLine line, int last, double width) in ended)
        {
            Point end = new Point(PlaceOf(last), HeightOf(line.ValueAt(last, false)));
            FormattedText text = Words(line.Name, ink);
            Rect place = new Rect(end.X + 7, end.Y - (text.Height / 2), text.Width, text.Height);
            bool isLongEnough = width > text.Width + NameHeight;  // or the names would hide the lines: zooming shows them
            if (isLongEnough && place.Right <= Bounds.Width - RightRoom && !written.Exists(one => one.Intersects(place)))
            {
                written.Add(place.Inflate(2));
                context.DrawEllipse(new SolidColorBrush(line.Colour), null, end, 3, 3);
                using (context.PushOpacity(0.75))
                {
                    context.FillRectangle(UiColours.BrushOf(this, UiColours.CardBrush), place.Inflate(1), 3);  // the lines behind it stay visible, but do not cross the letters
                }

                context.DrawText(text, place.TopLeft);
            }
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
}
