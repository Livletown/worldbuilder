// RegionSeats.cs
//
// WHAT: how many seats (or electors) each region has, before anybody counts who
// won them: by its people, by its voters, the same for each, or as the user wrote.
// A region is a value of the trait named in the law: a region, an estate, a wealth
// class, a substate of the map. Without one, the whole country is one region.

using System;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Model.ElectionRuns;

/// <summary>Shares seats between regions (see the file header).</summary>
internal sealed class RegionSeats
{
    private readonly Society society;
    private readonly ElectionLaw law;
    private readonly Ballot ballot;

    /// <summary>Prepares the sharing.</summary>
    /// <param name="society">The society.</param>
    /// <param name="law">The law in force.</param>
    /// <param name="ballot">The votes: they say who lives and votes where.</param>
    public RegionSeats(Society society, ElectionLaw law, Ballot ballot)
    {
        this.society = society;
        this.law = law;
        this.ballot = ballot;
    }

    /// <summary>True when the law names a trait whose values are regions.</summary>
    public bool HasRegions
    {
        get { return society.FindTrait(law.SeatsByTrait) is Trait trait && trait.Values.Count > 0; }
    }

    /// <summary>How many electors the regions have together.</summary>
    public int Electors
    {
        get { return law.Sharing == SeatSharing.Chosen && HasRegions ? ChosenSum() : Math.Clamp(law.ElectorCount, 1, ElectionLaw.MostSeats); }
    }

    private int ChosenSum()
    {
        double sum = 0;
        foreach (TraitValue value in society.FindTrait(law.SeatsByTrait)!.Values)
        {
            sum += Math.Max(0, law.SeatsOf.Of(value.Id));
        }

        return (int)Math.Clamp(Math.Round(sum), 1, ElectionLaw.MostSeats);
    }

    /// <summary>Shares seats between the regions.</summary>
    /// <param name="seats">How many.</param>
    /// <returns>The seats of each region, in their order; without regions, one number.</returns>
    public int[] Of(int seats)
    {
        double[] weights = new double[ballot.PeopleOfRegion.Length];
        double[] people = new double[weights.Length];
        int voting = 0;
        for (int region = 0; region < weights.Length; region++)
        {
            long voted = 0;
            foreach (long votes in ballot.VotesOfRegion[region])
            {
                voted += votes;
            }

            if (voted > 0)  // no seat for a region where nobody voted: it would stay empty
            {
                voting++;
                weights[region] = WeightOf(region);
                people[region] = ballot.PeopleOfRegion[region];
            }
        }

        if (Array.TrueForAll(weights, weight => weight <= 0))
        {
            weights = people;  // every number chosen is 0: an assembly without members would help nobody
        }

        return WithSomeForEach(weights, seats, voting);
    }

    private double WeightOf(int region)
    {
        return law.Sharing switch
        {
            SeatSharing.ByPeople => ballot.PeopleOfRegion[region],
            SeatSharing.ByVoters => ballot.CanVoteInRegion[region],
            SeatSharing.Chosen when HasRegions => Math.Max(0, law.SeatsOf.Of(society.FindTrait(law.SeatsByTrait)!.Values[region].Id)),
            _ => 1,
        };
    }

    // Some seats for each region at first (never more than there are), then the others in proportion.
    private int[] WithSomeForEach(double[] weights, int seats, int voting)
    {
        int each = HasRegions && voting > 0 && law.Sharing != SeatSharing.Chosen ? Math.Clamp(law.SeatsForEach, 0, seats / voting) : 0;
        int[] shared = SeatShares.ForRegions(weights, seats - (each * voting));
        for (int region = 0; region < shared.Length; region++)
        {
            shared[region] += weights[region] > 0 ? each : 0;
        }

        return shared;
    }
}
