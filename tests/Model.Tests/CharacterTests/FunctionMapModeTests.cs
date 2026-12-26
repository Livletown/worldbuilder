// FunctionMapModeTests.cs
//
// WHAT: the map modes that come from functions (format 1.15): which modes
// a States attribute gets, which holders a province shows on "Rulers"
// (the top state, or a vassal's own ruler), on "Holders of <name>" (the
// nearest state with that name), on "Rulers' lineages", the legend's
// counts, and the colour of a character (always the same).

using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Tests.AttributeTests;
using Xunit;

namespace Worldbuilder.Model.Tests.CharacterTests;

public sealed class FunctionMapModeTests
{
    // France (top), Burgundy (vassal of France, own colour), Dijon (substate of Burgundy), Paris (substate of France).
    private static readonly AttributeDefinition Realms = StateModelTests.Realms();

    private static CharacterBook Rulers()
    {
        MapColour gold = new MapColour(200, 160, 0);
        Character robert = new Character("ch-robert", "Robert") { LineageId = "ln-capet" };
        Character philip = new Character("ch-philip", "Philip");
        Character anna = new Character("ch-anna", "Anna");
        return new CharacterBook(new[] { robert, philip, anna }, new List<Marriage>(), new[] { new Lineage("ln-capet", "Capet", gold) })
            .WithFunction(new StateFunction("fn-king", "st-france", "King of France") { IsHeadOfState = true })
            .WithFunction(new StateFunction("fn-hand", "st-france", "Hand"))
            .WithFunction(new StateFunction("fn-duke", "st-burgundy", "Duke of Burgundy") { IsHeadOfState = true })
            .WithFunction(new StateFunction("fn-hand-b", "st-burgundy", "hand"))
            .WithHolding(new Holding("hd-1", "ch-robert", "fn-king") { Start = 1000 })
            .WithHolding(new Holding("hd-2", "ch-philip", "fn-duke") { Start = 1000 })
            .WithHolding(new Holding("hd-3", "ch-anna", "fn-hand") { Start = 1000 });
    }

    [Fact]
    public void States_with_functions_get_rulers_and_holders_modes()
    {
        Assert.Empty(FunctionMapModes.KeysOf(Realms, CharacterBook.Empty));
        List<string> keys = FunctionMapModes.KeysOf(Realms, Rulers());
        Assert.Equal(new[] { "rulers", "rulers-lineage", "holders:Hand" }, keys);
        Assert.True(FunctionMapModes.IsFunctionMode("holders:Hand"));
        Assert.False(FunctionMapModes.IsFunctionMode("depth-0"));
        Assert.Equal("States: holders of Hand", FunctionMapModes.TitleOf(Realms, "holders:Hand"));
        Assert.Equal("States: rulers' dynasties", FunctionMapModes.TitleOf(Realms, "rulers-lineage"));
    }

    [Fact]
    public void Rulers_follow_the_top_state_and_a_vassal_shows_its_own_ruler()
    {
        CharacterBook book = Rulers();
        Assert.Equal("ch-robert", Assert.Single(FunctionMapModes.HoldersShown(Realms, "st-paris", book, "rulers", 1010)).Id);

        // Burgundy is a vassal drawn in its own colour: Dijon shows the duke.
        Assert.Equal("ch-philip", Assert.Single(FunctionMapModes.HoldersShown(Realms, "st-dijon", book, "rulers", 1010)).Id);
        Assert.Empty(FunctionMapModes.HoldersShown(Realms, "st-paris", book, "rulers", 990));
        Assert.Empty(FunctionMapModes.HoldersShown(Realms, "st-savoy", book, "rulers", 1010));
        Assert.Empty(FunctionMapModes.HoldersShown(Realms, null, book, "rulers", 1010));

        // The starting values (minus infinity): only holdings without a start count.
        Assert.Empty(FunctionMapModes.HoldersShown(Realms, "st-paris", book, "rulers", FunctionMapModes.NumberLookedAt(null)));
    }

    [Fact]
    public void Holders_of_a_name_use_the_nearest_state_with_that_name()
    {
        CharacterBook book = Rulers();

        // Dijon has no Hand; Burgundy's "hand" (nobody holds it) is nearer than France's.
        Assert.Empty(FunctionMapModes.HoldersShown(Realms, "st-dijon", book, "holders:Hand", 1010));
        Assert.Equal("ch-anna", Assert.Single(FunctionMapModes.HoldersShown(Realms, "st-paris", book, "holders:Hand", 1010)).Id);
    }

    [Fact]
    public void Lineage_mode_legend_and_colours()
    {
        CharacterBook book = Rulers();
        List<Character> robert = FunctionMapModes.HoldersShown(Realms, "st-paris", book, "rulers", 1010);
        var lineage = Assert.Single(FunctionMapModes.MeaningOf(robert, book, "rulers-lineage", 1010));
        Assert.Equal("ln-capet", lineage.Key);
        Assert.Equal(new MapColour(200, 160, 0), lineage.Colour);
        Assert.Equal("Robert (Capet)", FunctionMapModes.InWords(robert, book, "rulers-lineage", 1010));
        Assert.Empty(FunctionMapModes.MeaningOf(FunctionMapModes.HoldersShown(Realms, "st-dijon", book, "rulers", 1010), book, "rulers-lineage", 1010));

        AttributeBook attributes = AttributeBook.Empty.WithNewAttribute(Realms)
            .WithValue("at-states", "pv-1", AttributeValue.FromState("st-paris"))
            .WithValue("at-states", "pv-2", AttributeValue.FromState("st-paris"))
            .WithValue("at-states", "pv-3", AttributeValue.FromState("st-dijon"));
        MapLegend legend = FunctionMapModes.LegendOf(attributes, "at-states", book, "rulers", 1010, new[] { "pv-1", "pv-2", "pv-3", "pv-4" });
        Assert.Equal("States: rulers", legend.Title);
        Assert.Equal(new[] { "Robert", "Philip", MapLegend.NoValueLabel }, new List<LegendEntry>(legend.Entries).ConvertAll(e => e.Label));
        Assert.Equal(new[] { 2, 1, 1 }, new List<LegendEntry>(legend.Entries).ConvertAll(e => e.ProvinceCount));

        Assert.Equal(CharacterColours.Of("ch-robert"), CharacterColours.Of("ch-robert"));
        Assert.Equal(CharacterColours.Of("ch-robert"), legend.Entries[0].Colour);
        Assert.Equal("Robert and Philip", FunctionMapModes.InWords(new List<Character> { robert[0], book.Find("ch-philip")! }, book, "rulers", 1010));
    }
}
