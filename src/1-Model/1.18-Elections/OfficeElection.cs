// OfficeElection.cs
//
// WHAT: the elections held for one office of a society: a parliament of 300
// seats, a president, a mayor. It has its own laws; the voters and the parties
// are those of the society.
//
// WHY THE OFFICE IS ONLY AN ID: the offices live with the characters (subset
// 1.9), which this subset does not know. Without an office on the map
// (OfficeId is null), the election can still be simulated.

using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Elections;

/// <summary>The elections for one office (see the file header).</summary>
/// <param name="Id">A unique ID ("el-...").</param>
/// <param name="Name">Its name, such as "Parliament".</param>
public sealed record OfficeElection(string Id, string Name)
{
    /// <summary>The ID of the office on the map ("fn-..."), or null.</summary>
    public string? OfficeId { get; init; }

    /// <summary>
    /// True when those who win it govern: power then wears them out
    /// (Society.WearOfPower). At most one election of a society has it.
    /// </summary>
    public bool Governs { get; init; }

    /// <summary>The laws: the first holds from the start, the others from their year, in the order of the years.</summary>
    public IReadOnlyList<ElectionLaw> Laws { get; init; } = new List<ElectionLaw> { new ElectionLaw() };

    /// <summary>Fields written by a newer app version, kept unchanged.</summary>
    public ExtraFields Extras { get; init; } = ExtraFields.None;

    /// <summary>The law in force in a year: the last one that has begun.</summary>
    /// <param name="year">The year.</param>
    /// <returns>The law.</returns>
    public ElectionLaw LawAt(double year)
    {
        ElectionLaw law = Laws[0];
        foreach (ElectionLaw later in Laws)
        {
            if (later.From != null && later.From.Value <= year)
            {
                law = later;
            }
        }

        return law;
    }
}
