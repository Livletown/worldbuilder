// VisualPageTests.cs
//
// WHAT: the example situations shown on the visual test page (see
// VisualPage.cs), and the test that writes the page. Each case is also
// checked with the full network checks, so the page never shows a broken
// network without a test failing.

using System.IO;

using Xunit;

namespace Worldbuilder.Model.Tests.BorderGraphTests;

public sealed class VisualPageTests
{
    private static readonly VisualCase[] Cases =
    {
        new VisualCase("Plus", "Two crossing lines: both are cut, one junction of degree 4.", 1,
            new[] { new double[] { 0, 5, 10, 5 }, new double[] { 5, 0, 5, 10 } }),
        new VisualCase("T junction, stopped short", "The second line stops 0.4 before the first; it is snapped onto it.", 1,
            new[] { new double[] { 0, 5, 10, 5 }, new double[] { 5, 0, 5, 4.6 } }),
        new VisualCase("Overshoot", "The second line goes 0.4 past the first; the tip is cut off.", 1,
            new[] { new double[] { 0, 5, 10, 5 }, new double[] { 5, 0, 5, 5.4 } }),
        new VisualCase("Zigzag", "One line crossing another four times.", 1,
            new[] { new double[] { 0, 5, 20, 5 }, new double[] { 1, 0, 3, 10, 5, 0, 7, 10, 9, 0 } }),
        new VisualCase("Closed loop", "A line drawn back near its start becomes one loop (an island coast).", 1,
            new[] { new double[] { 0, 0, 10, 0, 10, 10, 0, 10, 0.3, 0.2 } }),
        new VisualCase("Figure 8", "A line crossing itself: two loops meeting at one junction.", 1,
            new[] { new double[] { 0, 0, 10, 10, 10, 0, 0, 10, 0, 0 } }),
        new VisualCase("Island cut in two", "A line across an island cuts its coast twice.", 1,
            new[] { new double[] { 0, 0, 10, 0, 10, 10, 0, 10, 0, 0 }, new double[] { -5, 5, 15, 5 } }),
        new VisualCase("Tracing along a border", "The traced part is not doubled; only the new branch is added.", 1,
            new[] { new double[] { 0, 5, 10, 5 }, new double[] { 2, 5, 8, 5, 8, 0 } }),
        new VisualCase("Through a junction", "A third line passing 0.35 beside an existing junction joins it.", 1,
            new[] { new double[] { 0, 5, 10, 5 }, new double[] { 5, 0, 5, 10 }, new double[] { 0.5, 0, 10.5, 10 } }),
        new VisualCase("Grid", "Six lines in a 3 by 3 grid: every crossing found once.", 0.1,
            new[]
            {
                new double[] { 0, 0, 10, 0 }, new double[] { 0, 5, 10, 5 }, new double[] { 0, 10, 10, 10 },
                new double[] { 0, 0, 0, 10 }, new double[] { 5, 0, 5, 10 }, new double[] { 10, 0, 10, 10 },
            }),
        new VisualCase("Random lines", "Ten lines with random-looking bends, all crossings resolved (snap distance 0.15).", 0.15,
            new[]
            {
                new double[] { 1, 2, 9, 8, 3, 9 }, new double[] { 0, 6, 5, 1, 10, 4 }, new double[] { 2, 10, 6, 0 },
                new double[] { 8, 10, 1, 4, 7, 3 }, new double[] { 10, 9, 4, 6, 0, 1 }, new double[] { 5, 10, 5.2, 5, 9, 0 },
                new double[] { 0, 8, 10, 7 }, new double[] { 3, 0, 2.5, 6, 8, 6.5 }, new double[] { 6, 9, 9, 2 },
                new double[] { 1, 1, 9.5, 9.5 },
            }),
    };

    [Fact]
    public void The_visual_test_page_is_written()
    {
        string path = VisualPage.Write(Cases);
        Assert.True(File.Exists(path));
        Assert.Contains("<svg", File.ReadAllText(path));
    }
}
