// SeatTerms.cs
//
// WHAT: from the elections of an office, the terms its members sit: from which
// year to which year, and how many seats for each party. When all the seats are
// renewed at once, there is one term per election. When a third of them is renewed
// every two years, the members of each third sit for three elections.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.ElectionRuns;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Model.MapElections;

/// <summary>Seats filled together, for the same years.</summary>
/// <param name="Start">The year of their election.</param>
/// <param name="End">The year they are renewed.</param>
/// <param name="Part">Which part of the office they are, from 0 on.</param>
/// <param name="Parts">In how many parts the office is renewed.</param>
/// <param name="Seats">The seats of each party.</param>
/// <param name="Outcome">The election.</param>
internal sealed record SeatTerm(double Start, double End, int Part, int Parts, IReadOnlyList<KeyValuePair<string, int>> Seats, ElectionOutcome Outcome)
{
    /// <summary>How many of the seats held by people the user chose belong to this part: they are shared between the parts.</summary>
    /// <param name="taken">Those of the whole office.</param>
    /// <returns>Those of this part.</returns>
    public int TakenHere(int taken)
    {
        return (taken / Parts) + (Part < taken % Parts ? 1 : 0);
    }
}

/// <summary>Works out the terms (see the file header).</summary>
internal static class SeatTerms
{
    /// <summary>The terms of one office.</summary>
    /// <param name="society">The country.</param>
    /// <param name="track">The elections of the office.</param>
    /// <param name="choice">Which elections are wanted.</param>
    /// <returns>The terms, from the first to the last.</returns>
    public static List<SeatTerm> Of(Society society, ElectionTrack track, ResultsChoice choice)
    {
        List<SeatTerm> terms = new List<SeatTerm>();
        for (int i = 0; i < track.Outcomes.Count; i++)
        {
            ElectionOutcome outcome = track.Outcomes[i];
            foreach (PartWon renewed in outcome.Renewed)
            {
                double end = EndOf(track.Outcomes, i, renewed.Part);
                if (choice.Wants(outcome.Year) || (outcome.Parts > 1 && SitsThen(track, choice.OnlyYear, outcome.Year, end)))
                {
                    terms.Add(new SeatTerm(outcome.Year, end, renewed.Part, outcome.Parts, SeatsOf(society, renewed), outcome));
                }
            }
        }

        return terms;
    }

    // The next election that renews this part; after the last one, the year it would be held.
    private static double EndOf(IReadOnlyList<ElectionOutcome> outcomes, int index, int part)
    {
        for (int i = index + 1; i < outcomes.Count; i++)
        {
            if (!outcomes[i].RenewsOnlyAPart || new List<PartWon>(outcomes[i].Renewed).Exists(one => one.Part == part))
            {
                return outcomes[i].Year;
            }
        }

        // Part 0 is renewed first after an election that filled everything, then part 1...
        int elections = outcomes[index].RenewsOnlyAPart ? outcomes[index].Parts : part + 1;
        return outcomes[index].Year + (outcomes[index].Law.TermYears * elections);
    }

    // For one year only: whoever was elected before it and still sits then belongs to the office of that year.
    private static bool SitsThen(ElectionTrack track, double? year, double start, double end)
    {
        return year != null && start <= year && end > year && new List<ElectionOutcome>(track.Outcomes).Exists(one => one.Year == year);
    }

    private static List<KeyValuePair<string, int>> SeatsOf(Society society, PartWon renewed)
    {
        List<KeyValuePair<string, int>> seats = new List<KeyValuePair<string, int>>();
        for (int p = 0; p < society.Parties.Count; p++)
        {
            seats.Add(new KeyValuePair<string, int>(society.Parties[p].Id, renewed.Seats[p]));
        }

        return seats;
    }
}
