// FollowedBalance.cs
//
// WHAT: keeps the followed people (FollowedPeople.cs) true to the country they
// stand for. For each value of each trait it notes the GAP between what the draws
// gave and what they give on average; the children of the next cycles are then
// chosen so that the gaps close again.
//
// WHY: 20,000 rows stand for millions of people. When a row of nobles dies, 2,000
// nobles die at once. Without a correction such jumps add up, year after year,
// and after some centuries a small nobility is gone by bad luck alone, which would
// not happen to the real, much larger number of people.
//
// HOW A CHILD IS CHOSEN: several parents are drawn by luck, and the one whose traits
// are most missing is kept. This is the "minimisation" that medical trials use to
// get two groups alike (Stuart Pocock and Richard Simon, 1975).

using System;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Model.ElectionRuns;

/// <summary>The gaps between the followed people and the country (see the file header).</summary>
internal sealed class FollowedBalance
{
    /// <summary>How many parents are drawn for one child; the best one is kept.</summary>
    public const int Candidates = 40;

    private readonly Population people;
    private readonly double[][] gaps;  // in groups of people: [trait][value]; below 0: too few
    private readonly long[][] sizes;   // how many groups have each value now

    /// <summary>Begins without any gap.</summary>
    /// <param name="people">The followed people.</param>
    public FollowedBalance(Population people)
    {
        this.people = people;
        gaps = new double[people.Kinds.Traits.Count][];
        sizes = new long[gaps.Length][];
        for (int t = 0; t < gaps.Length; t++)
        {
            gaps[t] = new double[Math.Max(1, people.Kinds.Traits[t].Values.Count)];
            sizes[t] = new long[gaps[t].Length];
        }
    }

    /// <summary>Notes that a row has drawn a value, with these chances for each.</summary>
    /// <param name="trait">The place of the trait.</param>
    /// <param name="chances">The chance of each value.</param>
    /// <param name="drawn">The value drawn.</param>
    /// <param name="groups">How many groups the row holds.</param>
    public void NoteMove(int trait, double[] chances, int drawn, long groups)
    {
        for (int value = 0; value < chances.Length; value++)
        {
            gaps[trait][value] -= chances[value] * groups;
        }

        gaps[trait][drawn] += groups;
    }

    /// <summary>Notes that a row could die, and whether it did.</summary>
    /// <param name="row">The row, with its groups as they were before.</param>
    /// <param name="chance">The chance of dying in this cycle.</param>
    /// <param name="died">Whether it died.</param>
    public void NoteDeath(int row, double chance, bool died)
    {
        double more = (chance - (died ? 1 : 0)) * people.Groups[row];
        for (int t = 0; t < gaps.Length; t++)
        {
            gaps[t][people.Kinds.ValueOf(row, t)] += more;
        }
    }

    /// <summary>Notes how many children each value should have: as many as the share of the parents who have it.</summary>
    /// <param name="parents">How likely each row is to have children.</param>
    /// <param name="children">How many groups of children there are in all.</param>
    public void ExpectChildren(double[] parents, double children)
    {
        double sum = 0;
        foreach (double parent in parents)
        {
            sum += parent;
        }

        for (int t = 0; t < gaps.Length; t++)
        {
            sizes[t] = people.ByValue(t);
            for (int row = 0; row < parents.Length && sum > 0; row++)
            {
                gaps[t][people.Kinds.ValueOf(row, t)] -= children * parents[row] / sum;
            }
        }
    }

    /// <summary>How much the traits of a row are missing: the lowest number is the best parent.</summary>
    /// <param name="row">The row.</param>
    /// <param name="age">The place of the trait of age, which children do not take from their parents; -1 for none.</param>
    /// <returns>The sum of the gaps, each compared with the number of people who have the value: ten nobles matter more than ten peasants.</returns>
    public double GapOf(int row, int age)
    {
        double sum = 0;
        for (int t = 0; t < gaps.Length; t++)
        {
            int value = people.Kinds.ValueOf(row, t);
            sum += t == age ? 0 : gaps[t][value] / Math.Max(1, sizes[t][value]);
        }

        return sum;
    }

    /// <summary>Notes the children of a parent.</summary>
    /// <param name="parent">The row of the parent.</param>
    /// <param name="children">How many groups of children.</param>
    public void NoteChildren(int parent, long children)
    {
        for (int t = 0; t < gaps.Length; t++)
        {
            gaps[t][people.Kinds.ValueOf(parent, t)] += children;
        }
    }
}
