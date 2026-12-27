// Succession.cs
//
// WHAT: one succession that is on the map: who left which office of which
// state, and when; who took it; the law it is judged by; those who could have
// taken it under that law; and the warnings (SuccessionWarning.cs).

using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;

namespace Worldbuilder.Model.SuccessionRisks;

/// <summary>One succession and what was wrong with it (see the file header).</summary>
/// <param name="State">The state of the office.</param>
/// <param name="Office">The office.</param>
/// <param name="Seat">Who left it, and from which number it was free.</param>
/// <param name="Taker">Who took it.</param>
/// <param name="TakenAt">When they came: the number of the seat, or later when the office stayed empty.</param>
/// <param name="Law">The law it is judged by.</param>
/// <param name="Line">
/// Those who could take it under the law when it became free: the first in line
/// first, or the candidates of an election in no order. Empty when nobody could.
/// </param>
/// <param name="LineAt">
/// When that line was worked out: when the seat became free; or when it was taken,
/// for someone who became the lawful heir while it was empty.
/// </param>
public sealed record Succession(
    PoliticalState State, StateFunction Office, Vacancy Seat, Character Taker, double TakenAt, SuccessionLaw Law, IReadOnlyList<Character> Line, double LineAt)
{
    /// <summary>What was wrong, foreign inheritances first; empty when all was well.</summary>
    public IReadOnlyList<SuccessionWarning> Warnings { get; init; } = new List<SuccessionWarning>();

    /// <summary>The offices that whoever took it already held in other states; empty when there were none.</summary>
    public IReadOnlyList<SuccessionWarning> SecondOffices { get; init; } = new List<SuccessionWarning>();

    /// <summary>The lawful heir; null when nobody could inherit, or when the law names no heir (an election).</summary>
    public Character? Heir
    {
        get { return Law.NamesAnHeir && Line.Count > 0 ? Line[0] : null; }
    }

    /// <summary>The seat as it was when the line was worked out.</summary>
    public Vacancy SeatOfLine
    {
        get { return Seat with { At = LineAt }; }
    }
}

/// <summary>What to look at, and how to judge it.</summary>
/// <param name="UsualLaw">The law of the offices that have none of their own (StateFunction.Law).</param>
/// <param name="AgeOfMajority">Whoever comes to office under this age is a child.</param>
/// <param name="RulersOnly">True to look only at the heads of state, false for every office.</param>
public sealed record CheckChoices(SuccessionLaw UsualLaw, int AgeOfMajority, bool RulersOnly)
{
    /// <summary>The usual choices for crises: eldest child, men first, of age at 16, rulers only.</summary>
    public static readonly CheckChoices Usual = new CheckChoices(new SuccessionLaw(), 16, true);
}
