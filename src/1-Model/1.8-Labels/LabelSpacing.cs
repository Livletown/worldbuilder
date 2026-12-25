// LabelSpacing.cs
//
// WHAT: removes names that would overlap a larger name, for example the
// name of a small enclave written in the middle of a big region's name.
//
// WHY: two names on top of each other are unreadable. The larger name
// describes more of the map, so it wins. Zooming does not bring the smaller
// one back: all names grow together with the zoom, so they would still
// overlap. Hiding it keeps the map clean, as Paradox maps do.
//
// HOW: each name is seen as a row of discs, one per half font size along
// its path, each as wide as the letters are tall. Two names overlap when
// any of their discs overlap. Boxes are compared first, so most pairs are
// dismissed at once. A name of several lines (LabelLines.cs) has a row of
// discs per line, and is kept or dropped whole.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Labels;

/// <summary>Drops names that overlap larger ones (see the file header).</summary>
public static class LabelSpacing
{
    // A disc's radius as a share of the font size (capitals are about 0.7 tall).
    private const double DiscRadius = 0.38;

    /// <summary>Keeps the names that overlap no larger kept name.</summary>
    /// <param name="labels">The names, in any order.</param>
    /// <returns>The kept names, largest first (ties: in the given order).</returns>
    public static List<PlacedLabel> KeepClear(IReadOnlyList<PlacedLabel> labels)
    {
        ArgumentNullException.ThrowIfNull(labels);
        List<PlacedLabel> bySize = new List<PlacedLabel>(labels);

        // A stable sort (ties keep their order), so the result never depends on chance.
        List<int> order = new List<int>();
        for (int i = 0; i < bySize.Count; i++)
        {
            order.Add(i);
        }

        order.Sort((a, b) =>
        {
            int bySizeFirst = bySize[b].Placement.Size.CompareTo(bySize[a].Placement.Size);
            return bySizeFirst != 0 ? bySizeFirst : a.CompareTo(b);
        });

        List<PlacedLabel> kept = new List<PlacedLabel>();
        List<Discs> keptDiscs = new List<Discs>();  // one per line of each kept name
        foreach (int i in order)
        {
            List<Discs> lines = new List<Discs>();
            foreach (PlacedLabel line in LabelLines.Split(bySize[i]))
            {
                lines.Add(DiscsOf(line.Placement));
            }

            if (AllClear(lines, keptDiscs))
            {
                kept.Add(bySize[i]);
                keptDiscs.AddRange(lines);
            }
        }

        return kept;
    }

    // True when no line of a name overlaps a kept one.
    private static bool AllClear(List<Discs> lines, List<Discs> keptDiscs)
    {
        foreach (Discs line in lines)
        {
            foreach (Discs other in keptDiscs)
            {
                if (Overlap(line, other))
                {
                    return false;
                }
            }
        }

        return true;
    }

    // The discs along a name's path (see the file header).
    private static Discs DiscsOf(LabelPlacement placement)
    {
        double radius = placement.Size * DiscRadius;
        double spacing = placement.Size > 0 ? placement.Size * 0.5 : double.MaxValue;
        List<Position> centres = new List<Position> { placement.Path[0] };

        // Walk along the path, dropping a disc every 'spacing' units, also in
        // the middle of long segments.
        double untilNext = spacing;
        for (int i = 1; i < placement.Path.Count; i++)
        {
            Position a = placement.Path[i - 1];
            Position b = placement.Path[i];
            double step = Math.Sqrt(((b.X - a.X) * (b.X - a.X)) + ((b.Y - a.Y) * (b.Y - a.Y)));
            double done = 0;
            while (step - done >= untilNext)
            {
                done += untilNext;
                double t = done / step;
                centres.Add(new Position(a.X + ((b.X - a.X) * t), a.Y + ((b.Y - a.Y) * t)));
                untilNext = spacing;
            }

            untilNext -= step - done;
        }

        centres.Add(placement.Path[^1]);
        BoundingBox box = BoundingBox.Around(centres).Grow(radius);
        return new Discs(centres, radius, box);
    }

    private static bool Overlap(Discs a, Discs b)
    {
        if (!a.Box.Touches(b.Box))
        {
            return false;
        }

        double reach = a.Radius + b.Radius;
        foreach (Position p in a.Centres)
        {
            foreach (Position q in b.Centres)
            {
                double dx = p.X - q.X;
                double dy = p.Y - q.Y;
                if ((dx * dx) + (dy * dy) < reach * reach)
                {
                    return true;
                }
            }
        }

        return false;
    }

    private sealed record Discs(List<Position> Centres, double Radius, BoundingBox Box);
}
