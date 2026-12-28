// ModelUseParties.cs
//
// WHAT: another part of the ModelUse class ("partial class"): the parties of a model,
// with what they are liked for; and new countries made from a model.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.MapElections;

namespace Worldbuilder.Model.HistoricalElections;

/// <summary>Parties of a model, and new countries (see the file header).</summary>
public static partial class ModelUse
{
    private const double GroupsOfPeople = 10_000;  // enough for the few who vote in some models to be counted
    private const double UsualYears = 100;

    /// <summary>A country that is on no map, with the people and the opinion of a model, before <see cref="Apply"/>.</summary>
    /// <param name="model">The model.</param>
    /// <param name="name">The country's name.</param>
    /// <param name="seed">The number its luck comes from.</param>
    /// <returns>The country, still without traits, parties and elections.</returns>
    public static Society NewCountry(HistoricalModel model, string name, int seed)
    {
        ArgumentNullException.ThrowIfNull(model);
        Society society = new Society(SocietyBook.NewId("sy"), name) { Start = model.Year, End = model.Year + UsualYears, People = model.People, Seed = seed };
        return WithOpinion(society, model);
    }

    /// <summary>A country made from a state of the map, with the opinion of a model, before <see cref="Apply"/>.</summary>
    /// <param name="model">The model.</param>
    /// <param name="book">The provinces' values at the date shown.</param>
    /// <param name="characters">The offices of the states.</param>
    /// <param name="choice">The state, what tells its people apart, the years.</param>
    /// <param name="withParties">True when the parties of the model come instead of one for each people of the map.</param>
    /// <returns>The country, without elections, and without ages: the model brings its own.</returns>
    public static Society NewCountryInState(HistoricalModel model, AttributeBook book, CharacterBook characters, CountryChoice choice, bool withParties)
    {
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(book);
        Society society = CountryFromMap.Make(book, characters, choice) with { Elections = new List<OfficeElection>() };
        foreach (Trait ages in new List<Trait>(society.Traits).FindAll(trait => trait.Change == TraitChange.Ages))
        {
            society = SocietyEditing.WithoutTrait(society, ages.Id);
        }

        society = withParties ? society with { Parties = new List<Party>(), Leanings = NumberTable.Empty } : society;
        return WithOpinion(society, model);
    }

    private static Society WithOpinion(Society society, HistoricalModel model)
    {
        return society with { Turnout = model.Turnout, Swings = model.Swings, Institutes = model.Institutes, GroupSize = Math.Max(1, Math.Floor(society.People / GroupsOfPeople)) };
    }

    // The parties join those of the country, which keep everything.
    private static Society WithParties(Society society, ModelChoice choice, Dictionary<TraitRole, string> traitIds)
    {
        bool isNew = society.Parties.Count == 0;
        double? from = isNew || choice.From <= society.Start ? null : choice.From;
        List<Party> added = new List<Party>();
        NumberTable leanings = society.Leanings;
        foreach (ModelParty model in choice.Model.Parties)
        {
            string name = FreeName(model.Name, choice.Model, new List<Party>(society.Parties).ConvertAll(one => one.Name));
            MapColour colour = ElectionColours.At(model.Colour);
            bool isTaken = new List<Party>(society.Parties).Exists(one => one.Colour == colour);
            Party party = new Party(SocietyBook.NewId("pa"), name) { Colour = isTaken ? ElectionColours.FreeIn(society, from) : colour, From = from };
            society = SocietyEditing.WithParty(society, party);
            added.Add(party);
            foreach ((string value, double points) in model.Likings)
            {
                foreach (string valueId in ValuesFor(society, choice.Model, value, traitIds))
                {
                    leanings = leanings.With(NumberTable.Key(party.Id, valueId), points);
                }
            }
        }

        society = society with { Leanings = leanings };

        // Substates of the map know nothing of these parties: each gets some it likes more.
        if (society.FindTrait(traitIds.GetValueOrDefault(TraitRole.Region)) is Trait region && !HasTastes(society with { Parties = added }, region))
        {
            society = society with { Leanings = LocalTastes.In(society with { Parties = added }, region.Id).Leanings };
        }

        return society;
    }

    // The IDs of the values that a word of the model stands for: "" for everybody, several for an age, none when the need was left out.
    private static List<string> ValuesFor(Society society, HistoricalModel model, string name, Dictionary<TraitRole, string> traitIds)
    {
        if (name.Length == 0)
        {
            return new List<string> { "" };
        }

        List<string> ids = new List<string>();
        foreach (ModelTrait trait in model.Traits)
        {
            Trait? found = society.FindTrait(traitIds.GetValueOrDefault(trait.Role));
            if (found != null && new List<ModelValue>(trait.Values).Exists(value => value.Name == name))
            {
                ids.AddRange(ModelLaw.ValuesNamed(found, trait, new[] { name }));
            }
        }

        return ids;
    }

    // Whether a party of the country already likes or dislikes a value of a trait.
    private static bool HasTastes(Society society, Trait trait)
    {
        foreach (Party party in society.Parties)
        {
            foreach (TraitValue value in trait.Values)
            {
                if (society.Leanings.Of(NumberTable.Key(party.Id, value.Id)) != 0)
                {
                    return true;
                }
            }
        }

        return false;
    }
}
