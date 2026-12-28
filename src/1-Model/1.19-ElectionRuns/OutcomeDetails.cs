// OutcomeDetails.cs
//
// WHAT: three details of an election (ElectionOutcome): what each region gave,
// which part of the seats was renewed, and who was elected.
// WHY: the seats of a whole country hide them. A president of the United States is
// understood state by state, and people elected for six years keep their seat when
// another third of the Senate is renewed (1.20 needs it to say who sits until when).

using System.Collections.Generic;

namespace Worldbuilder.Model.ElectionRuns;

/// <summary>What one region (or estate, or substate) gave in an election.</summary>
/// <param name="ValueId">The value of the trait whose values are the regions.</param>
/// <param name="Seats">The seats, or the electors, won there by each party (all of the society's, in its order).</param>
public sealed record RegionScore(string ValueId, IReadOnlyList<int> Seats);

/// <summary>One part of the seats, renewed by an election.</summary>
/// <param name="Part">Its number, from 0 on.</param>
/// <param name="Seats">The seats won in it by each party (all of the society's, in its order).</param>
public sealed record PartWon(int Part, IReadOnlyList<int> Seats);

/// <summary>People elected together who are alike: of one party, one region and one kind.</summary>
/// <param name="Party">The place of their party in the society.</param>
/// <param name="Region">The place of their region in its trait; -1 when their seats belong to no region.</param>
/// <param name="Values">The place of their value for each trait of the society, in its order.</param>
/// <param name="Count">How many they are.</param>
public sealed record ElectedGroup(int Party, int Region, IReadOnlyList<int> Values, int Count)
{
    /// <summary>Which part of the seats they won, from 0 on: it says when their term ends (<see cref="PartWon"/>).</summary>
    public int Part { get; init; }
}
