// ThroneVote.cs
//
// WHAT: which vote of the election simulator (World > Elections) gives the throne in the
// event "Election", and WHO STANDS for each party of that country.
//
// WHY PARTIES NEED SOMEBODY WHO STANDS FOR THEM: the simulator elects parties, a throne needs a person. So
// the user says beforehand whom each party puts forward (a relative, a dynasty of
// the map...), and the votes decide which of them rules. The vote itself: ThroneVotes.cs.

using System;
using System.Collections.Generic;
using System.Linq;

namespace Worldbuilder.Model.ThroneHistories;

/// <summary>Whom a party puts forward.</summary>
/// <param name="PartyId">The party of the simulator.</param>
/// <param name="Taker">Who takes the throne when it wins; never ElectionWinner.</param>
public sealed record VoteCamp(string PartyId, ThroneTaker Taker)
{
    /// <summary>For DynastyOfMap: the dynasty's ID.</summary>
    public string? DynastyId { get; init; }

    /// <summary>For PersonOfMap: the person's ID.</summary>
    public string? PersonId { get; init; }

    /// <summary>For NewDynasty: its name, or "" to take one from the name lists.</summary>
    public string NewDynastyName { get; init; } = "";

    /// <summary>Whom a party puts forward as long as the user has not said it: all of them someone else.</summary>
    /// <param name="partyId">The party.</param>
    /// <param name="place">Its place in the list, 0 for the first one.</param>
    /// <returns>The lawful heir for the first party, a relative for the second, new dynasties for the others.</returns>
    public static VoteCamp Usual(string partyId, int place)
    {
        ThroneTaker taker = place switch
        {
            0 => ThroneTaker.LawfulHeir,
            1 => ThroneTaker.Relative,
            _ => ThroneTaker.NewDynasty,
        };
        return new VoteCamp(partyId, taker);
    }
}

/// <summary>A vote that gives a throne (see the file header).</summary>
/// <param name="SocietyId">The country of the simulator.</param>
/// <param name="ElectionId">Which of its elections: its law says who can vote and how.</param>
/// <param name="Camps">Who stands for each party; a party that is missing gets <see cref="VoteCamp.Usual"/>.</param>
public sealed record ThroneVote(string SocietyId, string ElectionId, IReadOnlyList<VoteCamp> Camps)
{
    /// <summary>Who may stand for a party, the first answers being the most likely ones.</summary>
    public static IReadOnlyList<ThroneTaker> TakersOfCamps { get; } = new[]
    {
        ThroneTaker.LawfulHeir, ThroneTaker.Relative, ThroneTaker.NewDynasty, ThroneTaker.DynastyOfMap, ThroneTaker.PersonOfMap,
    };

    /// <summary>Who stands for a party, if the user said it.</summary>
    /// <param name="partyId">The party.</param>
    /// <returns>The camp, or null.</returns>
    public VoteCamp? CampOf(string partyId)
    {
        return Camps.FirstOrDefault(camp => camp.PartyId == partyId);
    }

    // C# compares the lists of two records by asking "is it the same list?". The window reads its boxes
    // anew each time and must find the same event again, so the camps are compared one by one.

    /// <summary>Whether two votes say the same.</summary>
    /// <param name="other">The other one.</param>
    /// <returns>True when everything is equal, each camp included.</returns>
    public bool Equals(ThroneVote? other)
    {
        return other != null && SocietyId == other.SocietyId && ElectionId == other.ElectionId && Camps.SequenceEqual(other.Camps);
    }

    /// <summary>The number that goes with <see cref="Equals(ThroneVote?)"/>: equal votes have the same one.</summary>
    /// <returns>The number.</returns>
    public override int GetHashCode()
    {
        return HashCode.Combine(SocietyId, ElectionId, Camps.Count);
    }
}
