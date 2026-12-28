// LineWalker.cs
//
// WHAT: makes a line of heads from one date to another: how long each head
// stays, their family, and who follows them.
//
// WHEN NOBODY IS LEFT before the last day (everyone in line is dead, or the law
// asks for a stranger each time), a new person is made by the same rules as "Next
// holder" (NextHolder.Invent, subset 1.10).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.MainLines;

/// <summary>Goes from head to head (see the file header).</summary>
internal static class LineWalker
{
    /// <summary>Makes the line asked for; the people are added to the world.</summary>
    /// <param name="world">The people.</param>
    /// <param name="order">What to make.</param>
    /// <returns>One span for each head, in the order of time.</returns>
    public static List<LineSpan> Walk(LineWorld world, WalkOrder order)
    {
        List<LineSpan> spans = new List<LineSpan>();
        string headId = order.HeadId;
        double from = order.From;
        while (true)
        {
            world.Stop.ThrowIfCancellationRequested();
            LineSpan span = OneHead(world, headId, from, order);
            spans.Add(span);
            if (span.Until >= order.Until)
            {
                return spans;
            }

            Character? next = LineHeirs.Heir(world, headId, span.Until, order);
            headId = next?.Id ?? Invented(world, headId, span.Until, order);
            from = span.Until;
        }
    }

    /// <summary>A new person who takes the place of a head whose family has nobody left.</summary>
    /// <param name="world">The people.</param>
    /// <param name="beforeId">The head before.</param>
    /// <param name="at">When.</param>
    /// <param name="order">The walk.</param>
    /// <returns>The new person's ID.</returns>
    public static string Invented(LineWorld world, string beforeId, double at, WalkOrder order)
    {
        // Long after the last head, no child of theirs can be of a usual age: someone of the same dynasty then.
        // The same when the user wants no children for them.
        LineageSettings numbers = world.Settings.Numbers;
        double lastAlive = world.Person(beforeId).Death.Number ?? (world.BirthOf(beforeId) + numbers.LifespanMax);
        bool childless = beforeId == world.StaysChildless && world.Settings.Law.Rule != SuccessionRule.Stranger;
        if (at - lastAlive > numbers.LifespanMin || childless)
        {
            return Newcomers.Stranger(world, Math.Floor(at) - (world.Settings.GrownUpAge - numbers.MarriageAgeMin), at, world.Person(beforeId).LineageId, beforeId);
        }

        // Old enough to take the place at once, whatever the law says.
        SuccessionLaw law = world.Settings.Law with { YoungestAge = world.Settings.GrownUpAge };
        NewPeople people = new NewPeople(world.Settings.Numbers, world.Settings.Names, world.Settings.PickedList);
        (Character person, string problem) = NextHolder.Invent(world.Book, new Vacancy(order.OfficeId, world.Person(beforeId), at), law, people, world.Random);
        if (world.Settings.Spouses.ChildrenStayWithHeads && (person.FatherId == beforeId || person.MotherId == beforeId))
        {
            person = person with { LineageId = world.Person(beforeId).LineageId };  // as in HeadFamily.cs
        }

        world.Add(new[] { person });
        world.AddNote(problem.Length == 0 ? "" : "Some people have no name: " + problem);
        if (law.Rule != SuccessionRule.Stranger)
        {
            world.AddFault(5);
        }

        return person.Id;
    }

    private static LineSpan OneHead(LineWorld world, string headId, double from, WalkOrder order)
    {
        world.BecomesHead(headId);
        world.TakesTheirTurn(headId);
        double end = HeadLife.EndOf(world, headId, from, order);
        bool isLast = end >= order.Until;
        LineAim aim = isLast ? order.Aim : LineAim.GrownUpHeir;
        if (world.Settings.Law.Rule == SuccessionRule.Stranger && aim is LineAim.GrownUpHeir or LineAim.NobodyLeft)
        {
            aim = LineAim.Anything;  // no family matters: the next one always comes from elsewhere
        }

        if (aim == LineAim.HeadGoesOn)
        {
            // Their family is made where they go on.
            return new LineSpan(headId, from, end, false);
        }

        // The reign comes before the family: a dynasty whose children follow the parent of higher rank looks at it.
        bool dies = world.Person(headId).Death.Number == end;
        if (order.HoldOffice)
        {
            // Nobody types the end of a reign that ends with a death (Holding.cs).
            bool open = dies || (isLast && order.KeepsOffice);
            world.Add(new Holding(StableIds.NewHoldingId(), headId, order.OfficeId) { Start = from, End = open ? null : end });
        }

        if (world.Settles(headId))
        {
            bool mayHaveChildren = headId != world.StaysChildless && !HeirMaking.LeavesOnlySmallChildren(world, headId, end) && (aim != LineAim.NobodyLeft || world.Random.Chance(50));
            new HeadFamily(world, headId).Make(HeirMaking.YearsFor(world, end, aim, order), mayHaveChildren);
        }

        HeirMaking.Reach(world, headId, end, aim, order);
        if (end - from < Math.Max(1, world.Settings.FewYears / 2))
        {
            world.AddFault(1);
        }

        return new LineSpan(headId, from, end, dies);
    }
}
