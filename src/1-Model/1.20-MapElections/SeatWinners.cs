// SeatWinners.cs
//
// WHAT: the people that one election drew (ElectedGroup, 1.19), one by one, in a
// mixed order, to give them a name and a life. A sitting member who is elected again
// takes the place of one of them, of the same party and the same region: the seat of
// Ohio stays with somebody of Ohio.
//
// PARTS: when a third of a senate is renewed each time, the seats of one third are kept
// apart from the others, because their terms do not end in the same year.

using System.Collections.Generic;
using Worldbuilder.Model.ElectionRuns;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.Generators;

namespace Worldbuilder.Model.MapElections;

/// <summary>The winners of one election who have no name yet (see the file header).</summary>
internal sealed class SeatWinners
{
    private readonly Dictionary<(string PartyId, int Part), List<ElectedGroup>> left = new Dictionary<(string PartyId, int Part), List<ElectedGroup>>();

    /// <summary>Takes the winners of an election.</summary>
    /// <param name="society">The country.</param>
    /// <param name="outcome">The election.</param>
    /// <param name="random">The luck that mixes them.</param>
    public SeatWinners(Society society, ElectionOutcome outcome, SeededRandom random)
    {
        foreach (ElectedGroup group in outcome.Elected)
        {
            (string PartyId, int Part) party = (society.Parties[group.Party].Id, group.Part);
            left.TryAdd(party, new List<ElectedGroup>());
            for (int i = 0; i < group.Count; i++)
            {
                left[party].Insert(random.NextBelow(left[party].Count + 1), group with { Count = 1 });
            }
        }
    }

    /// <summary>Takes the next winner of a party.</summary>
    /// <param name="partyId">The party.</param>
    /// <param name="part">The part of the seats.</param>
    /// <returns>The winner, or null when all are taken.</returns>
    public ElectedGroup? Next(string partyId, int part)
    {
        List<ElectedGroup> winners = left.GetValueOrDefault((partyId, part)) ?? new List<ElectedGroup>();
        return winners.Count == 0 ? null : Taken(winners, winners.Count - 1);
    }

    /// <summary>Gives the seat of a winner to a member who sits already.</summary>
    /// <param name="partyId">The party.</param>
    /// <param name="part">The part of the seats.</param>
    /// <param name="region">The region of the member, or -1.</param>
    /// <returns>True when there was such a seat.</returns>
    public bool GiveBack(string partyId, int part, int region)
    {
        List<ElectedGroup> winners = left.GetValueOrDefault((partyId, part)) ?? new List<ElectedGroup>();
        int found = winners.FindIndex(winner => winner.Region == region);
        if (found < 0)
        {
            return false;
        }

        Taken(winners, found);
        return true;
    }

    private static ElectedGroup Taken(List<ElectedGroup> winners, int index)
    {
        ElectedGroup winner = winners[index];
        winners.RemoveAt(index);
        return winner;
    }
}
