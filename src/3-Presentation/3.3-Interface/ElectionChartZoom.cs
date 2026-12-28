// ElectionChartZoom.cs (subset 3.3 Interface)
//
// WHAT: the mouse on the chart of the Elections window: the wheel shows fewer or
// more years around the pointer, dragging moves to other years, and a click
// chooses the nearest election.
//
// WHY: five centuries with hundreds of parties do not fit in one look. The wheel
// and the drag are those of the map, so there is nothing new to learn.

using System;
using Avalonia.Input;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The years shown by the chart (see the file header).</summary>
internal sealed partial class ElectionChart
{
    private const int FewestShown = 8;     // cycles
    private const double WheelStep = 0.8;  // the part of the years that stays at one notch of the wheel
    private const double DragStart = 4;    // pixels: less is a click whose hand trembled
    private int firstShown;                // the first and the last cycles shown
    private int lastShown = 1;
    private double pressedAt = double.NaN; // where the mouse button went down, from the left
    private int firstAtPress;
    private bool dragging;

    /// <summary>Raised when other years are shown.</summary>
    public event EventHandler? ZoomChanged;

    /// <summary>True when some years are out of view.</summary>
    public bool IsZoomed
    {
        get { return firstShown > 0 || lastShown < content.LastCycle; }
    }

    /// <summary>Shows the whole history again.</summary>
    public void ShowAllYears()
    {
        ShowCycles(0, content.LastCycle);
    }

    /// <summary>Shows some of the years, never fewer than eight cycles.</summary>
    /// <param name="first">The first cycle.</param>
    /// <param name="last">The last cycle.</param>
    internal void ShowCycles(int first, int last)
    {
        int count = Math.Min(content.LastCycle, Math.Max(FewestShown, last - first));
        firstShown = Math.Clamp(first, 0, content.LastCycle - count);
        lastShown = Math.Max(firstShown + 1, firstShown + count);  // never 0 cycles wide
        InvalidateVisual();
        ZoomChanged?.Invoke(this, EventArgs.Empty);
    }

    // The same years stay in view when only a setting changed; another history is shown whole.
    private void KeepZoom(ElectionChartContent before, ElectionChartContent after)
    {
        if (after.Lines.Count > 0 && (before.LastCycle != after.LastCycle || before.YearOf(0) != after.YearOf(0)))
        {
            firstShown = 0;
            lastShown = Math.Max(1, after.LastCycle);
            ZoomChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private void OnWheel(object? sender, PointerWheelEventArgs e)
    {
        int under = CycleAt(e.GetPosition(this));
        if (under < 0 || e.Delta.Y == 0)
        {
            return;
        }

        // The year under the pointer stays under it.
        e.Handled = true;
        double factor = e.Delta.Y > 0 ? WheelStep : 1 / WheelStep;
        int shown = lastShown - firstShown;
        int wanted = (int)Math.Round(shown * factor);
        wanted = wanted == shown ? shown + (e.Delta.Y > 0 ? -1 : 1) : wanted;
        double part = (under - firstShown) / (double)shown;
        int first = (int)Math.Round(under - (part * Math.Clamp(wanted, Math.Min(FewestShown, content.LastCycle), content.LastCycle)));
        ShowCycles(first, first + wanted);
    }

    private void OnPressed(object? sender, PointerPressedEventArgs e)
    {
        pressedAt = e.GetPosition(this).X;
        firstAtPress = firstShown;
        dragging = false;
    }

    private void OnMoved(object? sender, PointerEventArgs e)
    {
        double x = e.GetPosition(this).X;
        bool isDown = e.GetCurrentPoint(this).Properties.IsLeftButtonPressed && !double.IsNaN(pressedAt);
        if (isDown && IsZoomed && (dragging || Math.Abs(x - pressedAt) > DragStart))
        {
            dragging = true;
            int first = firstAtPress - (int)Math.Round((x - pressedAt) / PlotWidth * (lastShown - firstShown));
            ShowCycles(first, first + lastShown - firstShown);
            Point(-1);
            return;
        }

        Point(CycleAt(e.GetPosition(this)));
    }

    private void OnReleased(object? sender, PointerReleasedEventArgs e)
    {
        bool wasClick = !dragging && !double.IsNaN(pressedAt);
        dragging = false;
        pressedAt = double.NaN;
        int cycle = CycleAt(e.GetPosition(this));
        int nearest = -1;
        foreach (int one in content.ElectionCycles)
        {
            nearest = nearest < 0 || Math.Abs(one - cycle) < Math.Abs(nearest - cycle) ? one : nearest;
        }

        if (wasClick && cycle >= 0 && nearest >= 0)
        {
            ElectionClicked?.Invoke(this, nearest);
        }
    }
}
