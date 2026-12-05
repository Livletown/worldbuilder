// BasicsTests.cs
//
// WHAT: tests of the building blocks of terrain styles: plain-arithmetic
// sine and cosine, the seeded random numbers, smooth noise, the guide
// frame and the style registry.
//
// WHY: every style relies on them; a fault here would show in every border.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;
using Xunit;

namespace Worldbuilder.Model.Tests.TerrainStyleTests;

public class BasicsTests
{
    [Fact]
    public void SineAndCosineMatchTheLibraryClosely()
    {
        for (double angle = -50; angle <= 50; angle += 0.0137)
        {
            Assert.True(Math.Abs(PlainMath.Sine(angle) - Math.Sin(angle)) < 1e-9, "sine at " + angle);
            Assert.True(Math.Abs(PlainMath.Cosine(angle) - Math.Cos(angle)) < 1e-9, "cosine at " + angle);
        }
    }

    [Fact]
    public void SameSeedAndStreamGiveTheSameNumbers()
    {
        SeededRandom first = new SeededRandom(42, 3);
        SeededRandom second = new SeededRandom(42, 3);
        for (int i = 0; i < 100; i++)
        {
            Assert.Equal(first.NextBits(), second.NextBits());
        }
    }

    [Fact]
    public void DifferentSeedsOrStreamsGiveDifferentNumbers()
    {
        Assert.NotEqual(new SeededRandom(1, 1).NextBits(), new SeededRandom(2, 1).NextBits());
        Assert.NotEqual(new SeededRandom(1, 1).NextBits(), new SeededRandom(1, 2).NextBits());
    }

    [Fact]
    public void RandomNumbersStayInTheirRanges()
    {
        SeededRandom random = new SeededRandom(7, 1);
        for (int i = 0; i < 10000; i++)
        {
            double value = random.NextDouble();
            Assert.InRange(value, 0, 0.9999999999999999);
            Assert.InRange(random.NextInt(3), 0, 2);
            Assert.InRange(random.NextBetween(-2, 5), -2, 5);
        }

        Assert.Throws<ArgumentException>(() => random.NextInt(0));
    }

    [Fact]
    public void SmoothNoiseIsRepeatableSmoothAndBounded()
    {
        for (double x = -20; x < 20; x += 0.01)
        {
            double here = SmoothNoise.Line(5, x);
            Assert.Equal(here, SmoothNoise.Line(5, x));
            Assert.InRange(here, -1.3, 1.3);
            Assert.True(Math.Abs(SmoothNoise.Line(5, x + 0.001) - here) < 0.02, "jump at " + x);
            double plane = SmoothNoise.Plane(9, x, x * 0.7);
            Assert.InRange(plane, -1.6, 1.6);
            Assert.True(Math.Abs(SmoothNoise.Plane(9, x + 0.001, x * 0.7) - plane) < 0.03, "plane jump at " + x);
        }
    }

    [Fact]
    public void GuideFrameMapsAlongAndSideways()
    {
        GuideFrame frame = new GuideFrame(new List<Position> { new Position(0, 0), new Position(100, 0) }, 10);
        Assert.Equal(100, frame.Length, 9);
        Position p = frame.Map(50, 10);
        Assert.Equal(50, p.X, 9);
        Assert.Equal(10, p.Y, 9);  // right of an eastward line is +y (screen y points down)
        Assert.Equal(0, frame.Envelope(0));
        Assert.Equal(0, frame.Envelope(100));
        Assert.Equal(1, frame.Envelope(50));
        Assert.Throws<ArgumentException>(() => new GuideFrame(new List<Position> { new Position(1, 1), new Position(1, 1) }, 10));
    }

    [Fact]
    public void RegistryListsSixStylesAndFindsThem()
    {
        List<TerrainStyle> newest = StyleRegistry.Newest();
        Assert.Equal(6, newest.Count);
        HashSet<string> names = new HashSet<string>();
        foreach (TerrainStyle style in newest)
        {
            Assert.True(names.Add(style.Name));
            Assert.Same(style, StyleRegistry.Find(style.Name, style.Version));
            Assert.Same(style, StyleRegistry.FindNewest(style.Name));
        }

        // Step 6c: the six walk styles, in this order; the older styles are retired.
        Assert.Equal(new[] { "smooth", "rule", "river", "noisy-fractured", "smooth-fractured", "fjords" }, newest.ConvertAll(s => s.Name));
        Assert.Equal(3, StyleRegistry.FindNewest("river")!.Version);
        Assert.True(StyleRegistry.IsRetired("mountain"));
        Assert.False(StyleRegistry.IsRetired("river"));

        // Older versions are kept, so old recipes rebuild the same lines.
        Assert.NotNull(StyleRegistry.Find("fjord-coast", 1));
        Assert.Equal(2, StyleRegistry.FindNewest("fjord-coast")!.Version);
        Assert.Equal(1, StyleRegistry.FindNewest("smooth-coast")!.Version);
        Assert.NotNull(StyleRegistry.Find("river", 2));
        Assert.Null(StyleRegistry.Find("river", 99));

        // Each (name, version) once: a duplicate would make Find return the first silently.
        HashSet<string> pairs = new HashSet<string>();
        foreach (TerrainStyle style in StyleRegistry.Every())
        {
            Assert.True(pairs.Add(style.Name + " " + style.Version), "twice: " + style.Name + " " + style.Version);
        }
        Assert.Null(StyleRegistry.FindNewest("lava"));
    }
}
