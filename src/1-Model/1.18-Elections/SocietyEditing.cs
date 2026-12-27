// SocietyEditing.cs
//
// WHAT: the changes of a society that touch several of its parts at once.
// Removing the trait "Religion" must also remove it from the tables of the
// other traits, from who likes which party, from the laws and from the events.
//
// WHY HERE: every window (and a later importer) then keeps societies whole in
// the same way, and a test can check it without a window.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Elections;

/// <summary>Changes a society while keeping it whole (see the file header).</summary>
public static class SocietyEditing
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
            parties.Add(party with { Id = newIds[party.Id] });
        }

        List<OpinionEvent> events = new List<OpinionEvent>(society.Events)
            .ConvertAll(one => newIds.TryGetValue(one.PartyId, out string? partyId) ? one with { PartyId = partyId } : one);
        return society with { Id = SocietyBook.NewId("sy"), Name = name, Parties = parties, Events = events, Leanings = society.Leanings.WithNewIds(newIds) };
    }

    /// <summary>A society with one trait changed, or added at the end when its ID is new.</summary>
    /// <param name="society">The society.</param>
    /// <param name="trait">The trait as it should be; for removed values use <see cref="WithoutValue"/> first.</param>
    /// <returns>The new society.</returns>
    public static Society WithTrait(Society society, Trait trait)
    {
        ArgumentNullException.ThrowIfNull(society);
        ArgumentNullException.ThrowIfNull(trait);
        return society with { Traits = Put(society.Traits, trait, one => one.Id == trait.Id) };
    }

    /// <summary>A society without one trait, and without anything that named it.</summary>
    /// <param name="society">The society.</param>
    /// <param name="traitId">The trait.</param>
    /// <returns>The new society.</returns>
    public static Society WithoutTrait(Society society, string traitId)
    {
        ArgumentNullException.ThrowIfNull(society);
        Trait? removed = society.FindTrait(traitId);
        if (removed == null)
        {
            return society;
        }

        foreach (TraitValue value in removed.Values)
        {
            society = WithoutValue(society, traitId, value.Id);
        }

        List<Trait> traits = new List<Trait>();
        foreach (Trait trait in society.Traits)
        {
            if (trait.Id != traitId)
            {
                traits.Add(VaryingWithout(trait, traitId));
            }
        }

        return ChangeLaws(society with { Traits = traits }, law => law with
        {
            SeatsByTrait = law.SeatsByTrait == traitId ? null : law.SeatsByTrait,
            WhoVotes = VoterRuleEditing.Forget(law.WhoVotes, traitId),
        });
    }

    /// <summary>A society without one value of a trait, and without anything that named it.</summary>
    /// <param name="society">The society.</param>
    /// <param name="traitId">The trait.</param>
    /// <param name="valueId">The value to remove.</param>
    /// <returns>The new society.</returns>
    public static Society WithoutValue(Society society, string traitId, string valueId)
    {
        ArgumentNullException.ThrowIfNull(society);
        List<Trait> traits = new List<Trait>();
        foreach (Trait trait in society.Traits)
        {
            List<TraitValue> values = new List<TraitValue>(trait.Values);
            if (trait.Id == traitId)
            {
                values.RemoveAll(value => value.Id == valueId);
            }

            traits.Add(trait with { Values = values, Starts = trait.Starts.Without(valueId), Moves = trait.Moves.Without(valueId) });
        }

        List<OpinionEvent> events = new List<OpinionEvent>(society.Events);
        events.RemoveAll(one => one.OnlyValue == valueId);
        society = society with { Traits = traits, Events = events, Leanings = society.Leanings.Without(valueId) };
        return ChangeLaws(society, law => law with { WhoVotes = VoterRuleEditing.Forget(law.WhoVotes, valueId) });
    }

    /// <summary>
    /// Whether the starting shares of a trait would wait for themselves: the Religion of each Region,
    /// while Region itself is given for each Religion. Neither can then be worked out.
    /// </summary>
    /// <param name="traits">All the traits.</param>
    /// <param name="trait">The trait.</param>
    /// <param name="with">The trait its shares vary with, or would vary with.</param>
    /// <returns>True when following "varies with" from there comes back to the trait.</returns>
    public static bool StartsGoRound(IReadOnlyList<Trait> traits, Trait trait, string? with)
    {
        ArgumentNullException.ThrowIfNull(traits);
        ArgumentNullException.ThrowIfNull(trait);
        List<Trait> all = new List<Trait>(traits);
        string? next = with;
        for (int step = 0; step < all.Count && next != null; step++)  // never more steps than traits, whatever a file says
        {
            if (next == trait.Id)
            {
                return true;
            }

            next = all.Find(one => one.Id == next)?.StartsVaryWith;
        }

        return false;
    }

    /// <summary>
    /// A trait whose starting shares no longer vary, or vary with another trait.
    /// What was typed for everybody is kept, and copied to each value to start from.
    /// </summary>
    /// <param name="trait">The trait.</param>
    /// <param name="with">The other trait, or null.</param>
    /// <returns>The new trait.</returns>
    public static Trait StartsVaryingWith(Trait trait, Trait? with)
    {
        ArgumentNullException.ThrowIfNull(trait);
        NumberTable starts = trait.Starts.ForEverybodyOnly();
        foreach (TraitValue given in with?.Values ?? new List<TraitValue>())
        {
            foreach (TraitValue value in trait.Values)
            {
                starts = starts.With(NumberTable.Key(given.Id, value.Id), starts.Of(NumberTable.Key("", value.Id)));
            }
        }

        return trait with { StartsVaryWith = with?.Id, Starts = starts };
    }

    /// <summary>The same for the chances of changing.</summary>
    /// <param name="trait">The trait.</param>
    /// <param name="with">The other trait, or null.</param>
    /// <returns>The new trait.</returns>
    public static Trait MovesVaryingWith(Trait trait, Trait? with)
    {
        ArgumentNullException.ThrowIfNull(trait);
        NumberTable moves = trait.Moves.ForEverybodyOnly();
        foreach (TraitValue given in with?.Values ?? new List<TraitValue>())
        {
            foreach (TraitValue from in trait.Values)
            {
                foreach (TraitValue to in trait.Values)
                {
                    moves = moves.With(NumberTable.Key(given.Id, from.Id, to.Id), moves.Of(NumberTable.Key("", from.Id, to.Id)));
                }
            }
        }

        return trait with { MovesVaryWith = with?.Id, Moves = moves };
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
        List<OpinionEvent> events = new List<OpinionEvent>(society.Events);
        events.RemoveAll(one => one.PartyId == partyId);
        return society with { Parties = parties, Events = events, Leanings = society.Leanings.Without(partyId) };
    }

    /// <summary>
    /// A society with one election changed, or added when its ID is new. When it
    /// governs, the others no longer do.
    /// </summary>
    /// <param name="society">The society.</param>
    /// <param name="election">The election as it should be.</param>
    /// <returns>The new society.</returns>
    public static Society WithElection(Society society, OfficeElection election)
    {
        ArgumentNullException.ThrowIfNull(society);
        ArgumentNullException.ThrowIfNull(election);
        List<OfficeElection> elections = Put(society.Elections, election, one => one.Id == election.Id);
        if (election.Governs)
        {
            elections = elections.ConvertAll(one => one.Id == election.Id || !one.Governs ? one : one with { Governs = false });
        }

        return society with { Elections = elections };
    }

    /// <summary>A society without one election.</summary>
    /// <param name="society">The society.</param>
    /// <param name="electionId">The election.</param>
    /// <returns>The new society.</returns>
    public static Society WithoutElection(Society society, string electionId)
    {
        ArgumentNullException.ThrowIfNull(society);
        List<OfficeElection> elections = new List<OfficeElection>(society.Elections);
        elections.RemoveAll(one => one.Id == electionId);
        return society with { Elections = elections };
    }

    /// <summary>An election with one of its laws replaced; the laws stay in the order of their years.</summary>
    /// <param name="election">The election.</param>
    /// <param name="old">The law to replace, or null to add one.</param>
    /// <param name="law">Its new form, or null to remove it (the first law always stays).</param>
    /// <returns>The new election.</returns>
    public static OfficeElection WithLaw(OfficeElection election, ElectionLaw? old, ElectionLaw? law)
    {
        ArgumentNullException.ThrowIfNull(election);
        List<ElectionLaw> laws = new List<ElectionLaw>(election.Laws);
        if (old != null && (law != null || !ReferenceEquals(old, laws[0])))
        {
            laws.RemoveAll(one => ReferenceEquals(one, old));
        }

        if (law != null)
        {
            // Among the laws that begin before it: the first law (no year) stays first.
            int place = laws.FindIndex(one => one.From != null && one.From > (law.From ?? double.NegativeInfinity));
            laws.Insert(place < 0 ? laws.Count : place, law);
        }

        return election with { Laws = laws };
    }

    private static Trait VaryingWithout(Trait trait, string removedTraitId)
    {
        trait = trait.StartsVaryWith == removedTraitId ? trait with { StartsVaryWith = null } : trait;
        return trait.MovesVaryWith == removedTraitId ? trait with { MovesVaryWith = null } : trait;
    }

    private static Society ChangeLaws(Society society, Func<ElectionLaw, ElectionLaw> change)
    {
        List<OfficeElection> elections = new List<OfficeElection>();
        foreach (OfficeElection election in society.Elections)
        {
            List<ElectionLaw> laws = new List<ElectionLaw>(election.Laws);
            elections.Add(election with { Laws = laws.ConvertAll(law => change(law)) });
        }

        return society with { Elections = elections };
    }

    // The list with one thing replaced (the one that "is" fits), or added at the end.
    private static List<T> Put<T>(IReadOnlyList<T> list, T thing, Predicate<T> isIt)
    {
        List<T> all = new List<T>(list);
        int index = all.FindIndex(isIt);
        if (index < 0)
        {
            all.Add(thing);
        }
        else
        {
            all[index] = thing;
        }

        return all;
    }
}
