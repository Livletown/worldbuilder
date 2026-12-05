// LineAdder.cs
//
// WHAT: the algorithm behind BorderGraph.AddLine: puts a newly drawn line
// into the network of borders, in five steps.
//   1. Clean the drawn line (drop repeated positions).
//   2. Find every contact of the line with the network and with itself
//      (ContactFinder.cs) and give each contact a junction point
//      (JunctionPicker.cs). Contacts lying on existing points and borders get
//      their junctions first, so the new line snaps to the existing network
//      and not the other way round.
//   3. Cut every existing border that was met at its junctions
//      (PolylineSplitter.cs). The first piece keeps the border's ID.
//   4. Cut the new line at its junctions and add the pieces as borders,
//      except pieces that would double an existing border (DuplicateFinder.cs).
//   4b. Check the borders just put in for crossings that snapping created,
//      and put any such border through steps 2 to 4 again (CrossingChecker.cs).
//      If crossings remain after several rounds, the whole line is undone
//      (ChangeTracker.cs): a line is added completely or not at all.
//   5. Tidy up the junctions made in this call (BorderJoiner.cs).
//
// WHY THIS WAY: the classic difficulty of such code is rounding: a crossing
// computed twice can land at two positions 0.0000001 apart, and the network
// then has two junctions where there should be one, with a gap between them
// (design document section 3: "the main risk"). Here every position is
// matched to a junction with a generous tolerance (the snap distance), so two
// computations of the same place always end at the same junction. Existing
// points are never moved; the new line bends slightly to reach them.
//
// Same drawing, same network: whenever there is a choice, it is made by
// position (GeometricOrder.cs), never by the random IDs.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Geometry;

/// <summary>Adds one line to a <see cref="BorderGraph"/> (see the file header). Used once, then thrown away.</summary>
internal sealed class LineAdder
{
    // Upper limit of check-and-repeat rounds (step 4b).
    private const int MaxRepairRounds = 10;

    private readonly BorderGraph graph;
    private readonly double snapDistance;

    // Below this distance two positions are "the same" (used to drop zero-length
    // segments). A millionth of the snap distance: far below anything visible.
    private readonly double tinyDistance;

    private readonly ChangeTracker tracker;
    private readonly JunctionPicker picker;

    // Borders put into the graph by the current round of steps 2 to 4.
    private readonly List<string> putBorderIds = new List<string>();

    /// <summary>Prepares to add a line.</summary>
    /// <param name="graph">The graph to change.</param>
    /// <param name="snapDistance">The snap distance, greater than 0.</param>
    public LineAdder(BorderGraph graph, double snapDistance)
    {
        CheckSnapDistance(snapDistance);
        this.graph = graph;
        this.snapDistance = snapDistance;
        tinyDistance = snapDistance * 1e-6;
        tracker = new ChangeTracker(graph);
        picker = new JunctionPicker(graph, tracker, snapDistance);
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
            return tracker.BuildResult(refused: false);
        }

        List<string> putIn = InsertLine(line, ExtraFields.None, null);
        bool clean = RepairCrossings(putIn);
        if (!clean)
        {
            tracker.UndoAll();
            return tracker.BuildResult(refused: true);
        }

        BorderJoiner.TidyCreatedPoints(graph, tracker);
        return tracker.BuildResult(refused: false);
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

    // Steps 2 to 4 for one line. Returns the IDs of the borders it put into
    // the graph (pieces of the line and of the borders it cut).
    // "extras" and "keepId" are used when a border is put through again by
    // RepairCrossings: its first piece keeps its ID and extra fields.
    private List<string> InsertLine(List<Position> line, ExtraFields extras, string? keepId)
    {
        putBorderIds.Clear();

        // Step 2: contacts, sorted, then one junction per contact.
        List<Contact> contacts = ContactFinder.FindAll(graph, line, snapDistance);
        contacts.Sort(CompareContacts);
        picker.PrepareFor(line);

        List<LineCut> newLineCuts = new List<LineCut>();
        List<string> metBorders = new List<string>();   // in the order first met
        Dictionary<string, List<LineCut>> borderCuts = new Dictionary<string, List<LineCut>>(StringComparer.Ordinal);
        foreach (Contact contact in contacts)
        {
            string junctionId = picker.JunctionFor(contact.Where);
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
                    metBorders.Add(contact.BorderId);
                }

                borderCuts[contact.BorderId].Add(new LineCut(contact.OtherPlace, junctionId));
            }
        }

        // Steps 3 and 4.
        foreach (string borderId in metBorders)
        {
            SplitExistingBorder(borderId, borderCuts[borderId]);
        }

        AddNewPieces(line, newLineCuts, extras, keepId);
        return new List<string>(putBorderIds);
    }

    // Order of contacts: by kind (existing points, then existing borders, then
    // the line itself, then its ends), then along the new line, then by
    // position. Only contacts at the very same place are left to the IDs.
    private static int CompareContacts(Contact first, Contact second)
    {
        int result = first.Kind.CompareTo(second.Kind);
        if (result == 0)
        {
            result = first.NewPlace.CompareTo(second.NewPlace);
        }

        if (result == 0)
        {
            result = GeometricOrder.ComparePositions(first.Where, second.Where);
        }

        if (result == 0)
        {
            result = first.OtherPlace.CompareTo(second.OtherPlace);
        }

        return result != 0 ? result : string.CompareOrdinal(first.BorderId, second.BorderId);
    }

    // Step 4b: snapping can bend a piece just enough to cross a border that
    // the drawn line did not cross (see CrossingChecker.cs). Each border put
    // in by the last round is checked; a failing one is taken out and put
    // through steps 2 to 4 again. Returns false if crossings remain after the
    // last round (the caller then undoes the whole line).
    private bool RepairCrossings(List<string> putIn)
    {
        List<string> toCheck = putIn;
        for (int round = 0; round <= MaxRepairRounds; round++)
        {
            List<string> failing = new List<string>();
            foreach (string borderId in toCheck)
            {
                if (graph.HasBorder(borderId) && !failing.Contains(borderId)
                    && CrossingChecker.HasBadContact(graph, borderId, tinyDistance))
                {
                    failing.Add(borderId);
                }
            }

            if (failing.Count == 0)
            {
                return true;
            }

            if (round == MaxRepairRounds)
            {
                return false;
            }

            GeometricOrder.SortBorders(graph, failing);
            List<string> next = new List<string>();
            foreach (string borderId in failing)
            {
                if (!graph.HasBorder(borderId))
                {
                    continue;  // already cut up while repairing another one
                }

                Border border = graph.GetBorder(borderId);
                List<Position> fullLine = graph.FullLine(border);
                tracker.RememberBorder(borderId);
                graph.RemoveBorder(borderId);
                next.AddRange(InsertLine(fullLine, border.Extras, borderId));
            }

            toCheck = next;
        }

        return false;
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

        if (pieces.Count == 1 && pieces[0].StartId == border.StartPointId && pieces[0].EndId == border.EndPointId
            && BorderShapes.SamePositions(pieces[0].Inner, border.InnerLine))
        {
            return;  // Only touched at its own ends: nothing to cut.
        }

        tracker.RememberBorder(borderId);
        graph.RemoveBorder(borderId);
        string? idToKeep = borderId;
        foreach (LinePiece piece in pieces)
        {
            // A spike of an existing border can only come from snapping
            // (out to a junction and back): it is dropped. So is a piece that
            // would double another border (A to B, then B to A).
            if (PolylineSplitter.IsSpike(piece) || DuplicateFinder.DuplicatesExistingBorder(graph, piece, snapDistance))
            {
                continue;
            }

            PutPiece(piece, border.Extras, ref idToKeep);
        }
    }

    // Step 4: adds the pieces of the new line that are not doubles. A spike
    // (the user drew out and straight back) becomes a dead end to its tip.
    private void AddNewPieces(List<Position> line, List<LineCut> cuts, ExtraFields extras, string? keepId)
    {
        foreach (LinePiece cutPiece in PolylineSplitter.Split(line, cuts, graph, tinyDistance))
        {
            LinePiece piece = cutPiece;
            if (PolylineSplitter.IsSpike(piece))
            {
                string tipId = picker.JunctionFor(piece.Inner[0]);
                if (tipId == piece.StartId)
                {
                    continue;  // the tip is within the snap distance: nothing left
                }

                piece = new LinePiece(piece.StartId, tipId, new List<Position>());
            }

            if (!DuplicateFinder.DuplicatesExistingBorder(graph, piece, snapDistance))
            {
                PutPiece(piece, extras, ref keepId);
            }
        }
    }

    // Puts one piece into the graph as a border. The first piece put takes
    // the ID to keep (if any); the others get new IDs.
    private void PutPiece(LinePiece piece, ExtraFields extras, ref string? idToKeep)
    {
        string id = idToKeep ?? StableIds.NewBorderId();
        idToKeep = null;
        tracker.RememberBorder(id);
        graph.PutBorder(new Border(id, piece.StartId, piece.EndId, piece.Inner, extras));
        putBorderIds.Add(id);
    }
}
