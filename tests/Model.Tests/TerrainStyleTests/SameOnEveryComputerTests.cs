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
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;
using Xunit;

namespace Worldbuilder.Model.Tests.TerrainStyleTests;

public class SameOnEveryComputerTests
{
    [Theory]
    [InlineData("fjord-coast", 1, 14455032269550031728UL)]
    [InlineData("smooth-coast", 1, 11381188810494491981UL)]
    [InlineData("mountain", 1, 8717672421659936386UL)]
    [InlineData("fragmented-political", 1, 3801362259536050845UL)]
    [InlineData("river", 1, 15012966852702273169UL)]
    [InlineData("fjord-coast", 2, 9914344922962991165UL)]
    [InlineData("rocky-coast", 1, 407604760176349129UL)]
    [InlineData("mountain", 2, 2495233890970707314UL)]
    [InlineData("fragmented-political", 2, 10862328753396979037UL)]
    [InlineData("river", 2, 5517290916587063377UL)]
    [InlineData("smooth", 1, 13065451017377551417UL)]
    [InlineData("rule", 1, 12543408988037431053UL)]
    [InlineData("river", 3, 15297396429100939356UL)]
    [InlineData("noisy-fractured", 1, 11066941726120020708UL)]
    [InlineData("smooth-fractured", 1, 143757970460470586UL)]
    [InlineData("fjords", 1, 6433628372366735949UL)]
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
        Assert.Equal(1417473755230629023UL, Fingerprint(style.Generate(guide, 0.5, 77)));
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
