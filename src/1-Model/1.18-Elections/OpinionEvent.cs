// OpinionEvent.cs
//
// WHAT: an event written by the user that moves opinion for or against a
// party: "1848, Bread riots, against the Conservatives, strong, among
// Workers". Its effect fades with the years. The simulation also makes up
// events of its own (Society.Surprises).

using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Elections;

/// <summary>An event that moves opinion (see the file header).</summary>
/// <param name="Id">A unique ID ("ev-...").</param>
/// <param name="Year">When it happens.</param>
/// <param name="Name">Its name.</param>
/// <param name="PartyId">The party it helps or harms.</param>
public sealed record OpinionEvent(string Id, double Year, string Name, string PartyId)
{
    /// <summary>From -3 (a disaster for the party) to 3 (a triumph).</summary>
    public double Strength { get; init; } = -2;

    /// <summary>The trait of the only people it moves, or null for everybody.</summary>
    public string? OnlyTrait { get; init; }

    /// <summary>With <see cref="OnlyTrait"/>: the value of the only people it moves.</summary>
    public string? OnlyValue { get; init; }

    /// <summary>Fields written by a newer app version, kept unchanged.</summary>
    public ExtraFields Extras { get; init; } = ExtraFields.None;
}
