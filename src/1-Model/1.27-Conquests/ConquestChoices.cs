// ConquestChoices.cs
//
// WHAT: what the user wants to see in the Conquests view: since when, in which
// colours, for which state, which kinds of change, and which parts of the fronts.
//
// WHY NOT SAVED IN THE MAP: like the zoom, it is a way of looking at the map
// [inferred]; the map file does not change.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Conquests;

/// <summary>What the colours of the Conquests view say.</summary>
public enum ConquestColours
{
    /// <summary>The colour of the state that gained, with stripes of the one that lost.</summary>
    Who,

    /// <summary>One colour for each kind of change.</summary>
    How,

    /// <summary>From light to dark, the date at which the province was gained.</summary>
    When,
}

/// <summary>The choices of the Conquests view (see the file header).</summary>
/// <param name="StatesId">The States attribute looked at.</param>
/// <param name="FromDateId">The first date, or null for the start.</param>
public sealed record ConquestChoices(string StatesId, string? FromDateId)
{
    /// <summary>What the colours say.</summary>
    public ConquestColours ColourBy { get; init; } = ConquestColours.Who;

    /// <summary>The one state whose gains and losses are shown, or null for all.</summary>
    public string? FocusStateId { get; init; }

    /// <summary>The kinds of change left pale.</summary>
    public IReadOnlyCollection<LandChangeKind> HiddenKinds { get; init; } = Array.Empty<LandChangeKind>();

    /// <summary>The kinds of relation that count as wars.</summary>
    public IReadOnlyCollection<string> WarKindIds { get; init; } = Array.Empty<string>();

    /// <summary>True for the front line of each war.</summary>
    public bool ShowFronts { get; init; } = true;

    /// <summary>True for the arrows that show how the fronts moved.</summary>
    public bool ShowArrows { get; init; } = true;

    /// <summary>True for the front at each date during a war, not only before and after.</summary>
    public bool ShowSteps { get; init; }

    /// <summary>True for a front between any two states when one took land from the other, even without a war written down.</summary>
    public bool FrontsWithoutWar { get; init; }
}
