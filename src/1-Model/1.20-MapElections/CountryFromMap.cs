// CountryFromMap.cs
//
// WHAT: makes a country of the election simulator from a state of the map, ready
// to run: its people are as the provinces say (StateOnMap.cs); each of the largest
// peoples (of the first trait ticked) has a party of its own, beside one that is
// for everybody; and there is an election for each office that is usually elected.
//
// WHY PARTIES BY PEOPLE: the map says who lives there, not what they think. A
// party for each people is a start that makes the first history mean something;
// the user then gives the parties their real names and ideas.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Elections;

namespace Worldbuilder.Model.MapElections;

/// <summary>What a country is made from.</summary>
/// <param name="StateId">The state.</param>
/// <param name="Name">The name of the country.</param>
/// <param name="Traits">What its people are told apart by, the most important first.</param>
/// <param name="PeopleId">The number attribute that counts the people, or null.</param>
/// <param name="Start">The first year.</param>
/// <param name="End">The last year.</param>
/// <param name="Seed">The number its luck comes from.</param>
public sealed record CountryChoice(string StateId, string Name, IReadOnlyList<TraitSource> Traits, string? PeopleId, double Start, double End, int Seed)
{
    /// <summary>The offices of the state to elect; null for those that usually are (assemblies, presidents...).</summary>
    public IReadOnlyList<string>? OfficeIds { get; init; }

    /// <summary>The name of one more election, whose office does not exist yet; "" for none.</summary>
    public string NewOffice { get; init; } = "";

    /// <summary>The seats of that one.</summary>
    public int NewOfficeSeats { get; init; } = 100;
}

/// <summary>Makes a country from a state (see the file header).</summary>
public static class CountryFromMap
{
    private const int MostPeopleParties = 4;
    private const double UsualPeoplePerProvince = 50_000;
    private const double SmallestPopulation = 1000;  // a sum below it is not a number of people, but a rank or a level

    /// <summary>Makes the country.</summary>
    /// <param name="book">The provinces' values at the date shown.</param>
    /// <param name="characters">The offices of the states.</param>
    /// <param name="choice">What it is made from.</param>
    /// <returns>A country that can run at once.</returns>
    public static Society Make(AttributeBook book, CharacterBook characters, CountryChoice choice)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(characters);
        ArgumentNullException.ThrowIfNull(choice);
        List<string> provinces = StateOnMap.ProvincesOf(book, choice.StateId);
        List<double> people = StateOnMap.PeopleOf(book, provinces, choice.PeopleId);
        Trait ages = Ages();
        List<Trait> traits = new List<Trait>();
        List<TraitSource> sources = new List<TraitSource>(choice.Traits);
        List<TraitSource> substates = sources.FindAll(source => source.UnderStateId != null);
        sources.RemoveAll(substates.Contains);
        sources.InsertRange(0, substates);  // first, so that the other shares are counted inside each substate
        foreach (TraitSource source in sources)
        {
            traits.Add(StateOnMap.MakeTrait(book, source, provinces, people, traits.Count > 0 ? traits[0] : null));
        }

        Trait? first = traits.Count > substates.Count ? traits[substates.Count] : null;
        traits.Add(ages);
        double sum = 0;
        people.ForEach(one => sum += one);
        double population = Math.Round(choice.PeopleId != null && sum >= SmallestPopulation ? sum : Math.Max(1, provinces.Count) * UsualPeoplePerProvince);
        Society society = new Society(SocietyBook.NewId("sy"), choice.Name)
        {
            StateId = choice.StateId, Start = choice.Start, End = choice.End, Seed = choice.Seed,
            People = population, GroupSize = RoundSize(population / 2000), Traits = traits, Institutes = 0,
        };
        society = WithParties(society, first);
        for (int i = 0; i < substates.Count; i++)
        {
            society = LocalTastes.In(society, traits[i].Id);
        }

        return WithElections(society, characters, choice);
    }

    private static Trait Ages()
    {
        (string Name, double Share, double Years)[] ages = { ("Children", 35, 16), ("Adults", 50, 40), ("Elders", 15, 15) };
        List<TraitValue> values = new List<TraitValue>();
        NumberTable starts = NumberTable.Empty;
        foreach ((string name, double share, double years) in ages)
        {
            TraitValue value = new TraitValue(SocietyBook.NewId("tv"), name) { Years = years, Colour = ElectionColours.At(values.Count) };
            values.Add(value);
            starts = starts.With(NumberTable.Key("", value.Id), share);
        }

        return new Trait(SocietyBook.NewId("tr"), "Generation") { Change = TraitChange.Ages, Values = values, Starts = starts };
    }

    // A party for each of the largest peoples, in the colour they have on the map, then one for everybody.
    private static Society WithParties(Society society, Trait? first)
    {
        List<Party> parties = new List<Party>();
        NumberTable leanings = NumberTable.Empty;
        for (int i = 0; first != null && i < first.Values.Count && i < MostPeopleParties; i++)
        {
            TraitValue people = first.Values[i];
            Party party = new Party(SocietyBook.NewId("pa"), people.Name + " party") { Colour = people.Colour };
            parties.Add(party);
            leanings = leanings.With(NumberTable.Key(party.Id, people.Id), 2);
        }

        if (parties.Count == 0)
        {
            parties.Add(new Party(SocietyBook.NewId("pa"), "Party of Reform") { Colour = ElectionColours.At(1) });
        }

        parties.Insert(parties.Count / 2, new Party(SocietyBook.NewId("pa"), "Party of the Realm") { Colour = ElectionColours.At(ElectionColours.Count - 1) });
        leanings = parties.Count > 2 ? leanings.With(NumberTable.Key(parties[(parties.Count - 1) / 2].Id, ""), 1) : leanings;
        return society with { Parties = parties, Leanings = leanings };
    }

    // One election for each office wanted, and one for a new parliament when there would be none.
    private static Society WithElections(Society society, CharacterBook characters, CountryChoice choice)
    {
        foreach (StateFunction office in LinkedOffices.FreeOffices(society, characters, choice.StateId))
        {
            bool isWanted = choice.OfficeIds == null ? LinkedOffices.IsUsuallyElected(office) : new List<string>(choice.OfficeIds).Contains(office.Id);
            society = isWanted ? SocietyEditing.WithElection(society, LinkedOffices.ElectionFor(society, office)) : society;
        }

        if (choice.NewOffice.Length > 0 || society.Elections.Count == 0)
        {
            string name = choice.NewOffice.Length > 0 ? choice.NewOffice : "Parliament";
            StateFunction planned = new StateFunction("fn-new", choice.StateId, name) { Seats = choice.NewOfficeSeats };
            society = SocietyEditing.WithElection(society, LinkedOffices.ElectionFor(society, planned) with { OfficeId = null });
        }

        return society;
    }

    // 1234 becomes 1000: a round size is easier to read.
    private static double RoundSize(double size)
    {
        double ten = 1;
        while (ten * 10 <= size)
        {
            ten *= 10;
        }

        return Math.Max(1, Math.Floor(size / ten) * ten);
    }
}
