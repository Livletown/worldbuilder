// FrontFinder.cs
//
// WHAT: works out the front of each war (FrontLine.cs): at the last date
// before the war, at each date during it where land changed (when wanted), and
// at its end (or at the second date of the view, when the war goes on then).
//
// SEVERAL WARS of the same two states make one front, from before the first to
// after the last: two thick lines would not say which one was reached.
//
// WHY THE DATES OF THE WAR and not those of the view: between 1000 and 1204, a
// war of 1060 to 1070 has its front in 1066, not in 1204, when the peace has
// long moved the borders for other reasons.
//
// THE FRONT AT A DATE: every border between a province of one enemy and a
// province of the other. Each border is walked with the first enemy on the
// left, so that following pieces join end to start into one long line; the
// line is cut where "who came forward here" changes.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Conquests;

/// <summary>Works out fronts (see the file header).</summary>
internal sealed class FrontFinder
{
    private readonly ProvinceMap map;
    private readonly LandHistory history;
    private readonly bool withSteps;
    private readonly ArrowMaker arrows;
    private readonly Dictionary<int, List<List<string>>> provincesByState = new Dictionary<int, List<List<string>>>();

    /// <summary>Prepares the search.</summary>
    /// <param name="map">The provinces.</param>
    /// <param name="history">Who held them, from the first date to the second.</param>
    /// <param name="withSteps">True for the front at each date during a war, false for only before and after (faster).</param>
    public FrontFinder(ProvinceMap map, LandHistory history, bool withSteps)
    {
        this.withSteps = withSteps;
        this.map = map;
        this.history = history;
        arrows = new ArrowMaker(map);
    }

    /// <summary>The front of the wars between two states: from before the first one to after the last one.</summary>
    /// <param name="wars">At least one war, all between the same two states.</param>
    /// <returns>The front, or null when the enemies never touch and took nothing from each other.</returns>
    public FrontLine? OfWars(IReadOnlyList<StateRelation> wars)
    {
        double start = double.PositiveInfinity;
        double end = double.NegativeInfinity;
        foreach (StateRelation war in wars)
        {
            start = Math.Min(start, war.Span.Start ?? double.NegativeInfinity);
            end = Math.Max(end, war.Span.End ?? double.PositiveInfinity);
        }

        // The land just before the war starts, and the land once it is over:
        // a peace that gives provinces is often written at its last year.
        int first = history.LastBefore(start, false);
        int last = history.LastBefore(end, true);
        if (last <= first)
        {
            // No land changed at a date of the war itself: what it changed is then written at the next date.
            last = Math.Max(first, history.LastBefore(history.NextDateAfter(end), true));
        }

        return Between(wars[0].FirstStateId, wars[0].SecondStateId, first, last);
    }

    /// <summary>The front between two states over the whole view, war or not.</summary>
    /// <param name="firstId">One state.</param>
    /// <param name="secondId">The other one.</param>
    /// <returns>The front, or null when they never touch and took nothing from each other.</returns>
    public FrontLine? OfNeighbours(string firstId, string secondId)
    {
        return Between(firstId, secondId, 0, history.Count - 1);
    }

    private FrontLine? Between(string firstId, string secondId, int firstDate, int lastDate)
    {
        List<int> dates = DatesLookedAt(firstDate, lastDate);
        List<Dictionary<string, string>> sides = dates.ConvertAll(date => SidesAt(date, firstId, secondId));
        Dictionary<string, string> before = sides[0];
        Dictionary<string, string> after = sides[sides.Count - 1];

        // The front reached. Who came forward is counted from the first date.
        List<DirectedBorder> reached = BordersBetween(after, dates.Count > 1 ? before : null, firstId);
        HashSet<string> inLast = new HashSet<string>(StringComparer.Ordinal);
        foreach (DirectedBorder border in reached)
        {
            inLast.Add(border.Step.BorderId);
        }

        // The earlier ones, without what they share with it.
        List<FrontStep> steps = new List<FrontStep>();
        for (int i = 0; i < dates.Count - 1; i++)
        {
            if (i > 0 && HaveSameSides(sides[i], sides[i - 1]))
            {
                continue;  // other states changed at that date, not these two
            }

            List<DirectedBorder> left = BordersBetween(sides[i], null, firstId).FindAll(border => !inLast.Contains(border.Step.BorderId));
            steps.Add(new FrontStep(history.At(dates[i]).DateId, Join(left, firstId, secondId)));
        }

        steps.Add(new FrontStep(history.At(lastDate).DateId, Join(reached, firstId, secondId)));
        List<FrontArrow> moves = arrows.Between(before, after, firstId, secondId);
        bool isEmpty = moves.Count == 0 && steps.TrueForAll(step => step.Pieces.Count == 0);
        return isEmpty ? null : new FrontLine(firstId, secondId, steps, moves);
    }

    // The places of the dates in the history: both ends, and those between when they are wanted.
    private List<int> DatesLookedAt(int firstDate, int lastDate)
    {
        List<int> dates = new List<int> { firstDate };
        for (int i = firstDate + 1; i <= lastDate; i++)
        {
            if (withSteps || i == lastDate)
            {
                dates.Add(i);
            }
        }

        return dates;
    }

    // The provinces of the two enemies at a date, each with the one it obeys.
    private Dictionary<string, string> SidesAt(int place, string firstId, string secondId)
    {
        Dictionary<string, string> sides = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (List<string> provinceIds in ProvincesByStateAt(place))
        {
            // All these provinces have the same state, so the same side.
            string? side = WarList.SideOf(history.At(place).ChainOf(provinceIds[0]), firstId, secondId);
            if (side != null)
            {
                foreach (string provinceId in provinceIds)
                {
                    sides.Add(provinceId, side);
                }
            }
        }

        return sides;
    }

    // The provinces of a date, one list per state. Read once for all the wars: this is what takes time.
    private List<List<string>> ProvincesByStateAt(int place)
    {
        if (!provincesByState.TryGetValue(place, out List<List<string>>? lists))
        {
            lists = new List<List<string>>();
            Dictionary<string, List<string>> listOf = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (Province province in map.Provinces)
            {
                string? own = history.At(place).OwnStateOf(province.Id);
                if (own == null)
                {
                    continue;
                }

                if (!listOf.TryGetValue(own, out List<string>? list))
                {
                    list = new List<string>();
                    listOf.Add(own, list);
                    lists.Add(list);
                }

                list.Add(province.Id);
            }

            provincesByState.Add(place, lists);
        }

        return lists;
    }

    private static bool HaveSameSides(Dictionary<string, string> one, Dictionary<string, string> other)
    {
        if (one.Count != other.Count)
        {
            return false;
        }

        foreach (KeyValuePair<string, string> entry in one)
        {
            if (other.GetValueOrDefault(entry.Key) != entry.Value)
            {
                return false;
            }
        }

        return true;
    }

    // One border of a front, walked with the first enemy on its left.
    private sealed record DirectedBorder(BorderStep Step, string StartPointId, string EndPointId, string? AdvancedId);

    private List<DirectedBorder> BordersBetween(Dictionary<string, string> sides, Dictionary<string, string>? earlier, string firstId)
    {
        List<DirectedBorder> found = new List<DirectedBorder>();
        foreach (Province province in map.Provinces)
        {
            if (sides.GetValueOrDefault(province.Id) != firstId)
            {
                continue;
            }

            foreach (ProvinceRing ring in province.Rings)
            {
                foreach (BorderStep step in ring.Steps)
                {
                    // A ring keeps its province on the left; the other side of the border is on the left of the way back.
                    string? neighbour = map.ProvinceOnLeftOf(new BorderStep(step.BorderId, !step.Reversed));
                    string? side = neighbour == null ? null : sides.GetValueOrDefault(neighbour);
                    if (side == null || side == firstId)
                    {
                        continue;
                    }

                    Border border = map.GetBorder(step.BorderId);
                    string start = step.Reversed ? border.EndPointId : border.StartPointId;
                    string end = step.Reversed ? border.StartPointId : border.EndPointId;
                    found.Add(new DirectedBorder(step, start, end, WhoAdvanced(earlier, province.Id, firstId, neighbour!, side)));
                }
            }
        }

        return found;
    }

    // Whoever holds one side of this border, and took it from the other enemy, came forward to it.
    private static string? WhoAdvanced(Dictionary<string, string>? earlier, string provinceId, string firstId, string neighbourId, string secondId)
    {
        if (earlier == null)
        {
            return null;
        }

        bool firstIsNew = earlier.GetValueOrDefault(provinceId) == secondId;
        bool secondIsNew = earlier.GetValueOrDefault(neighbourId) == firstId;
        if (firstIsNew == secondIsNew)
        {
            return null;  // nobody took this from the other, or both did: no side can be called the attacker
        }

        return firstIsNew ? firstId : secondId;
    }

    // Joins borders that follow each other, with the same attacker, into long lines.
    private List<FrontPiece> Join(List<DirectedBorder> borders, string firstId, string secondId)
    {
        List<FrontPiece> pieces = new List<FrontPiece>();
        List<DirectedBorder> left = new List<DirectedBorder>(borders);
        while (left.Count > 0)
        {
            List<DirectedBorder> chain = new List<DirectedBorder> { left[0] };
            left.RemoveAt(0);
            string? attacker = chain[0].AdvancedId;
            bool grew = true;
            while (grew)
            {
                grew = false;
                int next = left.FindIndex(border => border.StartPointId == chain[chain.Count - 1].EndPointId && border.AdvancedId == attacker);
                if (next >= 0)
                {
                    chain.Add(left[next]);
                    left.RemoveAt(next);
                    grew = true;
                }

                int before = left.FindIndex(border => border.EndPointId == chain[0].StartPointId && border.AdvancedId == attacker);
                if (before >= 0)
                {
                    chain.Insert(0, left[before]);
                    left.RemoveAt(before);
                    grew = true;
                }
            }

            pieces.Add(new FrontPiece(LineOf(chain), firstId, secondId, attacker));
        }

        return pieces;
    }

    private List<Position> LineOf(List<DirectedBorder> chain)
    {
        List<Position> line = new List<Position>();
        foreach (DirectedBorder border in chain)
        {
            List<Position> part = map.FullLine(map.GetBorder(border.Step.BorderId));
            if (border.Step.Reversed)
            {
                part.Reverse();
            }

            // The first position repeats the last one of the border before.
            line.AddRange(line.Count == 0 ? part : part.GetRange(1, part.Count - 1));
        }

        return line;
    }
}
