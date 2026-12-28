// RivalMaker.cs
//
// WHAT: finds or makes the person who claims a throne when the law gives it to
// the one who took it: the king's daughter inherits, and his brother says that
// the throne is his.
//
// WHY IT ALWAYS SUCCEEDS: the user enters events, and the people who fit are made
// (the project owner's rule). An event never fails because no brother was drawn.
//
// WHO IT IS, the first that is possible:
//   1. a grown-up who is in line already;
//   2. a new brother or sister of the ruler (Siblings.cs, subset 1.21);
//   3. a new distant cousin of the same dynasty, whose parents are not known. This
//      also serves when the ruler's parents were on the map before: they never get new children.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MainLines;

namespace Worldbuilder.Model.ThroneHistories;

/// <summary>Finds or makes a rival of whoever takes a throne (see the file header).</summary>
internal static class RivalMaker
{
    // Another attempt may draw a brother: that is nicer than a cousin without parents.
    private const int CousinFault = 5;

    /// <summary>Someone of the ruler's family who claims the throne.</summary>
    /// <param name="world">The people.</param>
    /// <param name="rulerId">The ruler who leaves.</param>
    /// <param name="at">When.</param>
    /// <param name="order">The walk that ends then.</param>
    /// <param name="takerId">Who takes the throne.</param>
    /// <returns>Their ID; there is always someone.</returns>
    public static string Rival(LineWorld world, string rulerId, double at, WalkOrder order, string takerId)
    {
        string? found = ThroneTakers.OtherGrownUp(world, rulerId, at, order, takerId)?.Id;
        if (found == null && AddBrother(world, rulerId, at))
        {
            found = ThroneTakers.OtherGrownUp(world, rulerId, at, order, takerId)?.Id;
        }

        return found ?? Cousin(world, rulerId, at);
    }

    /// <summary>A new grown-up of the ruler's dynasty, whose parents are not known.</summary>
    /// <param name="world">The people.</param>
    /// <param name="rulerId">The ruler.</param>
    /// <param name="at">When they are needed.</param>
    /// <returns>Their ID.</returns>
    public static string Cousin(LineWorld world, string rulerId, double at)
    {
        world.AddFault(CousinFault);
        double married = Math.Floor(at) - (world.Settings.GrownUpAge - world.Settings.Numbers.MarriageAgeMin);
        string id = Newcomers.Stranger(world, married, at, world.Person(rulerId).LineageId, rulerId);
        if (world.Settings.Law.Rule == SuccessionRule.EldestOfDynasty)
        {
            MakeYounger(world, id, world.BirthOf(rulerId) + 1, at);
        }

        return id;
    }

    // Where the eldest of the dynasty inherits, a cousin older than the ruler would have come before the ruler.
    private static void MakeYounger(LineWorld world, string id, double born, double at)
    {
        Character cousin = world.Person(id);
        if (world.BirthOf(id) >= born)
        {
            return;
        }

        if (at - born < world.Settings.GrownUpAge)
        {
            world.AddFault(20);  // the ruler was a child: another attempt may find someone else
            return;
        }

        world.Change(cousin with { Birth = new CharacterDate(born, "") });
    }

    /// <summary>True when the law names this person after the ruler.</summary>
    /// <param name="world">The people.</param>
    /// <param name="rulerId">The ruler who leaves.</param>
    /// <param name="at">When.</param>
    /// <param name="order">The walk that ends then.</param>
    /// <param name="id">The person.</param>
    /// <returns>True or false; false when the law names nobody beforehand.</returns>
    public static bool IsFirstInLine(LineWorld world, string rulerId, double at, WalkOrder order, string id)
    {
        List<Character> line = LineHeirs.InLine(world, rulerId, at, order);
        return world.Settings.Law.NamesAnHeir && line.Count > 0 && line[0].Id == id;
    }

    // True when a brother or sister could be made.
    private static bool AddBrother(LineWorld world, string rulerId, double at)
    {
        Sex rulerSex = world.Person(rulerId).Sex;
        Sex? preferred = world.Settings.PreferredSex;
        bool oneSexOnly = world.Settings.Law.Sexes is SuccessionSexes.MenOnly or SuccessionSexes.WomenOnly;
        if (oneSexOnly && rulerSex != preferred)
        {
            return false;  // a sister of the queen cannot claim it, and a brother would have come before the queen
        }

        Sex? sex = preferred == null || rulerSex == preferred ? preferred : rulerSex;

        // Not older than people usually become, so that there are some years left to claim the throne.
        BirthYears years = new BirthYears(at - world.Settings.Numbers.LifespanMin, at - world.Settings.GrownUpAge);
        return Siblings.Add(world, rulerId, sex, years, at) != null;
    }
}
