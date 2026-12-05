// FittedStyleTests.cs
//
// WHAT: checks the parts of the fitted styles (step 6b, part B) that the
// general style rules (StyleRulesTests) do not: the guide's bends, the big
// shapes added to coarse guides, and that version 1 styles are untouched.
//
// WHY: the fitted settings only match real borders if a coarse guide gets
// bigger shapes than a detailed one, as the real data showed; a mistake
// there would make straight-line borders far too tame (or wild).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;
using Xunit;

namespace Worldbuilder.Model.Tests.TerrainStyleTests;

public class FittedStyleTests
{
    [Fact]
    public void BendsCountTheGuidesStraightPieces()
    {
        List<Position> straight = new List<Position> { new Position(0, 0), new Position(500, 0), new Position(1000, 0) };
        Assert.Equal(1, new GuideFrame(straight, 100).Bends);
        Assert.Equal(12, new GuideFrame(Zigzag(12), 100).Bends);
    }

    [Theory]
    [InlineData(150)]
    [InlineData(400)]
    [InlineData(1000)]
    public void AHandDrawnStraightStrokeCountsAsFewBends(double length)
    {
        // A pen stroke: a position every 2 pixels, a slow 1.5-pixel sway and
        // about 1 pixel of tremor, simplified as the pen does for a styled
        // line (4 pixels, ToolSettings.GuideSimplifyPixels in 3.2).
        SeededRandom tremor = new SeededRandom(5, 1);
        List<Position> stroke = new List<Position>();
        for (double x = 0; x <= length; x += 2)
        {
            double sway = 1.5 * PlainMath.Sine(x / 40);
            stroke.Add(new Position(x, sway + tremor.NextBetween(-1, 1)));
        }

        List<Position> guide = LineSimplifier.Simplify(stroke, 4);
        int bends = new GuideFrame(guide, 800).Bends;
        Assert.True(bends <= 3, length + " pixels: " + bends + " bends");
    }

    [Fact]
    public void CoarseShapesAreAddedOnlyToGuidesCoarserThanTwelvePieces()
    {
        FittedSettings settings = new FittedSettings { CoarseAmount = 0.5, CoarseFrequency = 1.5 };
        GuideFrame detailed = new GuideFrame(Zigzag(12), 100);
        GuideFrame straight = new GuideFrame(new List<Position> { new Position(0, 0), new Position(1000, 0) }, 100);
        double largest = 0;
        for (int k = 0; k <= 100; k++)
        {
            Assert.Equal(0, FittedStyle.CoarseOffset(detailed, settings, 7, k / 100.0));
            largest = Math.Max(largest, Math.Abs(FittedStyle.CoarseOffset(straight, settings, 7, k / 100.0)));
        }

        Assert.True(largest > 0.05, "a straight guide got almost no big shapes: " + largest);
        Assert.Equal(1, FittedStyle.CoarseInletScale(12, 0.3));
        Assert.Equal(1 + (0.3 * 11), FittedStyle.CoarseInletScale(1, 0.3), 9);
    }

    [Theory]
    [InlineData("fjord-coast")]
    [InlineData("rocky-coast")]
    [InlineData("mountain")]
    [InlineData("fragmented-political")]
    [InlineData("river")]
    public void AStraightGuideGetsBiggerShapesThanADetailedOne(string name)
    {
        // The last fitted version of each (step 6c's walk styles are newer).
        TerrainStyle style = StyleRegistry.Find(name, name == "rocky-coast" ? 1 : 2)!;
        Assert.IsType<FittedStyle>(style);
        List<Position> straight = new List<Position> { new Position(0, 0), new Position(1000, 0) };
        double straightSum = 0;
        double detailedSum = 0;
        for (int seed = 1; seed <= 6; seed++)
        {
            straightSum += LargestDistance(style.Generate(straight, 0.5, seed), straight);
            detailedSum += LargestDistance(style.Generate(Zigzag(12), 0.5, seed), Zigzag(12));
        }

        Assert.True(straightSum > 1.5 * detailedSum, name + ": straight " + straightSum + ", detailed " + detailedSum);
    }

    [Fact]
    public void SquaringFlattensTopsAndSteepensSides()
    {
        Assert.Equal(0.1, FittedStyle.Squared(0.1, 0.1, 0), 12);
        Assert.Equal(0.08, FittedStyle.Squared(0.05, 0.1, 3), 12);
        Assert.Equal(-0.08, FittedStyle.Squared(-0.05, 0.1, 3), 12);

        // Near 0 the slope is 1 + squareness (steeper sides) ...
        Assert.InRange(FittedStyle.Squared(0.001, 0.1, 3), 0.0038, 0.004);

        // ... and large values level off below height * (1 + 3) / 3 (flat tops).
        Assert.True(FittedStyle.Squared(10, 0.1, 3) < 0.1334);
    }

    [Fact]
    public void DetailFollowsTheBigShapesAndKeepsTheirAnchors()
    {
        // A big shape: a square bump. The detail must stay close to it.
        ShapedLine big = new ShapedLine();
        big.Add(new Position(0, 0), 0);
        big.Add(new Position(400, 0), 400);
        big.Add(new Position(400, 200), 450);
        big.Add(new Position(600, 200), 550);
        big.Add(new Position(600, 0), 600);
        big.Add(new Position(1000, 0), 1000);
        GuideFrame guide = new GuideFrame(new List<Position> { new Position(0, 0), new Position(1000, 0) }, 500);
        FittedSettings settings = new FittedSettings { SampleCount = 500, DetailAmount = 0.004, DetailFrequency = 40, DetailPersistence = 0.6 };
        ShapedLine line = DetailLayer.Add(big, guide, settings, 1, 3, out GuideFrame lineFrame);

        Assert.Equal(lineFrame.StepCount + 1, line.Count);
        double highest = 0;
        for (int k = 0; k < line.Count; k++)
        {
            highest = Math.Max(highest, line.Points[k].Y);
            Assert.InRange(line.Anchors[k], 0, 1000);
        }

        // The bump's top (y = 200) is still there, with detail on it.
        Assert.InRange(highest, 195, 230);
    }

    [Theory]
    [InlineData("fjord-coast")]
    [InlineData("rocky-coast")]
    [InlineData("mountain")]
    [InlineData("fragmented-political")]
    [InlineData("river")]
    public void AnIslandDrawnAsASquareAlmostNeverFallsBackToTheGuide(string name)
    {
        // An island drawn in four strokes, closed (the pen test's square).
        List<Position> square = new List<Position>
        {
            new Position(100, 100), new Position(500, 100), new Position(500, 500), new Position(100, 500), new Position(100, 100),
        };
        TerrainStyle style = StyleRegistry.FindNewest(name)!;
        int plain = 0;
        for (int seed = 1; seed <= 60; seed++)
        {
            plain += style.Generate(square, 0.5, seed).Count <= 100 ? 1 : 0;
        }

        Assert.True(plain <= 0, name + ": " + plain + " of 60 islands came out (almost) as the bare guide");
    }

    [Fact]
    public void VersionOneStylesAreStillThere()
    {
        foreach (string name in new[] { "fjord-coast", "mountain", "fragmented-political", "river" })
        {
            Assert.False(StyleRegistry.Find(name, 1) is FittedStyle, name + " version 1 must stay the hand-made style");
            Assert.True(StyleRegistry.Find(name, 2) is FittedStyle, name + " version 2 must be the fitted style");
        }
    }

    // A 1,000-unit guide of the given number of pieces, gently zigzagging.
    private static List<Position> Zigzag(int pieces)
    {
        List<Position> guide = new List<Position>();
        for (int i = 0; i <= pieces; i++)
        {
            guide.Add(new Position(i * 1000.0 / pieces, i % 2 == 0 ? 0 : 40));
        }

        return guide;
    }

    // The largest distance from a line's positions to its guide.
    private static double LargestDistance(List<Position> line, List<Position> guide)
    {
        double largest = 0;
        foreach (Position p in line)
        {
            double nearest = double.MaxValue;
            for (int i = 1; i < guide.Count; i++)
            {
                nearest = Math.Min(nearest, SegmentMath.DistanceToSegment(p, guide[i - 1], guide[i]));
            }

            largest = Math.Max(largest, nearest);
        }

        return largest;
    }
}
