// ParliamentSeats.cs
//
// WHAT: WHERE the seats of a parliament view go (format 1.23). Given a
// number of seats, a layout and a number of rows (ParliamentLook, subset
// 1.9), it gives one position per seat and one seat size, in a box whose
// top-left corner is (0, 0), Y growing DOWN as on the screen. The seats
// come in the order they are filled: the first party gets the first seats,
// and so on (ParliamentPicture.cs).
//
// THE CURVED LAYOUTS (half circle, horseshoe, round table): the seats sit
// on rows that are arcs of circles around one centre, from the inner row
// (radius InnerRadius) to the outer one (radius 1).
//   1. Rows: as many as asked, else the fewest whose seats fit side by side
//      without overlapping (each seat needs one row's width of arc).
//   2. Seats per row: in proportion to each row's length (its radius), so
//      the seats are as far apart on the outer rows as on the inner ones;
//      the seats left over by rounding go to the outer rows.
//   3. Each row's seats are spread evenly along its arc.
//   4. ORDER: all seats are sorted by their angle, from the left end of the
//      arc to the right end (inner row first when two angles are equal).
//      Giving them to the parties in that order makes each party a WEDGE
//      from the inner row to the outer one, as in real parliament
//      diagrams. This is the method of the parliament diagram tool written
//      by David Richfield for Wikipedia (parliamentdiagram.toolforge.org);
//      rewritten here in plain steps.
//
// THE "ROWS" LAYOUT (straight benches): a grid about three times wider
// than deep, filled column by column from the left, the front row at the
// bottom; each party then makes a block of columns.
//
// WHY ANGLES WITH Math.Sin AND Math.Cos: these positions are only drawn,
// never saved, so a last-digit difference between Windows and macOS (rule
// 7 of CLAUDE.md is for what is saved or compared) cannot matter.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Model.Parliaments;

/// <summary>One seat's centre, in the box of a <see cref="SeatPlan"/> (Y grows down).</summary>
/// <param name="X">From the left edge.</param>
/// <param name="Y">From the top edge.</param>
/// <param name="Row">Its row, 0 being the inner (curved layouts) or front (rows) one.</param>
public readonly record struct SeatPlace(double X, double Y, int Row);

/// <summary>Where the seats go (see the file header).</summary>
/// <param name="Seats">One place per seat, in the order they are filled.</param>
/// <param name="SeatSize">The width of one seat; seats this wide never overlap.</param>
/// <param name="Width">The box's width (seats included).</param>
/// <param name="Height">The box's height (seats included).</param>
/// <param name="RowCount">The number of rows used.</param>
public sealed record SeatPlan(IReadOnlyList<SeatPlace> Seats, double SeatSize, double Width, double Height, int RowCount);

/// <summary>Places the seats of a parliament view (see the file header).</summary>
public static class ParliamentSeats
{
    /// <summary>The part of a seat's room it fills (the rest is the gap between two seats).</summary>
    public const double SeatFill = 0.8;

    /// <summary>
    /// Where the seats go.
    /// Example: <c>ParliamentSeats.Make(10, ParliamentLook.Hemicycle, 0)</c> gives 10 seats on 2 rows of a half circle.
    /// </summary>
    /// <param name="seatCount">How many seats (0 gives an empty plan).</param>
    /// <param name="layout">A layout name of ParliamentLook; an unknown one gives a half circle.</param>
    /// <param name="rows">How many rows; 0 lets the app choose.</param>
    /// <returns>The plan.</returns>
    /// <exception cref="ArgumentOutOfRangeException">When a number is below 0.</exception>
    public static SeatPlan Make(int seatCount, string layout, int rows)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(seatCount);
        ArgumentOutOfRangeException.ThrowIfNegative(rows);
        ArgumentNullException.ThrowIfNull(layout);
        if (seatCount == 0)
        {
            return new SeatPlan(new List<SeatPlace>(), 1, 1, 1, 0);
        }

        if (layout == ParliamentLook.RowsLayout)
        {
            return MakeBenches(seatCount, rows);
        }

        // The arc's span (radians) and where it starts (radians, 0 = right, counterclockwise).
        double span = Math.PI;
        double start = Math.PI;  // a half circle starts on the left
        double inner = 0.35;
        if (layout == ParliamentLook.Horseshoe)
        {
            span = 1.5 * Math.PI;
            start = 1.25 * Math.PI;  // bottom left, over the top, to the bottom right
        }
        else if (layout == ParliamentLook.Circle)
        {
            span = 2 * Math.PI;
            start = 0.5 * Math.PI;  // the top, going round clockwise
            inner = 0.5;
        }

        return MakeArcs(seatCount, rows, span, start, inner);
    }

    // The curved layouts (steps 1 to 4 of the file header).
    private static SeatPlan MakeArcs(int seatCount, int askedRows, double span, double start, double inner)
    {
        // More rows than seats would leave rows empty and shrink the seats: never more rows than seats.
        int rowCount = askedRows > 0 ? Math.Min(askedRows, seatCount) : RowsThatFit(seatCount, span, inner);
        double rowWidth = (1 - inner) / rowCount;
        double[] radii = new double[rowCount];
        double radiusSum = 0;
        for (int i = 0; i < rowCount; i++)
        {
            radii[i] = inner + rowWidth * (i + 0.5);  // the middle of each row's band
            radiusSum += radii[i];
        }

        int[] perRow = SeatsPerRow(seatCount, radii, radiusSum);

        // Step 3, and the seat size: the smallest room a seat has, along its row or across rows.
        List<(double Angle, double Radius, int Row)> seats = new List<(double, double, int)>();
        double room = rowWidth;
        for (int i = 0; i < rowCount; i++)
        {
            for (int k = 0; k < perRow[i]; k++)
            {
                double angle = start - span * (k + 0.5) / perRow[i];
                seats.Add((angle, radii[i], i));
            }

            if (perRow[i] > 0)
            {
                // The distance between two neighbours on the arc (a chord, as
                // seats are round): 2 r sin(half the angle between them).
                double step = span / perRow[i];
                double chord = 2 * radii[i] * Math.Sin(Math.Min(step, Math.PI) / 2);
                room = Math.Min(room, chord);
            }
        }

        // Step 4: by angle, from the start of the arc; inner row first on a tie.
        seats.Sort((a, b) =>
        {
            int byAngle = b.Angle.CompareTo(a.Angle);
            return byAngle != 0 ? byAngle : a.Row.CompareTo(b.Row);
        });

        return ToBox(seats, room * SeatFill, rowCount);
    }

    // Step 1: the fewest rows whose seats fit side by side.
    private static int RowsThatFit(int seatCount, double span, double inner)
    {
        for (int rows = 1; rows < ParliamentLook.MostRows; rows++)
        {
            double rowWidth = (1 - inner) / rows;
            int fits = 0;
            for (int i = 0; i < rows; i++)
            {
                double radius = inner + rowWidth * (i + 0.5);
                fits += (int)Math.Floor(span * radius / rowWidth);
            }

            if (fits >= seatCount)
            {
                return rows;
            }
        }

        return ParliamentLook.MostRows;
    }

    // Step 2: seats in proportion to each row's radius; the rest to the outer rows.
    private static int[] SeatsPerRow(int seatCount, double[] radii, double radiusSum)
    {
        int[] perRow = new int[radii.Length];
        int given = 0;
        for (int i = 0; i < radii.Length; i++)
        {
            perRow[i] = (int)Math.Floor(seatCount * radii[i] / radiusSum);
            given += perRow[i];
        }

        // Rounding down misses fewer seats than there are rows, so one turn
        // from the outer row inwards is enough (the loop wraps all the same).
        int row = radii.Length - 1;
        while (given < seatCount)
        {
            perRow[row]++;
            given++;
            row = row == 0 ? radii.Length - 1 : row - 1;
        }

        return perRow;
    }

    // Turns angles and radii into a box with (0, 0) at the top left.
    private static SeatPlan ToBox(List<(double Angle, double Radius, int Row)> seats, double size, int rowCount)
    {
        double left = double.MaxValue;
        double top = double.MaxValue;
        double right = double.MinValue;
        double bottom = double.MinValue;
        List<(double X, double Y, int Row)> points = new List<(double, double, int)>();
        foreach ((double angle, double radius, int row) in seats)
        {
            double x = radius * Math.Cos(angle);
            double y = -radius * Math.Sin(angle);  // the screen's Y grows down
            points.Add((x, y, row));
            left = Math.Min(left, x);
            right = Math.Max(right, x);
            top = Math.Min(top, y);
            bottom = Math.Max(bottom, y);
        }

        double half = size / 2;
        List<SeatPlace> places = new List<SeatPlace>();
        foreach ((double x, double y, int row) in points)
        {
            places.Add(new SeatPlace(x - left + half, y - top + half, row));
        }

        return new SeatPlan(places, size, right - left + size, bottom - top + size, rowCount);
    }

    // The "rows" layout: a grid filled column by column, front row at the bottom.
    private static SeatPlan MakeBenches(int seatCount, int askedRows)
    {
        int rows = askedRows > 0 ? Math.Min(askedRows, seatCount) : Math.Max(1, (int)Math.Round(Math.Sqrt(seatCount / 3.0)));
        int columns = (seatCount + rows - 1) / rows;  // rounded up
        List<SeatPlace> places = new List<SeatPlace>();
        for (int k = 0; k < seatCount; k++)
        {
            int column = k / rows;
            int row = k % rows;
            places.Add(new SeatPlace(column + 0.5, (rows - 1 - row) + 0.5, row));
        }

        return new SeatPlan(places, SeatFill, columns, rows, rows);
    }
}
