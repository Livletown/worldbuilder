// TimelineCanvasDrag.cs (subset 3.3 Interface)
//
// WHAT: another part of the TimelineCanvas class ("partial class"): the
// new dates of a period or an event being dragged (TimelineCanvasPointer.cs
// handles the mouse itself), and the tip showing an event's text.
//
// WHY A DATE KEEPS ITS PRECISION: a period "18/5/1804 to 2/12/1815"
// dragged while the panel shows whole years must not lose its days: the
// move is a whole number of years, months or days (the zoom's unit), and
// each date stays as precise as it was, or as the zoom, whichever is finer.

using System;
using Avalonia;
using Worldbuilder.Model.Chronicle;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The dates of a dragged period or event (see the file header).</summary>
public sealed partial class TimelineCanvas
{
    // The pressed item with its dates moved by some years. The move is a whole number of the
    // zoom's unit (years, months or days), and each date keeps its own precision unless the
    // zoom is finer: a day stays a day when moved by whole years.
    private object? MovedBy(double years)
    {
        double unit = View.ShowsMonths && View.ShowsDays ? 1.0 / (12 * TimelineDate.DaysPerMonth) : View.ShowsMonths ? 1.0 / 12 : 1.0;
        double shift = Math.Round(years / unit) * unit;
        if (original is TimelinePeriod period)
        {
            TimelineDate start = dragKind == DragKind.EndEdge ? period.Start : Shifted(period.Start, shift);
            TimelineDate end = dragKind == DragKind.StartEdge ? period.End : Shifted(period.End, shift);
            if (end.Position < start.Position)
            {
                // An edge dragged past the other: the period shrinks to one instant instead.
                if (dragKind == DragKind.StartEdge)
                {
                    start = end;
                }
                else
                {
                    end = start;
                }
            }

            return period.WithDates(start, end);
        }

        if (original is TimelineEvent item)
        {
            TimelineDate at = Shifted(item.At, shift);
            TimelineDate? until = item.Until == null ? null : Shifted(item.Until, shift);
            if (until != null && until.Position < at.Position)
            {
                until = at;
            }

            return item.WithDates(at, until);
        }

        return null;
    }

    // A date moved by some years, as precise as itself or as the zoom, whichever is finer.
    private TimelineDate Shifted(TimelineDate date, double shift)
    {
        bool withMonth = date.Month != null || View.ShowsMonths;
        bool withDay = date.Day != null || (View.ShowsMonths && View.ShowsDays);
        return TimelineDate.Nearest(date.Position + shift, withMonth, withDay);
    }

    // The text of an event under the mouse, shown as a tip (the box itself has room for its title only).
    private void ShowTextUnderMouse(Point point)
    {
        TimelineBox? box = layout?.HitTest(point);
        string? tip = box == null ? null : box.Text.Length > 0 ? box.Title + "\n" + box.Text : box.Kind == TimelinePart.Event ? box.Title : null;
        if (!Equals(Avalonia.Controls.ToolTip.GetTip(this), tip))
        {
            Avalonia.Controls.ToolTip.SetTip(this, tip);
        }
    }

    // The timeline with the dragged item at its new place.
    private TimelineBook WithDragged(TimelineBook book)
    {
        if (dragged is TimelinePeriod period)
        {
            return book.WithPeriod(period);
        }

        return dragged is TimelineEvent item ? book.WithEvent(item) : book;
    }
}
