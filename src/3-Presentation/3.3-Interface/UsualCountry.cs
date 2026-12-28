// UsualCountry.cs (subset 3.3 Interface)
//
// WHAT: the first guess when a country is made from a state of the map: what tells
// its people apart, what counts them, the years. The form "From a state of the map"
// starts from it, and a party added to a state that has no country yet uses it as it is.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.MapElections;

namespace Worldbuilder.Presentation.Interface;

/// <summary>First guesses about a state's people (see the file header).</summary>
internal static class UsualCountry
{
    /// <summary>How many years the history lasts at first.</summary>
    public const double Years = 100;

    private const int UsualTicks = 2;
    private static readonly string[] WordsAboutPeople = { "cultur", "relig", "faith", "ethni", "langu", "people", "class", "caste", "species", "race" };

    /// <summary>What can tell the people of a state apart, the likeliest first.</summary>
    /// <param name="book">The provinces' values.</param>
    /// <param name="stateId">The state.</param>
    /// <returns>The sources, its substates first, and how many of the first ones to take.</returns>
    public static (List<TraitSource> Sources, int Ticked) Sources(AttributeBook book, string stateId)
    {
        List<string> provinces = StateOnMap.ProvincesOf(book, stateId);
        List<TraitSource> sources = StateOnMap.Sources(book, provinces);
        List<TraitSource> aboutPeople = sources.FindAll(IsAboutPeople);
        sources.RemoveAll(aboutPeople.Contains);
        sources.InsertRange(0, aboutPeople);
        int ticked = aboutPeople.Count == 0 ? Math.Min(UsualTicks, sources.Count) : Math.Min(UsualTicks, aboutPeople.Count);
        List<TraitSource> substates = Substates.Sources(book, stateId);
        sources.InsertRange(0, substates.GetRange(0, Math.Min(1, substates.Count)));  // those under the substates can be added in the page People
        return (sources, substates.Count > 0 ? ticked + 1 : ticked);
    }

    /// <summary>The number attributes of the map, and the one that seems to count people.</summary>
    /// <param name="book">The attributes.</param>
    /// <returns>The attributes, and the place of that one (-1 for none).</returns>
    public static (List<AttributeDefinition> Numbers, int People) Numbers(AttributeBook book)
    {
        List<AttributeDefinition> numbers = new List<AttributeDefinition>(book.Attributes).FindAll(one => one.Kind == AttributeKind.Number);
        return (numbers, numbers.FindIndex(one => one.Name.Contains("opulation", StringComparison.Ordinal)));
    }

    /// <summary>The number attribute that seems to count people.</summary>
    /// <param name="book">The attributes.</param>
    /// <returns>Its ID, or null.</returns>
    public static string? PeopleId(AttributeBook book)
    {
        (List<AttributeDefinition> numbers, int people) = Numbers(book);
        return people < 0 ? null : numbers[people].Id;
    }

    /// <summary>The first year: the date shown on the map.</summary>
    /// <param name="editor">The map.</param>
    /// <returns>The year.</returns>
    public static double Start(MapEditor editor)
    {
        return Math.Round(editor.Timed.Timeline.Find(editor.ShownDateId)?.Order ?? 1900);
    }

    /// <summary>A country made from a state with the first guesses, without parties.</summary>
    /// <param name="editor">The map.</param>
    /// <param name="state">The state.</param>
    /// <returns>The country, not on the map yet.</returns>
    public static Society WithoutParties(MapEditor editor, PoliticalState state)
    {
        (List<TraitSource> sources, int ticked) = Sources(editor.Attributes, state.Id);
        double start = Start(editor);
        CountryChoice choice = new CountryChoice(state.Id, state.Name, sources.GetRange(0, ticked), PeopleId(editor.Attributes), start, start + Years, Random.Shared.Next(1, int.MaxValue));
        return CountryFromMap.Make(editor.Attributes, editor.Characters, choice) with { Parties = new List<Party>(), Leanings = NumberTable.Empty };
    }

    // Only a first guess at what matters, from the name: the culture of a province says more about its votes than its terrain.
    private static bool IsAboutPeople(TraitSource source)
    {
        return Array.Exists(WordsAboutPeople, word => source.Name.Contains(word, StringComparison.OrdinalIgnoreCase));
    }
}
