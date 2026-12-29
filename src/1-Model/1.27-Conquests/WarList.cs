// WarList.cs
//
// WHAT: the wars between states: the relations (World > States...) whose kind
// is a war. It says which kinds look like wars, which wars were fought in a
// stretch of time, and whether two states were enemies in it.
//
// WHY A GUESS FROM THE NAME: the kinds of relation are made by the user
// ("War", "Guerre de succession", "Trade"); the map file does not say which of
// them is a war. The names are searched for the word in a few languages, and
// the Conquests window shows the kinds with ticks, so that a wrong guess
// costs one click.
//
// WHY LEAGUES DO NOT COUNT: the members of a league are on the same side, even
// when the kind of the league is a war (a coalition).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Model.Conquests;

/// <summary>The wars between states (see the file header).</summary>
public sealed class WarList
{
    // War in English, French, Dutch/German, Spanish/Portuguese/Italian, and near synonyms.
    private static readonly string[] WarWords =
    {
        "guerre", "krieg", "oorlog", "guerra", "conflict", "conflit", "konflikt", "invasion", "hostil", "rebellion", "revolt",
    };

    private readonly List<StateRelation> wars = new List<StateRelation>();

    /// <summary>Gathers the wars.</summary>
    /// <param name="book">The relations between states.</param>
    /// <param name="warKindIds">The kinds of relation that are wars.</param>
    public WarList(CharacterBook book, IReadOnlyCollection<string> warKindIds)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(warKindIds);
        HashSet<string> kinds = new HashSet<string>(warKindIds, StringComparer.Ordinal);
        foreach (StateRelation relation in book.Relations)
        {
            if (kinds.Contains(relation.KindId))
            {
                wars.Add(relation);
            }
        }
    }

    /// <summary>The kinds of relation whose name says that they are wars.</summary>
    /// <param name="book">The kinds.</param>
    /// <returns>Their IDs. Example: "War" and "Guerre civile", not "Warm friendship".</returns>
    public static List<string> GuessWarKinds(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        List<string> found = new List<string>();
        foreach (RelationKind kind in book.RelationKinds)
        {
            if (LooksLikeWar(kind.Name))
            {
                found.Add(kind.Id);
            }
        }

        return found;
    }

    /// <summary>The wars fought at some moment after a number and until another one, included.</summary>
    /// <param name="after">The first number (minus infinity for the start).</param>
    /// <param name="until">The last number.</param>
    /// <returns>A new list.</returns>
    public List<StateRelation> Between(double after, double until)
    {
        return wars.FindAll(war => IsFought(war, after, until));
    }

    /// <summary>True when a state of one list and a state of the other were enemies after a number and until another one.</summary>
    /// <param name="one">A state and those above it.</param>
    /// <param name="other">Another state and those above it.</param>
    /// <param name="after">The first number.</param>
    /// <param name="until">The last number, included.</param>
    /// <returns>True for enemies.</returns>
    public bool AreEnemies(IReadOnlyList<string> one, IReadOnlyList<string> other, double after, double until)
    {
        ArgumentNullException.ThrowIfNull(one);
        ArgumentNullException.ThrowIfNull(other);
        foreach (StateRelation war in wars)
        {
            string? side = SideOf(one, war.FirstStateId, war.SecondStateId);
            string? otherSide = SideOf(other, war.FirstStateId, war.SecondStateId);
            if (side != null && otherSide != null && side != otherSide && IsFought(war, after, until))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Which of two enemies a state obeys: the first of them met going up from
    /// it. A vassal fights beside its overlord [inferred], unless it is itself
    /// one of the two (a revolt against that overlord).
    /// </summary>
    /// <param name="chain">The state and those above it, the smallest first.</param>
    /// <param name="firstId">One enemy.</param>
    /// <param name="secondId">The other one.</param>
    /// <returns>One of the two IDs, or null for neither.</returns>
    public static string? SideOf(IReadOnlyList<string> chain, string firstId, string secondId)
    {
        ArgumentNullException.ThrowIfNull(chain);
        foreach (string stateId in chain)
        {
            if (stateId == firstId || stateId == secondId)
            {
                return stateId;
            }
        }

        return null;
    }

    // The end of a relation is not part of it: a war from 1200 to 1210 is over in 1210.
    private static bool IsFought(StateRelation war, double after, double until)
    {
        return (war.Span.Start ?? double.NegativeInfinity) <= until && (war.Span.End ?? double.PositiveInfinity) > after;
    }

    // "war" and "wars" only as whole words: "Ward" and "Warm" are not wars.
    private static bool LooksLikeWar(string name)
    {
        string lower = name.ToLowerInvariant();
        foreach (string word in WarWords)
        {
            if (lower.Contains(word, StringComparison.Ordinal))
            {
                return true;
            }
        }

        string letters = "";
        foreach (char c in lower)
        {
            letters += char.IsLetter(c) ? c : ' ';
        }

        string[] words = letters.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return Array.IndexOf(words, "war") >= 0 || Array.IndexOf(words, "wars") >= 0;
    }
}
