// SameOnEveryComputerTests.cs
//
// WHAT: generates one line per style from fixed recipes and compares a
// fingerprint of every bit of every coordinate with a value written here.
//
// WHY: CLAUDE.md rule 7 and design document section 4: the same recipe
// must give exactly the same border on Windows and on macOS, today and in
// future versions of the app. GitHub runs these tests on both systems
// (Windows on Intel/AMD processors, macOS on Apple processors), so a
// difference anywhere shows up as a failing test there.
//
// If one of these values ever has to change, a released style has been
// changed by mistake: make a new style version instead (StyleRegistry).

using System;
using System.Collections.Generic;
using FantasyMap.Model.Geometry;
using FantasyMap.Model.TerrainStyles;
using Xunit;

namespace FantasyMap.Model.Tests.TerrainStyleTests;

public class SameOnEveryComputerTests
{
    [Theory]
    [InlineData("fjord-coast", 1, 14455032269550031728UL)]
    [InlineData("smooth-coast", 1, 11381188810494491981UL)]
    [InlineData("mountain", 1, 8717672421659936386UL)]
    [InlineData("fragmented-political", 1, 3801362259536050845UL)]
    [InlineData("river", 1, 15012966852702273169UL)]
    [InlineData("fjord-coast", 2, 11447079656745706788UL)]
    [InlineData("rocky-coast", 1, 12063538857717007122UL)]
    [InlineData("mountain", 2, 11475346597559050930UL)]
    [InlineData("fragmented-political", 2, 13849659122060738565UL)]
    [InlineData("river", 2, 8437506409206755266UL)]
    public void FixedRecipesGiveTheRecordedLines(string name, int version, ulong expected)
    {
        TerrainStyle style = StyleRegistry.Find(name, version)!;
        List<Position> guide = new List<Position>
        {
            new Position(10, 20), new Position(400.5, 90.25), new Position(820, -30), new Position(1200, 60),
        };
        Assert.Equal(expected, Fingerprint(style.Generate(guide, 0.65, 20261204)));
    }

    [Fact]
    public void AWigglyGuideNearTheBendToleranceGivesTheRecordedLine()
    {
        // The fitted styles depend on how many bends a guide counts
        // (GuideBends): this guide's wiggles are close to its tolerance, so
        // any change to the counting changes this line and fails the test.
        List<Position> guide = new List<Position>();
        for (int i = 0; i <= 100; i++)
        {
            double x = i * 10.0;
            guide.Add(new Position(x, (i % 7 == 0 ? 5.2 : 0) + (i % 13 == 0 ? -4.8 : 0) + (0.3 * (i % 3))));
        }

        TerrainStyle style = StyleRegistry.Find("fjord-coast", 2)!;
        Assert.Equal(3289504983250419781UL, Fingerprint(style.Generate(guide, 0.5, 77)));
    }

    // Mixes the exact bits of every coordinate into one number.
    private static ulong Fingerprint(List<Position> line)
    {
        ulong hash = (ulong)line.Count;
        foreach (Position p in line)
        {
            hash = SeededRandom.Mix(hash ^ (ulong)BitConverter.DoubleToInt64Bits(p.X));
            hash = SeededRandom.Mix(hash ^ (ulong)BitConverter.DoubleToInt64Bits(p.Y));
        }

        return hash;
    }
}
