// WalkStyleTests.cs
//
// WHAT: the rules of the walk styles (step 6c) that the general style rules
// (StyleRulesTests) do not check:
//   - "noisy" means square: corners of a Square walk are near 90 degrees;
//   - scale is in km: a long line gets proportionally more big bends than a
//     short one, instead of being a scaled copy;
//   - fjords cut into the land on the right, and are marked so the small
//     layer leaves them alone;
//   - loops are cut off (rivers, meeting fjords) and corners rounded;
//   - bad settings are refused;
//   - the rule style with a long distance between turns is one straight line.
// It also writes a picture of the six styles for people:
// artifacts/visual-tests/walk-styles-step-6c.html.
//
// WHY: the project owner's spec of 5 December 2026 (docs/steps/step-06c.md).

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;
using Xunit;

namespace Worldbuilder.Model.Tests.TerrainStyleTests;

public class WalkStyleTests
{
    private static List<Position> Straight(double length)
    {
        return new List<Position> { new Position(0, 0), new Position(length, 0) };
    }

    [Fact]
    public void SquareWalkCornersAreNearNinetyDegrees()
    {
        // Variety 10 degrees, no acute corners: every turn is either about
        // 90 degrees (+- 10, plus the along piece's tilt of at most 3), or
        // nearly straight on (two along pieces in a row, when the walk
        // stays on the same side). Never a "stock market graph" zigzag.
        SeededRandom random = new SeededRandom(7, 1);
        List<LocalStep> steps = LayerWalks.Square(2000, s => new SquareRules(50, 30, 10, 0), random, null);
        int checkedCorners = 0;
        for (int i = 1; i + 1 < steps.Count - 2; i++)
        {
            double turn = TurnDegrees(steps[i - 1], steps[i], steps[i + 1]);
            Assert.True(turn < 8 || (turn > 75 && turn < 105), "turn of " + turn + " degrees");
            checkedCorners++;
        }

        Assert.True(checkedCorners > 30);
    }

    [Fact]
    public void LongLinesGetMoreBigBendsThanShortOnes()
    {
        // Big layer only: 56 km pieces. A 1400 km line has about ten times
        // the corners of a 140 km line, not the same number.
        WalkStyle bigOnly = new WalkStyle("test", 1, "Test", new WalkSettings
        {
            Big = WalkStyles.NoisyFractured.Big,
            Small = new LayerSettings { Shape = LayerShape.None },
        });
        int shortCorners = 0;
        int longCorners = 0;
        for (int seed = 1; seed <= 10; seed++)
        {
            shortCorners += bigOnly.Generate(Straight(140), 0.5, seed).Count;
            longCorners += bigOnly.Generate(Straight(1400), 0.5, seed).Count;
        }

        Assert.InRange((double)longCorners / shortCorners, 5, 20);
    }

    [Fact]
    public void FjordsCutIntoTheLandOnTheRight()
    {
        // Land is on the right of the line as drawn: for a line drawn to the
        // right (+x) with y pointing down, that is +y. Fjords reach much
        // deeper into the land than the coast strays out to sea.
        TerrainStyle fjords = StyleRegistry.FindNewest("fjords")!;
        double deepestLand = 0;
        double farthestSea = 0;
        for (int seed = 1; seed <= 6; seed++)
        {
            foreach (Position p in fjords.Generate(Straight(1500), 0.5, seed))
            {
                deepestLand = Math.Max(deepestLand, p.Y);
                farthestSea = Math.Max(farthestSea, -p.Y);
            }
        }

        Assert.True(deepestLand > 1.5 * farthestSea, "land " + deepestLand + " sea " + farthestSea);
    }

    [Fact]
    public void AFjordGoesIntoTheLandAndBackToTheCoast()
    {
        // Every corner is marked as fjord (so the small layer skips it), the
        // tip is past the line on the land side, and the fjord ends back at
        // the coast, further along.
        FjordChannel channel = new FjordChannel(WalkStyles.Fjords.Fjords!, new SeededRandom(3, 2), 1000);
        List<LocalStep>? fjord = null;
        for (int tries = 0; tries < 50 && fjord == null; tries++)
        {
            fjord = channel.TryAfterAlong(100, -30, new SquareRules(56, 20, 11, 0));
        }

        Assert.NotNull(fjord);
        Assert.All(fjord!, step => Assert.True(step.InFjord));
        Assert.True(MaxSide(fjord!) > 30, "a fjord goes into the land, past the line");
        Assert.Equal(-30, fjord![fjord.Count - 1].Side, 9);
        Assert.True(fjord[fjord.Count - 1].Along > 100);
    }

    [Fact]
    public void LowerRoughnessGivesACalmerLine()
    {
        // Each sideways distance is multiplied by roughness x 2, so the
        // farthest point from a straight line grows with the roughness.
        foreach (string name in new[] { "smooth", "river", "noisy-fractured", "fjords" })
        {
            TerrainStyle style = StyleRegistry.FindNewest(name)!;
            double calm = FarthestFromStraight(style, 0.1);
            double typical = FarthestFromStraight(style, 0.5);
            double rough = FarthestFromStraight(style, 1.0);
            Assert.True(calm < typical && typical < rough, name + ": " + calm + " " + typical + " " + rough);
        }
    }

    [Fact]
    public void AUShapedStrokeIsNotCutShort()
    {
        // Two 600 km arms, 40 km apart. Only small loops may be cut off, so
        // the border still goes all the way round the bay.
        List<Position> u = new List<Position> { new Position(0, 0), new Position(600, 0), new Position(600, 40), new Position(0, 40) };
        foreach (string name in new[] { "river", "fjords" })
        {
            for (int seed = 1; seed <= 6; seed++)
            {
                List<Position> line = StyleRegistry.FindNewest(name)!.Generate(u, 0.5, seed);
                double farthest = 0;
                foreach (Position p in line)
                {
                    farthest = Math.Max(farthest, p.X);
                }

                Assert.True(farthest > 500, name + " seed " + seed + " reached only x = " + farthest);
            }
        }
    }

    [Fact]
    public void ALongStrokeStaysStyledAtFullRoughness()
    {
        // 5000 km: tiny knots are cut and the walk is retried, so the line
        // keeps its style instead of falling back to the bare stroke.
        foreach (string name in new[] { "noisy-fractured", "smooth-fractured", "river", "fjords" })
        {
            for (int seed = 1; seed <= 3; seed++)
            {
                List<Position> line = StyleRegistry.FindNewest(name)!.Generate(Straight(5000), 1.0, seed);
                Assert.True(line.Count > 100, name + " seed " + seed + ": only " + line.Count + " positions");
            }
        }
    }

    [Fact]
    public void LoopsAreCutAtTheCrossing()
    {
        // A line that loops: (0,0) (10,0) (10,10) (5,10) (5,-10) (20,-10).
        List<WalkPoint> line = new List<WalkPoint>
        {
            new WalkPoint(0, 0, 0), new WalkPoint(10, 0, 1), new WalkPoint(10, 10, 2),
            new WalkPoint(5, 10, 3), new WalkPoint(5, -10, 4), new WalkPoint(20, -10, 5),
        };
        List<WalkPoint> cut = LineTidying.CutLoops(line, 10);
        Assert.Equal(new[] { 0.0, 5, 5, 20 }, cut.ConvertAll(p => p.X));
        Assert.Equal(new[] { 0.0, 0, -10, -10 }, cut.ConvertAll(p => p.Y));
        Assert.Equal(0.5, cut[1].Anchor, 9);

        // A loop spanning more of the guide than allowed is left alone.
        Assert.Equal(line, LineTidying.CutLoops(line, 2));
    }

    [Fact]
    public void RoundingKeepsTheEnds()
    {
        List<WalkPoint> line = new List<WalkPoint> { new WalkPoint(0, 0, 0), new WalkPoint(10, 0, 1), new WalkPoint(10, 10, 2) };
        List<WalkPoint> round = LineTidying.RoundCorners(line, 3);
        Assert.Equal(line[0], round[0]);
        Assert.Equal(line[2], round[round.Count - 1]);
        Assert.True(round.Count > 10);
    }

    [Fact]
    public void RuleWithLongTurnsIsAStraightLine()
    {
        WalkStyle ruler = new WalkStyle("test-rule", 1, "Test", new WalkSettings
        {
            Big = new LayerSettings { Shape = LayerShape.FewTurns, PieceLength = 1000, MaxDistance = 47 },
        });
        Assert.Equal(Straight(900), ruler.Generate(Straight(900), 0.5, 4));
    }

    [Fact]
    public void BadSettingsAreRefused()
    {
        Assert.Throws<ArgumentException>(() => new WalkStyle("x", 1, "X", new WalkSettings
        {
            Big = new LayerSettings { Shape = LayerShape.Square, PieceLength = 0 },
        }));
        Assert.Throws<ArgumentException>(() => new WalkStyle("x", 1, "X", new WalkSettings
        {
            Small = new LayerSettings { Shape = LayerShape.FewTurns },
        }));
        Assert.Throws<ArgumentException>(() => new WalkStyle("x", 1, "X", new WalkSettings
        {
            Twist = new TwistSettings { Twist = 2 },
        }));
        Assert.Throws<ArgumentException>(() => new WalkStyle("x", 1, "X", new WalkSettings
        {
            Fjords = new FjordSettings { MouthWidth = 0 },
        }));
    }

    [Fact]
    public void WritesAPictureOfTheSixStyles()
    {
        // For people, not a check: a long (700 km) and a short (140 km) line
        // per style, at the same scale. Land (for fjords) is below each line.
        StringBuilder html = new StringBuilder("<!DOCTYPE html><html><head><meta charset=\"utf-8\"><title>Walk styles, step 6c</title></head><body style=\"font-family:sans-serif\">");
        List<Position> longGuide = new List<Position>();
        for (int i = 0; i <= 14; i++)
        {
            double x = i * 50;
            longGuide.Add(new Position(x, 45 * PlainMath.Sine((x / 170) + 0.4)));
        }

        foreach (TerrainStyle style in StyleRegistry.Newest())
        {
            html.Append("<h3>").Append(style.DisplayName).Append(" (").Append(style.Name).Append(' ').Append(style.Version).Append(")</h3>");
            html.Append("<svg width=\"1000\" height=\"300\" viewBox=\"-20 -150 960 300\" style=\"border:1px solid #ccc\">");
            AppendPath(html, longGuide, "rgba(220,30,30,0.5)", 1);
            AppendPath(html, style.Generate(longGuide, 0.5, 11), "#111", 1.4);
            List<Position> shortGuide = new List<Position> { new Position(780, 0), new Position(920, 0) };
            AppendPath(html, shortGuide, "rgba(220,30,30,0.5)", 1);
            AppendPath(html, style.Generate(shortGuide, 0.5, 12), "#111", 1.4);
            html.Append("</svg>");
        }

        html.Append("</body></html>");
        string folder = Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "artifacts", "visual-tests");
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "walk-styles-step-6c.html"), html.ToString());
    }

    private static void AppendPath(StringBuilder html, List<Position> line, string colour, double width)
    {
        html.Append("<polyline fill=\"none\" stroke=\"").Append(colour).Append("\" stroke-width=\"").Append(width.ToString(System.Globalization.CultureInfo.InvariantCulture)).Append("\" points=\"");
        foreach (Position p in line)
        {
            html.Append(p.X.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)).Append(',')
                .Append(p.Y.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)).Append(' ');
        }

        html.Append("\"/>");
    }

    private static double FarthestFromStraight(TerrainStyle style, double roughness)
    {
        double sum = 0;
        for (int seed = 1; seed <= 8; seed++)
        {
            foreach (Position p in style.Generate(Straight(700), roughness, seed))
            {
                sum += Math.Abs(p.Y);
            }
        }

        return sum;
    }

    private static double MaxSide(List<LocalStep> steps)
    {
        double max = double.MinValue;
        foreach (LocalStep step in steps)
        {
            max = Math.Max(max, step.Side);
        }

        return max;
    }

    // The turn at b between a-b and b-c, in degrees (0 = straight on).
    private static double TurnDegrees(LocalStep a, LocalStep b, LocalStep c)
    {
        double ux = b.Along - a.Along;
        double uy = b.Side - a.Side;
        double vx = c.Along - b.Along;
        double vy = c.Side - b.Side;
        double cosine = ((ux * vx) + (uy * vy)) / (Math.Sqrt((ux * ux) + (uy * uy)) * Math.Sqrt((vx * vx) + (vy * vy)));
        return Math.Acos(Math.Clamp(cosine, -1, 1)) * 180 / Math.PI;
    }
}
