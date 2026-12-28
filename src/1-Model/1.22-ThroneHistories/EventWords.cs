// EventWords.cs
//
// WHAT: the words for the kinds of events and their answers, for the window
// and for the messages. In the model, so that the tests and the checks
// (ThroneCheck.cs) name an event as the user reads it.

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
            _ => "The ruler dies, and the next one is elected.",
        };
    }

    /// <summary>Who takes the throne, in words.</summary>
    /// <param name="taker">The answer.</param>
    /// <returns>A few words.</returns>
    public static string Of(ThroneTaker taker)
    {
        return taker switch
        {
            ThroneTaker.LawfulHeir => "The lawful heir",
            ThroneTaker.Relative => "A relative",
            ThroneTaker.NewDynasty => "A new dynasty",
            ThroneTaker.DynastyOfMap => "A dynasty of the map",
            ThroneTaker.PersonOfMap => "A person of the map",
            _ => "The winner of a vote",
        };
    }

    /// <summary>What the lawful line does, in words.</summary>
    /// <param name="fate">The answer.</param>
    /// <returns>A few words.</returns>
    public static string Of(LawfulFate fate)
    {
        return fate switch
        {
            LawfulFate.Accepts => "Accepts it",
            LawfulFate.DiesOut => "Claims it, dies out",
            LawfulFate.GivesUp => "Claims it, gives up",
            _ => "Claims it, returns",
        };
    }
}
