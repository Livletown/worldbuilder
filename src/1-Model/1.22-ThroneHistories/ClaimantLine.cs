// ClaimantLine.cs
//
// WHAT: a line that claims the throne, as the events know it before any person is made: by
// the event in which it lost the throne. One event can leave two of them:
//   - the line that loses the throne in the event itself (Fate);
//   - when that line returns later, the family that ruled until then (RulersFate).

using System;

namespace Worldbuilder.Model.ThroneHistories;

/// <summary>A line that claims the throne (see the file header).</summary>
/// <param name="Lost">The event.</param>
/// <param name="AfterReturn">True for the family that had to leave when the line of the event returned.</param>
public sealed record ClaimantLine(ThroneEvent Lost, bool AfterReturn)
{
    /// <summary>What other events call it (ThroneEvent.TakerLineId).</summary>
    public string Id
    {
        get { return AfterReturn ? Lost.Id + "/rulers" : Lost.Id; }
    }

    /// <summary>When it lost the throne; infinity as long as the user has not typed the year of the return.</summary>
    public double From
    {
        get { return AfterReturn ? Lost.FateYear ?? double.PositiveInfinity : Lost.Year; }
    }

    /// <summary>What it does, if no later event brings it to the throne.</summary>
    public LawfulFate Fate
    {
        get { return AfterReturn ? Lost.RulersFate : Lost.Fate; }
    }

    /// <summary>When it returns, gives up or dies out, or null.</summary>
    public double? FateYear
    {
        get { return AfterReturn ? null : Lost.FateYear; }
    }
}
