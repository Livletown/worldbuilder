// LineAdder.cs
//
// WHAT: the algorithm behind BorderGraph.AddLine: puts a newly drawn line
// into the network of borders, in five steps.
//   1. Clean the drawn line (drop repeated positions).
//   2. Find every contact of the line with the network and with itself
//      (ContactFinder.cs) and give each contact a junction point. A contact
//      closer than the snap distance to an existing point, or to a junction
//      made earlier in this same call, reuses that point ("snapping").
//      Contacts lying on existing points and borders get their junctions
//      first, so that the new line snaps to the existing network and not
//      the other way round.
//   3. Cut every existing border that was met at its junctions
//      (PolylineSplitter.cs). The first piece keeps the border's ID. A piece
//      that would double another border is dropped (see step 4).
//   4. Cut the new line at its junctions and add the pieces as borders,
//      except pieces that run along an existing border between the same two
//      junctions: those would be doubles of a border already there.
//   4b. Check the borders just put in for crossings that snapping created,
//      and put any such border through steps 2 to 4 again (CrossingChecker.cs).
//   5. Tidy up the junctions made in this call: remove those no border uses,
//      and join back the two borders at a junction that only they use (it
//      was only needed for a piece that turned out to be a double).
//
// WHY THIS WAY: the classic difficulty of such code is rounding: a crossing
// computed twice can land at two positions 0.0000001 apart, and the network
// then has two junctions where there should be one, with a gap between them
// (design document section 3: "the main risk"). Here every position is
// matched to a junction with a generous tolerance (the snap distance), so two
// computations of the same place always end at the same junction. Existing
// points are never moved; the new line bends slightly to reach them.
//
// Known limits (written down in docs/steps/step-02a.md): a line leaving a
// junction at a very narrow angle to an existing border follows that border
// for a short stretch (under about two snap distances); snapping can bend a
// border by up to the snap distance, which in a very crowded spot could make
// it touch another one. Step 2b adds checks for such cases.

using System;
using System.Collections.Generic;

namespace FantasyMap.Model.Geometry;

/// <summary>Adds one line to a <see cref="BorderGraph"/> (see the file header). Used once, then thrown away.</summary>
internal sealed class LineAdder
{
    private readonly BorderGraph graph;
    private readonly double snapDistance;

    // Below this distance two positions are "the same" (used to drop zero-length
    // segments). A millionth of the snap distance: far below anything visible.
    private readonly double tinyDistance;

    // Points that a contact may snap to: existing points near the line, plus
    // every junction made during this call.
    private readonly List<MapPoint> snapCandidates = new List<MapPoint>();
    private readonly List<string> createdPointIds = new List<string>();

    // For every border touched by this call: how it was before (null if it is new).
    private readonly Dictionary<string, Border?> bordersBefore = new Dictionary<string, Border?>(StringComparer.Ordinal);

    // Borders put into the graph by the current InsertLine round.
    private readonly List<string> putBorderIds = new List<string>();

    // Upper limit of check-and-repeat rounds (step 4b).
    private const int MaxRepairRounds = 10;

    /// <summary>Prepares to add a line.</summary>
    /// <param name="graph">The graph to change.</param>
    /// <param name="snapDistance">The snap distance, greater than 0.</param>
    public LineAdder(BorderGraph graph, double snapDistance)
    {
        CheckSnapDistance(snapDistance);
        this.graph = graph;
        this.snapDistance = snapDistance;
        tinyDistance = snapDistance * 1e-6;
    }

    /// <summary>Throws when a snap distance is not a finite number above 0.</summary>
    /// <param name="snapDistance">The value to check.</param>
    internal static void CheckSnapDistance(double snapDistance)
    {
        if (!double.IsFinite(snapDistance) || snapDistance <= 0)
        {
            throw new ArgumentException($"The snap distance must be a number above 0, not {snapDistance}.", nameof(snapDistance));
        }
    }

    /// <summary>Adds the line (steps 1 to 5 of the file header).</summary>
    /// <param name="drawn">The drawn positions.</param>
    /// <returns>What changed.</returns>
    public AddLineResult Add(IReadOnlyList<Position> drawn)
    {
        List<Position> line = Clean(drawn);
        if (line.Count < 2)
        {
            // All positions were on top of each other: a click, not a line.
            return BuildResult();
        }

        List<string> touched = InsertLine(line, ExtraFields.None, null);
        RepairCrossings(touched);
        BorderJoiner.TidyCreatedPoints(graph, createdPointIds, RememberBorder, WasThereBefore);
        return BuildResult();
    }

    // Steps 2 to 4 for one line. Returns the IDs of the borders it put into
    // the graph (pieces of the line and of the borders it cut).
    // "extras" and "keepId" are used when a border is put through again by
    // RepairCrossings: its first piece keeps its ID and extra fields.
    private List<string> InsertLine(List<Position> line, ExtraFields extras, string? keepId)
    {
        putBorderIds.Clear();

        // Step 2: contacts, then one junction per contact, in a fixed order so
        // that the same drawing always gives the same network.
        List<Contact> contacts = ContactFinder.FindAll(graph, line, snapDistance);
        contacts.Sort(CompareContacts);
        CollectSnapCandidates(line);

        List<LineCut> newLineCuts = new List<LineCut>();
        SortedDictionary<string, List<LineCut>> borderCuts = new SortedDictionary<string, List<LineCut>>(StringComparer.Ordinal);
        foreach (Contact contact in contacts)
        {
            string junctionId = JunctionFor(contact.Where);
            newLineCuts.Add(new LineCut(contact.NewPlace, junctionId));
            if (contact.Kind == ContactKind.OnItself)
            {
                newLineCuts.Add(new LineCut(contact.OtherPlace, junctionId));
            }

            if (contact.BorderId != null)
            {
                if (!borderCuts.ContainsKey(contact.BorderId))
                {
                    borderCuts.Add(contact.BorderId, new List<LineCut>());
                }

                borderCuts[contact.BorderId].Add(new LineCut(contact.OtherPlace, junctionId));
            }
        }

        // Steps 3 and 4.
        foreach (KeyValuePair<string, List<LineCut>> entry in borderCuts)
        {
            SplitExistingBorder(entry.Key, entry.Value);
        }

        AddNewPieces(line, newLineCuts, extras, keepId);
        return new List<string>(putBorderIds);
    }

    // Step 4b: snapping can bend a piece just enough to cross a border that
    // the drawn line did not cross (see CrossingChecker.cs). Each border put
    // in by the last round is checked; a failing one is taken out and put
    // through steps 2 to 4 again. A few rounds always sufficed in the tests;
    // the limit only guarantees that the loop ends.
    private void RepairCrossings(List<string> touched)
    {
        List<string> toCheck = touched;
        for (int round = 0; round < MaxRepairRounds && toCheck.Count > 0; round++)
        {
            toCheck.Sort(string.CompareOrdinal);
            List<string> next = new List<string>();
            foreach (string borderId in toCheck)
            {
                if (!graph.HasBorder(borderId) || !CrossingChecker.HasBadContact(graph, borderId, tinyDistance))
                {
                    continue;
                }

                Border border = graph.GetBorder(borderId);
                List<Position> fullLine = graph.FullLine(border);
                RememberBorder(borderId);
                graph.RemoveBorder(borderId);
                next.AddRange(InsertLine(fullLine, border.Extras, borderId));
            }

            toCheck = next;
        }
    }

    // Step 1: checks the drawn positions and drops any that repeat the previous one.
    private List<Position> Clean(IReadOnlyList<Position> drawn)
    {
        ArgumentNullException.ThrowIfNull(drawn);
        if (drawn.Count < 2)
        {
            throw new ArgumentException("A line needs at least 2 positions.", nameof(drawn));
        }

        List<Position> line = new List<Position>();
        foreach (Position p in drawn)
        {
            if (!double.IsFinite(p.X) || !double.IsFinite(p.Y))
            {
                throw new ArgumentException($"Position {p} is not a finite number.", nameof(drawn));
            }

            if (line.Count == 0 || SegmentMath.Distance(line[line.Count - 1], p) > tinyDistance)
            {
                line.Add(p);
            }
        }

        return line;
    }

    // Order of contacts: by kind (existing points, then existing borders, then
    // the line itself, then its ends), then along the new line, then by
    // border ID, then along that border.
    private static int CompareContacts(Contact first, Contact second)
    {
        int result = first.Kind.CompareTo(second.Kind);
        if (result == 0)
        {
            result = first.NewPlace.CompareTo(second.NewPlace);
        }

        if (result == 0)
        {
            result = string.CompareOrdinal(first.BorderId, second.BorderId);
        }

        if (result == 0)
        {
            result = first.OtherPlace.CompareTo(second.OtherPlace);
        }

        return result;
    }

    // The existing points a contact could snap to. A contact lies at most one
    // snap distance from the line, and its junction at most one more.
    private void CollectSnapCandidates(List<Position> line)
    {
        snapCandidates.Clear();
        BoundingBox area = BoundingBox.Around(line).Grow(2 * snapDistance);
        foreach (MapPoint point in graph.Points)
        {
            if (area.Contains(point.Position))
            {
                snapCandidates.Add(point);
            }
        }
    }

    // The junction for a contact: the nearest candidate point within the snap
    // distance (ties go to the smaller ID), or else a new point right there.
    private string JunctionFor(Position where)
    {
        MapPoint? best = null;
        double bestDistance = double.MaxValue;
        foreach (MapPoint candidate in snapCandidates)
        {
            double distance = SegmentMath.Distance(where, candidate.Position);
            bool nearer = distance < bestDistance
                || (distance == bestDistance && best != null && string.CompareOrdinal(candidate.Id, best.Id) < 0);
            if (distance <= snapDistance && nearer)
            {
                best = candidate;
                bestDistance = distance;
            }
        }

        if (best != null)
        {
            return best.Id;
        }

        MapPoint created = new MapPoint(StableIds.NewPointId(), where);
        graph.AddPoint(created);
        snapCandidates.Add(created);
        createdPointIds.Add(created.Id);
        return created.Id;
    }

    // Step 3: cuts one existing border at its junctions. The first piece keeps
    // the border's ID (so most references to it stay valid); every piece keeps
    // the border's extra fields, so no data from a newer app version is lost.
    private void SplitExistingBorder(string borderId, List<LineCut> cuts)
    {
        Border border = graph.GetBorder(borderId);
        List<Position> fullLine = graph.FullLine(border);
        List<LineCut> allCuts = new List<LineCut>(cuts);
        allCuts.Add(new LineCut(0, border.StartPointId));
        allCuts.Add(new LineCut(fullLine.Count - 1, border.EndPointId));
        List<LinePiece> pieces = PolylineSplitter.Split(fullLine, allCuts, graph, tinyDistance);

        if (pieces.Count == 1 && IsSameBorder(pieces[0], border))
        {
            return;  // Only touched at its own ends: nothing to cut.
        }

        RememberBorder(borderId);
        graph.RemoveBorder(borderId);
        bool idUsed = false;
        foreach (LinePiece piece in pieces)
        {
            // Snapping can send a border to a junction and back again (A to B,
            // then B to A): the second trip would be a double of the first.
            if (DuplicateFinder.DuplicatesExistingBorder(graph, piece, snapDistance))
            {
                continue;
            }

            string id = idUsed ? StableIds.NewBorderId() : borderId;
            idUsed = true;
            RememberBorder(id);
            graph.PutBorder(new Border(id, piece.StartId, piece.EndId, piece.Inner, border.Extras));
            putBorderIds.Add(id);
        }
    }

    private static bool IsSameBorder(LinePiece piece, Border border)
    {
        return piece.StartId == border.StartPointId && piece.EndId == border.EndPointId
            && BorderShapes.SamePositions(piece.Inner, border.InnerLine);
    }

    // Step 4: adds the pieces of the new line that are not doubles.
    private void AddNewPieces(List<Position> line, List<LineCut> cuts, ExtraFields extras, string? keepId)
    {
        foreach (LinePiece piece in PolylineSplitter.Split(line, cuts, graph, tinyDistance))
        {
            if (DuplicateFinder.DuplicatesExistingBorder(graph, piece, snapDistance))
            {
                continue;
            }

            string id = keepId ?? StableIds.NewBorderId();
            keepId = null;
            RememberBorder(id);
            graph.PutBorder(new Border(id, piece.StartId, piece.EndId, piece.Inner, extras));
            putBorderIds.Add(id);
        }
    }

    // Must be called BEFORE a border is changed, removed or created.
    private void RememberBorder(string borderId)
    {
        if (!bordersBefore.ContainsKey(borderId))
        {
            bordersBefore.Add(borderId, graph.HasBorder(borderId) ? graph.GetBorder(borderId) : null);
        }
    }

    // True if the border existed before this call (touched or not).
    private bool WasThereBefore(string borderId)
    {
        return !bordersBefore.TryGetValue(borderId, out Border? before) || before != null;
    }

    private AddLineResult BuildResult()
    {
        List<string> added = new List<string>();
        List<string> changed = new List<string>();
        List<string> removed = new List<string>();
        foreach (KeyValuePair<string, Border?> entry in bordersBefore)
        {
            bool existsNow = graph.HasBorder(entry.Key);
            if (entry.Value == null && existsNow)
            {
                added.Add(entry.Key);
            }
            else if (entry.Value != null && !existsNow)
            {
                removed.Add(entry.Key);
            }
            else if (entry.Value != null && !BorderShapes.HaveSameShape(entry.Value, graph.GetBorder(entry.Key)))
            {
                changed.Add(entry.Key);
            }
        }

        List<string> addedPoints = createdPointIds.FindAll(graph.HasPoint);
        return new AddLineResult(added, changed, removed, addedPoints);
    }
}
