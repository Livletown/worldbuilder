// StyleLabTests.cs
//
// WHAT: 1) writes the style lab page (StyleLabPage); 2) checks that each
// style, at roughness 0.5, is about as rough as its real references.
//
// WHY: the page was for the visual approval of step 5 (the walk styles of
// step 6c replaced these styles in the list, see StyleLabPage.LabStyles); the measures are
// an automatic guard so later changes cannot quietly make a style much
// tamer or wilder than the real places it imitates.
//
// The band: for the length ratio and the fractal dimension, the part above
// 1 (the "extra" roughness) must lie between 0.6 times the smallest and
// 1.5 times the largest of the references; the deviation likewise. Rivers
// are checked on the length ratio only, because their references are
// whole-country rivers whose bends the data is too coarse to show (see
// RiverStyle.cs).

using System;
using System.Collections.Generic;
using System.IO;
using Worldbuilder.Model.TerrainStyles;
using Worldbuilder.Tests.Shared;
using Xunit;

namespace Worldbuilder.Model.Tests.TerrainStyleTests;

public class StyleLabTests
{
    [Fact]
    public void WritesTheStyleLabPage()
    {
        // Heavy test: waits until no speed test runs, so it never slows one
        // down (a speed test failed on macOS CI while this ran beside it).
        using IDisposable speedLock = SpeedTestLock.Take();
        string path = StyleLabPage.Write();
        string text = File.ReadAllText(path);
        foreach (TerrainStyle style in StyleLabPage.LabStyles())
        {
            Assert.Contains(style.DisplayName, text);
        }
    }

    /// <summary>The names of the lab styles (StyleLabPage.LabStyles).</summary>
    public static TheoryData<string> LabStyleNames()
    {
        TheoryData<string> data = new TheoryData<string>();
        foreach (TerrainStyle style in StyleLabPage.LabStyles())
        {
            data.Add(style.Name);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(LabStyleNames))]
    public void EachStyleIsAboutAsRoughAsItsRealReferences(string name)
    {
        // Heavy test: waits until no speed test runs, so it never slows one
        // down (a speed test failed on macOS CI while this ran beside it).
        using IDisposable speedLock = SpeedTestLock.Take();
        TerrainStyle style = StyleLabPage.LabStyles().Find(lab => lab.Name == name)!;
        List<LineMeasures> real = new List<LineMeasures>();
        foreach (ReferenceLine reference in ReferenceLines.Load())
        {
            if (reference.Style == name)
            {
                real.Add(LineMeasures.Of(reference.Points));
            }
        }

        if (name == "rocky-coast")
        {
            // Added in step 6b with no step-5 reference lines: its realism
            // is checked by the fitting tool's real windows (tools/StyleFitting).
            Assert.Empty(real);
            return;
        }

        Assert.Equal(3, real.Count);
        double sinuosity = 0;
        double dimension = 0;
        double deviation = 0;
        for (int seed = 1; seed <= 10; seed++)
        {
            LineMeasures made = LineMeasures.Of(style.Generate(StyleLabPage.StraightGuide, 0.5, seed));
            sinuosity += made.Sinuosity / 10;
            dimension += made.FractalDimension / 10;
            deviation += made.Deviation / 10;
        }

        CheckBand(name + " length ratio", sinuosity - 1, real, m => m.Sinuosity - 1);
        if (name != "river")
        {
            CheckBand(name + " fractal dimension", dimension - 1, real, m => m.FractalDimension - 1);
            CheckBand(name + " deviation", deviation, real, m => m.Deviation);
        }
    }

    private static void CheckBand(string what, double value, List<LineMeasures> real, Func<LineMeasures, double> pick)
    {
        double low = double.MaxValue;
        double high = double.MinValue;
        foreach (LineMeasures m in real)
        {
            low = Math.Min(low, pick(m));
            high = Math.Max(high, pick(m));
        }

        Assert.True(value >= 0.6 * low && value <= 1.5 * high,
            what + ": generated " + value.ToString("0.000") + ", references " + low.ToString("0.000") + " to " + high.ToString("0.000"));
    }
}
