// RuleRows.cs (subset 3.3 Interface)
//
// WHAT: puts what is on a hexagon of "who can vote" (RuleHexagon.cs) side by side,
// and goes on in a new row when there is no more room. A hexagon at the end of a
// row goes into the pointed end of the one around it, as in Scratch: nested
// conditions then take hardly more room than plain ones.

using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The rows of a hexagon (see the file header).</summary>
internal sealed class RuleRows : Panel
{
    private const double Edge = 3;    // above and under each row
    private const double Gap = 5;     // between two things of a row
    private const double Nested = 7;  // from the point of the hexagon to the point of one inside it
    private readonly bool wordsStay;

    /// <summary>Creates the rows, empty.</summary>
    /// <param name="wordsStay">True when a word ("and") must stay on the row of the block after it.</param>
    public RuleRows(bool wordsStay)
    {
        this.wordsStay = wordsStay;
    }

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize)
    {
        double room = Math.Max(60, availableSize.Width - (2 * RuleHexagon.MostPoint));
        foreach (Control child in Children)
        {
            child.Measure(new Size(room, double.PositiveInfinity));
        }

        return Place(availableSize.Width, null);
    }

    /// <inheritdoc/>
    protected override Size ArrangeOverride(Size finalSize)
    {
        Place(finalSize.Width + 0.5, (child, place) => child.Arrange(place));  // 0.5: rounded sizes must not begin another row
        return finalSize;
    }

    // Puts the children in rows, from left to right; gives the size of the whole.
    private Size Place(double width, Action<Control, Rect>? arrange)
    {
        double top = Edge;
        double widest = 0;
        int first = 0;
        while (first < Children.Count)
        {
            int after = EndOfRow(first, width, out double rowWidth, out double rowHeight);
            double left = Side(Children[first]);
            for (int i = first; i < after; i++)
            {
                Size size = Children[i].DesiredSize;
                arrange?.Invoke(Children[i], new Rect(left, top + ((rowHeight - size.Height) / 2), size.Width, size.Height));
                left += size.Width + (size.Width > 0 ? Gap : 0);
            }

            widest = Math.Max(widest, rowWidth);
            top += rowHeight + Edge;
            first = after;
        }

        return new Size(widest, Math.Max(top, 20));
    }

    // How many children the row that begins at "first" holds. A word ("and") stays with the block after it.
    private int EndOfRow(int first, double width, out double rowWidth, out double rowHeight)
    {
        int after = first;
        double left = Side(Children[first]);
        rowWidth = 0;
        rowHeight = 0;
        while (after < Children.Count)
        {
            int next = after + 1;
            double part = Children[after].DesiredSize.Width;
            double height = Children[after].DesiredSize.Height;
            while (next < Children.Count && wordsStay && !IsHexagon(Children[next - 1]))
            {
                part += Gap + Children[next].DesiredSize.Width;
                height = Math.Max(height, Children[next].DesiredSize.Height);
                next++;
            }

            double end = left + part + Side(Children[next - 1]);
            if (after > first && end > width)
            {
                break;
            }

            rowWidth = end;
            rowHeight = Math.Max(rowHeight, height);
            left += part + Gap;
            after = next;
        }

        return after;
    }

    // The room beside the first or the last thing of a row: a hexagon goes into the point, a word stays beside it.
    private static double Side(Control child)
    {
        return IsHexagon(child) ? Nested : RuleHexagon.MostPoint;
    }

    private static bool IsHexagon(Control child)
    {
        return child is RuleHexagon or RuleSlot;
    }
}
