// HeirMaking.cs
//
// WHAT: once a head has a family, makes the aim of the last day true: the
// right person must be first in line (LineAim, WalkOrder.cs).
//
// HOW: when the line asked from "Next holder" does not begin with the right
// person, a fitting child is added to the family; then whoever stands before them
// dies young, one after the other, until they are first. Only people made in this
// run who were never a head can die young. When that is not enough (someone of the
// map stands in line), a fault is counted, and the generator may try again.
//
// EARLIER SUCCESSIONS STAY TRUE: whoever dies young was not first in line before
// (they would have become the head), so nothing changes in the reigns already made.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Model.MainLines;

/// <summary>Sees to it that the right person inherits (see the file header).</summary>
internal static class HeirMaking
{
    /// <summary>The fault of an aim that could not be reached.</summary>
    public const int Missed = 100;

    /// <summary>When a needed child of the head should be born, or null when none is needed.</summary>
    /// <param name="world">The people.</param>
    /// <param name="end">When the head stops.</param>
    /// <param name="aim">What must be true then.</param>
    /// <param name="order">The walk.</param>
    /// <returns>The years.</returns>
    public static BirthYears? YearsFor(LineWorld world, double end, LineAim aim, WalkOrder order)
    {
        switch (aim)
        {
            case LineAim.ChildHeir:
                return new BirthYears(end - order.HeirAge, end - order.HeirAge);
            case LineAim.GrownUpHeir:
            case LineAim.HeirOfOtherSex:
                return new BirthYears(double.NegativeInfinity, LastBirthOfHeir(world, end, order));
            default:
                return null;
        }
    }

    /// <summary>Makes the aim true on the day the head stops.</summary>
    /// <param name="world">The people.</param>
    /// <param name="headId">The head, whose family is made.</param>
    /// <param name="end">When they stop.</param>
    /// <param name="aim">What must be true.</param>
    /// <param name="order">The walk.</param>
    public static void Reach(LineWorld world, string headId, double end, LineAim aim, WalkOrder order)
    {
        switch (aim)
        {
            case LineAim.GrownUpHeir:
                ReachGrownUp(world, headId, end, order);
                break;
            case LineAim.ChildHeir:
                ReachFirst(world, headId, end, ChildHeir(world, headId, end, order), order);
                break;
            case LineAim.HeirOfOtherSex:
                ReachOtherSex(world, headId, end, order);
                break;
            case LineAim.NobodyLeft:
                while (RemoveFrom(world, LineHeirs.InLine(world, headId, end, order), end))
                {
                }

                if (LineHeirs.InLine(world, headId, end, order).Count > 0)
                {
                    world.AddFault(Missed);
                }

                break;
            default:
                break;
        }
    }

    // The calm case: a grown-up of the preferred sex, who has some years to live.
    private static void ReachGrownUp(LineWorld world, string headId, double end, WalkOrder order)
    {
        bool needsChild = NeedsOwnChild(world, headId);
        if (HasGrownUpFirst(world, headId, end, order) && (!needsChild || HasChildFirst(world, headId, end, order)))
        {
            return;
        }

        double last = LastBirthOfHeir(world, end, order);
        HeadFamily family = new HeadFamily(world, headId);
        BirthYears anyYear = new BirthYears(double.NegativeInfinity, end - world.Settings.GrownUpAge);
        Character? child = headId == world.StaysChildless ? null
            : family.AddChild(world.Settings.PreferredSex, new BirthYears(double.NegativeInfinity, last), end) ?? family.AddChild(world.Settings.PreferredSex, anyYear, end);
        if (child != null)
        {
            ReachFirst(world, headId, end, child, order, needsChild ? 5 : Missed);  // 5: a relative of the map may stand before the child
            return;
        }

        // The head was too young, or too old: a brother or a cousin inherits, if the children in front of them die young.
        while (!HasGrownUpFirst(world, headId, end, order) && RemoveFirst(world, headId, end, order))
        {
        }

        if (!HasGrownUpFirst(world, headId, end, order))
        {
            world.AddFault(20);
        }
    }

    /// <summary>
    /// True when someone of the map, who should get children (LineWorld.NeedsChildren), dies too young to leave a grown-up one.
    /// None is made then: a child ruler is an event that the user asks for, so all of them would have to die young.
    /// </summary>
    /// <param name="world">The people.</param>
    /// <param name="headId">The head.</param>
    /// <param name="end">When they stop.</param>
    /// <returns>True or false.</returns>
    public static bool LeavesOnlySmallChildren(LineWorld world, string headId, double end)
    {
        return NeedsOwnChild(world, headId) && new HeadFamily(world, headId).ChildYears().First > end - world.Settings.GrownUpAge;
    }

    // Someone of the map who should not leave the throne to a brother (LineWorld.NeedsChildren),
    // unless the law itself prefers brothers, the eldest of the dynasty, or a vote.
    private static bool NeedsOwnChild(LineWorld world, string headId)
    {
        bool childrenFirst = world.Settings.Law.Rule is SuccessionRule.EldestChild or SuccessionRule.YoungestChild or SuccessionRule.ClosestRelative;
        return childrenFirst && headId == world.NeedsChildren;
    }

    private static bool HasChildFirst(LineWorld world, string headId, double end, WalkOrder order)
    {
        List<Character> line = LineHeirs.InLine(world, headId, end, order);
        return line.Count > 0 && line[0].AllParentIds().Contains(headId);
    }

    // Only children of the other sex: a kingdom whose king leaves only daughters.
    private static void ReachOtherSex(LineWorld world, string headId, double end, WalkOrder order)
    {
        Sex preferred = world.Settings.PreferredSex ?? Sex.Male;
        Sex other = preferred == Sex.Male ? Sex.Female : Sex.Male;
        List<Character> inTheWay = world.Book.ChildrenOf(headId, adoptive: false);
        inTheWay.AddRange(world.Book.ChildrenOf(headId, adoptive: true));
        foreach (Character child in inTheWay)
        {
            bool alive = LifeSpan.IsAliveAt(child, end);
            if (child.Sex != other && alive && !RemoveFrom(world, new List<Character> { child }, end))
            {
                world.AddFault(Missed);
            }
        }

        bool hasOne = world.Book.ChildrenOf(headId, adoptive: false)
            .Exists(child => child.Sex == other && !child.OutOfWedlock && LifeSpan.IsAliveAt(child, end) && LifeSpan.AgeAt(child, end) >= world.Settings.GrownUpAge);
        BirthYears years = new BirthYears(double.NegativeInfinity, LastBirthOfHeir(world, end, order));
        if (hasOne || new HeadFamily(world, headId).AddChild(other, years, end) != null)
        {
            return;
        }

        // The head is young: a daughter who is still a child inherits, else a sister.
        BirthYears anyYear = new BirthYears(double.NegativeInfinity, end - 1);
        if (new HeadFamily(world, headId).AddChild(other, anyYear, end) == null && Siblings.Add(world, headId, other, anyYear, end) == null)
        {
            world.AddFault(Missed);
        }
    }

    // A child who inherits, of the age that was asked for when that is possible. Else the head was too young,
    // for example a child too: then a younger child of theirs, or a younger brother, who inherits as a child.
    private static Character? ChildHeir(LineWorld world, string headId, double end, WalkOrder order)
    {
        Sex? sex = world.Settings.PreferredSex;
        BirthYears asked = new BirthYears(end - order.HeirAge, end - order.HeirAge);
        BirthYears asAChild = new BirthYears(end - world.Settings.GrownUpAge + 1, end - 1);
        HeadFamily family = new HeadFamily(world, headId);
        Character? child = family.AddChild(sex, asked, end) ?? Siblings.Add(world, headId, sex, asked, end);
        if (child != null)
        {
            return child;
        }

        world.AddFault(20);
        return family.AddChild(sex, asAChild, end) ?? Siblings.Add(world, headId, sex, asAChild, end);
    }

    // Whoever stands before the child dies young. The fault is counted when that is not enough.
    private static void ReachFirst(LineWorld world, string headId, double end, Character? child, WalkOrder order, int fault = Missed)
    {
        if (child == null)
        {
            world.AddFault(Missed);
            return;
        }

        if (!world.Settings.Law.NamesAnHeir)
        {
            return;  // an election: the child is one of the candidates
        }

        List<Character> line = LineHeirs.InLine(world, headId, end, order);
        while (line.Count > 0 && line[0].Id != child.Id && RemoveFrom(world, line.GetRange(0, 1), end))
        {
            line = LineHeirs.InLine(world, headId, end, order);
        }

        if (line.Count == 0 || line[0].Id != child.Id)
        {
            world.AddFault(fault);
        }
    }

    // An heir who faces an event some years later should be old enough for it.
    private static double LastBirthOfHeir(LineWorld world, double end, WalkOrder order)
    {
        double grownUpThen = end - world.Settings.GrownUpAge;
        if (end >= order.Until || order.Until - end > world.Settings.Numbers.LifespanMin)
        {
            return grownUpThen;
        }

        int needed = world.Settings.Numbers.MarriageAgeMin + 2 + (order.Aim == LineAim.ChildHeir ? order.HeirAge : world.Settings.GrownUpAge);
        return Math.Min(grownUpThen, order.Until - needed);
    }

    private static bool HasGrownUpFirst(LineWorld world, string headId, double end, WalkOrder order)
    {
        List<Character> line = LineHeirs.InLine(world, headId, end, order);
        if (!world.Settings.Law.NamesAnHeir)
        {
            return LineHeirs.GrownUps(world, line, end).Count > 0;
        }

        return line.Count > 0 && LifeSpan.AgeAt(line[0], end) >= world.Settings.GrownUpAge
            && (world.Settings.PreferredSex == null || line[0].Sex == world.Settings.PreferredSex);
    }

    private static bool RemoveFirst(LineWorld world, string headId, double end, WalkOrder order)
    {
        List<Character> line = LineHeirs.InLine(world, headId, end, order);
        return line.Count > 0 && RemoveFrom(world, line.GetRange(0, 1), end);
    }

    // The first person of the list who may die young does; false when none may.
    private static bool RemoveFrom(LineWorld world, List<Character> people, double end)
    {
        foreach (Character person in people)
        {
            double birth = world.BirthOf(person.Id);
            bool hasFamily = world.Book.MarriagesOf(person.Id).Count > 0 || world.Book.ChildrenOf(person.Id, adoptive: false).Count > 0;
            if (!world.MayChange(person.Id) || world.IsHead(person.Id) || hasFamily)
            {
                continue;
            }

            int last = (int)Math.Ceiling(end) - 1;
            world.SetDeath(person.Id, Math.Max(birth, world.Random.Between((int)Math.Ceiling(birth), last)));
            return true;
        }

        return false;
    }
}
