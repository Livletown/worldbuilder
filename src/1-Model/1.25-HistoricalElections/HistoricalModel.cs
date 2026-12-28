// HistoricalModel.cs
//
// WHAT: the description of elections as they were held once: who lived there, who
// voted, for which offices, how votes became seats, and the parties of the time.
//
// WHY A DESCRIPTION AND NOT A Society: a society is made of IDs (its own tribes, its
// own ages). A model must also fit a country that has other tribes, so it only says
// what KIND of thing it needs (TraitRole), and ModelFit.cs finds it.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Model.HistoricalElections;

/// <summary>When a model was in use.</summary>
public enum HistoricalEra
{
    /// <summary>Before 500.</summary>
    Ancient,

    /// <summary>500 to 1500.</summary>
    Medieval,

    /// <summary>1500 to 1815.</summary>
    EarlyModern,

    /// <summary>1815 to 1914.</summary>
    Nineteenth,

    /// <summary>1914 to 1990.</summary>
    Twentieth,

    /// <summary>In use now.</summary>
    Today,
}

/// <summary>Where a model was in use.</summary>
public enum HistoricalPlace
{
    /// <summary>Europe.</summary>
    Europe,

    /// <summary>The Americas.</summary>
    Americas,

    /// <summary>Asia.</summary>
    Asia,

    /// <summary>Africa.</summary>
    Africa,

    /// <summary>Oceania.</summary>
    Oceania,
}

/// <summary>Who has a voice, from the fewest to the most. A model has the first one that fits.</summary>
public enum Franchise
{
    /// <summary>A few people chosen by their function: electors, cardinals, chiefs.</summary>
    AFewElectors,

    /// <summary>Those born to it: citizens, nobles, an estate, a colour.</summary>
    ByBirth,

    /// <summary>Those who own or pay enough.</summary>
    ByWealth,

    /// <summary>All grown men.</summary>
    AllMen,

    /// <summary>All grown women and men.</summary>
    AllAdults,
}

/// <summary>What a trait is for in a model.</summary>
public enum TraitRole
{
    /// <summary>Where people live: tribes, cantons, districts. The substates of a state fit.</summary>
    Region,

    /// <summary>How old they are.</summary>
    Age,

    /// <summary>Men and women.</summary>
    Sex,

    /// <summary>Their order: nobles, clergy, commoners.</summary>
    Estate,

    /// <summary>What they own or pay.</summary>
    Wealth,

    /// <summary>Free, citizen, enslaved, elector...</summary>
    Status,

    /// <summary>Their religion.</summary>
    Religion,

    /// <summary>Their origin, as the law of the time saw it.</summary>
    Origin,
}

/// <summary>A value of a trait in a model.</summary>
/// <param name="Name">Its name.</param>
/// <param name="Share">Its share of the people; the shares of a trait need not add up to 100.</param>
/// <param name="Years">For ages only: how many years people stay in it.</param>
public sealed record ModelValue(string Name, double Share, double Years = 0);

/// <summary>A trait of the people in a model.</summary>
/// <param name="Role">What it is for.</param>
/// <param name="Name">Its name.</param>
/// <param name="Values">Its values.</param>
public sealed record ModelTrait(TraitRole Role, string Name, IReadOnlyList<ModelValue> Values);

/// <summary>A party or a faction of the time.</summary>
/// <param name="Name">Its name.</param>
/// <param name="Colour">Its colour (<see cref="ElectionColours"/>).</param>
/// <param name="Likings">Who likes it, from -3 to 3; the value "" stands for everybody.</param>
public sealed record ModelParty(string Name, int Colour, IReadOnlyList<(string Value, double Points)> Likings);

/// <summary>A condition to vote: one of these values.</summary>
/// <param name="Role">The trait it is about.</param>
/// <param name="Values">The names of the values that can vote.</param>
public sealed record ModelCondition(TraitRole Role, IReadOnlyList<string> Values);

/// <summary>An office of a model and the law of its elections.</summary>
/// <param name="Name">Its name.</param>
/// <param name="System">How votes become seats.</param>
/// <param name="Seats">How many seats; 0 when each region has the same number (<see cref="SeatsEach"/>).</param>
/// <param name="Term">The years between two elections.</param>
public sealed record ModelOffice(string Name, VotingSystem System, int Seats, double Term)
{
    /// <summary>With no fixed number of seats: how many each region has. Example: 2 for the Senate of the United States.</summary>
    public int SeatsEach { get; init; }

    /// <summary>The trait whose values each elect their own seats, or null for the whole country together.</summary>
    public TraitRole? SeatsBy { get; init; }

    /// <summary>How the seats are shared between them.</summary>
    public SeatSharing Sharing { get; init; } = SeatSharing.ByPeople;

    /// <summary>For <see cref="SeatSharing.Chosen"/>: the seats of each value of the model's own trait, by its name.</summary>
    public IReadOnlyList<(string Value, int Seats)> SeatsOf { get; init; } = Array.Empty<(string, int)>();

    /// <summary>Seats, or electors, that each region gets before the others are shared.</summary>
    public int ForEach { get; init; }

    /// <summary>For <see cref="VotingSystem.Electors"/>: how many electors there are; 0 for one per region.</summary>
    public int Electors { get; init; }

    /// <summary>The percentage of the votes under which a party gets no seat.</summary>
    public double Threshold { get; init; }

    /// <summary>For a proportional vote with a bonus: the percentage of the seats given to the first party.</summary>
    public double Bonus { get; init; }

    /// <summary>In how many parts the seats are renewed.</summary>
    public int Parts { get; init; } = 1;

    /// <summary>True when voting is a duty.</summary>
    public bool Compulsory { get; init; }

    /// <summary>True when those who win it govern.</summary>
    public bool Governs { get; init; }

    /// <summary>The age from which people vote; 0 for no condition.</summary>
    public int VotingAge { get; init; }

    /// <summary>The other conditions to vote, all of them needed.</summary>
    public IReadOnlyList<ModelCondition> Voters { get; init; } = Array.Empty<ModelCondition>();

    /// <summary>The age from which people can be elected; 0 when the law had no other rule than for voting.</summary>
    public int SittingAge { get; init; }

    /// <summary>The other conditions to be elected; null for those to vote. Example: women chose, men sat.</summary>
    public IReadOnlyList<ModelCondition>? Sitters { get; init; }

    /// <summary>Who has a voice, to sort the offices.</summary>
    public Franchise Franchise { get; init; } = Franchise.AllAdults;
}

/// <summary>Elections as they were held once (see the file header).</summary>
/// <param name="Id">Its ID in the app, never saved in a map.</param>
/// <param name="Name">Its name, such as "Athens".</param>
/// <param name="Era">When.</param>
/// <param name="Place">Where.</param>
/// <param name="Year">A year when these rules held (negative before our era).</param>
/// <param name="Years">The years, in words.</param>
public sealed record HistoricalModel(string Id, string Name, HistoricalEra Era, HistoricalPlace Place, int Year, string Years)
{
    /// <summary>How it worked, in two or three sentences.</summary>
    public string Summary { get; init; } = "";

    /// <summary>What the simulator does otherwise than history.</summary>
    public string Simplified { get; init; } = "";

    /// <summary>The page to read more, in Wikipedia.</summary>
    public string ReadMore { get; init; } = "";

    /// <summary>How many people lived there, roughly.</summary>
    public double People { get; init; } = 1_000_000;

    /// <summary>How many of those who could vote did, in percent, roughly.</summary>
    public double Turnout { get; init; } = 70;

    /// <summary>0 to 10: how much the mood of the country swings (<see cref="Society.Swings"/>).</summary>
    public double Swings { get; init; } = 3;

    /// <summary>How many institutes publish polls.</summary>
    public int Institutes { get; init; }

    /// <summary>What told people apart.</summary>
    public IReadOnlyList<ModelTrait> Traits { get; init; } = Array.Empty<ModelTrait>();

    /// <summary>The parties of the time.</summary>
    public IReadOnlyList<ModelParty> Parties { get; init; } = Array.Empty<ModelParty>();

    /// <summary>What was elected.</summary>
    public IReadOnlyList<ModelOffice> Offices { get; init; } = Array.Empty<ModelOffice>();

    /// <summary>A trait of the model by its role.</summary>
    /// <param name="role">The role.</param>
    /// <returns>The trait, or null.</returns>
    public ModelTrait? FindTrait(TraitRole role)
    {
        return new List<ModelTrait>(Traits).Find(trait => trait.Role == role);
    }
}
