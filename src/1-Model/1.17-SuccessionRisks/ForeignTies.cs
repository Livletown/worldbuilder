// ForeignTies.cs
//
// WHAT: the warnings of the group "foreign inheritance" for one person who
// takes, or would take, an office:
//   - they rule a state of another realm, or hold another office there;
//   - they are married to the ruler of another realm: a child of theirs could
//     inherit both;
//   - they are of another dynasty than the one who leaves.
//
// WHEN: at the number given, which is when the seat becomes free for an heir, and
// when they really came for whoever took it (perhaps years later).
//
// NOT FOREIGN: a state that the one who leaves already ruled as well. When a
// king of two realms dies, his son inherits both as before: nothing new.
//
// DYNASTIES: a branch counts as the same dynasty as the house it comes from, and
// two branches of one house as well (Valois and Bourbon, both from Capet).
// When one of the two people has no dynasty written, nothing is said.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;

namespace Worldbuilder.Model.SuccessionRisks;

/// <summary>Finds what ties a person to another realm (see the file header).</summary>
internal static class ForeignTies
{
    /// <summary>The warnings about one person who takes the office.</summary>
    /// <param name="book">The characters.</param>
    /// <param name="realms">Which states belong together.</param>
    /// <param name="succession">The succession.</param>
    /// <param name="person">The heir, or whoever took the office.</param>
    /// <param name="at">The number to look at (see the file header).</param>
    /// <returns>A new list, the most serious first.</returns>
    public static List<SuccessionWarning> Of(CharacterBook book, Realms realms, Succession succession, Character person, double at)
    {
        List<SuccessionWarning> warnings = new List<SuccessionWarning>();
        string name = book.WholeNameOf(person);
        foreach (StateFunction office in OfficesAbroad(book, realms, succession, person, at))
        {
            string state = realms.Find(office.StateId)!.Name;
            warnings.Add(office.IsHeadOfState
                ? new SuccessionWarning(WarningKind.ForeignRuler, name + " already rules " + state + ".")
                : new SuccessionWarning(WarningKind.ForeignOffice, name + " is " + office.ShownName + " in " + state + "."));
        }

        foreach (Character spouse in RulerSummaries.MarriedToAt(person.Id, book, at))
        {
            foreach (StateFunction office in OfficesAbroad(book, realms, succession, spouse, at))
            {
                if (office.IsHeadOfState && spouse.Id != succession.Seat.Before.Id)
                {
                    warnings.Add(new SuccessionWarning(WarningKind.ForeignMarriage,
                        name + " is married to " + book.WholeNameOf(spouse) + ", who rules " + realms.Find(office.StateId)!.Name + "."));
                }
            }
        }

        Lineage? before = book.FindLineage(succession.Seat.Before.LineageId);
        Lineage? after = book.FindLineage(person.LineageId);
        if (before != null && after != null && !AreOneHouse(book, before, after))
        {
            warnings.Add(new SuccessionWarning(WarningKind.OtherDynasty,
                name + " is of " + after.FullName + ", not " + before.FullName + "."));
        }

        // The throne abroad first, then the marriages, the other offices and the dynasty.
        warnings.Sort((a, b) => a.Kind.CompareTo(b.Kind));
        return warnings;
    }

    /// <summary>The offices that a person holds in other realms at a number (see "not foreign" in the file header).</summary>
    /// <param name="book">The characters.</param>
    /// <param name="realms">Which states belong together.</param>
    /// <param name="succession">The succession.</param>
    /// <param name="person">The person.</param>
    /// <param name="at">The number.</param>
    /// <returns>A new list; each office once.</returns>
    public static List<StateFunction> OfficesAbroad(CharacterBook book, Realms realms, Succession succession, Character person, double at)
    {
        List<StateFunction> offices = new List<StateFunction>();
        foreach (Holding holding in book.HoldingsOfCharacter(person.Id))
        {
            StateFunction? office = book.FindFunction(holding.FunctionId);
            if (office != null && !offices.Contains(office) && book.HoldsAt(holding, at)
                && realms.AreForeign(succession.State.Id, office.StateId, at) && !HeldBy(book, succession.Seat, office.Id))
            {
                offices.Add(office);
            }
        }

        return offices;
    }

    // Whether the one who leaves held this office too, until they left the seat at least.
    private static bool HeldBy(CharacterBook book, Vacancy seat, string officeId)
    {
        foreach (Holding holding in book.HoldingsOf(officeId))
        {
            bool started = holding.Start == null || holding.Start.Value < seat.At;
            if (holding.CharacterId == seat.Before.Id && started && (holding.LastNumber(seat.Before) ?? double.PositiveInfinity) >= seat.At)
            {
                return true;
            }
        }

        return false;
    }

    private static bool AreOneHouse(CharacterBook book, Lineage first, Lineage second)
    {
        HashSet<string> olderThanFirst = WithOlderHouses(book, first);
        olderThanFirst.IntersectWith(WithOlderHouses(book, second));
        return olderThanFirst.Count > 0;
    }

    // A house and all those it comes from.
    private static HashSet<string> WithOlderHouses(CharacterBook book, Lineage house)
    {
        HashSet<string> found = new HashSet<string>(StringComparer.Ordinal);
        Queue<Lineage> toLookAt = new Queue<Lineage>();
        toLookAt.Enqueue(house);
        while (toLookAt.Count > 0)
        {
            Lineage next = toLookAt.Dequeue();
            if (!found.Add(next.Id))
            {
                continue;
            }

            foreach (string? olderId in new[] { next.FirstParentId, next.SecondParentId })
            {
                Lineage? older = book.FindLineage(olderId);
                if (older != null)
                {
                    toLookAt.Enqueue(older);
                }
            }
        }

        return found;
    }
}
