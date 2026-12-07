// StateValueModeTests.cs
//
// WHAT: the map modes of the state attributes (format 1.18): one per state
// attribute after every other mode of a States attribute (hidden ones only
// when asked, none without states), each province coloured by its own
// state's value or else by the nearest state above with one, at the number
// looked at; the status line's words, the names of items and the legend.

using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Tests.AttributeTests;
using Xunit;

namespace Worldbuilder.Model.Tests.CharacterTests;

public sealed class StateValueModeTests
{
    private const string SystemMode = "state-value:at-system";
    private const string LevyMode = "state-value:at-levy";

    // France (top), Burgundy (vassal), Dijon (substate of Burgundy), Paris (substate of France), Savoy (top).
    private static readonly AttributeDefinition Realms = StateModelTests.Realms();

    [Fact]
    public void Each_state_attribute_gets_a_mode_after_the_others()
    {
        CharacterBook book = StateAttributeTests.Book()
            .WithFunction(new StateFunction("fn-king", "st-france", "King of France") { IsHeadOfState = true })
            .WithCharacterAttribute(CharacterAttributeTests.Faith())
            .WithStateAttribute(AttributeDefinition.MakeText("at-motto", "Motto").WithLabels(new string[0], true));
        Assert.Equal(new[] { "rulers", "rulers-lineage", "ruler-value:at-faith", SystemMode, LevyMode, "state-value:at-motto" },
            FunctionMapModes.KeysOf(Realms, book));
        Assert.DoesNotContain("state-value:at-motto", FunctionMapModes.KeysOf(Realms, book, showHidden: false));

        // No function at all: the state attributes' modes still come.
        Assert.Equal(new[] { SystemMode, LevyMode }, FunctionMapModes.KeysOf(Realms, StateAttributeTests.Book()));

        // A States attribute without states: none.
        AttributeDefinition empty = AttributeDefinition.MakeStates("at-empty", "Empty", new LinkKind[0], new PoliticalState[0]);
        Assert.Empty(FunctionMapModes.KeysOf(empty, StateAttributeTests.Book()));

        Assert.True(FunctionMapModes.IsFunctionMode(SystemMode));
        Assert.True(FunctionMapModes.IsStateValueKey(SystemMode));
        Assert.False(FunctionMapModes.IsStateValueKey("rulers"));
        Assert.Equal("States: Political system", FunctionMapModes.TitleOf(Realms, SystemMode, book));
        Assert.Equal("States: (state attribute)", FunctionMapModes.TitleOf(Realms, SystemMode));
        Assert.Equal("at-system", FunctionMapModes.StateAttributeOf(SystemMode, book)!.Id);
        Assert.Null(FunctionMapModes.StateAttributeOf(FunctionMapModes.RulersKey, book));
        Assert.Null(FunctionMapModes.FunctionShown(Realms, "st-paris", book, SystemMode));
    }

    [Fact]
    public void A_province_shows_its_states_value_or_the_nearest_above()
    {
        CharacterBook book = StateAttributeTests.Book()
            .WithStateValue("st-dijon", "at-system", null, AttributeValue.FromChoice("cs-republic"));

        // Paris has no value of its own: France's Monarchy, then Republic from 1300.
        var monarchy = Assert.Single(FunctionMapModes.ItemsShown(Realms, "st-paris", book, SystemMode, 1250));
        Assert.Equal(("v:cs-monarchy", new MapColour(140, 40, 170), "Monarchy"), monarchy);
        Assert.Equal("Monarchy", FunctionMapModes.ItemLabel(monarchy.Key, SystemMode, book));
        Assert.Equal("Republic", Assert.Single(FunctionMapModes.ItemsShown(Realms, "st-paris", book, SystemMode, 1300)).Label);
        Assert.Equal("Monarchy (France)", FunctionMapModes.ShownInWords(Realms, "st-paris", book, SystemMode, 1250));

        // Dijon has its own value; Burgundy (none) takes France's.
        Assert.Equal("Republic (Dijon)", FunctionMapModes.ShownInWords(Realms, "st-dijon", book, SystemMode, 1250));
        Assert.Equal("Monarchy (France)", FunctionMapModes.ShownInWords(Realms, "st-burgundy", book, SystemMode, 1250));

        // Savoy (no value anywhere above), no state, the starting values only.
        Assert.Empty(FunctionMapModes.ItemsShown(Realms, "st-savoy", book, SystemMode, 1250));
        Assert.Equal("no value", FunctionMapModes.ShownInWords(Realms, "st-savoy", book, SystemMode, 1250));
        Assert.Empty(FunctionMapModes.ItemsShown(Realms, null, book, SystemMode, 1250));
        Assert.Equal("Monarchy", Assert.Single(FunctionMapModes.ItemsShown(Realms, "st-paris", book, SystemMode, double.NegativeInfinity)).Label);

        // A number: Burgundy's levy from 1100, shown on Dijon too.
        Assert.Empty(FunctionMapModes.ItemsShown(Realms, "st-dijon", book, LevyMode, 1099));
        Assert.Equal("v:500", Assert.Single(FunctionMapModes.ItemsShown(Realms, "st-dijon", book, LevyMode, 1100)).Key);

        // A removed attribute shows nothing.
        Assert.Empty(FunctionMapModes.ItemsShown(Realms, "st-paris", book, "state-value:at-gone", 1250));
    }

    [Fact]
    public void The_legend_counts_provinces_per_value()
    {
        AttributeBook attributes = AttributeBook.Empty.WithNewAttribute(Realms)
            .WithValue("at-states", "pv-1", AttributeValue.FromState("st-paris"))
            .WithValue("at-states", "pv-2", AttributeValue.FromState("st-paris"))
            .WithValue("at-states", "pv-3", AttributeValue.FromState("st-savoy"));
        MapLegend legend = FunctionMapModes.LegendOf(attributes, "at-states", StateAttributeTests.Book(), SystemMode, 1250,
            new List<string> { "pv-1", "pv-2", "pv-3", "pv-4" });
        Assert.Equal("States: Political system", legend.Title);
        Assert.Equal(2, legend.Entries.Count);
        Assert.Equal(("Monarchy", 2), (legend.Entries[0].Label, legend.Entries[0].ProvinceCount));
        Assert.Equal((MapLegend.NoValueLabel, 2), (legend.Entries[1].Label, legend.Entries[1].ProvinceCount));
    }
}
