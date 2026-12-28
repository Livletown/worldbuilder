// Candidates.cs
//
// WHAT: the people who stand for each party, and those who win its seats.
//   - Those who can stand: the kinds that the law lets sit (SittingRule.cs, 1.18).
//   - Those of a party: among them, the ones who would vote for it. A party of the
//     workers has mostly workers, unless the law lets only the rich sit.
//   - Those who win: one is drawn for each seat. Where the seats belong to regions,
//     the member lives in the region.
//
// WHEN NOBODY CAN SIT in a region, somebody from elsewhere does; when nobody can in
// the whole country (the last noble has died), the seats go to anybody, and the
// result says so: an empty throne would stop the history of the user.
//
// PEOPLE LIKE THEM (ElectionLaw.LikeThemselves): some voters prefer a party whose
// candidates are like them. This is how the rule can change the votes: when only
// nobles can sit, the workers lose a reason to vote for the party of the workers.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Model.ElectionRuns;

/// <summary>Who stands and who wins (see the file header).</summary>
internal sealed class Candidates
{
    // At 100 %, a party whose candidates are all like a voter gets this many points of liking (each doubles the chance).
    private const double MostPoints = 5;

    private readonly Population people;
    private readonly bool[] canSit;     // for each kind
    private readonly double[] weights;  // [kind * width + place of the party among those present]
    private readonly PartiesPresent parties;
    private readonly int width;

    /// <summary>Prepares the candidates.</summary>
    /// <param name="people">The people.</param>
    /// <param name="canSit">For each kind, whether the law lets it sit.</param>
    /// <param name="weights">How much each kind likes each party present (Opinion.WeightsAt).</param>
    /// <param name="parties">The parties present.</param>
    public Candidates(Population people, bool[] canSit, double[] weights, PartiesPresent parties)
    {
        this.people = people;
        this.canSit = canSit;
        this.weights = weights;
        this.parties = parties;
        width = parties.Places.Length;
    }

    /// <summary>Whether somebody in the country can sit.</summary>
    /// <returns>False when the law asks for people who do not exist.</returns>
    public bool Exist()
    {
        for (int kind = 0; kind < canSit.Length; kind++)
        {
            if (canSit[kind] && people.Groups[kind] > 0)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>How much the kinds like the parties when they also look at who stands.</summary>
    /// <param name="percent">How much they look at it, from 0 to 100.</param>
    /// <returns>The new weights, in the same order; the same ones at 0.</returns>
    public double[] WeightsWithLikeness(double percent)
    {
        if (percent <= 0 || people.Kinds.Traits.Count == 0 || !Exist())
        {
            return weights;
        }

        double[][][] shares = SharesOfCandidates();
        double points = Opinion.PointOfLeaning * MostPoints * Math.Min(100, percent) / 100;
        double[] changed = new double[weights.Length];
        for (int kind = 0; kind < canSit.Length; kind++)
        {
            for (int p = 0; p < width; p++)
            {
                double like = 0;
                for (int t = 0; t < shares[p].Length; t++)
                {
                    like += shares[p][t][people.Kinds.ValueOf(kind, t)];
                }

                changed[(kind * width) + p] = weights[(kind * width) + p] * PlainNumbers.Exp(points * like / shares[p].Length);
            }
        }

        return changed;
    }

    /// <summary>Draws who wins the seats.</summary>
    /// <param name="won">The seats of each party, and of each region.</param>
    /// <param name="regionTrait">The place of the trait whose values are regions, or -1.</param>
    /// <param name="luck">The draws.</param>
    /// <returns>The people elected, those of the same kind, party and region together.</returns>
    public List<ElectedGroup> Winners(SeatsWon won, int regionTrait, Luck luck)
    {
        List<ElectedGroup> elected = new List<ElectedGroup>();
        int[] others = (int[])won.Seats.Clone();  // the seats that belong to no region
        bool hasRegions = regionTrait >= 0 && won.OfRegions != null;
        if (hasRegions)
        {
            List<int>[] kinds = KindsOfRegions(regionTrait, won.OfRegions!.Count);
            for (int region = 0; region < won.OfRegions!.Count; region++)
            {
                AddWinners(elected, won.OfRegions[region], kinds[region], region, luck);
                for (int p = 0; p < others.Length; p++)
                {
                    others[p] -= won.OfRegions[region][p];
                }
            }
        }

        AddWinners(elected, others, new List<int>(), -1, luck);
        return elected;
    }

    // For each party and each trait, the share of each value among its candidates.
    private double[][][] SharesOfCandidates()
    {
        double[][][] shares = new double[width][][];
        double[] all = new double[width];
        for (int p = 0; p < width; p++)
        {
            shares[p] = new List<Trait>(people.Kinds.Traits).ConvertAll(trait => new double[Math.Max(1, trait.Values.Count)]).ToArray();
        }

        for (int kind = 0; kind < canSit.Length; kind++)
        {
            for (int p = 0; canSit[kind] && people.Groups[kind] > 0 && p < width; p++)
            {
                double candidates = CandidatesOf(kind, p);
                all[p] += candidates;
                for (int t = 0; t < shares[p].Length; t++)
                {
                    shares[p][t][people.Kinds.ValueOf(kind, t)] += candidates;
                }
            }
        }

        for (int p = 0; p < width; p++)
        {
            foreach (double[] ofTrait in shares[p])
            {
                for (int value = 0; value < ofTrait.Length; value++)
                {
                    ofTrait[value] = all[p] > 0 ? ofTrait[value] / all[p] : 0;
                }
            }
        }

        return shares;
    }

    // How many people of a kind would vote for a party.
    private double CandidatesOf(int kind, int place)
    {
        double all = 0;
        for (int p = 0; p < width; p++)
        {
            all += weights[(kind * width) + p];
        }

        return all <= 0 ? 0 : people.Groups[kind] * weights[(kind * width) + place] / all;
    }

    private List<int>[] KindsOfRegions(int regionTrait, int regions)
    {
        List<int>[] kinds = new List<int>[regions];
        for (int region = 0; region < regions; region++)
        {
            kinds[region] = new List<int>();
        }

        for (int kind = 0; kind < canSit.Length; kind++)
        {
            if (canSit[kind] && people.Groups[kind] > 0)
            {
                kinds[people.Kinds.ValueOf(kind, regionTrait)].Add(kind);
            }
        }

        return kinds;
    }

    // The winners of one region: from there if somebody can sit, else from the whole country, else anybody.
    private void AddWinners(List<ElectedGroup> elected, int[] seats, List<int> here, int region, Luck luck)
    {
        List<int> from = here;
        for (int party = 0; party < seats.Length; party++)
        {
            if (seats[party] <= 0)
            {
                continue;
            }

            if (from.Count == 0)
            {
                bool anybody = !Exist();
                for (int kind = 0; kind < canSit.Length; kind++)
                {
                    if (people.Groups[kind] > 0 && (canSit[kind] || anybody))
                    {
                        from.Add(kind);
                    }
                }
            }

            foreach (KeyValuePair<int, int> one in Draw(from, party, seats[party], luck))
            {
                elected.Add(new ElectedGroup(party, region, ValuesOf(one.Key), one.Value));
            }
        }
    }

    // Draws people of a party: each kind as often as it has candidates. Gives how many of each kind.
    private SortedDictionary<int, int> Draw(List<int> kinds, int party, int seats, Luck luck)
    {
        int place = Array.IndexOf(parties.Places, party);
        double[] sums = new double[kinds.Count];  // the candidates up to this kind
        double sum = 0;
        for (int i = 0; i < kinds.Count; i++)
        {
            sum += place < 0 ? people.Groups[kinds[i]] : CandidatesOf(kinds[i], place);
            sums[i] = sum;
        }

        SortedDictionary<int, int> drawn = new SortedDictionary<int, int>();
        for (int seat = 0; seat < seats && kinds.Count > 0; seat++)
        {
            int found = Array.BinarySearch(sums, luck.Fraction() * sum);
            found = Math.Min(kinds.Count - 1, found < 0 ? ~found : found + 1);  // the first sum above the number drawn
            drawn[kinds[found]] = drawn.GetValueOrDefault(kinds[found]) + 1;
        }

        return drawn;
    }

    private int[] ValuesOf(int kind)
    {
        int[] values = new int[people.Kinds.Traits.Count];
        for (int t = 0; t < values.Length; t++)
        {
            values[t] = people.Kinds.ValueOf(kind, t);
        }

        return values;
    }
}
