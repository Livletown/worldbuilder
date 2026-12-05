// SplitStylesAndMathTests.cs
//
// WHAT: tests of the small rules of the split tool (step 10d): which style
// a border gets when two styles meet, softer bends on small provinces, the
// plain-arithmetic exponential and bell curve, and the same plan on every
// computer.
//
// WHY: the style rules were chosen by the project owner on a decision card
// (spec 4.4, 4.5); the plain arithmetic is rule 7 of CLAUDE.md.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Splitting;
using Worldbuilder.Model.TerrainStyles;
using Xunit;

namespace Worldbuilder.Model.Tests.SplittingTests;

public sealed class SplitStylesAndMathTests
{
    private static readonly TerrainStyle Smooth = StyleRegistry.FindNewest("smooth")!;
    private static readonly TerrainStyle Rule = StyleRegistry.FindNewest("rule")!;
    private static readonly TerrainStyle Clean = StyleRegistry.FindNewest("smooth-fractured")!;
    private static readonly TerrainStyle Rough = StyleRegistry.FindNewest("noisy-fractured")!;

    [Fact]
    public void A_centre_style_beats_the_default_and_between_two_the_rougher_wins()
    {
        Assert.Same(Clean, SplitStyles.Choose(null, null, Clean));
        Assert.Null(SplitStyles.Choose(null, null, null));
        Assert.Same(Smooth, SplitStyles.Choose(Smooth, null, Rough));
        Assert.Same(Smooth, SplitStyles.Choose(null, Smooth, Rough));
        Assert.Same(Rough, SplitStyles.Choose(Smooth, Rough, Clean));
        Assert.Same(Rough, SplitStyles.Choose(Rough, Smooth, Clean));
        Assert.Same(Rule, SplitStyles.Choose(Rule, Smooth, null));
        Assert.True(SplitStyles.Rank(Smooth) < SplitStyles.Rank(Rule));
        Assert.True(SplitStyles.Rank(Clean) < SplitStyles.Rank(Rough));
    }

    [Fact]
    public void Small_provinces_get_softer_bends_and_rule_keeps_its_km_between_turns()
    {
        // Clean steps: big max distance 27 km; sqrt(2916) = 54 = 0.5 x 4 x 27.
        Assert.Equal(0.5, SplitStyles.SofteningOf(Clean, 2916), 12);
        Assert.Equal(1, SplitStyles.SofteningOf(Clean, 1e6));
        Assert.Equal(0.1, SplitStyles.SofteningOf(Clean, 1));
        Assert.Equal(1, SplitStyles.SofteningOf(null, 1));

        WalkStyle softClean = (WalkStyle)SplitStyles.Soften(Clean, 0.5)!;
        WalkSettings original = ((WalkStyle)Clean).Settings;
        Assert.Equal(original.Big.MaxDistance * 0.5, softClean.Settings.Big.MaxDistance, 12);
        Assert.Equal(original.Big.PieceLength, softClean.Settings.Big.PieceLength);
        Assert.Equal(original.Small.PieceLength, softClean.Settings.Small.PieceLength);
        Assert.Equal(original.Small.MaxDistance * 0.5, softClean.Settings.Small.MaxDistance, 12);

        WalkStyle softRule = (WalkStyle)SplitStyles.Soften(Rule, 0.2)!;
        Assert.Equal(((WalkStyle)Rule).Settings.Big.PieceLength, softRule.Settings.Big.PieceLength);
        Assert.Same(Clean, SplitStyles.Soften(Clean, 1));
        Assert.NotNull(SplitStyles.Soften(StyleRegistry.FindNewest("fjords"), 0.1));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(-3.7)]
    [InlineData(0.123)]
    [InlineData(12.5)]
    [InlineData(-40)]
    public void Exp_matches_the_library_closely(double x)
    {
        double expected = Math.Exp(x);
        Assert.True(Math.Abs(SplitMath.Exp(x) - expected) <= expected * 1e-12, SplitMath.Exp(x) + " vs " + expected);
    }

    [Fact]
    public void Gauss_has_average_0_and_spread_1()
    {
        SeededRandom random = new SeededRandom(1, 1);
        double sum = 0;
        double squares = 0;
        const int Count = 20000;
        for (int i = 0; i < Count; i++)
        {
            double g = SplitMath.Gauss(random);
            sum += g;
            squares += g * g;
        }

        Assert.True(Math.Abs(sum / Count) < 0.03);
        Assert.True(Math.Abs((squares / Count) - 1) < 0.05);
    }

    [Fact]
    public void A_plan_is_the_same_on_every_computer()
    {
        MapEditor editor = new MapEditor();
        string land = SplitTestMaps.TwoProvinces(editor);
        SplitPlan grow = SplitPlanner.Plan(editor.Map, land, SplitTestMaps.NoRivers, new SplitSettings { Number = 9, Seed = 11 });
        SplitPlan cuts = SplitPlanner.Plan(editor.Map, land, SplitTestMaps.NoRivers, new SplitSettings { Number = 9, Seed = 11, Method = SplitMethod.StraightCuts });

        // Bit-exact fingerprints, recorded on Linux; Windows and macOS CI must give the same.
        Assert.Equal("1793001.208595148", SplitPlannerTests.Fingerprint(grow).ToString("R", System.Globalization.CultureInfo.InvariantCulture));
        Assert.Equal("1245874.027420289", SplitPlannerTests.Fingerprint(cuts).ToString("R", System.Globalization.CultureInfo.InvariantCulture));

        // With a river: river cells, crossing tests, river pieces.
        List<IReadOnlyList<Position>> river = new List<IReadOnlyList<Position>>
        {
            new List<Position> { new Position(-20, 150), new Position(130, 120), new Position(260, 180), new Position(420, 140) },
        };
        SplitPlan withRiver = SplitPlanner.Plan(editor.Map, land, river, new SplitSettings { Number = 9, Seed = 11 });
        Assert.Equal("1730864.9753687785", SplitPlannerTests.Fingerprint(withRiver).ToString("R", System.Globalization.CultureInfo.InvariantCulture));
    }
}
