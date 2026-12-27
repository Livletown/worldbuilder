// RelationModeTests.cs
//
// WHAT: the relations map mode (format 1.19): listed last under a States
// attribute once the map has a relation or a league; the chosen state is
// in the key; each province shows the chosen state, the ties of its
// nearest partner state (two ties: two items, as stripes) or nothing; the
// status line's words, the title, the legend and the state a click chooses.

using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Tests.AttributeTests;
using Xunit;

namespace Worldbuilder.Model.Tests.CharacterTests;

public sealed class RelationModeTests
{
    // France (top), Burgundy (vassal), Dijon (substate of Burgundy), Paris (substate of France), Savoy (top).
    private static readonly AttributeDefinition Realms = StateModelTests.Realms();

    [Fact]
    public void The_mode_is_listed_last_once_there_is_a_relation()
    {
        Assert.DoesNotContain(FunctionMapModes.RelationsKey, FunctionMapModes.KeysOf(Realms, CharacterBook.Empty.WithRelationKind(RelationTests.Alliance)));
        CharacterBook book = RelationTests.Book().WithStateAttribute(StateAttributeTests.PoliticalSystem());
        List<string> keys = FunctionMapModes.KeysOf(Realms, book);
        Assert.Equal(FunctionMapModes.RelationsKey, keys[keys.Count - 1]);

        // A States attribute without states: none.
        AttributeDefinition empty = AttributeDefinition.MakeStates("at-empty", "Empty", new LinkKind[0], new PoliticalState[0]);
        Assert.Empty(FunctionMapModes.KeysOf(empty, book));

        Assert.True(FunctionMapModes.IsFunctionMode("relations"));
        Assert.True(FunctionMapModes.IsFunctionMode("relations:st-france"));
        Assert.Equal("relations:st-france", FunctionMapModes.RelationsKeyOf("st-france"));
        Assert.Equal("relations", FunctionMapModes.RelationsKeyOf(null));
        Assert.Equal("st-france", FunctionMapModes.FocusOf("relations:st-france"));
        Assert.Null(FunctionMapModes.FocusOf("relations"));
        Assert.Null(FunctionMapModes.FocusOf("relations:"));
        Assert.Equal("States: relations of France", FunctionMapModes.TitleOf(Realms, "relations:st-france"));
        Assert.Equal("States: relations (click a state)", FunctionMapModes.TitleOf(Realms, "relations"));
    }

    [Fact]
    public void Provinces_show_the_chosen_state_and_its_partners()
    {
        CharacterBook book = RelationTests.Book();
        string key = FunctionMapModes.RelationsKeyOf("st-france");

        // 1245: Paris lies in France (the chosen state) but is its own partner through the league first.
        var paris = FunctionMapModes.ItemsShown(Realms, "st-paris", book, key, 1245);
        Assert.Equal("Paris: League of the Rhone (Alliance)", Assert.Single(paris).Label);
        Assert.Equal(RelationTests.Alliance.Colour, paris[0].Colour);

        // In 1210 Paris is not in the league: it shows France, the chosen state.
        var chosen = Assert.Single(FunctionMapModes.ItemsShown(Realms, "st-paris", book, key, 1210));
        Assert.Equal(FunctionMapModes.FocusColour, chosen.Colour);
        Assert.Equal("France (the chosen state)", chosen.Label);

        // Dijon lies in Burgundy, an ally until 1250; after that, Burgundy (a vassal) still lies under France, the chosen state.
        Assert.Equal("Burgundy: Alliance", Assert.Single(FunctionMapModes.ItemsShown(Realms, "st-dijon", book, key, 1245)).Label);
        Assert.Equal("France (the chosen state)", Assert.Single(FunctionMapModes.ItemsShown(Realms, "st-dijon", book, key, 1250)).Label);

        // Chosen Savoy: Dijon shows France, Savoy's enemy, the nearest partner above it.
        Assert.Equal("France: War", Assert.Single(FunctionMapModes.ItemsShown(Realms, "st-dijon", book, FunctionMapModes.RelationsKeyOf("st-savoy"), 1245)).Label);

        // Chosen Burgundy in 1100 (no tie yet): Savoy is grey.
        Assert.Empty(FunctionMapModes.ItemsShown(Realms, "st-savoy", book, FunctionMapModes.RelationsKeyOf("st-burgundy"), 1100));

        // Savoy: at war; a second tie (an alliance too) gives two items, drawn as stripes.
        Assert.Equal(RelationTests.War.Colour, Assert.Single(FunctionMapModes.ItemsShown(Realms, "st-savoy", book, key, 1245)).Colour);
        CharacterBook both = book.WithRelation(new StateRelation("rl-odd", "rk-ally", "st-france", "st-savoy"));
        Assert.Equal(2, FunctionMapModes.ItemsShown(Realms, "st-savoy", both, key, 1245).Count);

        // Nobody chosen: grey everywhere.
        Assert.Empty(FunctionMapModes.ItemsShown(Realms, "st-france", book, FunctionMapModes.RelationsKey, 1245));

        Assert.Equal("Savoy: War", FunctionMapModes.ShownInWords(Realms, "st-savoy", book, key, 1245));
        Assert.Equal("no relation", FunctionMapModes.ShownInWords(Realms, "st-savoy", book, key, 1200));
        Assert.Equal("click a province to choose its state", FunctionMapModes.ShownInWords(Realms, "st-savoy", book, "relations", 1200));
        Assert.Equal("Savoy", FunctionMapModes.RelationItemStateName("rl:st-savoy:rk-war", Realms, StateNameForm.Short));
        Assert.Equal("France", FunctionMapModes.RelationItemStateName("rf:st-france", Realms, StateNameForm.Short));
        Assert.Equal("France", FunctionMapModes.RelationItemStateName("rf:st-france", Realms, StateNameForm.Long));  // no title: the short name
        Assert.Null(FunctionMapModes.RelationItemStateName("v:cs-x", Realms, StateNameForm.Short));
    }

    [Fact]
    public void A_click_chooses_the_nearest_state_with_a_tie()
    {
        CharacterBook book = RelationTests.Book();

        // Dijon has no tie, nor has Burgundy before 1200: its top state, France.
        Assert.Equal("st-france", FunctionMapModes.FocusForClick(Realms, "st-dijon", book, 1000));
        // From 1200 Burgundy is allied with France: Burgundy.
        Assert.Equal("st-burgundy", FunctionMapModes.FocusForClick(Realms, "st-dijon", book, 1210));
        Assert.Null(FunctionMapModes.FocusForClick(Realms, null, book, 1210));
        Assert.Null(FunctionMapModes.FocusForClick(Realms, "st-gone", book, 1210));
    }

    [Fact]
    public void The_legend_counts_the_partners()
    {
        AttributeBook attributes = AttributeBook.Empty.WithNewAttribute(Realms);
        attributes = attributes.WithValue("at-states", "pv-1", AttributeValue.FromState("st-dijon"))
            .WithValue("at-states", "pv-2", AttributeValue.FromState("st-savoy"))
            .WithValue("at-states", "pv-3", AttributeValue.FromState("st-france"));
        MapLegend legend = FunctionMapModes.LegendOf(attributes, "at-states", RelationTests.Book(), "relations:st-france", 1245,
            new[] { "pv-1", "pv-2", "pv-3", "pv-4" });
        Assert.Equal("States: relations of France", legend.Title);
        List<string> labels = new List<LegendEntry>(legend.Entries).ConvertAll(entry => entry.Label + " " + entry.ProvinceCount);
        Assert.Equal(new[] { "Burgundy: Alliance 1", "Savoy: War 1", "France (the chosen state) 1", MapLegend.NoValueLabel + " 1" }, labels);
    }
}
