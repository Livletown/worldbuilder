// ProvincePageTests.cs
//
// WHAT: the example situations shown on the province page (ProvincePage.cs)
// and the test that writes it. Each case is also checked with the full
// province checks, so the page never shows a broken map without a failure.

using System.IO;

using Xunit;

namespace Worldbuilder.Model.Tests.ProvinceMapTests;

public sealed class ProvincePageTests
{
    private static readonly double[][] NoMerge = new double[0][];

    private static readonly ProvinceCase[] Cases =
    {
        new ProvinceCase("Closed square", "One closed line: one province.",
            new[] { new double[] { 0, 0, 10, 0, 10, 10, 0, 10, 0, 0 } }, NoMerge),
        new ProvinceCase("Split", "A line across the square: two provinces; the larger keeps the ID.",
            new[] { new double[] { 0, 0, 10, 0, 10, 10, 0, 10, 0, 0 }, new double[] { 6, -2, 7, 12 } }, NoMerge),
        new ProvinceCase("Loose line", "A line ending inside a province splits nothing.",
            new[] { new double[] { 0, 0, 10, 0, 10, 10, 0, 10, 0, 0 }, new double[] { 0, 5, 6, 5, 6, 8 } }, NoMerge),
        new ProvinceCase("Island", "A closed line inside a province: a new province, and a hole in the first.",
            new[] { new double[] { 0, 0, 10, 0, 10, 10, 0, 10, 0, 0 }, new double[] { 3, 3, 7, 3, 7, 7, 3, 7, 3, 3 } }, NoMerge),
        new ProvinceCase("Lake with an islet", "Island, lake on the island, islet on the lake: four provinces nested.",
            new[]
            {
                new double[] { 0, 0, 30, 0, 30, 30, 0, 30, 0, 0 }, new double[] { 5, 5, 25, 5, 25, 25, 5, 25, 5, 5 },
                new double[] { 10, 10, 20, 10, 20, 20, 10, 20, 10, 10 }, new double[] { 14, 14, 16, 14, 16, 16, 14, 16, 14, 14 },
            }, NoMerge),
        new ProvinceCase("Grid", "A 3 by 3 grid drawn with eight lines: nine provinces.",
            new[]
            {
                new double[] { 0, 0, 15, 0 }, new double[] { 0, 5, 15, 5 }, new double[] { 0, 10, 15, 10 }, new double[] { 0, 15, 15, 15 },
                new double[] { 0, 0, 0, 15 }, new double[] { 5, 0, 5, 15 }, new double[] { 10, 0, 10, 15 }, new double[] { 15, 0, 15, 15 },
            }, NoMerge),
        new ProvinceCase("Merge", "The same grid; the centre merged with its right and lower neighbours.",
            new[]
            {
                new double[] { 0, 0, 15, 0 }, new double[] { 0, 5, 15, 5 }, new double[] { 0, 10, 15, 10 }, new double[] { 0, 15, 15, 15 },
                new double[] { 0, 0, 0, 15 }, new double[] { 5, 0, 5, 15 }, new double[] { 10, 0, 10, 15 }, new double[] { 15, 0, 15, 15 },
            },
            new[] { new double[] { 7, 7, 12, 7 }, new double[] { 7, 7, 7, 12 } }),
        new ProvinceCase("Merge an island", "An island merged into the province around it: the hole disappears.",
            new[] { new double[] { 0, 0, 10, 0, 10, 10, 0, 10, 0, 0 }, new double[] { 3, 3, 7, 3, 7, 7, 3, 7, 3, 3 } },
            new[] { new double[] { 1, 1, 5, 5 } }),
        new ProvinceCase("Random lines", "Ten lines with bends: every closed area is a province.",
            new[]
            {
                new double[] { 0, 0, 20, 0, 20, 20, 0, 20, 0, 0 },
                new double[] { 2, 4, 18, 16, 6, 18 }, new double[] { 0, 12, 10, 2, 20, 8 }, new double[] { 4, 20, 12, 0 },
                new double[] { 16, 20, 2, 8, 14, 6 }, new double[] { 20, 18, 8, 12, 0, 2 }, new double[] { 10, 20, 10.4, 10, 18, 0 },
                new double[] { 0, 16, 20, 14 }, new double[] { 6, 0, 5, 12, 16, 13 }, new double[] { 12, 18, 18, 4 },
            }, NoMerge),
    };

    [Fact]
    public void The_province_page_is_written()
    {
        string path = ProvincePage.Write(Cases);
        Assert.True(File.Exists(path));
        Assert.Contains("<path", File.ReadAllText(path));
    }
}
