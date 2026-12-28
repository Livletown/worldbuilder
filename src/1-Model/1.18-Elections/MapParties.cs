// MapParties.cs
//
// WHAT: the parties of all the countries of a map, seen as one list of objects:
// finding one by its ID, tagging or removing several at once, whatever their country.
//
// WHY A PARTY STAYS INSIDE ITS COUNTRY (as a state stays inside its attribute): what
// people think of it only makes sense with the people of that country. The IDs are
// unique in the whole map, so the Parties window can still treat them as one list.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;

namespace Worldbuilder.Model.Elections;

/// <summary>The parties of a map (see the file header).</summary>
public static class MapParties
{
    /// <summary>Finds a party.</summary>
    /// <param name="book">The countries of the map.</param>
    /// <param name="partyId">The party's ID.</param>
    /// <returns>The party and its country, or null.</returns>
    public static (Party Party, Society Country)? Find(SocietyBook book, string? partyId)
    {
        ArgumentNullException.ThrowIfNull(book);
        foreach (Society society in book.Societies)
        {
            if (society.FindParty(partyId) is Party party)
            {
                return (party, society);
            }
        }

        return null;
    }

    /// <summary>The parties that say they come from another one.</summary>
    /// <param name="country">The country.</param>
    /// <param name="partyId">The other party.</param>
    /// <returns>The parties, in the order of their country.</returns>
    public static List<Party> HeirsOf(Society country, string partyId)
    {
        ArgumentNullException.ThrowIfNull(country);
        return new List<Party>(country.Parties).FindAll(party => new List<string>(party.Replaces).Contains(partyId));
    }

    /// <summary>The countries changed by removing parties.</summary>
    /// <param name="book">The countries of the map.</param>
    /// <param name="partyIds">The parties.</param>
    /// <returns>Only the countries that change.</returns>
    public static List<Society> Without(SocietyBook book, IEnumerable<string> partyIds)
    {
        return Changed(book, partyIds, (society, party) => SocietyEditing.WithoutParty(society, party.Id));
    }

    /// <summary>The countries changed by giving a tag to parties, or taking it away.</summary>
    /// <param name="book">The countries of the map.</param>
    /// <param name="partyIds">The parties.</param>
    /// <param name="tag">The tag.</param>
    /// <param name="has">True to give it.</param>
    /// <returns>Only the countries that change.</returns>
    public static List<Society> WithTag(SocietyBook book, IEnumerable<string> partyIds, string tag, bool has)
    {
        return Changed(book, partyIds, (society, party) =>
        {
            IReadOnlyList<string> tags = TagList.WithTag(party.Tags, tag, has);
            return TagList.Same(tags, party.Tags) ? society : SocietyEditing.WithParty(society, party with { Tags = tags });
        });
    }

    private static List<Society> Changed(SocietyBook book, IEnumerable<string> partyIds, Func<Society, Party, Society> change)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(partyIds);
        List<string> ids = new List<string>(partyIds);
        List<Society> all = new List<Society>();
        foreach (Society society in book.Societies)
        {
            Society changed = society;
            foreach (Party party in society.Parties)
            {
                changed = ids.Contains(party.Id) ? change(changed, party) : changed;
            }

            if (!ReferenceEquals(changed, society))
            {
                all.Add(changed);
            }
        }

        return all;
    }
}
