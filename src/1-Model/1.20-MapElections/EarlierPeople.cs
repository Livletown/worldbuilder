// EarlierPeople.cs
//
// WHAT: takes away the people that an earlier "Put on the map" elected, before
// new ones are elected. They all leave the office. Then a person the user did
// nothing with disappears, and one the user worked on stays among the characters.
//
// HOW TO KNOW WHETHER THE USER WORKED ON SOMEBODY: a family, another office,
// notes, a portrait... are easy to see. A changed name or date is not: what the
// app wrote at first is gone. So the ID of an elected person ends with a mark, a
// number worked out from the name, the sex and the dates given at first. When the
// person of today would get another mark, the user has changed something. A second mark,
// before it, does the same for their traits (since 0.101.0): "...-traits3n51207-8812...".
// It also says how many traits were given: with fewer today, an attribute was removed
// from the map, and this is not work on the person.

using System;
using System.Collections.Generic;
using System.Globalization;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.ElectionRuns;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Model.MapElections;

/// <summary>Takes away the people elected before (see the file header).</summary>
internal static class EarlierPeople
{
    private const string TraitsWord = "traits";

    /// <summary>The book without the people an earlier use put there for a country.</summary>
    /// <param name="book">The characters of the map.</param>
    /// <param name="society">The country.</param>
    /// <returns>The new book; the same one when there was nobody.</returns>
    public static CharacterBook TakenAway(CharacterBook book, Society society)
    {
        string holdingStart = PutResultsCommand.IdStart("hd", society);
        string personStart = PutResultsCommand.IdStart("ch", society);
        string ownAttributes = PutResultsCommand.IdStart("at", society);  // the party, and the traits of the country
        List<Holding> holdings = new List<Holding>(book.Holdings).FindAll(holding => !holding.Id.StartsWith(holdingStart, StringComparison.Ordinal));
        HashSet<string> tied = TiedToOthers(book, holdings);
        List<Character> people = new List<Character>(book.Characters).FindAll(person =>
            !person.Id.StartsWith(personStart, StringComparison.Ordinal) || tied.Contains(person.Id) || WasWorkedOn(person, ownAttributes));
        bool same = people.Count == book.Characters.Count && holdings.Count == book.Holdings.Count;
        return same ? book : OfficesFilled.WithLists(book, people, holdings, book.Functions, book.CharacterAttributes);
    }

    /// <summary>The mark at the end of the ID of an elected person (see the file header).</summary>
    /// <param name="name">The name.</param>
    /// <param name="sex">The sex.</param>
    /// <param name="birth">The year of birth.</param>
    /// <param name="death">The year of death.</param>
    /// <returns>Up to nine digits, always the same for the same person.</returns>
    public static string MarkOf(string name, Sex sex, double? birth, double? death)
    {
        string life = name + "/" + sex + "/" + birth?.ToString(CultureInfo.InvariantCulture) + "/" + death?.ToString(CultureInfo.InvariantCulture);
        return Luck.For(0, life).Below(1_000_000_000).ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>The mark of the traits given to an elected person (see the file header).</summary>
    /// <param name="traits">Their values of the country's traits, without the party.</param>
    /// <returns>Example: "traits3n51207-"; empty without traits.</returns>
    public static string TraitsMarkOf(IReadOnlyList<CharacterValue> traits)
    {
        if (traits.Count == 0)
        {
            return "";
        }

        List<string> given = new List<CharacterValue>(traits).ConvertAll(value => value.AttributeId + "/" + value.From?.ToString(CultureInfo.InvariantCulture) + "/" + value.Value.ChoiceId);
        given.Sort(StringComparer.Ordinal);
        int number = Luck.For(0, string.Join(";", given)).Below(1_000_000_000);
        return TraitsWord + traits.Count.ToString(CultureInfo.InvariantCulture) + "n" + number.ToString(CultureInfo.InvariantCulture) + "-";
    }

    // Everybody with an office of their own, a husband or wife, or a child.
    private static HashSet<string> TiedToOthers(CharacterBook book, List<Holding> holdings)
    {
        HashSet<string> tied = new HashSet<string>(StringComparer.Ordinal);
        foreach (Holding holding in holdings)
        {
            tied.Add(holding.CharacterId);
        }

        foreach (Marriage marriage in book.Marriages)
        {
            tied.Add(marriage.FirstId);
            tied.Add(marriage.SecondId);
        }

        foreach (Character person in book.Characters)
        {
            tied.UnionWith(person.AllParentIds());
        }

        return tied;
    }

    private static bool WasWorkedOn(Character person, string ownAttributes)
    {
        bool hasMore = person.AllParentIds().Count > 0 || person.LineageId != null || person.OutOfWedlock || person.Notes.Length > 0
            || person.PortraitFileName != null || person.Nickname.Length > 0 || person.Tags.Count > 0 || person.Extras.Count > 0
            || new List<CharacterValue>(person.Values).Exists(value => !value.AttributeId.StartsWith(ownAttributes, StringComparison.Ordinal));
        return hasMore || HasOtherTraits(person, ownAttributes) || !person.Id.EndsWith("-" + MarkOf(person.Name, person.Sex, person.Birth.Number, person.Death.Number), StringComparison.Ordinal);
    }

    // Whether the user changed or added a trait of the country (see the file header).
    private static bool HasOtherTraits(Character person, string ownAttributes)
    {
        List<CharacterValue> now = new List<CharacterValue>(person.Values).FindAll(value =>
            value.AttributeId.StartsWith(ownAttributes, StringComparison.Ordinal) && value.AttributeId != ownAttributes + "party");
        int start = person.Id.IndexOf("-" + TraitsWord, StringComparison.Ordinal);
        if (start < 0)
        {
            return now.Count > 0;
        }

        string count = person.Id.Substring(start + 1 + TraitsWord.Length).Split('n')[0];
        bool someAreGone = int.TryParse(count, NumberStyles.None, CultureInfo.InvariantCulture, out int given) && now.Count < given;
        return !someAreGone && !person.Id.Contains("-" + TraitsMarkOf(now), StringComparison.Ordinal);
    }
}
