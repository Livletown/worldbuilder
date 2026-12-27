// TinyProvinceMerge.cs
//
// WHAT: decides, for each tiny province, which neighbour it joins, and gives
// the list of borders to erase so that all of them join at once. Used by
// MergeTinyProvincesCommand.cs. It only reads the map.
//
// WHICH NEIGHBOUR, in this order:
//   1. one on the SAME SIDE of the rivers: a neighbour reached through a
//      border that no river runs along. A river drawn a little beside a
//      border leaves a sliver between the two: erasing the old border, not
//      the river's, makes the river the border, which is what was wanted;
//   2. one that is not tiny itself, so that slivers disappear into real
//      provinces instead of gathering into a new sliver;
//   3. the one with the longest shared border.
// If only tiny neighbours can be reached, they join, and the joined piece
// looks for a neighbour again. A province with no neighbour (an island) stays.
//
// WHY ALL AT ONCE: every merge finds the areas of the whole map again (about
// 0.1 s for 5,000 provinces). One merge after the other would take 10 s for
// 100 slivers; erasing all the borders in one go takes one search.
//
// HOW: "groups" of provinces that will become one. Each tiny province starts
// alone in its group. leaderOf follows the joins ("union-find", as in
// BorderEraser.cs in 1.1). A group that joins a province that is not tiny is
// "settled": that province becomes its leader, and it looks no further. So a
// group never holds two provinces that are not tiny.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.MapDocument;

/// <summary>Chooses the neighbours that tiny provinces join (see the file header).</summary>
internal sealed class TinyProvinceMerge
{
    private readonly ProvinceMap map;
    private readonly HashSet<string> tiny;

    // The rivers that may run along borders: their lines, and what counts as "on" them.
    private readonly List<(IReadOnlyList<Position> Line, double Tolerance)> riverLines = new List<(IReadOnlyList<Position>, double)>();
    private readonly Dictionary<string, double> lengths = new Dictionary<string, double>(StringComparer.Ordinal);
    private readonly Dictionary<string, bool> followsRiver = new Dictionary<string, bool>(StringComparer.Ordinal);

    // For each joined province the one it was joined to; a leader has no entry.
    private readonly Dictionary<string, string> leaderOf = new Dictionary<string, string>(StringComparer.Ordinal);

    // The borders round each group that is not settled, by the group's leader,
    // each with the province on the other side. Those that have come to lie
    // inside the group are taken out in BestNeighbour, so that a large group
    // of tiny provinces does not look at all its borders again at every join.
    private readonly Dictionary<string, List<(string BorderId, string Other)>> bordersRound
        = new Dictionary<string, List<(string BorderId, string Other)>>(StringComparer.Ordinal);

    /// <summary>Works out the joins.</summary>
    /// <param name="map">The map (not changed).</param>
    /// <param name="features">The rivers.</param>
    /// <param name="tinyIds">The provinces to merge, all existing, smallest first.</param>
    public TinyProvinceMerge(ProvinceMap map, MapFeatures features, IReadOnlyList<string> tinyIds)
    {
        this.map = map;
        tiny = new HashSet<string>(tinyIds, StringComparer.Ordinal);
        foreach (River river in features.Rivers)
        {
            // A water channel has water in its middle, never a border.
            if (river.Effects.Shaping != RiverShaping.Channel)
            {
                riverLines.Add((river.Line, RiverShaper.SplitTolerance(river.Line)));
            }
        }

        foreach (string id in tinyIds)
        {
            bordersRound[id] = BordersOf(id);
            if (bordersRound[id].Count == 0)
            {
                AloneCount++;
            }
        }

        foreach (string id in tinyIds)
        {
            JoinUntilSettled(id);
        }

        foreach (string id in tinyIds)
        {
            AddInnerBorders(id);
        }
    }

    /// <summary>The borders to erase: those inside the groups.</summary>
    public List<string> BordersToErase { get; } = new List<string>();

    /// <summary>How many of the tiny provinces touch no other province: they stay.</summary>
    public int AloneCount { get; private set; }

    // Joins the group of a tiny province to neighbours until it holds a
    // province that is not tiny, or has no neighbour left. Each turn joins
    // two groups, so there are at most as many turns as provinces.
    private void JoinUntilSettled(string id)
    {
        while (!IsSettled(LeaderOf(id)))
        {
            string? neighbour = BestNeighbour(LeaderOf(id));
            if (neighbour == null)
            {
                return;
            }

            Join(LeaderOf(id), neighbour);
        }
    }

    // The leader of the best group beside an unsettled group (see the file header), or null.
    private string? BestNeighbour(string leader)
    {
        Dictionary<string, SharedBorder> shared = new Dictionary<string, SharedBorder>(StringComparer.Ordinal);
        List<(string BorderId, string Other)> borders = bordersRound[leader];
        borders.RemoveAll(border => LeaderOf(border.Other) == leader);
        foreach ((string borderId, string other) in borders)
        {
            string otherLeader = LeaderOf(other);
            double length = LengthOf(borderId);
            double dryLength = FollowsRiver(borderId) ? 0 : length;
            SharedBorder before = shared.GetValueOrDefault(otherLeader);
            shared[otherLeader] = new SharedBorder(before.Length + length, before.DryLength + dryLength);
        }

        string? best = null;
        foreach (KeyValuePair<string, SharedBorder> entry in shared)
        {
            if (best == null || IsBetter(entry.Key, entry.Value, best, shared[best]))
            {
                best = entry.Key;
            }
        }

        return best;
    }

    private bool IsBetter(string id, SharedBorder border, string otherId, SharedBorder otherBorder)
    {
        bool sameSide = border.DryLength > 0;
        bool otherSameSide = otherBorder.DryLength > 0;
        if (sameSide != otherSameSide)
        {
            return sameSide;
        }

        bool real = IsSettled(id);
        bool otherReal = IsSettled(otherId);
        if (real != otherReal)
        {
            return real;
        }

        double length = sameSide ? border.DryLength : border.Length;
        double otherLength = sameSide ? otherBorder.DryLength : otherBorder.Length;
        return length != otherLength ? length > otherLength : string.CompareOrdinal(id, otherId) < 0;
    }

    // True when a group's leader is a province that is not tiny.
    private bool IsSettled(string leader)
    {
        return !tiny.Contains(leader);
    }

    private void Join(string leader, string otherLeader)
    {
        leaderOf[leader] = otherLeader;
        if (!IsSettled(otherLeader))
        {
            bordersRound[otherLeader].AddRange(bordersRound[leader]);
        }

        bordersRound.Remove(leader);
    }

    private string LeaderOf(string id)
    {
        string current = id;
        while (leaderOf.TryGetValue(current, out string? next))
        {
            current = next;
        }

        if (current != id)
        {
            leaderOf[id] = current;  // a shortcut: the next question about this province is answered at once
        }

        return current;
    }

    // Adds the borders between a tiny province and the rest of its group.
    private void AddInnerBorders(string id)
    {
        string leader = LeaderOf(id);
        foreach ((string borderId, string other) in BordersOf(id))
        {
            // Between two tiny provinces the border is seen from both: added once, from the smaller ID.
            bool seenTwice = tiny.Contains(other) && string.CompareOrdinal(other, id) < 0;
            if (LeaderOf(other) == leader && !seenTwice)
            {
                BordersToErase.Add(borderId);
            }
        }
    }

    // The borders of a province that have ANOTHER province on the other side, with that province.
    private List<(string BorderId, string Other)> BordersOf(string provinceId)
    {
        List<(string BorderId, string Other)> found = new List<(string, string)>();
        foreach (ProvinceRing ring in map.GetProvince(provinceId).Rings)
        {
            foreach (BorderStep step in ring.Steps)
            {
                string? left = map.ProvinceOnLeftOf(step);
                string? right = map.ProvinceOnLeftOf(new BorderStep(step.BorderId, !step.Reversed));
                string? other = left == provinceId ? right : left;
                if (other != null && other != provinceId)
                {
                    found.Add((step.BorderId, other));
                }
            }
        }

        return found;
    }

    // The length of a border (remembered, like FollowsRiver below).
    private double LengthOf(string borderId)
    {
        if (lengths.TryGetValue(borderId, out double known))
        {
            return known;
        }

        List<Position> line = map.FullLine(map.GetBorder(borderId));
        double length = 0;
        for (int i = 0; i + 1 < line.Count; i++)
        {
            length += SegmentMath.Distance(line[i], line[i + 1]);
        }

        lengths[borderId] = length;
        return length;
    }

    // True when a river runs exactly along the border (remembered: a border is asked about several times).
    private bool FollowsRiver(string borderId)
    {
        if (followsRiver.TryGetValue(borderId, out bool known))
        {
            return known;
        }

        List<Position> line = map.FullLine(map.GetBorder(borderId));
        bool follows = false;
        foreach ((IReadOnlyList<Position> riverLine, double tolerance) in riverLines)
        {
            follows = follows || RiverShaper.LiesAlong(line, riverLine, tolerance);
        }

        followsRiver[borderId] = follows;
        return follows;
    }

    // The border shared with one neighbour: its whole length, and the length no river runs along.
    private readonly record struct SharedBorder(double Length, double DryLength);
}
