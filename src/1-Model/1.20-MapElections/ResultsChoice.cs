// ResultsChoice.cs
//
// WHAT: what the user wants on the map from the results of a country's elections
// (the small panel "Put on the map..."), and what was done.

namespace Worldbuilder.Model.MapElections;

/// <summary>What to put on the map.</summary>
public sealed record ResultsChoice
{
    /// <summary>Fill the linked offices with elected people.</summary>
    public bool People { get; init; } = true;

    /// <summary>Give the elected people the traits of the country (religion, estate...), as attributes of characters.</summary>
    public bool Traits { get; init; } = true;

    /// <summary>Write each election and each reform as an event of the timeline.</summary>
    public bool Events { get; init; } = true;

    /// <summary>Give the country's state the value "Ruling party", from each change of power on.</summary>
    public bool RulingParty { get; init; } = true;

    /// <summary>Colour the provinces by the party that comes first there, at each election.</summary>
    public bool Provinces { get; init; }

    /// <summary>Only the elections of this year; null for all of them.</summary>
    public double? OnlyYear { get; init; }

    /// <summary>How many women among 100 elected people.</summary>
    public int WomenPercent { get; init; } = 50;

    /// <summary>The election whose votes colour the provinces; null for the one that governs, or else the first.</summary>
    public string? ProvincesOf { get; init; }

    /// <summary>Whether a year is one of those wanted.</summary>
    /// <param name="year">The year of an election.</param>
    /// <returns>True when it is.</returns>
    public bool Wants(double year)
    {
        return OnlyYear == null || OnlyYear.Value == year;
    }
}
