// LineMagnetBuild.cs
//
// WHAT: steps 4 and 5 of the line magnet (LineMagnet.cs): building the
// pulled line from the spots found, following the targets' own nodes
// between two spots, through a junction when two targets meet, and
// removing positions that add nothing.
//
// WHY A SEPARATE FILE: LineMagnet.cs stays under the 300-line limit.

using System.Collections.Generic;

namespace Worldbuilder.Model.Geometry;

/// <summary>Building the pulled line (see the file header).</summary>
public static partial class LineMagnet
{
    // Step 4: the pulled line, position by position.
    private static List<Built> Build(List<DensePosition> dense, Spot?[] spots, IReadOnlyList<IReadOnlyList<Position>> targets, double distance)
    {
        double longest = LongestWalkDistances * distance;
        List<Built> result = new List<Built>();
        Spot? previous = null;
        for (int i = 0; i < dense.Count; i++)
        {
            Spot? spot = spots[i];
            if (spot == null)
            {
                // A free position: kept as drawn, unless step 1 added it
                // (it lies on the straight piece between two drawn ones).
                previous = null;
                if (!dense[i].Added)
                {
                    AddIfNew(result, new Built(dense[i].Where, false, false));
                }

                continue;
            }

            if (previous != null && previous.Target == spot.Target)
            {
                AddNodesBetween(result, targets[spot.Target], previous, spot, longest);
            }
            else if (previous != null)
            {
                FollowThroughJunction(result, targets, previous, spot, distance);
            }

            AddIfNew(result, new Built(spot.Where, true, spot.OnNode));
            previous = spot;
        }

        return result;
    }

    // The target's own nodes between two spots on it, forwards or
    // backwards. A closed target (a loop, such as an island's coast) is
    // followed the shorter way round (by length). When the way along the
    // target is longer than "longest", the two spots are on far parts of
    // it (both sides of a narrow inlet, for example): the line then goes
    // straight, instead of a long detour in and back out.
    // Reminder: a spot keeps the index of its piece even when it jumped
    // onto the piece's END node (Piece + 1); the counting below allows for it.
    private static void AddNodesBetween(List<Built> result, IReadOnlyList<Position> target, Spot from, Spot to, double longest)
    {
        int pieces = target.Count - 1;
        int a = from.Piece;
        int b = to.Piece;
        if (a == b)
        {
            return;
        }

        bool loop = target.Count > 3 && target[0] == target[pieces];
        List<Position>? forward = null;
        List<Position>? backward = null;
        if (loop || b > a)
        {
            // Nodes a+1, a+2, ..., b.
            forward = new List<Position>();
            int count = loop ? Modulo(b - a, pieces) : b - a;
            for (int step = 1; step <= count; step++)
            {
                forward.Add(target[Modulo(a + step, pieces)]);
            }
        }

        if (loop || a > b)
        {
            // Nodes a, a-1, ..., b+1.
            backward = new List<Position>();
            int count = loop ? Modulo(a - b, pieces) : a - b;
            for (int step = 0; step < count; step++)
            {
                backward.Add(target[Modulo(a - step, pieces)]);
            }
        }

        List<Position> nodes = ShorterWay(forward, backward, from.Where, to.Where);
        if (WayLength(from.Where, nodes, to.Where) > longest)
        {
            return;
        }

        foreach (Position node in nodes)
        {
            AddIfNew(result, new Built(node, true, true));
        }
    }

    // The shorter of two ways (either may be null, not both).
    private static List<Position> ShorterWay(List<Position>? first, List<Position>? second, Position from, Position to)
    {
        if (first == null)
        {
            return second!;
        }

        if (second == null)
        {
            return first;
        }

        return WayLength(from, first, to) <= WayLength(from, second, to) ? first : second;
    }

    // The length of the way from "from" through the nodes to "to".
    private static double WayLength(Position from, List<Position> nodes, Position to)
    {
        double length = 0;
        Position previous = from;
        foreach (Position node in nodes)
        {
            length += SegmentMath.Distance(previous, node);
            previous = node;
        }

        return length + SegmentMath.Distance(previous, to);
    }

    // Two spots on two different targets: if the targets meet at an end
    // (two borders at a junction, a river and its tributary), the line
    // follows the first to that node, then the second from it. Otherwise
    // the line goes straight from one spot to the other; also when the node
    // where they meet is more than 2 magnet distances from either spot (it
    // would be a detour, for example round a thin province). Not done: a
    // target that ends in the MIDDLE of another (a T-junction) is not
    // followed through; the line cuts that corner.
    private static void FollowThroughJunction(List<Built> result, IReadOnlyList<IReadOnlyList<Position>> targets, Spot from, Spot to, double distance)
    {
        IReadOnlyList<Position> first = targets[from.Target];
        IReadOnlyList<Position> second = targets[to.Target];
        Position? shared = SharedEnd(first, second, from.Where);
        if (shared == null
            || SegmentMath.Distance(shared.Value, from.Where) > 2 * distance
            || SegmentMath.Distance(shared.Value, to.Where) > 2 * distance)
        {
            return;
        }

        double longest = LongestWalkDistances * distance;
        AddNodesBetween(result, first, from, EndSpot(from.Target, first, shared.Value), longest);
        AddIfNew(result, new Built(shared.Value, true, true));
        AddNodesBetween(result, second, EndSpot(to.Target, second, shared.Value), to, longest);
    }

    // The end two targets have in common (the one nearest to "near" if
    // they share both), or null.
    private static Position? SharedEnd(IReadOnlyList<Position> first, IReadOnlyList<Position> second, Position near)
    {
        Position[] firstEnds = { first[0], first[first.Count - 1] };
        Position[] secondEnds = { second[0], second[second.Count - 1] };
        Position? best = null;
        foreach (Position a in firstEnds)
        {
            foreach (Position b in secondEnds)
            {
                bool nearer = best == null || SegmentMath.Distance(near, a) < SegmentMath.Distance(near, best.Value);
                if (a == b && nearer)
                {
                    best = a;
                }
            }
        }

        return best;
    }

    // A spot at one end of a target (its first or last position).
    private static Spot EndSpot(int targetIndex, IReadOnlyList<Position> target, Position end)
    {
        return target[0] == end
            ? new Spot(targetIndex, 0, end, true)
            : new Spot(targetIndex, target.Count - 2, end, true);
    }

    // Step 5: a stuck position in the middle of a straight stretch of a
    // target (both neighbours stuck, all three in one straight line) is
    // removed. Nodes of the targets are always kept.
    private static List<MagnetPosition> RemoveInlineSpots(List<Built> built)
    {
        List<MagnetPosition> result = new List<MagnetPosition>();
        for (int i = 0; i < built.Count; i++)
        {
            // Compared with the last position KEPT (the one before may
            // have been removed) and the next one built.
            MagnetPosition? previousKept = result.Count > 0 ? result[result.Count - 1] : null;
            bool inline = previousKept != null && i + 1 < built.Count
                && built[i].Stuck && !built[i].Node
                && previousKept.Value.Stuck && built[i + 1].Stuck
                && OnStraightPiece(built[i].Where, previousKept.Value.Where, built[i + 1].Where);
            if (!inline)
            {
                result.Add(new MagnetPosition(built[i].Where, built[i].Stuck));
            }
        }

        return result;
    }

    // True when p lies on the straight piece from a to b (allowing for rounding).
    private static bool OnStraightPiece(Position p, Position a, Position b)
    {
        double tolerance = 1e-9 * (1 + SegmentMath.Distance(a, b));
        return SegmentMath.DistanceToSegment(p, a, b) <= tolerance;
    }

    // Adds a position unless it repeats the last one; a repeated position
    // keeps the "stuck" and "node" marks of both.
    private static void AddIfNew(List<Built> result, Built position)
    {
        if (result.Count > 0 && result[result.Count - 1].Where == position.Where)
        {
            Built last = result[result.Count - 1];
            result[result.Count - 1] = new Built(last.Where, last.Stuck || position.Stuck, last.Node || position.Node);
            return;
        }

        result.Add(position);
    }

    // The remainder of a divided by n, from 0 to n - 1 (C#'s % can be negative).
    private static int Modulo(int a, int n)
    {
        return ((a % n) + n) % n;
    }
}
