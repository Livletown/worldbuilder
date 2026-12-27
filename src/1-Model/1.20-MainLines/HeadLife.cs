// HeadLife.cs
//
// WHAT: decides when a head stops being one: on the last day of the walk, or
// before it, at their death.
//
// HOW: each person was given a year of death when they were made. It is kept
// when it leaves room for what must happen on the last day. Otherwise it is moved:
//   - a head too old for the aim (a queen of seventy cannot leave a child of
//     six) dies earlier, so that an heir of a fitting age faces the event;
//   - a head who would die a few years before the last day lives until then,
//     instead of leaving an heir who rules for two years;
//   - a head who would die a few years after they began lives a little longer.
// People who were on the map before keep their dates, whatever happens.

using System;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;

namespace Worldbuilder.Model.MainLines;

/// <summary>Decides how long a head stays (see the file header).</summary>
internal static class HeadLife
{
    /// <summary>When a head stops; their year of death is moved when needed and allowed.</summary>
    /// <param name="world">The people.</param>
    /// <param name="headId">The head.</param>
    /// <param name="from">When they became the head.</param>
    /// <param name="order">The walk.</param>
    /// <returns>The last day of the walk, or the year of an earlier death.</returns>
    public static double EndOf(LineWorld world, string headId, double from, WalkOrder order)
    {
        LineageSettings numbers = world.Settings.Numbers;
        double birth = world.BirthOf(headId);
        double? death = world.Person(headId).Death.Number;
        if (!world.MayChange(headId))
        {
            // Without a year of death on the map, a usual length of life is assumed.
            double assumed = Math.Max(birth + world.Random.Between(numbers.LifespanMin, numbers.LifespanMax), from + 1);
            return Math.Min(death ?? assumed, order.Until);
        }

        int few = world.Settings.FewYears;
        double natural = death ?? (birth + numbers.LifespanMax);
        if (natural < from + few)
        {
            natural = Math.Max(from + 1, Math.Min(from + world.Random.Between(few, few * 4), birth + numbers.LifespanMax));
        }

        (double youngest, double oldest) = AgesFor(world, headId, order);
        double ageThen = order.Until - birth;
        bool roomBefore = order.Until - from > 3 * few;
        if (natural < order.Until && order.Until - natural < few && ageThen <= Math.Min(oldest, numbers.LifespanMax + few))
        {
            natural = order.Until;
        }
        else if (natural >= order.Until && ageThen > oldest && roomBefore)
        {
            natural = world.Random.Between((int)Math.Ceiling(from) + few, (int)Math.Floor(order.Until) - (2 * few));
        }

        if (natural >= order.Until && ageThen < youngest && order.Until > from)
        {
            world.AddFault(3);  // too young for the aim: another attempt may do better
        }

        // Nobody dies before their last child is born (someone driven from a throne has a family already).
        natural = Math.Max(natural, EarliestDeath(world, headId));
        if (natural < order.Until)
        {
            world.SetDeath(headId, natural);
            return natural;
        }

        SetDeathAtTheEnd(world, headId, natural, order);
        return order.Until;
    }

    private static double EarliestDeath(LineWorld world, string headId)
    {
        double earliest = double.NegativeInfinity;
        foreach (Marriage marriage in world.Book.MarriagesOf(headId))
        {
            earliest = Math.Max(earliest, marriage.Married.Number ?? earliest);
        }

        foreach (Character child in world.Book.ChildrenOf(headId, adoptive: false))
        {
            earliest = Math.Max(earliest, child.Birth.Number ?? earliest);
        }

        return earliest;
    }

    // On the last day the head dies, or lives on for some years.
    private static void SetDeathAtTheEnd(LineWorld world, string headId, double natural, WalkOrder order)
    {
        if (order.LastHeadDies)
        {
            world.SetDeath(headId, order.Until);
            return;
        }

        int few = world.Settings.FewYears;
        double after = order.Until + world.Random.Between(few / 2, few * 3) + 1;
        world.SetDeath(headId, Math.Max(natural, after));
    }

    // The ages at which a head can face the last day as the aim wants it.
    private static (double Youngest, double Oldest) AgesFor(LineWorld world, string headId, WalkOrder order)
    {
        LineageSettings numbers = world.Settings.Numbers;
        bool isMother = world.Person(headId).Sex == Sex.Female;
        double oldestMother = numbers.LastChildAge;
        double oldestFather = numbers.LifespanMax;
        return order.Aim switch
        {
            LineAim.ChildHeir => (numbers.MarriageAgeMin + order.HeirAge + 1, order.HeirAge + (isMother ? oldestMother : oldestFather)),
            LineAim.GrownUpHeir or LineAim.HeirOfOtherSex => (numbers.MarriageAgeMin + world.Settings.GrownUpAge + 1, numbers.LifespanMax),
            LineAim.HeadGoesOn => (world.Settings.GrownUpAge, numbers.LifespanMax - (2 * world.Settings.FewYears)),
            _ => (0, numbers.LifespanMax),
        };
    }
}
