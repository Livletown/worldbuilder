// StyleTools.cs
//
// WHAT: small building blocks shared by several styles: a noise key from a
// seed, a line offset sideways from the guide, and a "domain warp".
//
// WHY: written once so every style uses the same, tested pieces.
//
// Domain warp (Inigo Quilez, "Domain warping", 2002, and Musgrave in
// "Texturing and Modeling"): every position is pushed a little in a
// direction given by 2D smooth noise at that position. Nearby positions
// move alike, so the line keeps its character but gains lobes, bulges and
// overhangs that a sideways offset alone cannot make (a sideways offset
// can never make the line turn back on itself).

using System;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.TerrainStyles;

/// <summary>Shared helpers for terrain styles (see the file header).</summary>
public static class StyleTools
{
    /// <summary>A noise key for one use (purpose) of a seed.</summary>
    /// <param name="seed">The recipe's seed.</param>
    /// <param name="purpose">Any number naming the use, different for each use within a style.</param>
    /// <returns>A key for <see cref="SmoothNoise"/>.</returns>
    public static ulong Key(int seed, ulong purpose)
    {
        return SeededRandom.Mix(SeededRandom.Mix((ulong)(uint)seed) + purpose);
    }

    /// <summary>
    /// Builds a line by moving each guide sample sideways by an offset,
    /// faded to 0 at both ends (GuideFrame.Envelope).
    /// </summary>
    /// <param name="frame">The guide.</param>
    /// <param name="offsets">Sideways offset for each sample (StepCount + 1 values), in map units.</param>
    /// <returns>The shaped line, each position anchored at its sample.</returns>
    public static ShapedLine OffsetLine(GuideFrame frame, double[] offsets)
    {
        ArgumentNullException.ThrowIfNull(frame);
        ArgumentNullException.ThrowIfNull(offsets);
        ShapedLine line = new ShapedLine();
        for (int k = 0; k <= frame.StepCount; k++)
        {
            double s = k * frame.StepLength;
            line.Add(frame.Map(s, offsets[k] * frame.Envelope(s)), s);
        }

        return line;
    }

    /// <summary>
    /// Pushes every position of a line by 2D smooth noise (see the file header),
    /// faded to 0 at the guide's ends.
    /// </summary>
    /// <param name="line">The line; changed in place.</param>
    /// <param name="frame">The guide (gives the scale and the fade).</param>
    /// <param name="key">Noise key.</param>
    /// <param name="wavelength">Size of the pushed areas, as a part of the guide length (0.1 = a tenth).</param>
    /// <param name="amount">Largest push, as a part of the guide length.</param>
    public static void Warp(ShapedLine line, GuideFrame frame, ulong key, double wavelength, double amount)
    {
        ArgumentNullException.ThrowIfNull(line);
        ArgumentNullException.ThrowIfNull(frame);
        double scale = frame.Length;
        for (int k = 0; k < line.Count; k++)
        {
            Position p = line.Points[k];

            // Positions measured in guide lengths from the start, so the
            // look does not depend on the map's units.
            double x = (p.X - frame.Start.X) / scale / wavelength;
            double y = (p.Y - frame.Start.Y) / scale / wavelength;
            double push = amount * scale * frame.Envelope(line.Anchors[k]);
            double dx = SmoothNoise.Plane(key, x, y) * push;
            double dy = SmoothNoise.Plane(key + 1, x, y) * push;
            line.Points[k] = new Position(p.X + dx, p.Y + dy);
        }
    }
}
