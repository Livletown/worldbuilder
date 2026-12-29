// ArrowMaker.cs
//
// WHAT: the arrows that show how a front moved. For each enemy, the provinces
// it took from the other are gathered into groups of neighbours; each group
// gets one to four arrows, from the old front into the land taken.
//
// HOW MANY, AND WHERE:
//   1. the direction of the advance goes from the middle of the old front of
//      the group to the middle of its provinces;
//   2. the group is measured across that direction (its width), and from the
//      old front to its farthest province (its depth): twice as wide as deep
//      gives two arrows side by side, at most four, and never more than its
//      provinces;
//   3. the provinces are sorted across the direction and shared between the
//      arrows. Each arrow ends in the province farthest from the old front,
//      starts at the point of the old front nearest to it, so that it crosses
//      the front instead of following it, and bends towards their middle.
// Land taken over the sea has no old front: its arrow starts in the nearest
// province that its taker already held.
//
// WHY COMPUTED, NOT DRAWN BY HAND: the arrows then follow the history when it
// is changed. They show where land changed hands, not the road of an army,
// which the map does not know. Plain arithmetic only (rule 7 of CLAUDE.md).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Conquests;

/// <summary>Makes the arrows of a front (see the file header).</summary>
internal sealed class ArrowMaker
{
    private const int MostArrows = 4;

    // An arrow starts behind the old front by this part of its length, so that it visibly crosses it.
    private const double StartBehind = 0.2;

    // How far an arrow may bend to the side, compared with its length.
    private const double MostBend = 0.2;

    private readonly ProvinceMap map;
    private readonly ProvincePlaces places;

    /// <summary>Prepares the work on a map.</summary>
    /// <param name="map">The provinces.</param>
    public ArrowMaker(ProvinceMap map)
    {
        this.map = map;
        places = new ProvincePlaces(map);
    }

    /// <summary>The arrows between two dates, both ways.</summary>
    /// <param name="before">The provinces of the two enemies at first, each with the one it obeys.</param>
    /// <param name="after">The same at the end.</param>
    /// <param name="firstId">One enemy.</param>
    /// <param name="secondId">The other one.</param>
    /// <returns>The arrows (empty when nothing was taken).</returns>
    public List<FrontArrow> Between(Dictionary<string, string> before, Dictionary<string, string> after, string firstId, string secondId)
    {
        List<FrontArrow> arrows = new List<FrontArrow>();
        AddArrows(arrows, before, after, firstId, secondId);
        AddArrows(arrows, before, after, secondId, firstId);
        return arrows;
    }

    private void AddArrows(List<FrontArrow> arrows, Dictionary<string, string> before, Dictionary<string, string> after, string takerId, string loserId)
    {
        HashSet<string> taken = new HashSet<string>(StringComparer.Ordinal);
        foreach (Province province in map.Provinces)
        {
            if (before.GetValueOrDefault(province.Id) == loserId && after.GetValueOrDefault(province.Id) == takerId)
            {
                taken.Add(province.Id);
            }
        }

        foreach (List<string> group in GroupsOfNeighbours(taken))
        {
            List<IReadOnlyList<Position>> oldFront = OldFrontOf(group, before, takerId);
            if (oldFront.Count > 0)
            {
                AddFromFront(arrows, group, oldFront, takerId);
            }
            else
            {
                AddOverTheSea(arrows, group, before, takerId);
            }
        }
    }

    // Cuts the provinces taken into groups that touch each other.
    private List<List<string>> GroupsOfNeighbours(HashSet<string> taken)
    {
        List<List<string>> groups = new List<List<string>>();
        HashSet<string> left = new HashSet<string>(taken, StringComparer.Ordinal);
        foreach (Province province in map.Provinces)
        {
            if (!left.Remove(province.Id))
            {
                continue;
            }

            List<string> group = new List<string> { province.Id };
            for (int i = 0; i < group.Count; i++)  // the list grows while it is read
            {
                foreach (BorderStep step in StepsOf(group[i]))
                {
                    string? neighbour = map.ProvinceOnLeftOf(new BorderStep(step.BorderId, !step.Reversed));
                    if (neighbour != null && left.Remove(neighbour))
                    {
                        group.Add(neighbour);
                    }
                }
            }

            groups.Add(group);
        }

        return groups;
    }

    private IEnumerable<BorderStep> StepsOf(string provinceId)
    {
        foreach (ProvinceRing ring in map.GetProvince(provinceId).Rings)
        {
            foreach (BorderStep step in ring.Steps)
            {
                yield return step;
            }
        }
    }

    // The borders where the group touched the land its taker already held.
    private List<IReadOnlyList<Position>> OldFrontOf(List<string> group, Dictionary<string, string> before, string takerId)
    {
        List<IReadOnlyList<Position>> lines = new List<IReadOnlyList<Position>>();
        foreach (string provinceId in group)
        {
            foreach (BorderStep step in StepsOf(provinceId))
            {
                string? neighbour = map.ProvinceOnLeftOf(new BorderStep(step.BorderId, !step.Reversed));
                if (neighbour != null && before.GetValueOrDefault(neighbour) == takerId)
                {
                    lines.Add(map.FullLine(map.GetBorder(step.BorderId)));
                }
            }
        }

        return lines;
    }

    private void AddFromFront(List<FrontArrow> arrows, List<string> group, List<IReadOnlyList<Position>> oldFront, string takerId)
    {
        Position from = ProvincePlaces.MiddleOfLines(oldFront);
        Position to = places.MiddleOf(group);
        double length = SegmentMath.Distance(from, to);

        // A group that surrounds its old front has no direction: any one will do.
        Position ahead = length < 1e-9 ? new Position(1, 0) : new Position((to.X - from.X) / length, (to.Y - from.Y) / length);
        Position across = new Position(-ahead.Y, ahead.X);

        double width = places.ExtentAlong(group, across);
        Position farthest = FarthestFrom(oldFront, group);
        double depth = Math.Max(SegmentMath.Distance(farthest, ProvincePlaces.NearestOn(oldFront, farthest)), 1e-9);
        int count = Math.Clamp((int)Math.Round(width / depth), 1, Math.Min(MostArrows, group.Count));

        // The provinces from one side to the other; the ID decides between two at the same place.
        List<string> sorted = new List<string>(group);
        sorted.Sort((a, b) =>
        {
            int order = ProvincePlaces.Dot(places.MiddleOf(a), across).CompareTo(ProvincePlaces.Dot(places.MiddleOf(b), across));
            return order != 0 ? order : string.CompareOrdinal(a, b);
        });
        for (int i = 0; i < count; i++)
        {
            int start = i * sorted.Count / count;
            int end = (i + 1) * sorted.Count / count;
            List<string> share = sorted.GetRange(start, end - start);
            Position tip = FarthestFrom(oldFront, share);
            arrows.Add(MakeArrow(takerId, ProvincePlaces.NearestOn(oldFront, tip), tip, share));
        }
    }

    private void AddOverTheSea(List<FrontArrow> arrows, List<string> group, Dictionary<string, string> before, string takerId)
    {
        Position to = places.MiddleOf(group);
        Position? nearest = null;
        foreach (Province province in map.Provinces)
        {
            if (before.GetValueOrDefault(province.Id) != takerId)
            {
                continue;
            }

            Position middle = places.MiddleOf(province.Id);
            if (nearest == null || SegmentMath.Distance(middle, to) < SegmentMath.Distance(nearest.Value, to))
            {
                nearest = middle;
            }
        }

        if (nearest != null)
        {
            // Straight, and not started any farther back: it already starts inland.
            Position tip = places.MiddleOf(places.NearestProvince(group, to));
            arrows.Add(new FrontArrow(takerId, nearest.Value, SegmentMath.PointAt(nearest.Value, tip, 0.5), tip));
        }
    }

    // The middle of the province that lies farthest from the old front.
    private Position FarthestFrom(List<IReadOnlyList<Position>> oldFront, List<string> provinceIds)
    {
        Position farthest = places.MiddleOf(provinceIds[0]);
        double distance = -1;
        foreach (string provinceId in provinceIds)
        {
            Position middle = places.MiddleOf(provinceId);
            double toFront = SegmentMath.Distance(middle, ProvincePlaces.NearestOn(oldFront, middle));
            if (toFront > distance)
            {
                farthest = middle;
                distance = toFront;
            }
        }

        return farthest;
    }

    // An arrow from the old front to its tip, bent towards the middle of its provinces.
    private FrontArrow MakeArrow(string takerId, Position from, Position tip, List<string> provinceIds)
    {
        Position start = new Position(from.X - (StartBehind * (tip.X - from.X)), from.Y - (StartBehind * (tip.Y - from.Y)));
        Position half = SegmentMath.PointAt(start, tip, 0.5);
        double length = SegmentMath.Distance(start, tip);
        if (length < 1e-9)
        {
            return new FrontArrow(takerId, start, half, tip);
        }

        // How far the middle of the provinces lies beside the straight line.
        Position side = new Position(-(tip.Y - start.Y) / length, (tip.X - start.X) / length);
        double beside = Math.Clamp(ProvincePlaces.Dot(places.MiddleOf(provinceIds), side) - ProvincePlaces.Dot(half, side), -MostBend * length, MostBend * length);

        // A quadratic Bezier curve passes halfway between its bend and its straight line, hence twice as far.
        Position bend = new Position(half.X + (2 * beside * side.X), half.Y + (2 * beside * side.Y));
        return new FrontArrow(takerId, start, bend, tip);
    }
}
