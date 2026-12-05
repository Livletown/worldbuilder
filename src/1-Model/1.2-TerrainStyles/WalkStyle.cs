// WalkStyle.cs
//
// WHAT: a terrain style made of two "walks" (step 6c): the big layer walks
// along the user's guide, then the small layer walks along the big layer.
// Its look comes entirely from a WalkSettings; the six built-in styles
// (WalkStyles.cs) and every custom style are WalkStyles with different
// settings.
//
// HOW (in order):
//  1. the big layer: Square, Smooth or FewTurns (LayerWalks), with river
//     twist and fjords when the settings ask for them;
//  2. rivers: corners rounded (LineTidying.RoundCorners);
//  3. rivers and fjord coasts: loops cut off (LineTidying.CutLoops);
//  4. the small layer, along every stretch of the big layer except fjords
//     (project owner: a fjord gets no small noise);
//  5. rivers: rounded again, and loops cut again.
// TerrainStyle.Generate then puts the ends back on the junctions, repairs
// any remaining crossing, and simplifies.
//
// ROUGHNESS: the roughness slider scales every "how far from the line"
// distance: 0.5 (strength 1) is exactly the look the project owner approved in the
// gallery, 1 is twice as far, 0 is the guide itself.

using System;
using System.Collections.Generic;

namespace FantasyMap.Model.TerrainStyles;

/// <summary>
/// A two-layer walk style (see the file header). Example:
/// <c>new WalkStyle("noisy-fractured", 1, "Noisy fractured", WalkStyles.NoisyFractured)</c>.
/// </summary>
public sealed class WalkStyle : TerrainStyle
{
    // Separate random streams, so changing one layer never changes the others.
    private const ulong BigStream = 61;
    private const ulong FjordStream = 62;
    private const ulong SmallStream = 63;
    private const ulong TwistStream = 64;
    private const ulong TwistNoiseStream = 1000;

    // The rough guide is resampled into this many equal steps first.
    private const int GuideSamples = 600;

    // How many sets of random numbers are tried before giving up on a clean walk.
    private const int Attempts = 30;

    // Distance between the seeds of two tries (a prime, so tries never repeat a seed of a nearby recipe pattern).
    private const int AttemptSeedStep = 104729;

    // Rivers: the twist changes along a river over stretches of about this many km.
    private const double TwistStretch = 220;

    private readonly string name;
    private readonly int version;
    private readonly string displayName;

    /// <summary>Creates a walk style.</summary>
    /// <param name="name">Name stored in files, for example "fjords" or "custom-1".</param>
    /// <param name="version">Version, 1 or more.</param>
    /// <param name="displayName">Name shown to people.</param>
    /// <param name="settings">The settings (checked here).</param>
    /// <exception cref="ArgumentException">When a setting is out of range.</exception>
    public WalkStyle(string name, int version, string displayName, WalkSettings settings)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(displayName);
        ArgumentNullException.ThrowIfNull(settings);
        settings.Check();
        this.name = name;
        this.version = version;
        this.displayName = displayName;
        Settings = settings;
    }

    /// <inheritdoc/>
    public override string Name
    {
        get { return name; }
    }

    /// <inheritdoc/>
    public override int Version
    {
        get { return version; }
    }

    /// <inheritdoc/>
    public override string DisplayName
    {
        get { return displayName; }
    }

    /// <summary>The settings that make this style's look.</summary>
    public WalkSettings Settings { get; }

    /// <inheritdoc/>
    protected override int SampleCount
    {
        get { return GuideSamples; }
    }

    /// <inheritdoc/>
    protected override ShapedLine Shape(GuideFrame frame, double strength, int seed)
    {
        ArgumentNullException.ThrowIfNull(frame);
        List<WalkPoint> guide = new List<WalkPoint>();
        for (int i = 0; i <= frame.StepCount; i++)
        {
            double s = i * frame.StepLength;
            Geometry.Position place = frame.Map(s, 0);
            guide.Add(new WalkPoint(place.X, place.Y, s));
        }

        // A walk can cross itself (a small-layer step folding over a big
        // corner). Rather than smoothing the crossing away, the walk is
        // drawn again with other random numbers derived from the seed, up to
        // 30 times (the gallery did the same); the last try goes on to
        // CrossingRepair. The same seed still always gives the same line.
        List<WalkPoint> line = new List<WalkPoint>();
        for (int attempt = 0; attempt < Attempts; attempt++)
        {
            line = Walk(guide, strength, unchecked(seed + (attempt * AttemptSeedStep)));
            if (CrossingFinder.FindSelfCrossings(ToPositions(line)).Count == 0)
            {
                break;
            }
        }

        ShapedLine shaped = new ShapedLine();
        foreach (WalkPoint point in line)
        {
            shaped.Add(new Geometry.Position(point.X, point.Y), point.Anchor);
        }

        return shaped;
    }

    // Steps 1 to 5 of the file header, for one set of random numbers.
    private List<WalkPoint> Walk(List<WalkPoint> guide, double strength, int seed)
    {
        List<WalkPoint> line = BigLayer(guide, strength, seed);
        if (Settings.RoundCorners && Settings.Big.Shape == LayerShape.Square)
        {
            line = LineTidying.RoundCorners(line, 3);
        }

        if (Settings.CutLoops)
        {
            line = LineTidying.CutLoops(line);
        }

        if (Settings.Small.Shape != LayerShape.None)
        {
            line = SmallLayerExceptFjords(line, strength, new SeededRandom(seed, SmallStream));
            if (Settings.RoundCorners)
            {
                line = LineTidying.RoundCorners(line, 2);
            }

            if (Settings.CutLoops)
            {
                line = LineTidying.CutLoops(line);
            }
        }

        return line;
    }

    private static List<Geometry.Position> ToPositions(List<WalkPoint> line)
    {
        List<Geometry.Position> positions = new List<Geometry.Position>(line.Count);
        foreach (WalkPoint point in line)
        {
            positions.Add(new Geometry.Position(point.X, point.Y));
        }

        return positions;
    }

    // Step 1: the big layer along the guide.
    private List<WalkPoint> BigLayer(List<WalkPoint> guide, double strength, int seed)
    {
        WalkRuler ruler = new WalkRuler(guide);
        LayerSettings big = Settings.Big;
        SeededRandom random = new SeededRandom(seed, BigStream);
        double maxDistance = big.MaxDistance * strength;
        switch (big.Shape)
        {
            case LayerShape.Smooth:
                return ruler.Bend(LayerWalks.Smooth(ruler.Length, big, maxDistance, random), big.PieceLength * 0.5);
            case LayerShape.FewTurns:
                return ruler.Bend(LayerWalks.FewTurns(ruler.Length, big, maxDistance, random), 1);
            case LayerShape.Square:
                Func<double, SquareRules> rulesAt = RulesAlong(strength, seed);
                FjordChannel? fjords = Settings.Fjords == null ? null : new FjordChannel(Settings.Fjords, new SeededRandom(seed, FjordStream));
                List<LocalStep> steps = LayerWalks.Square(ruler.Length, rulesAt, random,
                    fjords == null ? null : fjords.TryAfterAlong);
                return ruler.Bend(steps, big.PieceLength * 0.5);
            default:
                return guide;
        }
    }

    // The Square rules along the line: fixed, or (rivers) changing with the twist.
    private Func<double, SquareRules> RulesAlong(double strength, int seed)
    {
        LayerSettings big = Settings.Big;
        TwistSettings? twist = Settings.Twist;
        if (twist == null)
        {
            SquareRules fixedRules = new SquareRules(big.PieceLength, big.MaxDistance * strength, big.CornerVariety, big.AcuteShare);
            return s => fixedRules;
        }

        // This river's own twist: the style's twist, moved by up to 60 % of
        // "change between rivers" either way (each seed is another river).
        double riverTwist = PlainMath.Clamp(
            twist.Twist + (twist.ChangeBetweenRivers * new SeededRandom(seed, TwistStream).NextBetween(-0.6, 0.6)), 0, 1);
        return s =>
        {
            double t = PlainMath.Clamp(riverTwist + (twist.ChangeAlongRiver * (SlowNoise(s / TwistStretch, seed) - 0.5) * 1.6), 0, 1);

            // More twist: further from the line, and more (and sharper)
            // backward turns, which become the loops of meanders once rounded.
            return new SquareRules(big.PieceLength, big.MaxDistance * strength * (0.4 + (0.6 * t)), big.CornerVariety,
                t * 0.9, 10 + (40 * t), 20 + (60 * t));
        };
    }

    // Step 4: the small layer, everywhere except along fjords.
    private List<WalkPoint> SmallLayerExceptFjords(List<WalkPoint> big, double strength, SeededRandom random)
    {
        List<WalkPoint> result = new List<WalkPoint> { big[0] };
        int runStart = 0;
        for (int i = 1; i < big.Count; i++)
        {
            if (big[i].InFjord)
            {
                AddSmallLayer(big, runStart, i - 1, strength, random, result);
                result.Add(big[i]);
                runStart = i;
            }
        }

        AddSmallLayer(big, runStart, big.Count - 1, strength, random, result);
        return result;
    }

    // Adds the small layer along big[first..last] to the result (without its first point, already there).
    private void AddSmallLayer(List<WalkPoint> big, int first, int last, double strength, SeededRandom random, List<WalkPoint> result)
    {
        if (last <= first)
        {
            return;
        }

        LayerSettings small = Settings.Small;
        WalkRuler ruler = new WalkRuler(big.GetRange(first, last - first + 1));
        double maxDistance = small.MaxDistance * strength;
        List<LocalStep> steps = small.Shape == LayerShape.Smooth
            ? LayerWalks.Smooth(ruler.Length, small, maxDistance, random)
            : LayerWalks.Square(ruler.Length, s => new SquareRules(small.PieceLength, maxDistance, small.CornerVariety, small.AcuteShare), random, null);
        double window = Math.Max(small.PieceLength * 1.5, maxDistance * 3);
        List<WalkPoint> bent = ruler.Bend(steps, Math.Max(window, 0.01));
        for (int k = 1; k < bent.Count; k++)
        {
            result.Add(bent[k]);
        }
    }

    // Smooth random values between 0 and 1: one random value per whole
    // number x, joined by smooth S-shaped curves ("value noise").
    private static double SlowNoise(double x, int seed)
    {
        int whole = (int)Math.Floor(x);
        double part = x - whole;
        double a = new SeededRandom(seed, TwistNoiseStream + (ulong)whole).NextDouble();
        double b = new SeededRandom(seed, TwistNoiseStream + (ulong)(whole + 1)).NextDouble();
        double w = PlainMath.SmoothStep(0, 1, part);
        return a + (w * (b - a));
    }
}
