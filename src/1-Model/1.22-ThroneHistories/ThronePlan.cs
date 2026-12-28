// ThronePlan.cs
//
// WHAT: what the user asks for in "Generate people > A throne": which office,
// from when to when, who begins, the events. And the request: the plan with the
// map's characters, the shared choices (LineSettings) and the seed.
//
// AN OFFICE THAT DOES NOT EXIST YET (NewOffice): for a state that has no ruler,
// which is the project owner's first use: "too much work to create the first
// characters of a state". It is added together with its rulers.

using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MainLines;

namespace Worldbuilder.Model.ThroneHistories;

/// <summary>Who rules first.</summary>
public enum FirstRuler
{
    /// <summary>The founder of a new dynasty.</summary>
    NewDynasty,

    /// <summary>The lawful heir of the last holder of the office.</summary>
    HeirOfTheLast,

    /// <summary>A person of the map.</summary>
    PersonOfMap,
}

/// <summary>What is asked for (see the file header).</summary>
/// <param name="OfficeId">The office: one of the map, or NewOffice.</param>
/// <param name="From">When the first ruler begins.</param>
/// <param name="Until">The last year.</param>
public sealed record ThronePlan(string OfficeId, double From, double Until)
{
    /// <summary>The office to add, or null when it is on the map.</summary>
    public StateFunction? NewOffice { get; init; }

    /// <summary>Who rules first.</summary>
    public FirstRuler First { get; init; }

    /// <summary>For NewDynasty: its name, or "" to take one from the name lists.</summary>
    public string FirstDynastyName { get; init; } = "";

    /// <summary>For PersonOfMap: their ID.</summary>
    public string? FirstPersonId { get; init; }

    /// <summary>
    /// A first ruler who is on the map without children gets some, one of whom inherits, unless this is their ID: then
    /// none is made, and a relative inherits. An ID and not yes or no, because "the heir of the last one" may become
    /// somebody else when the years change. The user is asked when a new child contradicts
    /// a succession that is on the map (ContradictedSuccessions, subset 1.17).
    /// </summary>
    public string? ChildlessFirstId { get; init; }

    /// <summary>True when the last ruler still rules after the last year; false when they die in it.</summary>
    public bool LastStillRules { get; init; }

    /// <summary>True to save the law with the office.</summary>
    public bool SaveLaw { get; init; }

    /// <summary>What happens, in any order.</summary>
    public IReadOnlyList<ThroneEvent> Events { get; init; } = new List<ThroneEvent>();
}

/// <summary>All that is needed to make the history.</summary>
/// <param name="Book">The map's characters.</param>
/// <param name="Plan">What is asked for.</param>
/// <param name="Settings">The people, their names and the law.</param>
/// <param name="Seed">The seed: the same one and the same choices give the same history.</param>
public sealed record ThroneRequest(CharacterBook Book, ThronePlan Plan, LineSettings Settings, long Seed)
{
    /// <summary>The countries of the election simulator, for the events that ask for a vote.</summary>
    public ThroneVotes Votes { get; init; } = ThroneVotes.None;
}
