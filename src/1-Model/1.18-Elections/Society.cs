// Society.cs
//
// WHAT: a country as its elections see it: how many people, their traits, the
// parties, what moves opinion, how good the polls are, and the elections held.
//
// THE PEOPLE are counted in groups of GroupSize people who change and vote
// together (the project owner's idea). The simulation does not follow the
// groups one by one: it keeps how many groups there are of each kind
// ("young Catholic workers: 41"), which gives the same chances and is much
// faster (subset 1.19, Population.cs).
//
// TIME: the simulation starts in the year Start and moves on by cycles of
// CycleYears until End. Years are the same numbers as those of the map's dates.
//
// LEANINGS: from -3 (never) to 3 (strongly for), under the key (party, value);
// an empty value means "everybody", so it is how strong the party is overall.
// The party TurnoutKey stands for "goes to vote".
//
// SETTINGS THAT CHANGE (since 0.103.0): the leanings, the levels, the polls, the
// growth and the chances of changing written here are those of the first year.
// Dated holds other ones for later years; between two years, a setting moves
// gradually (SettingsInTime.cs).
//
// THE FOUR LEVELS from 0 to 10 are explained where they are used (subset 1.19,
// Opinion.cs and Districts.cs): 0 switches them off.

using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Elections;

/// <summary>A country, its people, its parties and its elections (see the file header).</summary>
/// <param name="Id">A unique ID ("sy-...").</param>
/// <param name="Name">Its name.</param>
public sealed record Society(string Id, string Name)
{
    /// <summary>Stands for a party in <see cref="Leanings"/>: how likely each value is to go and vote.</summary>
    public const string TurnoutKey = "turnout";

    /// <summary>
    /// The rules of the simulation used, saved so that a country keeps its history. 1: all the parties share
    /// their luck, so one more party changes everything. 2 (0.99.0): each party has a luck of its own, so a
    /// party founded in 1950 changes nothing before 1950.
    /// </summary>
    public const int RulesNow = 2;

    /// <summary>The first rules where each party has a luck of its own.</summary>
    public const int RulesWithOwnLuck = 2;

    /// <summary>The state on the map ("st-..."), or null.</summary>
    public string? StateId { get; init; }

    /// <summary>The year it starts.</summary>
    public double Start { get; init; } = 1900;

    /// <summary>The year it ends.</summary>
    public double End { get; init; } = 2000;

    /// <summary>The years of one cycle.</summary>
    public double CycleYears { get; init; } = 1;

    /// <summary>How many people live there at the start.</summary>
    public double People { get; init; } = 1_000_000;

    /// <summary>How many people one group stands for: a smaller number gives finer results and less luck.</summary>
    public double GroupSize { get; init; } = 1000;

    /// <summary>The growth of the population in percent per year; may be negative.</summary>
    public double Growth { get; init; }

    /// <summary>The traits, in the order shown.</summary>
    public IReadOnlyList<Trait> Traits { get; init; } = new List<Trait>();

    /// <summary>The parties, in the order they sit, from left to right.</summary>
    public IReadOnlyList<Party> Parties { get; init; } = new List<Party>();

    /// <summary>Who likes which party, and who goes to vote; key: (party or <see cref="TurnoutKey"/>, value or "").</summary>
    public NumberTable Leanings { get; init; } = NumberTable.Empty;

    /// <summary>How many of those who can vote do it, in percent, before the leanings.</summary>
    public double Turnout { get; init; } = 70;

    /// <summary>0 to 10: how much the mood of the whole country swings from year to year.</summary>
    public double Swings { get; init; } = 3;

    /// <summary>0 to 10: how often scandals, successes and changes of side happen by themselves.</summary>
    public double Surprises { get; init; } = 3;

    /// <summary>0 to 10: how fast those who govern lose favour.</summary>
    public double WearOfPower { get; init; } = 3;

    /// <summary>0 to 10: how different two districts are from each other.</summary>
    public double LocalDifferences { get; init; } = 4;

    /// <summary>The events written by the user.</summary>
    public IReadOnlyList<OpinionEvent> Events { get; init; } = new List<OpinionEvent>();

    /// <summary>How many institutes publish a poll at each cycle; 0 for none.</summary>
    public int Institutes { get; init; } = 3;

    /// <summary>How many people each poll asks.</summary>
    public int PollSample { get; init; } = 1000;

    /// <summary>How far an institute is usually off for a party, in points of percentage, besides the luck of who is asked.</summary>
    public double PollSlant { get; init; } = 1.5;

    /// <summary>The elections, one per office.</summary>
    public IReadOnlyList<OfficeElection> Elections { get; init; } = new List<OfficeElection>();

    /// <summary>The settings written for later years, in the order of the years (see the file header).</summary>
    public IReadOnlyList<DatedSettings> Dated { get; init; } = new List<DatedSettings>();

    /// <summary>The number all the luck comes from: the same number gives the same history.</summary>
    public int Seed { get; init; } = 1;

    /// <summary>The rules of the simulation it was made with.</summary>
    public int Rules { get; init; } = RulesNow;

    /// <summary>Fields written by a newer app version, kept unchanged.</summary>
    public ExtraFields Extras { get; init; } = ExtraFields.None;

    /// <summary>A trait by ID.</summary>
    /// <param name="traitId">The ID.</param>
    /// <returns>The trait, or null.</returns>
    public Trait? FindTrait(string? traitId)
    {
        return new List<Trait>(Traits).Find(trait => trait.Id == traitId);
    }

    /// <summary>A party by ID.</summary>
    /// <param name="partyId">The ID.</param>
    /// <returns>The party, or null.</returns>
    public Party? FindParty(string? partyId)
    {
        return new List<Party>(Parties).Find(party => party.Id == partyId);
    }

    /// <summary>An election by ID.</summary>
    /// <param name="electionId">The ID.</param>
    /// <returns>The election, or null.</returns>
    public OfficeElection? FindElection(string? electionId)
    {
        return new List<OfficeElection>(Elections).Find(election => election.Id == electionId);
    }
}
