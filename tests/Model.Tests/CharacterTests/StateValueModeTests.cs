// StateValueModeTests.cs
//
// WHAT: the map modes of the state attributes (format 1.18): one per state
// attribute and level of states, after every other mode of a States
// attribute (hidden ones only when asked, none without states), each
// province coloured by the value of the state shown for it on that level
// (that state's own value only), at the number looked at; the keys, the
// status line's words, the names of items and the legend.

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
    public void Each_state_attribute_gets_one_mode_per_level_after_the_others()
    {
        CharacterBook book = StateAttributeTests.Book()
            .WithFunction(new StateFunction("fn-king", "st-france", "King of France") { IsHeadOfState = true })
            .WithCharacterAttribute(CharacterAttributeTests.Faith())
            .WithStateAttribute(AttributeDefinition.MakeText("at-motto", "Motto").WithLabels(new string[0], true));

        // Realms reaches level 2 (France > Burgundy > Dijon): three modes per state attribute.
        Assert.Equal(new[]
            {
                "rulers", "rulers-lineage", "ruler-value:at-faith",
                SystemMode, "state-value:1:at-system", "state-value:2:at-system",
                LevyMode, "state-value:1:at-levy", "state-value:2:at-levy",
                "state-value:at-motto", "state-value:1:at-motto", "state-value:2:at-motto",
            },
            FunctionMapModes.KeysOf(Realms, book));
        Assert.DoesNotContain("state-value:at-motto", FunctionMapModes.KeysOf(Realms, book, showHidden: false));
        Assert.Equal(new[] { SystemMode, LevyMode }, FunctionMapModes.KeysOf(Realms, StateAttributeTests.Book(), deepestLevel: 0));

        // A States attribute without states: none.
        AttributeDefinition empty = AttributeDefinition.MakeStates("at-empty", "Empty", new LinkKind[0], new PoliticalState[0]);
        Assert.Empty(FunctionMapModes.KeysOf(empty, StateAttributeTests.Book()));

        Assert.True(FunctionMapModes.IsFunctionMode("state-value:1:at-system"));
        Assert.False(FunctionMapModes.IsStateValueKey("rulers"));
        Assert.True(FunctionMapModes.IsStateValueKey(SystemMode));
        Assert.Equal("state-value:2:at-system", FunctionMapModes.StateValueKeyOf("at-system", 2));
        Assert.Equal(SystemMode, FunctionMapModes.StateValueKeyOf("at-system", 0));
        Assert.True(FunctionMapModes.TryReadStateValueKey("state-value:2:at-system", out string id, out int level));
        Assert.Equal(("at-system", 2), (id, level));
        Assert.True(FunctionMapModes.TryReadStateValueKey(SystemMode, out id, out level));
        Assert.Equal(("at-system", 0), (id, level));  // the key saved by older versions: the top states
        Assert.Equal("States: Political system (top states)", FunctionMapModes.TitleOf(Realms, SystemMode, book));
        Assert.Equal("States: Political system (1 level down)", FunctionMapModes.TitleOf(Realms, "state-value:1:at-system", book));
        Assert.Equal("States: (state attribute) (top states)", FunctionMapModes.TitleOf(Realms, SystemMode));
        Assert.Equal("at-system", FunctionMapModes.StateAttributeOf("state-value:1:at-system", book)!.Id);
        Assert.Null(FunctionMapModes.StateAttributeOf(FunctionMapModes.RulersKey, book));
        Assert.Null(FunctionMapModes.FunctionShown(Realms, "st-paris", book, SystemMode));
    }

    [Theory]
    [InlineData("state-value:-1:at-1", "-1:at-1", 0)]
    [InlineData("state-value:99999999999:at-1", "99999999999:at-1", 0)]
    [InlineData("state-value:01:at-1", "at-1", 1)]
    [InlineData("state-value::at-1", ":at-1", 0)]
    [InlineData("state-value:2:x", "2:x", 0)]  // an ID typed by hand, not made by the app: never a level
    [InlineData("state-value:3:at-1", "at-1", 3)]
    public void Keys_are_read_safely(string key, string attributeId, int level)
    {
        Assert.True(FunctionMapModes.TryReadStateValueKey(key, out string readId, out int readLevel));
        Assert.Equal((attributeId, level), (readId, readLevel));
        Assert.False(FunctionMapModes.TryReadStateValueKey(null, out _, out _));
    }

    [Fact]
    public void A_province_shows_the_value_of_its_state_on_the_level()
    {
        CharacterBook book = StateAttributeTests.Book()
            .WithStateValue("st-dijon", "at-system", null, AttributeValue.FromChoice("cs-republic"));

        // Top states: Paris lies in France, Monarchy, then Republic from 1300.
        var monarchy = Assert.Single(FunctionMapModes.ItemsShown(Realms, "st-paris", book, SystemMode, 1250));
        Assert.Equal(("v:cs-monarchy", new MapColour(140, 40, 170), "Monarchy"), monarchy);
        Assert.Equal("Monarchy", FunctionMapModes.ItemLabel(monarchy.Key, SystemMode, book));
        Assert.Equal("Republic", Assert.Single(FunctionMapModes.ItemsShown(Realms, "st-paris", book, SystemMode, 1300)).Label);
        Assert.Equal("Monarchy (France)", FunctionMapModes.ShownInWords(Realms, "st-paris", book, SystemMode, 1250));

        // One level down: Paris itself has no value, so grey; it does not take France's.
        Assert.Empty(FunctionMapModes.ItemsShown(Realms, "st-paris", book, "state-value:1:at-system", 1250));
        Assert.Equal("no value", FunctionMapModes.ShownInWords(Realms, "st-paris", book, "state-value:1:at-system", 1250));

        // Dijon lies in Burgundy, a vassal drawn in its own colour: Burgundy is shown at the top and one level down.
        Assert.Empty(FunctionMapModes.ItemsShown(Realms, "st-dijon", book, SystemMode, 1250));
        Assert.Equal("Republic (Dijon)", FunctionMapModes.ShownInWords(Realms, "st-dijon", book, "state-value:2:at-system", 1250));

        // Savoy (no value), no state, the starting values only.
        Assert.Empty(FunctionMapModes.ItemsShown(Realms, "st-savoy", book, SystemMode, 1250));
        Assert.Empty(FunctionMapModes.ItemsShown(Realms, null, book, SystemMode, 1250));
        Assert.Equal("Monarchy", Assert.Single(FunctionMapModes.ItemsShown(Realms, "st-paris", book, SystemMode, double.NegativeInfinity)).Label);

        // A number: Burgundy's levy from 1100, on Dijon's province at the top level (Burgundy is shown there).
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
        Assert.Equal("States: Political system (top states)", legend.Title);
        Assert.Equal(2, legend.Entries.Count);
        Assert.Equal(("Monarchy", 2), (legend.Entries[0].Label, legend.Entries[0].ProvinceCount));
        Assert.Equal((MapLegend.NoValueLabel, 2), (legend.Entries[1].Label, legend.Entries[1].ProvinceCount));
    }
}
