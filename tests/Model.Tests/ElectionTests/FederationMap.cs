// FederationMap.cs
//
// WHAT: a map for the tests of elections held substate by substate: the example
// world, whose kingdom of Valmere is cut into four substates. One of them has a
// county under it, and the kingdom keeps no province of its own.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.Examples;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapElections;

namespace Worldbuilder.Model.Tests.ElectionTests;

/// <summary>Makes the map (see the file header).</summary>
internal static class FederationMap
{
    /// <summary>The state at the top.</summary>
    public const string StateId = "st-valmere";

    /// <summary>Its substates.</summary>
    public static readonly string[] Under = { "st-one", "st-two", "st-three", "st-four" };

    /// <summary>The county under the first substate.</summary>
    public const string County = "st-county";

    // Building the example world takes seconds; nothing of it ever changes, so the tests share one.
    private static readonly Lazy<AttributeBook> Made = new Lazy<AttributeBook>(MakeAttributes);
    private static readonly Lazy<CharacterBook> MadeCharacters = new Lazy<CharacterBook>(() => ExampleWorld.Build().Characters);

    /// <summary>The people and offices of the example world.</summary>
    public static CharacterBook Characters
    {
        get { return MadeCharacters.Value; }
    }

    /// <summary>The provinces' values.</summary>
    /// <returns>The attributes of the map.</returns>
    public static AttributeBook Attributes()
    {
        return Made.Value;
    }

    private static AttributeBook MakeAttributes()
    {
        AttributeBook book = ExampleWorld.Build().Attributes;
        List<string> provinces = StateOnMap.ProvincesOf(book, StateId);
        AttributeDefinition states = Substates.AttributeOf(book, StateId)!;
        List<PoliticalState> all = new List<PoliticalState>(states.States);
        foreach (string id in Under)
        {
            all.Add(new PoliticalState(id, id, new MapColour(10, 20, 30), StateId, "lk-sub"));
        }

        all.Add(new PoliticalState(County, County, new MapColour(40, 50, 60), Under[0], "lk-sub"));
        book = book.WithChangedAttribute(states.WithStates(states.LinkKinds, all));
        List<KeyValuePair<string, AttributeValue?>> values = new List<KeyValuePair<string, AttributeValue?>>();
        for (int i = 0; i < provinces.Count; i++)
        {
            values.Add(new KeyValuePair<string, AttributeValue?>(provinces[i], AttributeValue.FromState(i == 0 ? County : Under[i % Under.Length])));
        }

        return book.WithValues(states.Id, values);
    }

    /// <summary>A country made from the kingdom, told apart by its substates and its cultures.</summary>
    /// <returns>The country, without elections.</returns>
    public static Society Country()
    {
        AttributeBook book = Attributes();
        List<TraitSource> sources = StateOnMap.Sources(book, StateOnMap.ProvincesOf(book, StateId));
        TraitSource[] chosen = { sources.Find(one => one.AttributeId == "at-culture")!, Substates.Sources(book, StateId)[0] };
        CountryChoice choice = new CountryChoice(StateId, "Federation", chosen, "at-population", 1900, 2000, 7);
        return CountryFromMap.Make(book, Characters, choice) with { Elections = new List<OfficeElection>() };
    }
}
