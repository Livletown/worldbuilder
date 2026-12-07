// StateModelTests.cs
//
// WHAT: tests of states (format 1.12, StateFamily.cs and
// AttributeDefinitionStates.cs): the rules a States attribute keeps (no
// link without a kind, no state under itself, no circle), the chain of
// states above a state, levels, which state each level's map mode shows
// (with the "drawn in the upper state's colour" rule), cleaning links to
// removed states and kinds, colours, words and the legend.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Xunit;

namespace Worldbuilder.Model.Tests.AttributeTests;

public sealed class StateModelTests
{
    private static readonly MapColour Blue = new MapColour(0, 0, 200);
    private static readonly MapColour Red = new MapColour(200, 0, 0);
    private static readonly MapColour Green = new MapColour(0, 150, 0);
    private static readonly MapColour Grey = new MapColour(120, 120, 120);

    /// <summary>
    /// France (top); Burgundy, a vassal of France (keeps its own colour);
    /// Dijon, a substate of Burgundy; Paris, a substate of France; Savoy, a top state.
    /// </summary>
    public static AttributeDefinition Realms()
    {
        return AttributeDefinition.MakeStates("at-states", "States",
            new[] { new LinkKind("lk-sub", "Substate", true), new LinkKind("lk-vassal", "Vassal", false) },
            new[]
            {
                new PoliticalState("st-france", "France", Blue, null, null),
                new PoliticalState("st-burgundy", "Burgundy", Red, "st-france", "lk-vassal"),
                new PoliticalState("st-dijon", "Dijon", Green, "st-burgundy", "lk-sub"),
                new PoliticalState("st-paris", "Paris", Grey, "st-france", "lk-sub"),
                new PoliticalState("st-savoy", "Savoy", Grey, null, null),
            });
    }

    [Fact]
    public void A_states_attribute_refuses_broken_links()
    {
        LinkKind[] kinds = { new LinkKind("lk-sub", "Substate", true) };
        PoliticalState top = new PoliticalState("st-a", "A", Blue, null, null);

        // An upper state without a kind, a kind without an upper state.
        Assert.Throws<ArgumentException>(() => AttributeDefinition.MakeStates("at-1", "S", kinds,
            new[] { top, new PoliticalState("st-b", "B", Red, "st-a", null) }));
        Assert.Throws<ArgumentException>(() => AttributeDefinition.MakeStates("at-1", "S", kinds,
            new[] { top, new PoliticalState("st-b", "B", Red, null, "lk-sub") }));

        // Under itself, under a missing state, by a missing kind.
        Assert.Throws<ArgumentException>(() => AttributeDefinition.MakeStates("at-1", "S", kinds,
            new[] { new PoliticalState("st-a", "A", Blue, "st-a", "lk-sub") }));
        Assert.Throws<ArgumentException>(() => AttributeDefinition.MakeStates("at-1", "S", kinds,
            new[] { top, new PoliticalState("st-b", "B", Red, "st-gone", "lk-sub") }));
        Assert.Throws<ArgumentException>(() => AttributeDefinition.MakeStates("at-1", "S", kinds,
            new[] { top, new PoliticalState("st-b", "B", Red, "st-a", "lk-gone") }));

        // A circle: A under B, B under A.
        ArgumentException circle = Assert.Throws<ArgumentException>(() => AttributeDefinition.MakeStates("at-1", "S", kinds,
            new[] { new PoliticalState("st-a", "A", Blue, "st-b", "lk-sub"), new PoliticalState("st-b", "B", Red, "st-a", "lk-sub") }));
        Assert.Contains("circle", circle.Message);

        // Two changes at one date, and repeated IDs.
        Assert.Throws<ArgumentException>(() => AttributeDefinition.MakeStates("at-1", "S", kinds,
            new[] { top, new PoliticalState("st-b", "B", Red, null, null, linkChanges: new[] { new StateLinkChange("dt-1", null, null), new StateLinkChange("dt-1", "st-a", "lk-sub") }) }));
        Assert.Throws<ArgumentException>(() => AttributeDefinition.MakeStates("at-1", "S", kinds, new[] { top, top }));
    }

    [Fact]
    public void The_chain_and_the_level_of_a_state_follow_its_links()
    {
        AttributeDefinition realms = Realms();
        List<PoliticalState> chain = realms.UpperChain("st-dijon");
        Assert.Equal(new[] { "st-dijon", "st-burgundy", "st-france" }, chain.ConvertAll(state => state.Id));
        Assert.Equal(0, realms.StateLevel("st-france"));
        Assert.Equal(2, realms.StateLevel("st-dijon"));
        Assert.Equal(-1, realms.StateLevel("st-gone"));
        Assert.Equal(2, realms.DeepestStateLevel());
        Assert.Equal("st-burgundy", realms.StateOnLevel("st-dijon", 1)!.Id);
        Assert.Null(realms.StateOnLevel("st-paris", 2));
        Assert.Equal(new[] { "st-burgundy", "st-paris" }, realms.StatesDirectlyUnder("st-france").ConvertAll(state => state.Id));
    }

    [Fact]
    public void Each_level_shows_the_state_above_and_a_vassal_keeps_its_own_colour()
    {
        AttributeDefinition realms = Realms();

        // Top level: Paris (a substate) is shown as France; Dijon stops at
        // Burgundy, because Burgundy is a vassal, drawn in its own colour.
        Assert.Equal("st-france", realms.StateShownOnLevel("st-paris", 0)!.Id);
        Assert.Equal("st-burgundy", realms.StateShownOnLevel("st-dijon", 0)!.Id);
        Assert.Equal("st-savoy", realms.StateShownOnLevel("st-savoy", 0)!.Id);

        // One level down: Dijon shows Burgundy; Paris is itself on that level.
        Assert.Equal("st-burgundy", realms.StateShownOnLevel("st-dijon", 1)!.Id);
        Assert.Equal("st-paris", realms.StateShownOnLevel("st-paris", 1)!.Id);

        // A level deeper than the state: its own state.
        Assert.Equal("st-france", realms.StateShownOnLevel("st-france", 2)!.Id);
        Assert.Equal("st-dijon", realms.StateShownOnLevel("st-dijon", 5)!.Id);

        // The same through the map-mode rules (level keys).
        AttributeValue dijon = AttributeValue.FromState("st-dijon");
        Assert.Equal(Red, AttributeColours.ColourOf(realms, dijon, StateLevels.KeyOf(0)));
        Assert.Equal(Green, AttributeColours.ColourOf(realms, dijon, null));
        Assert.Equal("Burgundy", AttributeColours.Describe(realms, dijon, StateLevels.KeyOf(1)));
        Assert.Equal(Blue, AttributeColours.ColourOf(realms, AttributeValue.FromState("st-paris"), StateLevels.KeyOf(0)));
    }

    [Fact]
    public void Level_keys_and_names_read_back()
    {
        Assert.Equal("depth-3", StateLevels.KeyOf(3));
        Assert.True(StateLevels.TryReadLevel("depth-3", out int level));
        Assert.Equal(3, level);
        Assert.False(StateLevels.TryReadLevel("lv-region", out _));
        Assert.False(StateLevels.TryReadLevel(null, out _));
        Assert.Equal("top states", StateLevels.NameOf(0));
        Assert.Equal("1 level down", StateLevels.NameOf(1));
        Assert.Equal("2 levels down", StateLevels.NameOf(2));
        Assert.Equal("States: 1 level down", MapLegend.TitleOf(Realms(), StateLevels.KeyOf(1)));
    }

    [Fact]
    public void Cleaning_drops_links_to_removed_states_and_kinds()
    {
        AttributeDefinition realms = Realms();
        List<PoliticalState> withoutBurgundy = new List<PoliticalState>(realms.States);
        withoutBurgundy.RemoveAll(state => state.Id == "st-burgundy");

        // Strict: Dijon would lie under a missing state.
        Assert.Throws<ArgumentException>(() => realms.WithStates(realms.LinkKinds, withoutBurgundy));
        AttributeDefinition cleaned = realms.WithStatesCleaned(realms.LinkKinds, withoutBurgundy);
        Assert.Null(cleaned.FindState("st-dijon")!.UpperId);
        Assert.Equal("st-france", cleaned.FindState("st-paris")!.UpperId);

        // Removing the kind "Substate": Dijon and Paris lie under none.
        AttributeDefinition noSubstates = realms.WithStatesCleaned(new[] { realms.LinkKinds[1] }, realms.States);
        Assert.Null(noSubstates.FindState("st-paris")!.UpperId);
        Assert.Equal("st-france", noSubstates.FindState("st-burgundy")!.UpperId);
    }

    [Fact]
    public void A_province_of_a_removed_state_moves_to_the_state_above()
    {
        AttributeBook book = AttributeBook.Empty.WithNewAttribute(Realms())
            .WithValue("at-states", "pv-1", AttributeValue.FromState("st-dijon"))
            .WithValue("at-states", "pv-2", AttributeValue.FromState("st-savoy"));
        AttributeDefinition realms = book.Find("at-states")!;
        List<PoliticalState> kept = new List<PoliticalState>(realms.States);
        kept.RemoveAll(state => state.Id == "st-dijon" || state.Id == "st-savoy");
        AttributeBook after = book.WithChangedAttribute(realms.WithStatesCleaned(realms.LinkKinds, kept));
        Assert.Equal("st-burgundy", after.ValueOf("at-states", "pv-1")!.ChoiceId);
        Assert.Null(after.ValueOf("at-states", "pv-2"));
    }

    [Fact]
    public void The_legend_lists_only_the_states_shown()
    {
        AttributeBook book = AttributeBook.Empty.WithNewAttribute(Realms())
            .WithValue("at-states", "pv-1", AttributeValue.FromState("st-dijon"))
            .WithValue("at-states", "pv-2", AttributeValue.FromState("st-paris"))
            .WithValue("at-states", "pv-3", AttributeValue.FromState("st-paris"));
        MapLegend legend = MapLegend.For(book, "at-states", StateLevels.KeyOf(0), new[] { "pv-1", "pv-2", "pv-3", "pv-4" });
        Assert.Equal("States: top states", legend.Title);
        Assert.Equal(3, legend.Entries.Count);
        Assert.Equal(new LegendEntry(Blue, "France", 2) { StateId = "st-france" }, legend.Entries[0]);  // the state's ID shows its flag (format 1.20)
        Assert.Equal(new LegendEntry(Red, "Burgundy", 1) { StateId = "st-burgundy" }, legend.Entries[1]);
        Assert.Equal(MapLegend.NoValueLabel, legend.Entries[2].Label);
    }

    [Fact]
    public void A_circle_is_found_in_any_table_of_links()
    {
        Dictionary<string, string?> uppers = new Dictionary<string, string?>
        {
            ["a"] = "b", ["b"] = "c", ["c"] = null, ["d"] = "e", ["e"] = "d",
        };
        string? found = AttributeDefinition.StateInCircle(uppers);
        Assert.True(found == "d" || found == "e");
        uppers["e"] = "a";
        Assert.Null(AttributeDefinition.StateInCircle(uppers));
    }
}
