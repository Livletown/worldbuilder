// FaceFinder.cs
//
// WHAT: finds every closed area ("face") of a border graph: the outer walk
// of each area and the walks around its holes.
//
// WHY: design document, "Draw provinces": closed regions become provinces
// automatically. This is the step that sees the closed regions.
//
// HOW (the classic "face walking" method on a planar graph, described for
// example in M. de Berg et al., "Computational Geometry: Algorithms and
// Applications", 3rd ed., chapter 2, "doubly-connected edge lists"):
//   1. Each border can be walked in two directions ("steps"); each step has
//      one area on its left. At every junction the steps leaving it are
//      sorted by direction (AngleOrder.cs).
//   2. Start from any unused step and walk: on arriving at a junction, turn
//      to the leaving step that comes just BEFORE the way back, in angle
//      order. This choice keeps the same area on the left of every step.
//      Repeat until back at the first step.
//      Every step belongs to exactly one such walk.
//   3. A border whose two steps fall in the same walk has the same area on
//      both sides: a loose line ending inside an area, or a lone line
//      joining an island to the coast. Such borders ("bridges") separate
//      nothing, so they are left out and the walks are found again.
//   4. The sign of a walk's area says if it is the outer edge of an area
//      (positive) or goes round the outside of a separate group of borders
//      (negative). Each negative walk is a hole of the smallest outer walk
//      of another group that contains it (FaceLayout.ContainerOf), or lies
//      in the endless outside of the map when none does.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Geometry;

/// <summary>Finds the closed areas of a border graph (see the file header).</summary>
internal static class FaceFinder
{
    /// <summary>Finds every walk of the graph, without bridges.</summary>
    /// <param name="graph">A clean graph (no borders crossing without a junction).</param>
    /// <returns>The walks and how they nest.</returns>
    public static FaceLayout Find(BorderGraph graph)
    {
        HashSet<string> noBridges = new HashSet<string>(StringComparer.Ordinal);
        Dictionary<BorderStep, int> walkOfStep;
        List<List<BorderStep>> walks = Walk(graph, noBridges, out walkOfStep);

        // Step 3: borders with both steps in one walk are bridges.
        HashSet<string> bridges = new HashSet<string>(StringComparer.Ordinal);
        foreach (Border border in graph.BordersInAnyOrder)
        {
            if (walkOfStep[new BorderStep(border.Id, false)] == walkOfStep[new BorderStep(border.Id, true)])
            {
                bridges.Add(border.Id);
            }
        }

        if (bridges.Count > 0)
        {
            walks = Walk(graph, bridges, out walkOfStep);
        }

        Dictionary<string, int> groupOfPoint = GroupPoints(graph, bridges);
        List<FaceCycle> cycles = new List<FaceCycle>();
        foreach (List<BorderStep> steps in walks)
        {
            FaceCycle cycle = new FaceCycle(steps, TwiceArea(graph, steps), BoxOf(graph, steps));
            Border first = graph.GetBorder(steps[0].BorderId);
            cycle.Group = groupOfPoint[first.StartPointId];
            cycles.Add(cycle);
        }

        return new FaceLayout(graph, cycles, bridges);
    }

    // Steps 1 and 2. Borders are taken in ID order so that the walks come
    // out in the same order every time for the same map.
    private static List<List<BorderStep>> Walk(BorderGraph graph, HashSet<string> left, out Dictionary<BorderStep, int> walkOfStep)
    {
        Dictionary<string, List<BorderStep>> leaving = SortedLeavingSteps(graph, left);
        walkOfStep = new Dictionary<BorderStep, int>();
        List<List<BorderStep>> walks = new List<List<BorderStep>>();
        int stepCount = 2 * graph.BorderCount;
        foreach (Border border in graph.Borders)
        {
            if (left.Contains(border.Id))
            {
                continue;
            }

            for (int direction = 0; direction < 2; direction++)
            {
                BorderStep start = new BorderStep(border.Id, direction == 1);
                if (walkOfStep.ContainsKey(start))
                {
                    continue;
                }

                List<BorderStep> walk = new List<BorderStep>();
                BorderStep current = start;
                do
                {
                    walkOfStep.Add(current, walks.Count);
                    walk.Add(current);
                    if (walk.Count > stepCount)
                    {
                        throw new InvalidOperationException("A walk round an area did not close: the graph is broken.");
                    }

                    current = NextStep(graph, leaving, current);
                }
                while (current != start);

                walks.Add(walk);
            }
        }

        return walks;
    }

    // Arriving at a junction by "step", the next step is the one leaving the
    // junction just before the way back (the same border, walked the other
    // way) in angle order.
    private static BorderStep NextStep(BorderGraph graph, Dictionary<string, List<BorderStep>> leaving, BorderStep step)
    {
        Border border = graph.GetBorder(step.BorderId);
        string arrival = step.Reversed ? border.StartPointId : border.EndPointId;
        List<BorderStep> around = leaving[arrival];
        int wayBack = around.IndexOf(new BorderStep(step.BorderId, !step.Reversed));
        return around[(wayBack - 1 + around.Count) % around.Count];
    }

    // For every point, the steps leaving it (except along left-out borders), in angle order.
    private static Dictionary<string, List<BorderStep>> SortedLeavingSteps(BorderGraph graph, HashSet<string> left)
    {
        Dictionary<string, List<BorderStep>> leaving = new Dictionary<string, List<BorderStep>>(StringComparer.Ordinal);
        foreach (MapPoint point in graph.PointsInAnyOrder)
        {
            List<BorderStep> steps = new List<BorderStep>();
            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string borderId in graph.BordersAtPointInAnyOrder(point.Id))
            {
                // A loop is listed twice at its point, but adds both of its
                // steps the first time it is met.
                if (left.Contains(borderId) || !seen.Add(borderId))
                {
                    continue;
                }

                Border border = graph.GetBorder(borderId);
                if (border.StartPointId == point.Id)
                {
                    steps.Add(new BorderStep(borderId, false));
                }

                if (border.EndPointId == point.Id)
                {
                    steps.Add(new BorderStep(borderId, true));
                }
            }

            AngleOrder.Sort(graph, steps);
            leaving.Add(point.Id, steps);
        }

        return leaving;
    }

    // Twice the signed area of a walk: the shoelace sum over every segment of
    // every step, without building the outline (faster on big maps).
    internal static double TwiceArea(BorderGraph graph, List<BorderStep> steps)
    {
        double sum = 0;
        foreach (BorderStep step in steps)
        {
            Border border = graph.GetBorder(step.BorderId);
            Position previous = graph.GetPoint(border.StartPointId).Position;
            double borderSum = 0;
            for (int i = 0; i <= border.InnerLine.Count; i++)
            {
                Position next = i < border.InnerLine.Count ? border.InnerLine[i] : graph.GetPoint(border.EndPointId).Position;
                borderSum += previous.X * next.Y - next.X * previous.Y;
                previous = next;
            }

            // Walking backwards turns each term into its exact opposite.
            sum += step.Reversed ? -borderSum : borderSum;
        }

        return sum;
    }

    // The box round all borders of a walk.
    internal static BoundingBox BoxOf(BorderGraph graph, List<BorderStep> steps)
    {
        BoundingBox box = graph.BoxOf(steps[0].BorderId);
        foreach (BorderStep step in steps)
        {
            BoundingBox other = graph.BoxOf(step.BorderId);
            box = new BoundingBox(Math.Min(box.MinX, other.MinX), Math.Min(box.MinY, other.MinY),
                Math.Max(box.MaxX, other.MaxX), Math.Max(box.MaxY, other.MaxY));
        }

        return box;
    }

    // Numbers the connected groups of points (bridges left out), by a
    // simple flood fill: start at an unnumbered point, number everything
    // reachable from it, repeat.
    private static Dictionary<string, int> GroupPoints(BorderGraph graph, HashSet<string> bridges)
    {
        Dictionary<string, int> groupOfPoint = new Dictionary<string, int>(StringComparer.Ordinal);
        int group = 0;
        foreach (MapPoint start in graph.PointsInAnyOrder)
        {
            if (groupOfPoint.ContainsKey(start.Id))
            {
                continue;
            }

            Stack<string> toVisit = new Stack<string>();
            toVisit.Push(start.Id);
            groupOfPoint.Add(start.Id, group);
            while (toVisit.Count > 0)
            {
                string pointId = toVisit.Pop();
                foreach (string borderId in graph.BordersAtPointInAnyOrder(pointId))
                {
                    if (bridges.Contains(borderId))
                    {
                        continue;
                    }

                    Border border = graph.GetBorder(borderId);
                    string other = border.StartPointId == pointId ? border.EndPointId : border.StartPointId;
                    if (groupOfPoint.TryAdd(other, group))
                    {
                        toVisit.Push(other);
                    }
                }
            }

            group++;
        }

        return groupOfPoint;
    }
}
