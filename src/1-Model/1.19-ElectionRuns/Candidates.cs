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
// the whole country (the last noble has died), the seats go to any grown person, and
// the result says so: an empty throne would stop the history of the user.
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

    private readonly Society society;
    private readonly Population people;
    private readonly bool[] canSit;     // for each kind
    private readonly double[] weights;  // [kind * width + place of the party among those present]
    private readonly PartiesPresent parties;
    private readonly int width;
    private readonly double[] allWeights;  // for each kind, over all the parties

    /// <summary>Prepares the candidates.</summary>
    /// <param name="society">The country.</param>
    /// <param name="people">The people.</param>
    /// <param name="canSit">For each kind, whether the law lets it sit.</param>
    /// <param name="weights">How much each kind likes each party present (Opinion.WeightsAt).</param>
    /// <param name="parties">The parties present.</param>
    public Candidates(Society society, Population people, bool[] canSit, double[] weights, PartiesPresent parties)
    {
        this.society = society;
        this.people = people;
        this.canSit = canSit;
        this.weights = weights;
        this.parties = parties;
        width = parties.Places.Length;
        allWeights = SumsOfWeights();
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
    /// <param name="partUp">The part of the seats renewed, or -1 for all of them (Chamber.PartUp).</param>
    /// <param name="parts">In how many parts the seats are renewed.</param>
    /// <param name="luck">The draws.</param>
    /// <returns>The people elected, those of the same kind, party, region and part together.</returns>
    public List<ElectedGroup> Winners(SeatsWon won, int regionTrait, int partUp, int parts, Luck luck)
    {
        List<ElectedGroup> elected = new List<ElectedGroup>();
        bool hasRegions = regionTrait >= 0 && won.OfRegions != null;
        int regions = hasRegions ? won.OfRegions!.Count : 0;
        List<int>[] kinds = KindsOfRegions(regionTrait, regions);
        int inRegions = 0;
        for (int region = 0; region < regions; region++)
        {
            inRegions += Sum(won.OfRegions![region]);
        }

        // The seats in their order: first those of no region (a bonus), then region after region.
        int seat = 0;
        for (int region = -1; region < regions; region++)
        {
            int count = region < 0 ? won.InOrder.Count - inRegions : Sum(won.OfRegions![region]);
            int[,] seats = new int[parts, society.Parties.Count];
            for (int i = 0; i < count; i++, seat++)
            {
                // When everything is renewed, the seats go to part 0, 1, 2, 0, 1, 2... as in Chamber.Put.
                seats[partUp >= 0 ? partUp : seat % parts, won.InOrder[seat]]++;
            }

            List<int> from = region < 0 || kinds[region].Count == 0 ? KindsOfTheCountry() : kinds[region];
            AddWinners(elected, seats, from, region, luck);
        }

        return elected;
    }

    // For each party and each trait, the share of each value among its candidates: shares[party][trait][value].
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
            if (!canSit[kind] || people.Groups[kind] <= 0)
            {
                continue;
            }

            for (int p = 0; p < width; p++)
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

    private static int Sum(int[] numbers)
    {
        int sum = 0;
        foreach (int number in numbers)
        {
            sum += number;
        }

        return sum;
    }

    // How many people of a kind would vote for a party.
    private double CandidatesOf(int kind, int place)
    {
        return allWeights[kind] <= 0 ? 0 : people.Groups[kind] * weights[(kind * width) + place] / allWeights[kind];
    }

    // The sum of the weights of each kind.
    private double[] SumsOfWeights()
    {
        double[] sums = new double[canSit.Length];
        for (int kind = 0; kind < sums.Length; kind++)
        {
            for (int p = 0; p < width; p++)
            {
                sums[kind] += weights[(kind * width) + p];
            }
        }

        return sums;
    }

    // For each region, the kinds of people there who can sit.
    private List<int>[] KindsOfRegions(int regionTrait, int regions)
    {
        List<int>[] kinds = new List<int>[regions];
        for (int region = 0; region < regions; region++)
        {
            kinds[region] = new List<int>();
        }

        for (int kind = 0; kind < canSit.Length && regions > 0; kind++)
        {
            if (canSit[kind] && people.Groups[kind] > 0)
            {
                kinds[people.Kinds.ValueOf(kind, regionTrait)].Add(kind);
            }
        }

        return kinds;
    }

    // Those who can sit; when nobody can, the grown people; when there are none, everybody.
    private List<int> KindsOfTheCountry()
    {
        Trait? ages = SittingRule.AgesOf(society);
        List<int> able = new List<int>();
        List<int> grown = new List<int>();
        List<int> all = new List<int>();
        for (int kind = 0; kind < canSit.Length; kind++)
        {
            if (people.Groups[kind] <= 0)
            {
                continue;
            }

            all.Add(kind);
            if (canSit[kind])
            {
                able.Add(kind);
            }

            if (ages == null || SittingRule.IsGrown(ages, people.Kinds.ValueIdOf(kind, ages.Id)))
            {
                grown.Add(kind);
            }
        }

        return able.Count > 0 ? able : grown.Count > 0 ? grown : all;
    }

    // The winners of one region. seats[part, party] says how many.
    private void AddWinners(List<ElectedGroup> elected, int[,] seats, List<int> from, int region, Luck luck)
    {
        for (int part = 0; part < seats.GetLength(0); part++)
        {
            for (int party = 0; party < seats.GetLength(1); party++)
            {
                if (seats[part, party] == 0)
                {
                    continue;
                }

                foreach (KeyValuePair<int, int> one in Draw(from, party, seats[part, party], luck))
                {
                    elected.Add(new ElectedGroup(party, region, ValuesOf(one.Key), one.Value) { Part = part });
                }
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
