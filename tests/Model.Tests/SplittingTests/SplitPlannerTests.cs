// SplitPlannerTests.cs
//
// WHAT: tests of the split planner (step 10d) without changing a map:
// repeatable draws, the count by average size, pinned centres and their
// styles, rivers as borders for both methods, the stretch, and speed.
//
// WHY: the planner decides everything the preview shows; these are the
// rules of the spec's sections 2, 3 and 4.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Splitting;
using Worldbuilder.Model.TerrainStyles;
using Worldbuilder.Tests.Shared;
using Xunit;

namespace Worldbuilder.Model.Tests.SplittingTests;

public sealed class SplitPlannerTests
{
    // A river across the rectangle from left to right, a little wavy.
    private static readonly List<IReadOnlyList<Position>> Across = new List<IReadOnlyList<Position>>
    {
        new List<Position> { new Position(-20, 150), new Position(100, 140), new Position(200, 160), new Position(300, 145), new Position(420, 150) },
    };

    private static (MapEditor Editor, string Land) Rectangle()
    {
        MapEditor editor = new MapEditor();
        string land = SplitTestMaps.TwoProvinces(editor);
        return (editor, land);
    }

    [Fact]
    public void The_same_draw_gives_the_same_plan_and_a_reroll_another()
    {
        (MapEditor editor, string land) = Rectangle();
        SplitSettings settings = new SplitSettings { Number = 15, Seed = 4 };

        SplitPlan first = SplitPlanner.Plan(editor.Map, land, SplitTestMaps.NoRivers, settings);
        SplitPlan again = SplitPlanner.Plan(editor.Map, land, SplitTestMaps.NoRivers, settings);
        SplitPlan reroll = SplitPlanner.Plan(editor.Map, land, SplitTestMaps.NoRivers, settings with { Seed = 5 });

        Assert.Equal(Fingerprint(first), Fingerprint(again));
        Assert.NotEqual(Fingerprint(first), Fingerprint(reroll));
    }

    [Fact]
    public void The_count_follows_the_average_size()
    {
        SplitSettings settings = new SplitSettings { ByAverageSize = true, AverageSize = 10000 };
        Assert.Equal(12, settings.CountFor(120000));
        Assert.Equal(2, settings.CountFor(100));
        Assert.Equal(SplitSettings.MaximumCount, settings.CountFor(1e12));

        (MapEditor editor, string land) = Rectangle();
        SplitPlan plan = SplitPlanner.Plan(editor.Map, land, SplitTestMaps.NoRivers, settings);
        Assert.Equal(12, plan.ProvinceCount);
        double total = 0;
        foreach (double area in plan.Areas)
        {
            total += area;
        }

        Assert.True(Math.Abs(total - (400 * 300)) < 400 * 300 * 0.01, total + " km²");
    }

    [Fact]
    public void Each_pinned_centre_gets_its_own_province_and_can_have_its_own_style()
    {
        (MapEditor editor, string land) = Rectangle();
        TerrainStyle rough = StyleRegistry.FindNewest("noisy-fractured")!;
        List<PinnedCentre> pins = new List<PinnedCentre>
        {
            new PinnedCentre(new Position(60, 60), rough),
            new PinnedCentre(new Position(340, 60), null),
            new PinnedCentre(new Position(200, 240), null),
        };
        SplitSettings settings = new SplitSettings { Number = 3, Pins = pins };

        SplitPlan plan = SplitPlanner.Plan(editor.Map, land, SplitTestMaps.NoRivers, settings);

        Assert.Equal(3, plan.ProvinceCount);
        HashSet<int> numbers = new HashSet<int>();
        foreach (PinnedCentre pin in pins)
        {
            numbers.Add(plan.ProvinceAt(pin.Where));
        }

        Assert.Equal(3, numbers.Count);
        List<string> styleNames = new List<string>();
        foreach (PlannedLine line in plan.Lines)
        {
            styleNames.Add(line.Style!.Name);
        }

        // The pinned style wins on its province's borders; the others keep Clean steps.
        Assert.Contains("noisy-fractured", styleNames);
        Assert.Contains("smooth-fractured", styleNames);
    }

    [Fact]
    public void A_river_becomes_the_border_and_the_border_sits_exactly_on_it()
    {
        (MapEditor editor, string land) = Rectangle();
        List<PinnedCentre> pins = new List<PinnedCentre>
        {
            new PinnedCentre(new Position(200, 50), null),
            new PinnedCentre(new Position(200, 250), null),
        };
        SplitSettings settings = new SplitSettings { Number = 2, Pins = pins };

        SplitPlan plan = SplitPlanner.Plan(editor.Map, land, Across, settings);

        double onRiver = 0;
        foreach (PlannedLine line in plan.Lines)
        {
            if (!line.OnRiver)
            {
                continue;
            }

            Assert.Null(line.Style);
            for (int i = 0; i + 1 < line.Guide.Count; i++)
            {
                Assert.True(SegmentMath.DistanceToLine(line.Guide[i], Across[0]) < 1e-9);
                onRiver += SegmentMath.Distance(line.Guide[i], line.Guide[i + 1]);
            }
        }

        // Nearly all of the 400 km of river inside the province is border.
        Assert.True(onRiver > 360, "Only " + onRiver + " km of border on the river.");
        Assert.NotEqual(plan.ProvinceAt(new Position(30, 100)), plan.ProvinceAt(new Position(30, 200)));
        Assert.NotEqual(plan.ProvinceAt(new Position(370, 100)), plan.ProvinceAt(new Position(370, 200)));
    }

    [Fact]
    public void Straight_cuts_follow_a_river_that_divides_the_land_well()
    {
        (MapEditor editor, string land) = Rectangle();
        SplitSettings settings = new SplitSettings { Number = 2, Method = SplitMethod.StraightCuts, Irregular = 0 };

        SplitPlan plan = SplitPlanner.Plan(editor.Map, land, Across, settings);

        Assert.Equal(2, plan.ProvinceCount);
        for (double x = 20; x < 400; x += 60)
        {
            Assert.NotEqual(plan.ProvinceAt(new Position(x, 100)), plan.ProvinceAt(new Position(x, 200)));
            Assert.Equal(plan.ProvinceAt(new Position(20, 100)), plan.ProvinceAt(new Position(x, 100)));
        }
    }

    [Fact]
    public void Straight_cuts_never_take_a_small_corner_cut_off_by_a_river_as_a_half()
    {
        // A river cuts off the top-left corner (about 3 % of the land).
        List<IReadOnlyList<Position>> corner = new List<IReadOnlyList<Position>>
        {
            new List<Position> { new Position(-10, 70), new Position(60, 40), new Position(90, -10) },
        };
        (MapEditor editor, string land) = Rectangle();
        for (int seed = 1; seed <= 8; seed++)
        {
            SplitSettings settings = new SplitSettings { Number = 2, Method = SplitMethod.StraightCuts, Seed = seed };
            SplitPlan plan = SplitPlanner.Plan(editor.Map, land, corner, settings);
            Assert.Equal(2, plan.ProvinceCount);
            Assert.True(Math.Min(plan.Areas[0], plan.Areas[1]) > 400 * 300 * 0.1, "seed " + seed);
        }
    }

    [Fact]
    public void Curved_cuts_bend_more_than_straight_cuts_and_keep_halves_balanced()
    {
        // After 0.15.0, "straight cuts but less straight": the line between
        // the two halves of a 400 x 300 rectangle wanders further across
        // its rows than a straight cut's, and neither half is tiny.
        (MapEditor editor, string land) = Rectangle();
        double straight = 0;
        double curved = 0;
        for (int seed = 1; seed <= 8; seed++)
        {
            straight += CutWander(SplitPlanner.Plan(editor.Map, land, SplitTestMaps.NoRivers,
                new SplitSettings { Number = 2, Method = SplitMethod.StraightCuts, Seed = seed }));
            SplitPlan plan = SplitPlanner.Plan(editor.Map, land, SplitTestMaps.NoRivers,
                new SplitSettings { Number = 2, Method = SplitMethod.CurvedCuts, Seed = seed });
            curved += CutWander(plan);
            Assert.Equal(2, plan.ProvinceCount);
            Assert.True(Math.Min(plan.Areas[0], plan.Areas[1]) > 400 * 300 * 0.1, "seed " + seed);
        }

        Assert.True(curved > straight * 1.3, $"curved {curved / 8:0.0}, straight {straight / 8:0.0}");
    }

    // How far (map units) the place where the two halves meet moves across
    // the rows of the rectangle: the largest minus the smallest.
    private static double CutWander(SplitPlan plan)
    {
        double low = double.MaxValue;
        double high = double.MinValue;
        for (double y = 15; y < 300; y += 10)
        {
            int? left = plan.ProvinceAt(new Position(2, y));
            for (double x = 2; x < 400; x += 2)
            {
                if (plan.ProvinceAt(new Position(x, y)) != left)
                {
                    low = Math.Min(low, x);
                    high = Math.Max(high, x);
                    break;
                }
            }
        }

        return high == double.MinValue ? 0 : high - low;
    }

    [Fact]
    public void A_province_too_small_for_the_grid_is_refused_in_plain_words()
    {
        MapEditor editor = new MapEditor();
        Assert.True(editor.Execute(new DrawLineCommand(new[] { new Position(0, 0), new Position(1000, 0), new Position(1000, 0.001), new Position(0, 0.001), new Position(0, 0) }, 1e-5)).WasDone);
        string thin = editor.Map.Provinces[0].Id;
        ArgumentException problem = Assert.Throws<ArgumentException>(() => SplitPlanner.Plan(editor.Map, thin, SplitTestMaps.NoRivers, new SplitSettings()));
        Assert.Contains("too thin", problem.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Stretch_makes_provinces_long_in_its_direction()
    {
        (MapEditor editor, string land) = Rectangle();
        SplitSettings flat = new SplitSettings { Number = 20, Stretch = 1, StretchDirection = 0 };
        SplitSettings tall = flat with { StretchDirection = 90 };

        Assert.True(MeanWidthOverHeight(SplitPlanner.Plan(editor.Map, land, SplitTestMaps.NoRivers, flat)) > 1.5);
        Assert.True(MeanWidthOverHeight(SplitPlanner.Plan(editor.Map, land, SplitTestMaps.NoRivers, tall)) < 0.67);
    }

    [Fact]
    public void A_plan_of_120_provinces_is_made_quickly()
    {
        using IDisposable speedLock = SpeedTestLock.Take();
        (MapEditor editor, string land) = Rectangle();
        SplitPlanner.Plan(editor.Map, land, Across, new SplitSettings { Number = 10 }); // warm-up
        Stopwatch watch = Stopwatch.StartNew();

        SplitPlan plan = SplitPlanner.Plan(editor.Map, land, Across, new SplitSettings { Number = 120 });

        watch.Stop();
        Assert.True(plan.ProvinceCount >= 110, plan.ProvinceCount + " provinces");
        // The prototype took about 0.4 s in a browser; CI machines are slower than a desktop.
        Assert.True(watch.ElapsedMilliseconds < 4000, "Planning took " + watch.ElapsedMilliseconds + " ms.");
    }

    [Fact]
    public void Wrong_settings_are_refused_in_plain_words()
    {
        (MapEditor editor, string land) = Rectangle();
        Assert.Throws<ArgumentException>(() => SplitPlanner.Plan(editor.Map, land, SplitTestMaps.NoRivers, new SplitSettings { Number = 1 }));
        Assert.Throws<ArgumentException>(() => SplitPlanner.Plan(editor.Map, land, SplitTestMaps.NoRivers, new SplitSettings { Evenness = 2 }));
        Assert.Throws<ArgumentException>(() => SplitPlanner.Plan(editor.Map, "pv-none", SplitTestMaps.NoRivers, new SplitSettings()));
    }

    /// <summary>A number that changes when any planned line changes.</summary>
    internal static double Fingerprint(SplitPlan plan)
    {
        double sum = plan.ProvinceCount;
        int k = 1;
        foreach (PlannedLine line in plan.Lines)
        {
            foreach (Position p in line.Guide)
            {
                sum += ((p.X * 1.000003) + (p.Y * 0.999997)) * (k % 97);
                k++;
            }

            sum += line.Seed % 1000;
        }

        return sum;
    }

    // The average, over the provinces, of their width divided by their height (sampled every 5 km).
    private static double MeanWidthOverHeight(SplitPlan plan)
    {
        double[] minX = new double[plan.ProvinceCount];
        double[] maxX = new double[plan.ProvinceCount];
        double[] minY = new double[plan.ProvinceCount];
        double[] maxY = new double[plan.ProvinceCount];
        Array.Fill(minX, double.MaxValue);
        Array.Fill(minY, double.MaxValue);
        Array.Fill(maxX, double.MinValue);
        Array.Fill(maxY, double.MinValue);
        for (double x = 2.5; x < 400; x += 5)
        {
            for (double y = 2.5; y < 300; y += 5)
            {
                int n = plan.ProvinceAt(new Position(x, y));
                minX[n] = Math.Min(minX[n], x);
                maxX[n] = Math.Max(maxX[n], x);
                minY[n] = Math.Min(minY[n], y);
                maxY[n] = Math.Max(maxY[n], y);
            }
        }

        double sum = 0;
        for (int n = 0; n < plan.ProvinceCount; n++)
        {
            sum += (maxX[n] - minX[n] + 5) / (maxY[n] - minY[n] + 5);
        }

        return sum / plan.ProvinceCount;
    }
}
