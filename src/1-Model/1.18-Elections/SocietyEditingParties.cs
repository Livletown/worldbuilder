// SocietyEditingParties.cs
//
// WHAT: another part of the SocietyEditing class ("partial class"): the changes
// that touch the parties. A party is named in the leanings, in the events and by
// the parties that replace it: all of them follow.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Elections;

/// <summary>Changes the parties of a society while keeping it whole (see the file header).</summary>
public static partial class SocietyEditing
{
    /// <summary>
    /// A second country like the first. Its parties have IDs of their own: on the map, a party is a
    /// choice of an attribute, and a file refuses two choices with the same ID.
    /// </summary>
    /// <param name="society">The country to copy.</param>
    /// <param name="name">The name of the copy.</param>
    /// <returns>The copy.</returns>
    public static Society Copy(Society society, string name)
    {
        ArgumentNullException.ThrowIfNull(society);
        Dictionary<string, string> newIds = new Dictionary<string, string>(StringComparer.Ordinal);
        List<Party> parties = new List<Party>();
        foreach (Party party in society.Parties)
        {
            newIds[party.Id] = SocietyBook.NewId("pa");
            parties.Add(party with { Id = newIds[party.Id], LuckOf = party.LuckId });  // the same luck, so the same history
        }

        parties = parties.ConvertAll(party => party with { Replaces = new List<string>(party.Replaces).ConvertAll(old => newIds.GetValueOrDefault(old, old)) });

        List<OpinionEvent> events = new List<OpinionEvent>(society.Events)
            .ConvertAll(one => newIds.TryGetValue(one.PartyId, out string? partyId) ? one with { PartyId = partyId } : one);
        return society with { Id = SocietyBook.NewId("sy"), Name = name, Parties = parties, Events = events, Leanings = society.Leanings.WithNewIds(newIds), Dated = DatedEditing.WithNewIds(society.Dated, newIds) };
    }

    /// <summary>A society with one party changed, or added at the end when its ID is new.</summary>
    /// <param name="society">The society.</param>
    /// <param name="party">The party as it should be.</param>
    /// <returns>The new society.</returns>
    public static Society WithParty(Society society, Party party)
    {
        ArgumentNullException.ThrowIfNull(society);
        ArgumentNullException.ThrowIfNull(party);
        return society with { Parties = Put(society.Parties, party, one => one.Id == party.Id) };
    }

    /// <summary>A society without one party, its leanings and its events.</summary>
    /// <param name="society">The society.</param>
    /// <param name="partyId">The party.</param>
    /// <returns>The new society.</returns>
    public static Society WithoutParty(Society society, string partyId)
    {
        ArgumentNullException.ThrowIfNull(society);
        List<Party> parties = new List<Party>(society.Parties);
        parties.RemoveAll(party => party.Id == partyId);
        parties = parties.ConvertAll(party => new List<string>(party.Replaces).Contains(partyId)
            ? party with { Replaces = new List<string>(party.Replaces).FindAll(old => old != partyId) }
            : party);
        List<OpinionEvent> events = new List<OpinionEvent>(society.Events);
        events.RemoveAll(one => one.PartyId == partyId);
        return society with { Parties = parties, Events = events, Leanings = society.Leanings.Without(partyId), Dated = DatedEditing.Without(society.Dated, partyId) };
    }

    /// <summary>
    /// A society with copies of some parties, of this country or another one: with their colour, years, tags
    /// and notes, and with what people think of them when it is the same country (the traits of another one
    /// are not the same). A copy has a luck of its own.
    /// </summary>
    /// <param name="society">The society that receives them.</param>
    /// <param name="from">The society they come from.</param>
    /// <param name="partyIds">The parties to copy.</param>
    /// <param name="newIds">Receives the ID of the copy of each party.</param>
    /// <returns>The new society.</returns>
    public static Society WithCopies(Society society, Society from, IEnumerable<string> partyIds, IDictionary<string, string> newIds)
    {
        ArgumentNullException.ThrowIfNull(society);
        ArgumentNullException.ThrowIfNull(from);
        ArgumentNullException.ThrowIfNull(partyIds);
        ArgumentNullException.ThrowIfNull(newIds);
        NumberTable leanings = society.Leanings;
        IReadOnlyList<DatedSettings> dated = society.Dated;
        List<Party> parties = new List<Party>(society.Parties);
        foreach (string id in partyIds)
        {
            if (from.FindParty(id) is not Party party)
            {
                continue;
            }

            newIds[id] = SocietyBook.NewId("pa");
            string name = parties.Exists(one => one.Name == party.Name) ? party.Name + " (copy)" : party.Name;
            parties.Add(party with { Id = newIds[id], Name = name, LuckOf = null, Replaces = society.Id == from.Id ? party.Replaces : new List<string>() });
            dated = society.Id == from.Id ? DatedEditing.WithCopyOfParty(dated, id, newIds[id]) : dated;
            foreach (KeyValuePair<string, double> number in society.Id == from.Id ? from.Leanings.All : NumberTable.Empty.All)
            {
                if (number.Key.StartsWith(id + "|", StringComparison.Ordinal))
                {
                    leanings = leanings.With(newIds[id] + number.Key.Substring(id.Length), number.Value);
                }
            }
        }

        return society with { Parties = parties, Leanings = leanings, Dated = dated };
    }
}
