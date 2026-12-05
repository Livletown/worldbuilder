// StyleRulesTests.cs
//
// WHAT: the rules every terrain style must keep, checked on many seeds,
// roughness values and guide shapes (straight, tight hairpins, curved,
// hand-drawn zigzag, closed loop):
//   - the line starts and ends exactly at the guide's ends (junctions stay);
//   - it never crosses itself;
//   - the same recipe always gives exactly the same line;
//   - roughness 0 gives the guide itself; a bad roughness is refused.
//
// WHY: design document section 4 and decision 8b. A crossing line would
// break the map; a line that changed between runs would break saved maps.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;
using Worldbuilder.Tests.Shared;
using Xunit;

namespace Worldbuilder.Model.Tests.TerrainStyleTests;

public class StyleRulesTests
{
    public static TheoryData<string> StyleNames()
    {
        TheoryData<string> data = new TheoryData<string>();
        foreach (TerrainStyle style in StyleRegistry.Newest())
        {
            data.Add(style.Name);
        }

        return data;
    }

    /// <summary>Every registered (name, version): old versions must keep the rules too.</summary>
    public static TheoryData<string, int> StyleVersions()
    {
        TheoryData<string, int> data = new TheoryData<string, int>();
        foreach (TerrainStyle style in StyleRegistry.Every())
        {
            data.Add(style.Name, style.Version);
        }

        return data;
    }

    /// <summary>Guides of different shapes, in map units.</summary>
    public static List<List<Position>> Guides()
    {
        List<Position> arc = new List<Position>();
        List<Position> loop = new List<Position>();
        for (int i = 0; i <= 40; i++)
        {
            double angle = PlainMath.Pi * i / 40;
            arc.Add(new Position(500 - (400 * PlainMath.Cosine(angle)), 300 - (250 * PlainMath.Sine(angle))));
            double around = 2 * PlainMath.Pi * i / 40;
            loop.Add(new Position(300 + (200 * PlainMath.Cosine(around)), 300 + (140 * PlainMath.Sine(around))));
        }

        loop[40] = loop[0];
        List<Position> zigzag = new List<Position>
        {
            new Position(0, 0), new Position(120, 40), new Position(180, -30), new Position(320, 10),
            new Position(360, 120), new Position(520, 90), new Position(610, 200),
        };
        // Tight hairpins: the hardest case for crossing repair.
        List<Position> hairpins = new List<Position>
        {
            new Position(0, 0), new Position(10, 50), new Position(20, 0), new Position(30, 50), new Position(40, 0), new Position(50, 50),
        };
        return new List<List<Position>>
        {
            new List<Position> { new Position(0, 0), new Position(800, 0) },
            hairpins,
            arc,
            zigzag,
            loop,
        };
    }

    [Theory]
    [MemberData(nameof(StyleVersions))]
    public void LinesKeepTheirEndsAndNeverCrossThemselves(string name, int version)
    {
        // Heavy test: waits until no speed test runs, so it never slows one
        // down (a speed test failed on macOS CI while this ran beside it).
        using IDisposable speedLock = SpeedTestLock.Take();
        TerrainStyle style = StyleRegistry.Find(name, version)!;
        foreach (List<Position> guide in Guides())
        {
            foreach (double roughness in new[] { 0.3, 0.6, 1.0 })
            {
                for (int seed = 1; seed <= 8; seed++)
                {
                    List<Position> line = style.Generate(guide, roughness, seed);
                    string where = name + " seed " + seed + " roughness " + roughness + " guide of " + guide.Count;
                    Assert.Equal(guide[0], line[0]);
                    Assert.Equal(guide[guide.Count - 1], line[line.Count - 1]);
                    Assert.True(line.Count >= 2, where);
                    Assert.True(CrossingFinder.FindSelfCrossings(line).Count == 0, "self-crossing: " + where);
                    for (int i = 1; i < line.Count; i++)
                    {
                        Assert.True(double.IsFinite(line[i].X) && double.IsFinite(line[i].Y), where);
                    }
                }
            }
        }
    }

    [Theory]
    [MemberData(nameof(StyleVersions))]
    public void SameRecipeGivesTheSameLine(string name, int version)
    {
        TerrainStyle style = StyleRegistry.Find(name, version)!;
        List<Position> guide = Guides()[3];
        Assert.Equal(style.Generate(guide, 0.7, 123), style.Generate(guide, 0.7, 123));
        Assert.NotEqual(style.Generate(guide, 0.7, 123), style.Generate(guide, 0.7, 124));
    }

    [Theory]
    [MemberData(nameof(StyleVersions))]
    public void RoughnessZeroKeepsTheGuideAndBadRoughnessIsRefused(string name, int version)
    {
        TerrainStyle style = StyleRegistry.Find(name, version)!;
        List<Position> guide = Guides()[3];
        Assert.Equal(guide, style.Generate(guide, 0, 5));
        Assert.Throws<ArgumentException>(() => style.Generate(guide, 1.5, 5));
        Assert.Throws<ArgumentException>(() => style.Generate(guide, double.NaN, 5));
        Assert.Throws<ArgumentException>(() => style.Generate(new List<Position> { new Position(0, 0) }, 0.5, 5));
    }

    [Fact]
    public void FjordsCutIntoTheRightHandSide()
    {
        // Version 1, and the inlet cutter of the fitted styles alone (in
        // version 2 the big shapes added to a straight guide go both ways,
        // which would hide the side of the inlets in this measure).
        TerrainStyle inletsOnly = new FittedStyle("inlets-only", 1, "Inlets only", new FittedSettings
        {
            SampleCount = 800, InletsPerLine = 12, InletDepth = 0.08, InletDepthSpread = 0.6, InletWidth = 0.08,
        });
        foreach (TerrainStyle style in new[] { StyleRegistry.Find("fjord-coast", 1)!, inletsOnly })
        {
            Assert.True(DeeperOnTheRight(style) >= 9, style.Name + ": fjords went right in fewer than 9 of 10 coasts");
        }
    }

    // In how many of 10 coasts drawn eastward the line goes much further
    // right (+y on a y-down screen) than left.
    private static int DeeperOnTheRight(TerrainStyle style)
    {
        List<Position> guide = new List<Position> { new Position(0, 0), new Position(1000, 0) };
        int deeperRight = 0;
        for (int seed = 1; seed <= 10; seed++)
        {
            double lowest = 0;
            double highest = 0;
            foreach (Position p in style.Generate(guide, 0.5, seed))
            {
                lowest = Math.Min(lowest, p.Y);
                highest = Math.Max(highest, p.Y);
            }

            if (highest > -lowest * 2)
            {
                deeperRight++;
            }
        }

        return deeperRight;
    }
}
