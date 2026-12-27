// AncestorCouples.cs
//
// WHAT: turns the people the user chose as ancestors into the couples that
// begin the families: each ancestor with their latest spouse, if any. Two
// chosen people married to each other are ONE couple.
//
// It also gives a new dynasty to the couples that have none ("The Lords of
// X" need a name to be told apart): FoundDynasties makes the lineages and a
// book in which the ancestors and their descendants belong to them (FoundedDynasty.cs in 1.9).
// The map itself changes only with "Keep" (AddFamilyCommand, 1.5).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Generators;

/// <summary>An ancestor and their latest spouse (both null fields when never married).</summary>
/// <param name="Founder">The ancestor chosen.</param>
/// <param name="Marriage">Their latest marriage without a divorce, or null.</param>
/// <param name="Partner">The spouse of that marriage, or null.</param>
public sealed record AncestorCouple(Character Founder, Marriage? Marriage, Character? Partner);

/// <summary>The couples of the chosen ancestors (see the file header).</summary>
public static class AncestorCouples
{
    /// <summary>The couples of these people, in their order; unknown IDs are left out.</summary>
    /// <param name="book">The characters.</param>
    /// <param name="ancestorIds">The people chosen.</param>
    /// <returns>A new list, shorter than the IDs when two of them are married to each other.</returns>
    public static List<AncestorCouple> Of(CharacterBook book, IReadOnlyList<string> ancestorIds)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(ancestorIds);
        List<AncestorCouple> couples = new List<AncestorCouple>();
        HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (string id in ancestorIds)
        {
            Character? founder = book.Find(id);
            if (founder == null || seen.Contains(id))
            {
                continue;
            }

            (Marriage? marriage, Character? partner) = LatestMarriage(book, founder);
            seen.Add(id);
            if (partner != null && LatestMarriage(book, partner).Partner?.Id == id)
            {
                seen.Add(partner.Id);
            }

            couples.Add(new AncestorCouple(founder, marriage, partner));
        }

        return couples;
    }

    /// <summary>
    /// A person's latest marriage without a divorce. A marriage without a year
    /// counts as the earliest; between equal years, the one entered last wins.
    /// </summary>
    /// <param name="book">The characters.</param>
    /// <param name="person">The person.</param>
    /// <returns>The marriage and the spouse, or nulls.</returns>
    internal static (Marriage? Marriage, Character? Partner) LatestMarriage(CharacterBook book, Character person)
    {
        Marriage? existing = null;
        foreach (Marriage marriage in book.MarriagesOf(person.Id))
        {
            double married = marriage.Married.Number ?? double.NegativeInfinity;
            double latest = existing?.Married.Number ?? double.NegativeInfinity;
            if (marriage.Divorced.IsUnknown && (existing == null || married >= latest))
            {
                existing = marriage;
            }
        }

        return (existing, existing == null ? null : book.Find(existing.OtherThan(person.Id)));
    }

    /// <summary>True for an unmarried ancestor who died before the youngest marriage age: no family begins with them.</summary>
    /// <param name="couple">The ancestor.</param>
    /// <param name="birth">Their birth number (known or assumed).</param>
    /// <param name="settings">The numbers (marriage age).</param>
    /// <returns>True when no family begins with them.</returns>
    internal static bool DiedTooYoung(AncestorCouple couple, double birth, LineageSettings settings)
    {
        return couple.Partner == null && couple.Founder.Death.Number <= birth + settings.MarriageAgeMin;
    }

    /// <summary>Gives a new dynasty to each couple in which neither has one (see the file header).</summary>
    /// <param name="request">The ancestors, and the title, rule, colours and names of new dynasties.</param>
    /// <returns>The characters with these dynasties, the dynasties, and a remark for the user, or "".</returns>
    public static (CharacterBook Book, List<FoundedDynasty> Founded, string Note) FoundDynasties(FamilySetRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        // Its own random numbers, so that the families drawn from the same seed do not depend on this step.
        LineageNamer namer = new LineageNamer(request, new SeededRandom(unchecked(request.Seed + 7919)));
        CharacterBook book = request.Book;
        LineageSettings settings = request.Settings.Checked();
        List<FoundedDynasty> founded = new List<FoundedDynasty>();
        foreach (AncestorCouple couple in Of(book, request.AncestorIds))
        {
            double birth = couple.Founder.Birth.Number ?? request.AncestorBirthIfUnknown;
            if (couple.Founder.LineageId != null || couple.Partner?.LineageId != null || DiedTooYoung(couple, birth, settings))
            {
                continue;
            }

            MapColour colour = LineageNamer.ColourOf(request.Colours, founded.Count);
            string name = namer.NameFor(book, couple.Founder, birth);
            Lineage lineage = new Lineage(StableIds.NewLineageId(), name, colour)
            {
                Label = request.Label,
                Rule = request.Rule,
                Founded = couple.Marriage?.Married ?? CharacterDate.Unknown,
            };
            founded.Add(new FoundedDynasty(couple.Founder.Id, lineage));
        }

        return (FoundedDynasty.AddTo(book, founded), founded, namer.Note);
    }
}
