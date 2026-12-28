// PeopleAges.cs
//
// WHAT: one cycle of growing older, dying and being born.
//   - With a trait of age, a part of each age moves to the next one: a cycle of
//     1 year moves 1 out of 20 people of an age that lasts 20 years. Those who
//     leave the last age die.
//   - Children replace the dead, plus the growth the user asked for. They enter
//     the first age and take after their parents for everything else.
//   - Without a trait of age, only the growth changes the number of people.
//
// WHY THE CHILDREN FOLLOW FROM THE GROWTH: "the population grows by 1 % a year"
// is easy to say; a birth rate that keeps a country from emptying is not.
//
// SIMPLIFIED (written down on purpose): people of one age are not told apart by
// their exact age, so a few leave it early and a few late; and only the last age
// dies. The parents are the people between the first and the last age, or
// everybody when there are fewer than three ages.

using System;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Model.ElectionRuns;

/// <summary>Ageing, deaths and births (see the file header).</summary>
internal static class PeopleAges
{
    /// <summary>Lets one cycle pass.</summary>
    /// <param name="society">The society, for its growth and its cycles.</param>
    /// <param name="people">The people; their counts change.</param>
    /// <param name="luck">The draws.</param>
    public static void Pass(Society society, Population people, Luck luck)
    {
        int age = -1;
        for (int t = 0; t < people.Kinds.Traits.Count; t++)
        {
            Trait trait = people.Kinds.Traits[t];
            age = age < 0 && trait.Change == TraitChange.Ages && trait.Values.Count > 0 ? t : age;
        }

        long before = people.Total;
        double[] parents = ParentWeights(people, age);
        long deaths = age < 0 ? 0 : GrowOlder(society, people, age, luck);
        double growth = before * society.Growth / 100 * society.CycleYears;
        if (deaths + growth >= 0)
        {
            Birth(people, age, parents, luck.Round(deaths + growth), luck);
        }
        else
        {
            Leave(people, Math.Min(1, -(deaths + growth) / Math.Max(1, people.Total)), luck);
        }
    }

    private static long GrowOlder(Society society, Population people, int age, Luck luck)
    {
        if (people.Kinds.AreFollowed)
        {
            return FollowedPeople.GrowOlder(people, age, society.CycleYears, luck);
        }

        Trait trait = people.Kinds.Traits[age];
        long[] after = new long[people.Groups.Length];
        long deaths = 0;
        for (int kind = 0; kind < people.Groups.Length; kind++)
        {
            int value = people.Kinds.ValueOf(kind, age);
            double years = Math.Max(0.001, trait.Values[value].Years);
            long leaving = luck.Of(people.Groups[kind], society.CycleYears / years);
            after[kind] += people.Groups[kind] - leaving;
            if (value + 1 < trait.Values.Count)
            {
                after[people.Kinds.WithValue(kind, age, value + 1)] += leaving;
            }
            else
            {
                deaths += leaving;
            }
        }

        after.CopyTo(people.Groups, 0);
        return deaths;
    }

    // How many people of each kind can have children, taken before the deaths of the cycle.
    private static double[] ParentWeights(Population people, int age)
    {
        double[] weights = new double[people.Groups.Length];
        double sum = 0;
        for (int kind = 0; kind < weights.Length; kind++)
        {
            int last = age < 0 ? 0 : people.Kinds.Traits[age].Values.Count - 1;
            int value = age < 0 ? 0 : people.Kinds.ValueOf(kind, age);
            bool isParent = last < 2 || (value > 0 && value < last);
            weights[kind] = isParent ? people.Groups[kind] : 0;
            sum += weights[kind];
        }

        if (sum <= 0)
        {
            for (int kind = 0; kind < weights.Length; kind++)
            {
                weights[kind] = people.Groups[kind];  // nobody of the right age: everybody, or the country would empty
            }
        }

        return weights;
    }

    private static void Birth(Population people, int age, double[] parents, long children, Luck luck)
    {
        if (people.Kinds.AreFollowed && age >= 0)
        {
            FollowedPeople.Birth(people, age, parents, children, luck);
            return;
        }

        long[] born = new long[parents.Length];
        luck.Share(children, parents, born);
        for (int kind = 0; kind < born.Length; kind++)
        {
            people.Groups[age < 0 ? kind : people.Kinds.WithValue(kind, age, 0)] += born[kind];
        }
    }

    // A shrinking population: people leave whatever their kind.
    private static void Leave(Population people, double chance, Luck luck)
    {
        for (int kind = 0; kind < people.Groups.Length; kind++)
        {
            people.Groups[kind] -= luck.Of(people.Groups[kind], chance);
        }
    }
}
