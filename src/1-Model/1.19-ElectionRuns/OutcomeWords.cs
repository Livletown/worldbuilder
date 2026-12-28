// OutcomeWords.cs
//
// WHAT: says the result of an election in one or two sentences, as the first
// page of a newspaper would. Example: "Socialists in the lead, governing with
// Greens: 162 of 300 seats. Power changes hands."
//
// THE WORDING fits a party named "Socialists" as well as "Party of the Crown":
// no verb depends on whether the name is one or many.
//
// WHY: a table of numbers answers every question except the first one people
// ask: "who won?"

using System;
using System.Collections.Generic;
using System.Globalization;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Model.ElectionRuns;

/// <summary>Says a result in words (see the file header).</summary>
public static class OutcomeWords
{
    /// <summary>The result of an election in words.</summary>
    /// <param name="history">The history it belongs to.</param>
    /// <param name="track">The election's own history.</param>
    /// <param name="index">Which of its outcomes.</param>
    /// <returns>One to four short sentences.</returns>
    public static string Of(ElectionHistory history, ElectionTrack track, int index)
    {
        ArgumentNullException.ThrowIfNull(history);
        ArgumentNullException.ThrowIfNull(track);
        Society society = history.Society;
        ElectionOutcome outcome = track.Outcomes[index];
        if (outcome.CouldVote <= 0)
        {
            return "Nobody could vote.";
        }

        if (outcome.Voted <= 0 || outcome.Seats == 0)
        {
            return "Nobody came to vote.";
        }

        bool governs = society.FindElection(track.ElectionId)?.Governs ?? false;
        List<string> sentences = new List<string> { outcome.Seats == 1 ? OneWinner(society, outcome) : ManySeats(society, outcome, governs) };
        ElectionOutcome? before = index > 0 ? track.Outcomes[index - 1] : null;
        if (before != null && before.Government.Count > 0 && outcome.Government.Count > 0 && before.Government[0] != outcome.Government[0])
        {
            string what = governs ? "Power" : outcome.Law.HasOneWinner ? "The office" : "The majority";
            sentences.Add(what + " changes hands.");
        }

        if (outcome.RenewsOnlyAPart)
        {
            sentences.Add(outcome.SeatsRenewed + " of the seats were renewed.");
        }

        AddSurprises(society, outcome, sentences);
        return string.Join(" ", sentences);
    }

    /// <summary>A share as people write it.</summary>
    /// <param name="share">From 0 to 1.</param>
    /// <returns>For example "23.4 %".</returns>
    public static string Percent(double share)
    {
        return (share * 100).ToString("0.0", CultureInfo.InvariantCulture) + " %";
    }

    private static string OneWinner(Society society, ElectionOutcome outcome)
    {
        PartyScore winner = Best(outcome, score => score.Seats);
        string name = NameOf(society, winner.PartyId);
        if (outcome.Law.System == VotingSystem.Electors)
        {
            int all = 0;
            foreach (PartyScore score in outcome.Scores)
            {
                all += score.Electors;
            }

            return "Victory for " + name + " with " + winner.Electors + " of " + all + " electors, and " + Percent(winner.Share) + " of the votes.";
        }

        if (outcome.Law.System == VotingSystem.ByLot)
        {
            return "The lot falls on " + name + ".";
        }

        SecondRoundScore? second = outcome.SecondRound;
        if (second == null)
        {
            return "Victory for " + name + " with " + Percent(winner.Share) + " of the votes.";
        }

        bool firstWon = second.FirstPartyId == winner.PartyId;
        double share = firstWon ? second.FirstShare : 1 - second.FirstShare;
        string loser = NameOf(society, firstWon ? second.SecondPartyId : second.FirstPartyId);
        return "Victory for " + name + " in the second round against " + loser + ", " + Percent(share) + " to " + Percent(1 - share) + ".";
    }

    // The government always has a majority: Coalition.cs adds parties until it has one.
    private static string ManySeats(Society society, ElectionOutcome outcome, bool governs)
    {
        PartyScore first = Best(outcome, score => score.Seats);
        List<string> allies = new List<string>();
        foreach (string partyId in outcome.Government)
        {
            if (partyId != first.PartyId)
            {
                allies.Add(NameOf(society, partyId));
            }
        }

        string name = NameOf(society, first.PartyId);
        string seats = outcome.GovernmentSeats + " of " + outcome.Seats + " seats";
        if (allies.Count == 0)
        {
            return "Victory for " + name + ", " + (governs ? "governing alone" : "with a majority alone") + ": " + seats + ".";
        }

        return name + " in the lead, " + (governs ? "governing with " : "and a majority together with ") + Joined(allies) + ": " + seats + ".";
    }

    // What the numbers hide: a vote and seats that disagree, and polls that were wrong.
    private static void AddSurprises(Society society, ElectionOutcome outcome, List<string> sentences)
    {
        PartyScore mostVotes = Best(outcome, score => score.Votes);
        PartyScore mostSeats = Best(outcome, score => score.Seats);
        bool isWhole = !outcome.RenewsOnlyAPart;  // the seats of earlier elections say nothing about these votes
        if (isWhole && outcome.SecondRound == null && outcome.Law.System != VotingSystem.ByLot && mostVotes.Seats < mostSeats.Seats)
        {
            sentences.Add("Yet " + NameOf(society, mostVotes.PartyId) + " got the most votes.");
        }

        PartyScore polled = Best(outcome, score => score.Polled ?? -1);
        if (polled.Polled != null && polled.PartyId != mostVotes.PartyId)
        {
            sentences.Add("The polls were wrong: they put " + NameOf(society, polled.PartyId) + " first.");
        }
    }

    // The party with the highest of some number; the first one of the list on a tie.
    private static PartyScore Best(ElectionOutcome outcome, Func<PartyScore, double> number)
    {
        PartyScore best = outcome.Scores[0];
        foreach (PartyScore score in outcome.Scores)
        {
            if (number(score) > number(best))
            {
                best = score;
            }
        }

        return best;
    }

    private static string NameOf(Society society, string partyId)
    {
        return society.FindParty(partyId)?.NameInShort ?? "?";
    }

    private static string Joined(List<string> names)
    {
        return names.Count < 2 ? string.Concat(names) : string.Join(", ", names.GetRange(0, names.Count - 1)) + " and " + names[^1];
    }
}
