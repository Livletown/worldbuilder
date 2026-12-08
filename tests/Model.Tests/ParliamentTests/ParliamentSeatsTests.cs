// ParliamentSeatsTests.cs
//
// WHAT: where the seats of a parliament view go (subset 1.11): as many
// places as seats in every layout, no two seats overlapping, inside the
// box, the rows chosen or asked for, a half circle filled from left to
// right, an unknown layout drawn as a half circle.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Parliaments;
using System.Linq;
using Xunit;

namespace Worldbuilder.Model.Tests.ParliamentTests;

public sealed class ParliamentSeatsTests
{
    public static IEnumerable<object[]> Cases()
    {
        foreach (string layout in new[] { ParliamentLook.Hemicycle, ParliamentLook.Horseshoe, ParliamentLook.Circle, ParliamentLook.RowsLayout })
        {
            foreach (int seats in new[] { 1, 2, 3, 7, 12, 50, 101, 650 })
            {
                foreach (int rows in new[] { 0, 1, 4 })
                {
                    yield return new object[] { layout, seats, rows };
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void Every_seat_has_a_place_inside_the_box_and_none_overlap(string layout, int seats, int rows)
    {
        SeatPlan plan = ParliamentSeats.Make(seats, layout, rows);
        Assert.Equal(seats, plan.Seats.Count);
        Assert.True(plan.SeatSize > 0);
        double half = plan.SeatSize / 2;
        foreach (SeatPlace seat in plan.Seats)
        {
            Assert.InRange(seat.X, half - 1e-9, plan.Width - half + 1e-9);
            Assert.InRange(seat.Y, half - 1e-9, plan.Height - half + 1e-9);
        }

        // No two seat centres closer than a seat's width (a few hundred seats: every pair is fine).
        for (int i = 0; i < plan.Seats.Count; i++)
        {
            for (int j = i + 1; j < plan.Seats.Count; j++)
            {
                double dx = plan.Seats[i].X - plan.Seats[j].X;
                double dy = plan.Seats[i].Y - plan.Seats[j].Y;
                Assert.True(Math.Sqrt(dx * dx + dy * dy) >= plan.SeatSize - 1e-9, "seats " + i + " and " + j + " overlap");
            }
        }
    }

    [Fact]
    public void The_app_chooses_more_rows_for_more_seats_and_keeps_the_rows_asked_for()
    {
        Assert.Equal(1, ParliamentSeats.Make(3, ParliamentLook.Hemicycle, 0).RowCount);
        int small = ParliamentSeats.Make(20, ParliamentLook.Hemicycle, 0).RowCount;
        int large = ParliamentSeats.Make(600, ParliamentLook.Hemicycle, 0).RowCount;
        Assert.True(large > small, small + " rows for 20 seats, " + large + " for 600");
        Assert.Equal(5, ParliamentSeats.Make(600, ParliamentLook.Hemicycle, 5).RowCount);
        Assert.Equal(3, ParliamentSeats.Make(30, ParliamentLook.RowsLayout, 3).RowCount);
        Assert.Equal(3, ParliamentSeats.Make(3, ParliamentLook.Hemicycle, 50).RowCount);  // never more rows than seats
    }

    [Fact]
    public void A_half_circle_is_filled_from_left_to_right_and_is_wider_than_high()
    {
        SeatPlan plan = ParliamentSeats.Make(40, ParliamentLook.Hemicycle, 0);
        Assert.True(plan.Width > plan.Height);
        Assert.True(plan.Seats[0].X < plan.Width / 3, "the first seat is on the left");
        Assert.True(plan.Seats[39].X > plan.Width * 2 / 3, "the last seat is on the right");

        // The first quarter of the seats (the first party) all lie in the left half: a wedge.
        for (int i = 0; i < 10; i++)
        {
            Assert.True(plan.Seats[i].X < plan.Width / 2);
        }
    }

    [Fact]
    public void Benches_are_filled_column_by_column_from_the_left_with_the_front_row_at_the_bottom()
    {
        SeatPlan plan = ParliamentSeats.Make(6, ParliamentLook.RowsLayout, 2);
        Assert.Equal(new[] { 0.5, 0.5, 1.5, 1.5, 2.5, 2.5 }, plan.Seats.Select(s => s.X).ToArray());
        Assert.Equal(1.5, plan.Seats[0].Y);  // the front row (row 0) at the bottom
        Assert.Equal(0, plan.Seats[0].Row);
        Assert.Equal(0.5, plan.Seats[1].Y);
    }

    [Fact]
    public void An_unknown_layout_is_drawn_as_a_half_circle_and_no_seats_give_an_empty_plan()
    {
        Assert.Equal(ParliamentSeats.Make(25, ParliamentLook.Hemicycle, 0), ParliamentSeats.Make(25, "facingBenches", 0), new PlanComparer());
        Assert.Empty(ParliamentSeats.Make(0, ParliamentLook.Circle, 0).Seats);
        Assert.Throws<ArgumentOutOfRangeException>(() => ParliamentSeats.Make(-1, ParliamentLook.Circle, 0));
    }

    // Two plans are the same when their numbers and places are (a record compares the list by reference).
    private sealed class PlanComparer : IEqualityComparer<SeatPlan>
    {
        public bool Equals(SeatPlan? a, SeatPlan? b)
        {
            if (a == null || b == null)
            {
                return a == b;
            }

            return a.SeatSize == b.SeatSize && a.Width == b.Width && a.Height == b.Height && a.RowCount == b.RowCount
                && System.Linq.Enumerable.SequenceEqual(a.Seats, b.Seats);
        }

        public int GetHashCode(SeatPlan plan)
        {
            return plan.Seats.Count;
        }
    }
}
