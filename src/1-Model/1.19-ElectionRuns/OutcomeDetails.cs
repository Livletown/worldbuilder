// OutcomeDetails.cs
//
// WHAT: two details of an election (ElectionOutcome): what each region gave, and
// which part of the seats was renewed.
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
