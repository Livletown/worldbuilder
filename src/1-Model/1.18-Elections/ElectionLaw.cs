// ElectionLaw.cs
//
// WHAT: the law of one election from a year on: how long a term lasts, who can
// vote, and how votes become seats. An election has a law for the start, and
// one more for each reform (OfficeElection.Laws).
//
// WHY THE WAYS OF VOTING ARE A FIXED LIST: turning votes into seats is a
// calculation, too long to be built with blocks (the project owner's choice).
// "Who can vote" is made of conditions, so it is built freely (VoterRule.cs).

using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Elections;

/// <summary>How votes become seats.</summary>
public enum VotingSystem
{
    /// <summary>Several seats: each party gets seats in proportion to its votes.</summary>
    Proportional,

    /// <summary>Several seats: the first party gets a share of the seats at once, the others are shared in proportion.</summary>
    ProportionalWithBonus,

    /// <summary>Several seats: one seat per district, for whoever comes first there.</summary>
    DistrictsOneRound,

    /// <summary>Several seats: one seat per district, with a second round between the first two when nobody has half of the votes.</summary>
    DistrictsTwoRounds,

    /// <summary>One seat for the whole country, for whoever comes first.</summary>
    OneWinnerOneRound,

    /// <summary>One seat for the whole country, with a second round between the first two when nobody has half of the votes.</summary>
    OneWinnerTwoRounds,

    /// <summary>Several seats: in each region, the first party takes all the seats at stake there (the Senate of the United States).</summary>
    RegionsFirst,

    /// <summary>One seat: each region has electors, all for the first party there; the most electors win (the President of the United States).</summary>
    Electors,

    /// <summary>One or several seats, drawn by lot among those who can vote (the Council of Athens).</summary>
    ByLot,
}

/// <summary>How the seats are shared between the values of a trait (regions, estates...) before anybody votes.</summary>
public enum SeatSharing
{
    /// <summary>In proportion to the people who live there.</summary>
    ByPeople,

    /// <summary>In proportion to those who can vote.</summary>
    ByVoters,

    /// <summary>The same number for each, as for the three estates of a kingdom.</summary>
    Same,

    /// <summary>The numbers written by the user, one for each (<see cref="ElectionLaw.SeatsOf"/>).</summary>
    Chosen,
}

/// <summary>The law of an election from a year on (see the file header).</summary>
public sealed record ElectionLaw
{
    /// <summary>The most seats of one election.</summary>
    public const int MostSeats = 5000;

    /// <summary>The year from which it holds, or null for the first law, which holds from the start.</summary>
    public double? From { get; init; }

    /// <summary>The years between two elections.</summary>
    public double TermYears { get; init; } = 5;

    /// <summary>How votes become seats.</summary>
    public VotingSystem System { get; init; } = VotingSystem.Proportional;

    /// <summary>How many seats (1 for a single winner). An election tied to an office takes the seats of the office instead.</summary>
    public int Seats { get; init; } = 100;

    /// <summary>For the proportional systems: parties with less than this percentage of the votes get no seat.</summary>
    public double Threshold { get; init; }

    /// <summary>For <see cref="VotingSystem.ProportionalWithBonus"/>: the percentage of the seats given to the first party at once.</summary>
    public double Bonus { get; init; } = 25;

    /// <summary>The trait whose values each elect their own seats (regions, estates), or null for the whole country together.</summary>
    public string? SeatsByTrait { get; init; }

    /// <summary>With <see cref="SeatsByTrait"/>: how many seats each value gets.</summary>
    public SeatSharing Sharing { get; init; } = SeatSharing.ByPeople;

    /// <summary>With <see cref="SeatsByTrait"/>: seats that each value gets at first, before the others are shared. Example: 2 electors for each state.</summary>
    public int SeatsForEach { get; init; }

    /// <summary>For <see cref="SeatSharing.Chosen"/>: the seats of each value, under its ID. When their sum is not the number of seats, they are followed in proportion.</summary>
    public NumberTable SeatsOf { get; init; } = NumberTable.Empty;

    /// <summary>For <see cref="VotingSystem.Electors"/>: how many electors there are. With <see cref="SeatSharing.Chosen"/>, the sum of the numbers written counts instead.</summary>
    public int ElectorCount { get; init; } = 100;

    /// <summary>
    /// In how many parts the seats are renewed, one part at each election. 1: all at once. 3: a third of them each
    /// time, so that a seat lasts three times <see cref="TermYears"/>.
    /// </summary>
    public int Parts { get; init; } = 1;

    /// <summary>True when voting is a duty: nearly everybody then goes to vote.</summary>
    public bool Compulsory { get; init; }

    /// <summary>Who can vote.</summary>
    public RuleGroup WhoVotes { get; init; } = RuleGroup.Everybody;

    /// <summary>Who can be elected; when it says nothing, whoever can vote (<see cref="SittingRule"/>).</summary>
    public RuleGroup WhoCanSit { get; init; } = RuleGroup.Everybody;

    /// <summary>How much voters prefer the parties whose candidates are like them, from 0 to 100.</summary>
    public double LikeThemselves { get; init; }

    /// <summary>Fields written by a newer app version, kept unchanged.</summary>
    public ExtraFields Extras { get; init; } = ExtraFields.None;

    /// <summary>True for the systems that elect one person.</summary>
    public bool HasOneWinner
    {
        get { return IsForOneWinner(System); }
    }

    /// <summary>Whether a system elects one person.</summary>
    /// <param name="system">The system.</param>
    /// <returns>True for the two "one winner" systems and the electors.</returns>
    public static bool IsForOneWinner(VotingSystem system)
    {
        return system == VotingSystem.OneWinnerOneRound || system == VotingSystem.OneWinnerTwoRounds || system == VotingSystem.Electors;
    }

    /// <summary>Whether a system can fill a number of seats.</summary>
    /// <param name="system">The system.</param>
    /// <param name="seats">The number of seats.</param>
    /// <returns>True when it can; drawing by lot works for any number.</returns>
    public static bool Fits(VotingSystem system, int seats)
    {
        return system == VotingSystem.ByLot || IsForOneWinner(system) == (seats == 1);
    }

    /// <summary>
    /// The same law for another number of seats: one seat needs a system with one
    /// winner, several seats one without. The rounds, or the regions, are kept.
    /// </summary>
    /// <param name="seats">The number of seats, 1 or more.</param>
    /// <returns>The law.</returns>
    public ElectionLaw ForSeats(int seats)
    {
        VotingSystem system = System;
        if (!Fits(System, seats))
        {
            system = System switch
            {
                VotingSystem.DistrictsTwoRounds => VotingSystem.OneWinnerTwoRounds,
                VotingSystem.OneWinnerTwoRounds => VotingSystem.DistrictsTwoRounds,
                VotingSystem.RegionsFirst => VotingSystem.Electors,
                VotingSystem.Electors => VotingSystem.RegionsFirst,
                _ => seats == 1 ? VotingSystem.OneWinnerOneRound : VotingSystem.Proportional,
            };
        }

        return seats == Seats && system == System ? this : this with { Seats = seats, System = system };
    }
}
