// Succession.cs
//
// WHAT: one succession looked at: who leaves which office of which state, and
// when; the line of succession; who really took the office, when history
// already says it; and the warnings (SuccessionWarning.cs).

using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;

namespace Worldbuilder.Model.SuccessionRisks;

/// <summary>One succession and what may go wrong in it (see the file header).</summary>
/// <param name="State">The state of the office.</param>
/// <param name="Office">The office.</param>
/// <param name="Seat">Who leaves it, and from which number it is free.</param>
/// <param name="Line">Those who may take it under the law, the first in line first; empty when nobody can.</param>
/// <param name="Taker">Who really took it, or null when that is not known or not looked at.</param>
public sealed record Succession(PoliticalState State, StateFunction Office, Vacancy Seat, IReadOnlyList<Character> Line, Character? Taker)
{
    /// <summary>What may go wrong, foreign inheritances first; empty when all is well.</summary>
    public IReadOnlyList<SuccessionWarning> Warnings { get; init; } = new List<SuccessionWarning>();

    /// <summary>The first in line, or null when nobody can inherit.</summary>
    public Character? Heir
    {
        get { return Line.Count == 0 ? null : Line[0]; }
    }
}

/// <summary>What to look for, and under which law.</summary>
/// <param name="Law">
/// The law of succession, the same for every office. A rule that draws the
/// next holder at random has no heir to judge: use one that follows the family
/// tree, or the eldest of the dynasty.
/// </param>
/// <param name="AgeOfMajority">Under this age, an heir is a child.</param>
/// <param name="RulersOnly">True to look only at the heads of state, false for every office.</param>
public sealed record CheckChoices(SuccessionLaw Law, int AgeOfMajority, bool RulersOnly)
{
    /// <summary>The choices at first: eldest child, men first, of age at 16, rulers only.</summary>
    public static readonly CheckChoices Usual = new CheckChoices(new SuccessionLaw(), 16, true);
}
