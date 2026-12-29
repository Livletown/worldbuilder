// FrontTests.cs
//
// WHAT: the fronts of wars, the side of their teeth, and their arrows
// (subset 1.27), on a grid where Red is on the left and Blue on the right.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Worldbuilder.Model.Conquests;
using Worldbuilder.Model.Geometry;
using Xunit;

namespace Worldbuilder.Model.Tests.ConquestTests;

public sealed class FrontTests
{
    private static double X(FrontStep step)
    {
        return Assert.Single(step.Pieces.SelectMany(piece => piece.Line).Select(position => position.X).Distinct());
    }

    [Fact]
    public void The_front_goes_from_the_border_before_the_war_to_the_one_after_it()
    {
        WarMap map = new WarMap(6, 3, 2);
        map.War("blue", "red", 1050, 1250);
        map.Give("red", 1100, WarMap.Columns(2, 3, 3));
        map.Give("red", 1200, WarMap.Columns(3, 4, 3));
        map.Give("red", 1300, WarMap.Columns(4, 5, 3));  // after the war: not on its front

        FrontLine front = Assert.Single(map.Compare(1000, 1300).Fronts);
        Assert.Equal(new[] { 200.0, 400.0 }, front.Steps.Select(X));
        FrontLine withSteps = Assert.Single(map.Compare(1000, 1300, choices => choices with { ShowSteps = true }).Fronts);
        Assert.Equal(new[] { 200.0, 300.0, 400.0 }, withSteps.Steps.Select(X));

        // One line of three borders, moved by Red.
        FrontPiece piece = Assert.Single(front.Steps[^1].Pieces);
        Assert.Equal(4, piece.Line.Count);
        Assert.Equal("st-red", piece.AdvancedId);
        Assert.All(front.Arrows, arrow => Assert.Equal("st-red", arrow.StateId));
        Assert.All(front.Arrows, arrow => Assert.True(arrow.Start.X < 200 && arrow.Tip.X > 300));
    }

    [Fact]
    public void Teeth_point_from_the_attacker_to_the_enemy()
    {
        foreach (string attacker in new[] { "red", "blue" })
        {
            WarMap map = new WarMap(6, 3, 3);
            map.War("red", "blue", 1050, null);
            map.Give(attacker, 1100, attacker == "red" ? WarMap.Columns(3, 4, 3) : WarMap.Columns(2, 3, 3));
            FrontPiece piece = Assert.Single(Assert.Single(map.Compare(1000, 1200).Fronts).Steps[^1].Pieces);
            Assert.Equal("st-" + attacker, piece.AdvancedId);
            IReadOnlyList<IReadOnlyList<Position>> teeth = FrontShapes.Teeth(piece.Line, piece.AdvancedId == piece.RightStateId, 10, 40);
            Assert.NotEmpty(teeth);
            double front = piece.Line[0].X;
            Assert.All(teeth, tooth => Assert.True(attacker == "red" ? tooth[1].X > front : tooth[1].X < front));
        }
    }

    [Fact]
    public void Both_enemies_may_advance_in_the_same_war()
    {
        WarMap map = new WarMap(6, 4, 3);
        map.War("red", "blue", 1050, 1150);
        map.Give("red", 1100, "pv-3-0", "pv-3-1");
        map.Give("blue", 1100, "pv-2-2", "pv-2-3");
        FrontLine front = Assert.Single(map.Compare(1000, 1200).Fronts);
        Assert.Equal(new[] { "st-blue", "st-red" }, front.Arrows.Select(arrow => arrow.StateId).Distinct().Order());
        Assert.Contains(front.Steps[^1].Pieces, piece => piece.AdvancedId == "st-red");
        Assert.Contains(front.Steps[^1].Pieces, piece => piece.AdvancedId == "st-blue");
    }

    [Fact]
    public void A_war_without_a_move_has_a_front_without_arrows_and_a_peace_has_none()
    {
        WarMap map = new WarMap(4, 2, 2);
        Assert.Empty(map.Compare(1000, 1200).Fronts);
        map.War("red", "blue", 1050, 1150);
        FrontLine still = Assert.Single(map.Compare(1000, 1200).Fronts);
        Assert.Empty(still.Arrows);
        Assert.Null(Assert.Single(still.Steps[^1].Pieces).AdvancedId);
        Assert.Empty(map.Compare(1200, 1300).Fronts);  // the war is over
        Assert.Empty(map.Compare(1000, 1200, choices => choices with { WarKindIds = Array.Empty<string>() }).Fronts);
        Assert.Empty(map.Compare(1000, 1200, choices => choices with { FocusStateId = "st-green" }).Fronts);
    }

    [Fact]
    public void Land_taken_without_a_war_has_a_front_only_when_asked()
    {
        WarMap map = new WarMap(4, 2, 2);
        map.Give("red", 1100, WarMap.Columns(2, 3, 2));
        Assert.Empty(map.Compare(1000, 1200).Fronts);
        Assert.NotEmpty(Assert.Single(map.Compare(1000, 1200, choices => choices with { FrontsWithoutWar = true }).Fronts).Arrows);
    }

    [Fact]
    public void Land_written_at_the_first_date_after_the_war_moves_the_front()
    {
        WarMap map = new WarMap(6, 2, 2);
        map.War("red", "blue", 1110, 1150);
        map.Give("red", 1200, WarMap.Columns(2, 3, 2));
        map.Give("red", 1300, WarMap.Columns(3, 4, 2));  // long after the peace
        FrontLine front = Assert.Single(map.Compare(1000, 1300).Fronts);
        Assert.Equal(new[] { 200.0, 300.0 }, front.Steps.Select(X));
        Assert.NotEmpty(front.Arrows);
    }

    [Fact]
    public void Two_wars_of_the_same_states_make_one_front()
    {
        WarMap map = new WarMap(6, 2, 2);
        map.War("red", "blue", 1050, 1101);
        map.War("blue", "red", 1150, 1201);
        map.Give("red", 1100, WarMap.Columns(2, 3, 2));
        map.Give("red", 1200, WarMap.Columns(3, 4, 2));
        Assert.Equal(new[] { 200.0, 400.0 }, Assert.Single(map.Compare(1000, 1300).Fronts).Steps.Select(X));
    }

    [Fact]
    public void Land_taken_from_a_third_state_gives_no_teeth_towards_the_enemy()
    {
        WarMap map = new WarMap(6, 1, 2);
        map.Give("green", null, "pv-2-0");
        map.War("red", "blue", 1050, null);
        map.Give("red", 1100, "pv-2-0");
        FrontLine front = Assert.Single(map.Compare(1000, 1200).Fronts);
        Assert.Null(Assert.Single(front.Steps[^1].Pieces).AdvancedId);
    }

    [Fact]
    public void Vassals_fight_on_the_side_of_their_overlord()
    {
        WarMap map = new WarMap(6, 2, 2);
        map.Give("green", null, WarMap.Columns(2, 4, 2));
        map.Link("green", "blue", null);
        map.War("red", "blue", 1050, 1150);
        map.Give("red", 1100, WarMap.Columns(2, 3, 2));
        FrontLine front = Assert.Single(map.Compare(1000, 1200).Fronts);
        Assert.Equal(new[] { 200.0, 300.0 }, front.Steps.Select(X));
    }

    [Fact]
    public void Land_taken_far_away_gets_an_arrow_from_the_nearest_land()
    {
        WarMap map = new WarMap(6, 1, 2);
        map.War("red", "blue", 1050, 1150);
        map.Give("red", 1100, "pv-5-0");
        FrontArrow arrow = Assert.Single(Assert.Single(map.Compare(1000, 1200).Fronts).Arrows);
        Assert.InRange(arrow.Start.X, 100, 200);
        Assert.InRange(arrow.Tip.X, 500, 600);
    }

    [Fact]
    public void An_arrow_is_a_closed_shape_that_ends_in_its_tip()
    {
        IReadOnlyList<Position> outline = FrontShapes.ArrowOutline(new Position(0, 0), new Position(50, 0), new Position(100, 0), 10);
        Assert.Contains(new Position(100, 0), outline);
        Assert.Equal(20, outline.Max(point => point.Y) - outline.Min(point => point.Y), 6);  // the head is twice the body
        Assert.Empty(FrontShapes.ArrowOutline(new Position(1, 1), new Position(1, 1), new Position(1, 1), 10));
        Assert.Empty(FrontShapes.Teeth(new[] { new Position(0, 0), new Position(3, 0) }, true, 10, 30));
    }

    [Fact]
    public void A_map_of_5000_provinces_is_compared_quickly()
    {
        WarMap map = new WarMap(100, 50, 40);
        map.War("red", "blue", 1050, null);
        map.Give("red", 1100, WarMap.Columns(40, 50, 50));
        map.Give("red", 1200, WarMap.Columns(50, 60, 50));
        map.Compare(1000, 1300);
        Stopwatch watch = Stopwatch.StartNew();
        ConquestView view = map.Compare(1000, 1300, choices => choices with { ShowSteps = true });
        Assert.Equal(1000, view.Changes.Count);

        // About a tenth of a second on the computer of the tests; the limit only catches a disaster on a busy one.
        Assert.True(watch.ElapsedMilliseconds < 2000, watch.ElapsedMilliseconds + " ms");
        TestContext.Current.TestOutputHelper?.WriteLine(watch.ElapsedMilliseconds + " ms");
    }

    [Fact]
    public void Many_wars_at_many_dates_are_worked_out_quickly()
    {
        WarMap map = new WarMap(100, 50, 40);
        string[] states = { "red", "green", "grey", "blue" };
        for (int i = 0; i < states.Length; i++)
        {
            for (int j = i + 1; j < states.Length; j++)
            {
                map.War(states[i], states[j], 1050, null);
            }
        }

        // Sixty dates, at each of which one column of Blue is taken.
        for (int i = 0; i < 60; i++)
        {
            map.AddYear(1101 + i);
            map.Give(states[i % 3], 1101 + i, WarMap.Columns(40 + i, 41 + i, 50));
        }

        Stopwatch watch = Stopwatch.StartNew();
        Assert.NotEmpty(map.Compare(1000, 1300, choices => choices with { ShowSteps = true }).Fronts);
        Assert.True(watch.ElapsedMilliseconds < 5000, watch.ElapsedMilliseconds + " ms");
        TestContext.Current.TestOutputHelper?.WriteLine(watch.ElapsedMilliseconds + " ms");
    }
}
