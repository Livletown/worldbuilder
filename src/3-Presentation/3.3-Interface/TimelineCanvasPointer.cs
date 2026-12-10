// TimelineCanvasPointer.cs (subset 3.3 Interface)
//
// WHAT: the other part of the TimelineCanvas class ("partial class"): the
// mouse and keys of the timeline panel (0.47.0):
// - the wheel zooms around the mouse; dragging the background moves the years;
// - a click on a period or an event selects it; dragging it moves it in
//   time (its length kept); dragging a period's left or right edge
//   changes only its start or end (the project owner's choice "forms
//   plus dragging");
// - a double-click opens its form; a double-click on empty space offers
//   a new event there; a click on the axis shows the map at the nearest date;
// - Delete removes the selected period or event.
//
// WHY THE CANVAS ONLY TELLS (events) AND NEVER CHANGES THE MAP: the map
// changes only through commands (CLAUDE.md rule 6); the panel turns
// these events into commands. While dragging, the moved item is only
// drawn at its new place; ONE command is sent when the mouse is released,
// so one Ctrl+Z puts it back.
//
// HOW PRECISE A DRAGGED DATE IS: as precise as the zoom allows (a whole
// year, a month when months are 24 pixels wide or more, a day when days are
// 8 pixels wide or more), so a date never gets a day nobody could aim at.

using System;
using Avalonia;
using Avalonia.Input;
using Worldbuilder.Model.Chronicle;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The mouse and keys of the timeline (see the file header).</summary>
public sealed partial class TimelineCanvas
{
    private const double EdgeGrip = 6;     // pixels from a band's edge that grab the edge
    private const double AxisGrip = 14;    // pixels from the axis that count as a click on it
    private const double DragStart = 3;    // pixels the mouse must move before a press becomes a drag

    private enum DragKind
    {
        None,
        Pan,
        Move,
        StartEdge,
        EndEdge,
    }

    private DragKind dragKind = DragKind.None;
    private Point pressedAt;
    private TimelineView viewAtPress = new TimelineView(0, 1);
    private bool pressedOnAxis;
    private bool movedSincePress;
    private object? original;   // the TimelinePeriod or TimelineEvent pressed
    private object? dragged;    // the same, at its new dates (drawn instead of the original)

    /// <summary>Raised when a period was dragged to new dates (name of the command, period at its new dates).</summary>
    public event EventHandler<(string Name, TimelinePeriod Period)>? PeriodMoved;

    /// <summary>Raised when an event was dragged to a new date.</summary>
    public event EventHandler<TimelineEvent>? EventMoved;

    /// <summary>Raised on a double-click on a period or an event (its ID).</summary>
    public event EventHandler<string>? ItemOpened;

    /// <summary>Raised on a double-click on empty space (the date there, as precise as the zoom allows).</summary>
    public event EventHandler<TimelineDate>? EmptyDoubleClicked;

    /// <summary>Raised on a click on the axis (the place on the axis clicked).</summary>
    public event EventHandler<double>? AxisClicked;

    /// <summary>Raised when Delete is pressed with a period or an event selected (its ID).</summary>
    public event EventHandler<string>? DeleteRequested;

    /// <summary>The date nearest to a place on the axis, as precise as the zoom allows (see the file header).</summary>
    /// <param name="position">A place on the axis.</param>
    /// <returns>The date.</returns>
    public TimelineDate Snap(double position)
    {
        return TimelineDate.Nearest(position, View.ShowsMonths, View.ShowsMonths && View.ShowsDays);
    }

    /// <inheritdoc />
    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);
        double x = e.GetPosition(this).X;
        if (e.Delta.Y != 0)
        {
            ShowYears(View.Zoomed(e.Delta.Y > 0 ? 1.25 : 0.8, x));
        }
        else if (e.Delta.X != 0)
        {
            ShowYears(View.Panned(e.Delta.X * 40));  // a touchpad's sideways swipe
        }

        e.Handled = true;
    }

    /// <inheritdoc />
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        Focus();
        Point point = e.GetPosition(this);
        TimelineBox? box = layout?.HitTest(point);
        bool editable = box != null && box.Kind != TimelinePart.Reign;
        if (e.ClickCount == 2)
        {
            OnDoubleClick(editable ? box : null, point);
            e.Handled = true;
            return;
        }

        pressedAt = point;
        viewAtPress = View;
        movedSincePress = false;
        original = null;
        dragged = null;
        pressedOnAxis = false;
        if (editable)
        {
            Select(box!.Id);
            original = (object?)timeline.FindPeriod(box.Id) ?? timeline.FindEvent(box.Id);
            dragKind = KindOfGrip(box, point);
        }
        else
        {
            Select(null);
            dragKind = DragKind.Pan;
            pressedOnAxis = layout != null && Math.Abs(point.Y - layout.AxisY) <= AxisGrip;
        }

        e.Pointer.Capture(this);
        e.Handled = true;
    }

    /// <inheritdoc />
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (dragKind == DragKind.None)
        {
            return;
        }

        double dx = e.GetPosition(this).X - pressedAt.X;
        if (!movedSincePress && Math.Abs(dx) < DragStart)
        {
            return;
        }

        movedSincePress = true;
        if (dragKind == DragKind.Pan)
        {
            ShowYears(viewAtPress.Panned(dx));
            return;
        }

        dragged = MovedBy(dx / View.PixelsPerYear);
        Redraw();
    }

    /// <inheritdoc />
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        DragKind kind = dragKind;
        object? result = dragged;
        dragKind = DragKind.None;
        dragged = null;
        e.Pointer.Capture(null);
        if (kind == DragKind.Pan && !movedSincePress && pressedOnAxis)
        {
            AxisClicked?.Invoke(this, View.PositionAt(pressedAt.X));
        }

        if (result is TimelinePeriod period && !period.Equals(original))
        {
            PeriodMoved?.Invoke(this, (kind == DragKind.Move ? "Move period" : "Change period dates", period));
        }
        else if (result is TimelineEvent item && !item.Equals(original))
        {
            EventMoved?.Invoke(this, item);
        }

        Redraw();
    }

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Key == Key.Delete || e.Key == Key.Back)
        {
            if (SelectedId != null)
            {
                DeleteRequested?.Invoke(this, SelectedId);
            }

            e.Handled = true;  // even with nothing selected: Delete here must never erase provinces of the map
        }
        else if (e.Key == Key.Escape && dragKind != DragKind.None)
        {
            dragKind = DragKind.None;  // a drag given up: nothing is sent
            dragged = null;
            Redraw();
            e.Handled = true;
        }
    }

    private void OnDoubleClick(TimelineBox? box, Point point)
    {
        dragKind = DragKind.None;
        if (box != null)
        {
            ItemOpened?.Invoke(this, box.Id);
        }
        else
        {
            EmptyDoubleClicked?.Invoke(this, Snap(View.PositionAt(point.X)));
        }
    }

    // A period's edges change one date; anywhere else (and on any event) the whole thing moves.
    private static DragKind KindOfGrip(TimelineBox box, Point point)
    {
        if (box.Kind == TimelinePart.Period && box.Area.Width > 3 * EdgeGrip)
        {
            if (point.X - box.Area.Left <= EdgeGrip)
            {
                return DragKind.StartEdge;
            }

            if (box.Area.Right - point.X <= EdgeGrip)
            {
                return DragKind.EndEdge;
            }
        }

        return DragKind.Move;
    }

    // The pressed item with its dates moved by some years (as precise as the zoom allows).
    private object? MovedBy(double years)
    {
        if (original is TimelinePeriod period)
        {
            TimelineDate start = period.Start;
            TimelineDate end = period.End;
            if (dragKind != DragKind.EndEdge)
            {
                start = Snap(period.Start.Position + years);
            }

            if (dragKind != DragKind.StartEdge)
            {
                end = Snap(period.End.Position + years);
            }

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
            TimelineDate at = Snap(item.At.Position + years);
            TimelineDate? until = item.Until == null ? null : Snap(item.Until.Position + years);
            if (until != null && until.Position < at.Position)
            {
                until = at;
            }

            return item.WithDates(at, until);
        }

        return null;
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
