// LinkedOffices.cs
//
// WHAT: an election can be linked to an office of the map (World > States...).
// It then has the name of that office and fills the seats that office has: this
// file reads them. It also says which offices have no election yet, which
// elections have no office, and makes the election of an office.
//
// WHY READ EACH TIME, not saved with the election: the name and the number would
// otherwise be kept twice, and be wrong as soon as the office changes.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Model.MapElections;

/// <summary>Elections and the offices of the map (see the file header).</summary>
public static class LinkedOffices
{
    // An office with one seat is elected at first only when its name says so: a king is not.
    private static readonly string[] ElectedWords = { "president", "doge", "consul", "mayor", "tribune", "elected" };

    /// <summary>A society whose linked elections have the names and the seats of their offices.</summary>
    /// <param name="society">The society.</param>
    /// <param name="book">The characters and offices of the map.</param>
    /// <returns>The society to run; the same one when nothing differs.</returns>
    public static Society WithTheirSeats(Society society, CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(society);
        ArgumentNullException.ThrowIfNull(book);
        List<OfficeElection> elections = new List<OfficeElection>();
        bool changed = false;
        foreach (OfficeElection election in society.Elections)
        {
            StateFunction? office = book.FindFunction(election.OfficeId);
            string name = office == null || office.Name.Length == 0 ? election.Name : office.Name;
            changed = changed || name != election.Name;
            List<ElectionLaw> laws = new List<ElectionLaw>();
            foreach (ElectionLaw law in election.Laws)
            {
                ElectionLaw fitted = office == null ? law : law.ForSeats(office.Seats);
                changed = changed || !ReferenceEquals(fitted, law);
                laws.Add(fitted);
            }

            elections.Add(election with { Name = name, Laws = laws });
        }

        return changed ? society with { Elections = elections } : society;
    }

    /// <summary>
    /// Whether two countries give the same history. WHY NOT ==: <see cref="WithTheirSeats"/> makes new lists each
    /// time, and == compares lists by their identity, so the simulation would run again at every change of the map.
    /// </summary>
    /// <param name="one">A country, or null.</param>
    /// <param name="other">Another one, or null.</param>
    /// <returns>True when nothing differs.</returns>
    public static bool IsSame(Society? one, Society? other)
    {
        if (one == null || other == null || one.Elections.Count != other.Elections.Count)
        {
            return one == other;
        }

        for (int i = 0; i < one.Elections.Count; i++)
        {
            OfficeElection first = one.Elections[i];
            OfficeElection second = other.Elections[i];
            if (first with { Laws = second.Laws } != second || !new List<ElectionLaw>(first.Laws).TrueForAll(law => new List<ElectionLaw>(second.Laws).Contains(law)) || first.Laws.Count != second.Laws.Count)
            {
                return false;
            }
        }

        return one with { Elections = other.Elections } == other;
    }

    /// <summary>The offices of a state that no election of the country fills yet.</summary>
    /// <param name="society">The country.</param>
    /// <param name="book">The offices of the map.</param>
    /// <param name="stateId">The state; null for the offices of every state.</param>
    /// <returns>The offices, in their order.</returns>
    public static List<StateFunction> FreeOffices(Society society, CharacterBook book, string? stateId)
    {
        ArgumentNullException.ThrowIfNull(society);
        ArgumentNullException.ThrowIfNull(book);
        HashSet<string> taken = new HashSet<string>(StringComparer.Ordinal);
        foreach (OfficeElection election in society.Elections)
        {
            taken.Add(election.OfficeId ?? "");
        }

        return new List<StateFunction>(book.Functions).FindAll(office => !taken.Contains(office.Id)
            && office.Seats <= ElectionLaw.MostSeats && (stateId == null || office.StateId == stateId));
    }

    /// <summary>The elections of a country that fill no office of the map.</summary>
    /// <param name="society">The country.</param>
    /// <param name="book">The offices of the map.</param>
    /// <returns>The elections; one whose office was removed is among them.</returns>
    public static List<OfficeElection> WithoutOffice(Society society, CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(society);
        ArgumentNullException.ThrowIfNull(book);
        return new List<OfficeElection>(society.Elections).FindAll(election => book.FindFunction(election.OfficeId) == null);
    }

    /// <summary>Whether the holders of an office are probably elected: an assembly, or a name like "President".</summary>
    /// <param name="office">The office.</param>
    /// <returns>True when it is worth an election at first; the user can say otherwise.</returns>
    public static bool IsUsuallyElected(StateFunction office)
    {
        ArgumentNullException.ThrowIfNull(office);
        return office.Seats > 1 || Array.Exists(ElectedWords, word => office.Name.Contains(word, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>The election of an office, with a law that can run at once.</summary>
    /// <param name="society">The country: the same people vote as in its other elections.</param>
    /// <param name="office">The office.</param>
    /// <returns>The election, not in the country yet.</returns>
    public static OfficeElection ElectionFor(Society society, StateFunction office)
    {
        ArgumentNullException.ThrowIfNull(society);
        ArgumentNullException.ThrowIfNull(office);
        ElectionLaw law = new ElectionLaw { WhoVotes = UsualVoters(society) }.ForSeats(office.Seats);
        return new OfficeElection(SocietyBook.NewId("el"), office.ShownName)
        {
            OfficeId = office.Id, Governs = society.Elections.Count == 0, Laws = new List<ElectionLaw> { law },
        };
    }

    /// <summary>
    /// A country given to a state: each election without an office gets the free office of the state that has
    /// its name, and an election for an office of another state is no longer linked to it.
    /// </summary>
    /// <param name="society">The country.</param>
    /// <param name="book">The offices of the map.</param>
    /// <param name="stateId">The state, or null for none.</param>
    /// <returns>The new country.</returns>
    public static Society InState(Society society, CharacterBook book, string? stateId)
    {
        ArgumentNullException.ThrowIfNull(society);
        ArgumentNullException.ThrowIfNull(book);
        Society moved = society with { StateId = stateId };
        foreach (OfficeElection election in society.Elections)
        {
            StateFunction? office = book.FindFunction(election.OfficeId);
            if (stateId != null && office != null && office.StateId == stateId)
            {
                continue;
            }

            StateFunction? sameName = stateId == null ? null : FreeOffices(moved, book, stateId).Find(one => string.Equals(one.Name, election.Name, StringComparison.OrdinalIgnoreCase));
            moved = SocietyEditing.WithElection(moved, election with { OfficeId = sameName?.Id });
        }

        return moved;
    }

    // Those who vote in the last election; else everybody but the youngest age; else everybody.
    private static RuleGroup UsualVoters(Society society)
    {
        if (society.Elections.Count > 0)
        {
            return society.Elections[^1].Laws[^1].WhoVotes;
        }

        Trait? ages = new List<Trait>(society.Traits).Find(trait => trait.Change == TraitChange.Ages && trait.Values.Count > 1);
        return ages == null ? RuleGroup.Everybody
            : new RuleGroup(RuleGroupKind.All, new List<VoterRule> { new RuleIs(ages.Id, new[] { ages.Values[0].Id }, true) });
    }
}
