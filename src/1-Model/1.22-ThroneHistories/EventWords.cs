// EventWords.cs
//
// WHAT: the words for the kinds of events and their answers, for the window
// and for the messages. In the model, so that the tests and the checks
// (ThroneCheck.cs) name an event as the user reads it.

using System;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Model.ThroneHistories;

/// <summary>Names of the events (see the file header).</summary>
public static class EventWords
{
    /// <summary>The name of a kind.</summary>
    /// <param name="kind">The kind.</param>
    /// <param name="law">The law: where women come first, it is a son who inherits against the custom.</param>
    /// <returns>One to three words.</returns>
    public static string Of(ThroneEventKind kind, SuccessionLaw law)
    {
        bool womenFirst = law?.Sexes is SuccessionSexes.WomenFirst or SuccessionSexes.WomenOnly;
        return kind switch
        {
            ThroneEventKind.ChildRuler => "Child ruler",
            ThroneEventKind.DaughterInherits => womenFirst ? "A son inherits" : "A daughter inherits",
            ThroneEventKind.DisputedSuccession => "Disputed succession",
            ThroneEventKind.DynastyEnds => "Dynasty dies out",
            ThroneEventKind.Coup => "Coup",
            ThroneEventKind.Abdication => "Abdication",
            ThroneEventKind.SuddenDeath => "Sudden death",
            ThroneEventKind.Interregnum => "Interregnum",
            ThroneEventKind.NoThrone => "Occupation, republic",
            _ => "Election",
        };
    }

    /// <summary>What a kind means, in one sentence.</summary>
    /// <param name="kind">The kind.</param>
    /// <returns>The sentence.</returns>
    public static string Meaning(ThroneEventKind kind)
    {
        return kind switch
        {
            ThroneEventKind.ChildRuler => "The ruler dies and a child inherits.",
            ThroneEventKind.DaughterInherits => "The ruler leaves no child of the sex the law puts first, only of the other one, who takes the throne. If the law excludes them, the lawful heir may claim it.",
            ThroneEventKind.DisputedSuccession => "The ruler dies, and someone else takes the throne before the lawful heir.",
            ThroneEventKind.DynastyEnds => "The ruler dies and nobody of their family is left: another family takes the throne.",
            ThroneEventKind.Coup => "The ruler is overthrown.",
            ThroneEventKind.Abdication => "The ruler gives the throne to the lawful heir and lives on.",
            ThroneEventKind.SuddenDeath => "The ruler dies in this very year; the lawful heir inherits.",
            ThroneEventKind.Interregnum => "The ruler dies, and nobody rules for some years.",
            ThroneEventKind.NoThrone => "There is no ruler any more, for some years or for good: the state is occupied, or becomes a republic. The family that ruled claims the throne, and it or another line takes it back in the year you choose.",
            _ => "The ruler dies, and the next one is elected.",
        };
    }

    /// <summary>Who takes the throne, in words.</summary>
    /// <param name="taker">The answer.</param>
    /// <param name="kind">The kind of the event: after a republic, it is a whole family that comes back.</param>
    /// <returns>A few words.</returns>
    public static string Of(ThroneTaker taker, ThroneEventKind kind)
    {
        return taker switch
        {
            ThroneTaker.LawfulHeir when kind == ThroneEventKind.NoThrone => "The last ruling family",
            ThroneTaker.LawfulHeir => "The lawful heir",
            ThroneTaker.Relative => "A relative",
            ThroneTaker.NewDynasty => "A new dynasty",
            ThroneTaker.DynastyOfMap => "A dynasty of the map",
            ThroneTaker.PersonOfMap => "A person of the map",
            ThroneTaker.ClaimantLine => "A line that claims it",
            _ => "The winner of a vote",
        };
    }

    /// <summary>Why there is no throne, in words.</summary>
    /// <param name="reason">The answer.</param>
    /// <returns>A few words.</returns>
    public static string Of(NoThroneReason reason)
    {
        return reason switch
        {
            NoThroneReason.Occupation => "An occupation",
            NoThroneReason.Republic => "A republic",
            _ => "Something else",
        };
    }

    /// <summary>What stands in the place of the reigns after an event NoThrone.</summary>
    /// <param name="one">The event.</param>
    /// <returns>For example "Republic", or the name the user typed.</returns>
    public static string InsteadOfThrone(ThroneEvent one)
    {
        ArgumentNullException.ThrowIfNull(one);
        string name = one.ReasonName.Trim();
        return one.Reason switch
        {
            NoThroneReason.Occupation => "Occupation",
            NoThroneReason.Republic => "Republic",
            _ => name.Length == 0 ? "No ruler" : name,
        };
    }

    /// <summary>The event in which a line lost the throne, in words.</summary>
    /// <param name="line">The line.</param>
    /// <param name="law">The law (see <see cref="Of(ThroneEventKind, SuccessionLaw)"/>).</param>
    /// <returns>For example "Coup of 1120", "Republic of 1200" or "Return of 1140".</returns>
    public static string LostIn(ClaimantLine line, SuccessionLaw law)
    {
        ArgumentNullException.ThrowIfNull(line);
        ThroneEvent lost = line.Lost;
        string what = line.AfterReturn ? "Return" : lost.Kind == ThroneEventKind.NoThrone ? InsteadOfThrone(lost) : Of(lost.Kind, law);
        return what + " of " + CharacterDate.NumberText(line.From);
    }

    /// <summary>What the line that loses the throne does, in words.</summary>
    /// <param name="fate">The answer.</param>
    /// <returns>A few words.</returns>
    public static string Of(LawfulFate fate)
    {
        return fate switch
        {
            LawfulFate.Accepts => "Accepts it",
            LawfulFate.DiesOut => "Claims it, dies out",
            LawfulFate.GivesUp => "Claims it, gives up",
            LawfulFate.GoesOn => "Claims it, goes on",
            _ => "Claims it, returns",
        };
    }
}
