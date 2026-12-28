// FollowedPeople.cs
//
// WHAT: the people of a country with many traits. With 14 traits of 4 values
// there are 268 million kinds of people: far too many to count one by one, and
// nearly all of them empty. The people are then FOLLOWED instead: at most
// 20,000 rows (SocietyCheck.MostKinds), each one some groups of people who have
// the same traits and do everything together. Kinds.cs keeps the values of each
// row, Population.cs how many groups it holds; the votes are counted as usual.
//
// WHAT IT COSTS: this is a sample, like a poll of 20,000 people. FollowedBalance.cs
// keeps the shares from drifting away over the centuries, but what fewer than one
// person in 20,000 has may be missing altogether.
//
// THE START has no luck in the shares: each trait gives its values to exactly the
// right number of rows (largest remainders), and only WHICH rows is drawn.
// This is "quota sampling", the usual way of polling institutes.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Model.ElectionRuns;

/// <summary>The start, the changes, the ages and the births of followed people (see the file header).</summary>
internal static class FollowedPeople
{
    /// <summary>Gives every row its values at the start.</summary>
    /// <param name="kinds">The rows; their values change.</param>
    /// <param name="luck">The draws.</param>
    public static void Start(Kinds kinds, Luck luck)
    {
        // A trait whose shares depend on another one waits until that one is given.
        bool[] isDone = new bool[kinds.Traits.Count];
        for (int turn = 0; turn < isDone.Length; turn++)
        {
            for (int t = 0; t < isDone.Length; t++)
            {
                int varies = Population.StartsVaryWith(kinds, t);
                if (!isDone[t] && (varies < 0 || isDone[varies]))
                {
                    GiveValues(kinds, t, varies, luck);
                    isDone[t] = true;
                }
            }
        }
    }

    /// <summary>One cycle of a trait that changes by chance: each row keeps its value or takes another.</summary>
    /// <param name="people">The people.</param>
    /// <param name="t">The place of the trait.</param>
    /// <param name="trait">The trait, with its chances of this year.</param>
    /// <param name="crowd">How much each value attracts (<see cref="PeopleMoves"/>).</param>
    /// <param name="luck">The draws.</param>
    public static void Move(Population people, int t, Trait trait, double[] crowd, Luck luck)
    {
        Kinds kinds = people.Kinds;
        int varies = kinds.TraitIndex(trait.MovesVaryWith);

        // The chances are the same for all rows with the same value: worked out once.
        // Its place is that of the value "from", after those of the other values given before.
        int values = Math.Max(1, trait.Values.Count);
        double[]?[] known = new double[]?[values * (varies < 0 ? 1 : Math.Max(1, kinds.Traits[varies].Values.Count))];
        for (int row = 0; row < kinds.Count; row++)
        {
            int from = kinds.ValueOf(row, t);
            int given = varies < 0 || kinds.Traits[varies].Values.Count == 0 ? -1 : kinds.ValueOf(row, varies);
            int place = (Math.Max(0, given) * values) + from;
            double[]? chances = known[place];
            if (chances == null)
            {
                chances = new double[trait.Values.Count];
                PeopleMoves.FillChances(trait, given < 0 ? "" : kinds.Traits[varies].Values[given].Id, from, crowd, chances);
                known[place] = chances;
            }

            if (people.Groups[row] > 0)
            {
                int drawn = Draw(chances, luck);
                people.Balance!.NoteMove(t, chances, drawn, people.Groups[row]);
                kinds.SetValue(row, t, drawn);
            }
        }
    }

    /// <summary>One cycle of growing older: rows pass to the next age, and those who leave the last one die.</summary>
    /// <param name="people">The people; a dead row holds 0 groups.</param>
    /// <param name="age">The place of the trait of age.</param>
    /// <param name="cycleYears">The length of the cycle.</param>
    /// <param name="luck">The draws.</param>
    /// <returns>How many groups died.</returns>
    public static long GrowOlder(Population people, int age, double cycleYears, Luck luck)
    {
        Trait trait = people.Kinds.Traits[age];
        long deaths = 0;
        for (int row = 0; row < people.Groups.Length; row++)
        {
            int value = people.Kinds.ValueOf(row, age);
            if (people.Groups[row] == 0)
            {
                continue;
            }

            double chance = Math.Min(1, cycleYears / Math.Max(0.001, trait.Values[value].Years));
            bool leaves = luck.Fraction() < chance;
            bool isLast = value + 1 >= trait.Values.Count;
            if (isLast)
            {
                people.Balance!.NoteDeath(row, chance, leaves);
            }

            if (leaves && isLast)
            {
                deaths += people.Groups[row];
                people.Groups[row] = 0;
            }
            else if (leaves)
            {
                people.Kinds.SetValue(row, age, value + 1);
            }
        }

        return deaths;
    }

    /// <summary>
    /// Children take the empty rows, those of the dead first of all: each copies the traits of a parent, except the
    /// age. When there is no empty row, they join families that already have children.
    /// </summary>
    /// <param name="people">The people.</param>
    /// <param name="age">The place of the trait of age; -1 when there is none.</param>
    /// <param name="parents">How likely each row is to have children.</param>
    /// <param name="children">How many groups of children.</param>
    /// <param name="luck">The draws.</param>
    public static void Birth(Population people, int age, double[] parents, long children, Luck luck)
    {
        people.Balance!.ExpectChildren(parents, children);
        List<int> free = new List<int>();
        List<int> young = new List<int>();
        double[] sums = new double[parents.Length];  // the sum of the parents up to each row, to draw a row quickly
        double sum = 0;
        for (int row = 0; row < parents.Length; row++)
        {
            if (people.Groups[row] == 0)
            {
                free.Add(row);
            }
            else
            {
                sum += parents[row];
                if (age < 0 || people.Kinds.ValueOf(row, age) == 0)
                {
                    young.Add(row);
                }
            }

            sums[row] = sum;
        }

        // The same number of children to each row, and one more to the first ones.
        List<int> rows = free.Count > 0 ? free : young;
        for (int i = 0; i < Math.Min(rows.Count, children); i++)
        {
            int row = rows[i];
            long here = (children / rows.Count) + (i < children % rows.Count ? 1 : 0);
            int parent = free.Count > 0 && sum > 0 ? BestParent(people, age, sums, luck) : row;
            for (int t = 0; t < people.Kinds.Traits.Count && parent != row; t++)
            {
                people.Kinds.SetValue(row, t, people.Kinds.ValueOf(parent, t));
            }

            people.Balance.NoteChildren(parent, here);
            people.Groups[row] += here;
            if (age >= 0)
            {
                people.Kinds.SetValue(row, age, 0);
            }
        }
    }

    // Draws a parent. When a row stands for several groups, it is the best of several drawn (FollowedBalance.cs).
    private static int BestParent(Population people, int age, double[] sums, Luck luck)
    {
        int draws = people.Total > people.Kinds.Count ? FollowedBalance.Candidates : 1;
        int best = -1;
        double bestGap = 0;
        for (int i = 0; i < draws; i++)
        {
            // The first row whose sum passes a random part of the whole.
            int found = Array.BinarySearch(sums, luck.Fraction() * sums[^1]);
            int parent = Math.Min(found >= 0 ? found + 1 : ~found, sums.Length - 1);
            double gap = people.Balance!.GapOf(parent, age);
            if (best < 0 || gap < bestGap)
            {
                best = parent;
                bestGap = gap;
            }
        }

        return best;
    }

    // Gives one trait its values, separately for each value of the trait it varies with.
    private static void GiveValues(Kinds kinds, int t, int varies, Luck luck)
    {
        Trait trait = kinds.Traits[t];
        if (trait.Values.Count == 0)
        {
            return;
        }

        int groups = varies < 0 ? 1 : kinds.Traits[varies].Values.Count;
        for (int given = 0; given < groups; given++)
        {
            List<int> rows = new List<int>();
            for (int row = 0; row < kinds.FilledRows; row++)
            {
                if (varies < 0 || kinds.ValueOf(row, varies) == given)
                {
                    rows.Add(row);
                }
            }

            double[] shares = new double[trait.Values.Count];
            for (int value = 0; value < shares.Length; value++)
            {
                shares[value] = Population.ShareOf(trait, varies < 0 ? "" : kinds.Traits[varies].Values[given].Id, value);
            }

            Shuffle(rows, luck);
            long[] quotas = Population.Quotas(shares, rows.Count);
            int next = 0;
            for (int value = 0; value < quotas.Length; value++)
            {
                for (long i = 0; i < quotas[value]; i++)
                {
                    kinds.SetValue(rows[next], t, value);
                    next++;
                }
            }
        }
    }

    // Every order equally likely (Ronald Fisher and Frank Yates, 1938; this form: Richard Durstenfeld, 1964).
    private static void Shuffle(List<int> rows, Luck luck)
    {
        for (int i = rows.Count - 1; i > 0; i--)
        {
            int other = luck.Below(i + 1);
            (rows[i], rows[other]) = (rows[other], rows[i]);
        }
    }

    // One value, each with its chance; the chances add up to 1.
    private static int Draw(double[] chances, Luck luck)
    {
        double left = luck.Fraction();
        int last = 0;
        for (int value = 0; value < chances.Length; value++)
        {
            if (chances[value] > 0)
            {
                last = value;
                left -= chances[value];
                if (left < 0)
                {
                    return value;
                }
            }
        }

        return last;  // the chances added up to a hair less than 1
    }
}
