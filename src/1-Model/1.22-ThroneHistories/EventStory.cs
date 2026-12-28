// EventStory.cs
//
// WHAT: tells what happened in an event, in one or two short sentences with the
// names: "Hugh Ardent is overthrown and dies. Odo Marl takes the throne. Three claimants
// follow until 1160, when Robert Ardent takes it back."
//
// WHY: the user asks for events "without bothering with the characters"; this is
// where they read who the characters became, before keeping them.
//
// WHY THE NAMES ARE WRITTEN LAST: Harold I is only "the first" once a second Harold
// has ruled, which may be a century after the event. While the history is made, a
// person stands in the sentence as their ID between two marks (NameLater);
// WithNames puts the names once every ruler is known.

using System.Collections.Generic;
using System.Globalization;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MainLines;

namespace Worldbuilder.Model.ThroneHistories;

/// <summary>Writes the outcome of the events (see the file header).</summary>
internal static class EventStory
{
    // A control character: nobody can type it in a name.
    private const char Mark = '\u0002';

    /// <summary>What stands for a person until the names are written (see the file header).</summary>
    /// <param name="personId">The person.</param>
    /// <returns>The ID between two marks.</returns>
    public static string NameLater(string personId)
    {
        return Mark + personId + Mark;
    }

    /// <summary>Writes the names, with the numbers of the rulers.</summary>
    /// <param name="words">Sentences made here.</param>
    /// <param name="book">The book with the whole history.</param>
    /// <param name="officeId">The throne, whose numbers count.</param>
    /// <returns>The sentences to show.</returns>
    public static string WithNames(string words, CharacterBook book, string officeId)
    {
        // Cut at the marks, every second part is an ID: "", "ch-1", " dies. ", "ch-2", " inherits."
        string[] parts = words.Split(Mark);
        for (int i = 1; i < parts.Length; i += 2)
        {
            parts[i] = book.WholeNameOf(book.Find(parts[i])!, officeId);
        }

        return string.Concat(parts);
    }

    /// <summary>What happened to the ruler, and who took the throne.</summary>
    /// <param name="world">The people.</param>
    /// <param name="happened">The event.</param>
    /// <param name="last">The last reign before it.</param>
    /// <param name="takerId">Who took the throne.</param>
    /// <param name="lawful">The lawful heir, or null.</param>
    /// <param name="plan">The plan.</param>
    /// <returns>The sentences.</returns>
    public static string Tell(LineWorld world, ThroneEvent happened, LineSpan last, string takerId, Character? lawful, ThronePlan plan)
    {
        string ruler = Name(world, last.PersonId);
        string words = happened.Kind switch
        {
            ThroneEventKind.Coup => ruler + (last.DiesThen ? " is overthrown and dies." : " is overthrown."),
            ThroneEventKind.Abdication => ruler + " gives up the throne.",
            _ => ruler + (last.DiesThen ? " dies." : " loses the throne: someone who was on the map keeps their dates."),
        };
        if (happened.Kind == ThroneEventKind.DynastyEnds)
        {
            words = words.TrimEnd('.') + ", the last of the line.";
        }

        if (happened.Kind == ThroneEventKind.Interregnum)
        {
            words += " Nobody rules until " + CharacterDate.NumberText(happened.TakenFrom) + ".";
        }

        double? age = LifeSpan.AgeAt(world.Person(takerId), happened.TakenFrom);
        string years = age == null ? "" : ", " + CharacterDate.NumberText(System.Math.Floor(age.Value)) + ",";
        string how = happened.Kind == ThroneEventKind.Election ? " is elected"
            : lawful?.Id == takerId || happened.Kind == ThroneEventKind.DaughterInherits ? " inherits" : " takes the throne";
        words += " " + Name(world, takerId) + OtherHouse(world, takerId, last.PersonId) + years + how;
        bool passedOver = lawful != null && lawful.Id != takerId && happened.Kind != ThroneEventKind.Interregnum;
        return words + (passedOver && last.DiesThen ? " instead of " + Name(world, lawful!.Id) + "." : ".");
    }

    /// <summary>How the throne ended.</summary>
    /// <param name="world">The people.</param>
    /// <param name="happened">The event.</param>
    /// <param name="last">The last reign before it.</param>
    /// <returns>The sentences.</returns>
    public static string TellNoThrone(LineWorld world, ThroneEvent happened, LineSpan last)
    {
        return HowItEnded(happened) + ": " + Name(world, last.PersonId) + (last.DiesThen ? " dies" : " loses the throne")
            + (happened.EmptyUntil == null ? ", and there is no ruler any more." : ", and there is no ruler until " + CharacterDate.NumberText(happened.TakenFrom) + ".");
    }

    // "The state becomes a republic", or the name the user typed.
    private static string HowItEnded(ThroneEvent happened)
    {
        return happened.Reason switch
        {
            NoThroneReason.Occupation => "The state is occupied",
            NoThroneReason.Republic => "The state becomes a republic",
            _ => EventWords.InsteadOfThrone(happened),
        };
    }

    /// <summary>Who comes to the throne when no family claimed it meanwhile (EventMakerNoThrone.cs).</summary>
    /// <param name="world">The people.</param>
    /// <param name="personId">Who.</param>
    /// <returns>A sentence that begins with a space.</returns>
    public static string TellNextRuler(LineWorld world, string personId)
    {
        return " " + Name(world, personId) + " rules then.";
    }

    /// <summary>When the law keeps the throne in no family: the last ruler has no line that claims it.</summary>
    /// <param name="world">The people.</param>
    /// <param name="rulerId">The last ruler.</param>
    /// <returns>A sentence that begins with a space.</returns>
    public static string TellNoFamily(LineWorld world, string rulerId)
    {
        return " This law keeps the throne in no family: the family of " + Name(world, rulerId) + " does not claim it.";
    }

    /// <summary>Which other line takes the throne back after a time without one.</summary>
    /// <param name="world">The people.</param>
    /// <param name="personId">Who.</param>
    /// <param name="year">When.</param>
    /// <returns>A sentence that begins with a space.</returns>
    public static string TellReturn(LineWorld world, string personId, double year)
    {
        string? house = world.Book.FindLineage(world.Person(personId).LineageId)?.FullName;
        return " " + Name(world, personId) + (house == null ? "" : " of " + house) + " takes it back in " + CharacterDate.NumberText(year) + ".";
    }

    /// <summary>What the claimants did.</summary>
    /// <param name="world">The people.</param>
    /// <param name="fate">How it ends.</param>
    /// <param name="claims">The claimants.</param>
    /// <param name="until">When it ends.</param>
    /// <returns>A sentence that begins with a space.</returns>
    public static string TellClaims(LineWorld world, LawfulFate fate, List<LineSpan> claims, double until)
    {
        string first = Name(world, claims[0].PersonId);
        string who = claims.Count == 1
            ? " " + first + " claims it"
            : " " + first + " claims it, then " + (claims.Count - 1).ToString(CultureInfo.InvariantCulture) + (claims.Count == 2 ? " heir" : " heirs");
        string year = CharacterDate.NumberText(until);
        string last = claims.Count == 1 ? "they" : Name(world, claims[claims.Count - 1].PersonId);
        return who + fate switch
        {
            LawfulFate.Returns => ", until " + last + (claims.Count == 1 ? " take it back in " : " takes it back in ") + year + ".",
            LawfulFate.GivesUp => ", and the claim is given up in " + year + ".",
            LawfulFate.GoesOn => ", and the claim goes on.",
            _ => ", and the line dies out in " + year + ".",
        };
    }

    // " of House Carrow" when the dynasty changes: two people often have the same first name.
    private static string OtherHouse(LineWorld world, string takerId, string rulerId)
    {
        string? dynasty = world.Person(takerId).LineageId;
        Lineage? house = dynasty == world.Person(rulerId).LineageId ? null : world.Book.FindLineage(dynasty);
        return house == null ? "" : " of " + house.FullName;
    }

    private static string Name(LineWorld world, string id)
    {
        return NameLater(world.Person(id).Id);
    }
}
