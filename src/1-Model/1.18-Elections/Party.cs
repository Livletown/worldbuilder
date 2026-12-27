// Party.cs
//
// WHAT: one party (or faction, or candidate's camp) that people can vote for.
// How much each group likes it stands in the society (Society.Leanings).
//
// From and Until: a party that is founded or dissolved during the history
// can only be voted for between the two years.

using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Elections;

/// <summary>One party (see the file header).</summary>
/// <param name="Id">A unique ID ("pa-...").</param>
/// <param name="Name">Its name, such as "Liberals".</param>
public sealed record Party(string Id, string Name)
{
    /// <summary>Its colour in the pictures.</summary>
    public MapColour Colour { get; init; } = ElectionColours.At(0);

    /// <summary>The year it is founded (included), or null: it is there from the start.</summary>
    public double? From { get; init; }

    /// <summary>The year it is dissolved (excluded), or null: never.</summary>
    public double? Until { get; init; }

    /// <summary>Fields written by a newer app version, kept unchanged.</summary>
    public ExtraFields Extras { get; init; } = ExtraFields.None;

    /// <summary>Whether people can vote for it in a year.</summary>
    /// <param name="year">The year.</param>
    /// <returns>True from its foundation until its end.</returns>
    public bool ExistsAt(double year)
    {
        return (From == null || From.Value <= year) && (Until == null || year < Until.Value);
    }
}
