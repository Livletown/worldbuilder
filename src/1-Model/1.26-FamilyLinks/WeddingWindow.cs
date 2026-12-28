// WeddingWindow.cs
//
// WHAT: the years in which two people can marry: both grown up, alive, and free.
//
// THE SAME TWO may marry again after a divorce.
//
// FREE MEANS: after the end of every earlier marriage (divorce or death), and without
// a later wedding on the map while the new husband or wife is still alive. A couple with a child whose
// wedding was not written down counts as married, as in MapSpouses.cs (1.10), unless
// the child was born out of wedlock.
//
// DEATHS THAT ARE NOT WRITTEN: the person is taken to reach the longest lifespan.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;

namespace Worldbuilder.Model.FamilyLinks;

/// <summary>When two people can marry (see the file header).</summary>
/// <param name="Years">The years, or null when they never can.</param>
/// <param name="Problem">Why not, a whole sentence; "" when they can.</param>
internal sealed record WeddingWindow(PossibleYears? Years, string Problem)
{
    /// <summary>Works out the years. Both people have a year of birth.</summary>
    /// <param name="book">The characters.</param>
    /// <param name="one">One person.</param>
    /// <param name="other">The other one.</param>
    /// <param name="numbers">The marriage ages and lifespans.</param>
    /// <returns>The years, or why there are none.</returns>
    public static WeddingWindow Between(CharacterBook book, Character one, Character other, LineageSettings numbers)
    {
        (Character younger, Character elder) = one.Birth.Number >= other.Birth.Number ? (one, other) : (other, one);
        double grownUp = younger.Birth.Number!.Value + numbers.MarriageAgeMin;
        double firstDeath = Math.Min(DeathOf(one, numbers), DeathOf(other, numbers));
        double last = Math.Floor(firstDeath - 1);  // both live at least a year after the wedding
        if (grownUp > last)
        {
            Character first = DeathOf(one, numbers) <= DeathOf(other, numbers) ? one : other;
            string problem = first == elder
                ? Name(book, elder) + " dies in " + Number(firstDeath) + ", before " + Name(book, younger) + " is grown up."
                : Name(book, younger) + " dies too young to marry.";
            return new WeddingWindow(null, problem);
        }

        if (book.MarriagesOf(one.Id).Exists(marriage => marriage.Joins(other.Id) && marriage.Divorced.Number == null) || HaveChildAsCouple(book, one, other))
        {
            return new WeddingWindow(null, Name(book, one) + " and " + Name(book, other) + " are married already.");
        }

        double start = grownUp;
        foreach (Character person in new[] { one, other })
        {
            foreach ((double from, double until, string spouseId) in UnionsOf(book, person, numbers))
            {
                if (from < firstDeath && until + 1 > start)
                {
                    start = until + 1;
                    if (start > last)
                    {
                        string spouse = book.Find(spouseId) is Character known ? Name(book, known) : "someone else";
                        return new WeddingWindow(null, Name(book, person) + " is married to " + spouse + " until " + Number(until) + ", and " + Number(firstDeath) + " is the year of the first death.");
                    }
                }
            }
        }

        return new WeddingWindow(new PossibleYears(Math.Ceiling(start), last), "");
    }

    /// <summary>The years in which a man and a woman can have a child, married or not: both grown up and alive, the woman not too old.</summary>
    /// <param name="one">One of them, with a year of birth.</param>
    /// <param name="other">The other one.</param>
    /// <param name="numbers">The ages.</param>
    /// <returns>The years, or null when there are none.</returns>
    public static PossibleYears? YearsForChild(Character one, Character other, LineageSettings numbers)
    {
        Character mother = one.Sex == Sex.Female ? one : other;
        double first = Math.Ceiling(Math.Max(one.Birth.Number!.Value, other.Birth.Number!.Value) + numbers.MarriageAgeMin + 1);
        double lastTogether = Math.Min(DeathOf(one, numbers), DeathOf(other, numbers));
        double last = Math.Floor(Math.Min(mother.Birth.Number!.Value + numbers.LastChildAge, lastTogether));
        return first <= last ? new PossibleYears(first, last) : null;
    }

    /// <summary>The year of death, or the longest life when it is not written.</summary>
    /// <param name="person">Someone with a year of birth.</param>
    /// <param name="numbers">The lifespans.</param>
    /// <returns>The number.</returns>
    public static double DeathOf(Character person, LineageSettings numbers)
    {
        return person.Death.Number ?? (person.Birth.Number!.Value + numbers.LifespanMax);
    }

    // A child who was not born out of wedlock, and no wedding on the map: it was not written down.
    private static bool HaveChildAsCouple(CharacterBook book, Character one, Character other)
    {
        return !book.MarriagesOf(one.Id).Exists(marriage => marriage.Joins(other.Id))
            && book.ChildrenOf(one.Id, adoptive: false).Exists(child => !child.OutOfWedlock && (child.FatherId == other.Id || child.MotherId == other.Id));
    }

    // Every marriage, written or not: from when, until when, with whom.
    private static List<(double From, double Until, string SpouseId)> UnionsOf(CharacterBook book, Character person, LineageSettings numbers)
    {
        List<(double From, double Until, string SpouseId)> unions = new List<(double From, double Until, string SpouseId)>();
        double ownDeath = DeathOf(person, numbers);
        foreach (Marriage marriage in book.MarriagesOf(person.Id))
        {
            string spouseId = marriage.OtherThan(person.Id);
            unions.Add((marriage.Married.Number ?? double.NegativeInfinity, marriage.Divorced.Number ?? EndWith(spouseId), spouseId));
        }

        foreach (Character child in book.ChildrenOf(person.Id, adoptive: false))
        {
            string? otherParent = child.FatherId == person.Id ? child.MotherId : child.FatherId;
            if (otherParent != null && !child.OutOfWedlock && !unions.Exists(union => union.SpouseId == otherParent))
            {
                unions.Add(((child.Birth.Number - 1) ?? double.NegativeInfinity, EndWith(otherParent), otherParent));
            }
        }

        unions.Sort((a, b) => a.From.CompareTo(b.From));
        return unions;

        double EndWith(string spouseId)
        {
            Character? spouse = book.Find(spouseId);
            return spouse?.Death.Number ?? (spouse?.Birth.Number == null ? ownDeath : Math.Min(ownDeath, DeathOf(spouse, numbers)));
        }
    }

    private static string Name(CharacterBook book, Character person)
    {
        return book.ShortNameOf(person);
    }

    private static string Number(double year)
    {
        return CharacterDate.NumberText(Math.Floor(year));
    }
}
