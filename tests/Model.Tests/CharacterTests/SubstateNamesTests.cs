// SubstateNamesTests.cs
//
// WHAT: tests of which substate is written over a province and with which
// words (0.50.0): the next level down or the lowest state, counted from the
// state whose colour is shown; nothing for a state shown itself; a vassal
// drawn in its own colour counts as shown; the words under the name on each
// kind of map mode.

using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Xunit;

namespace Worldbuilder.Model.Tests.CharacterTests;

public sealed class SubstateNamesTests
{
    private static readonly MapColour Grey = new MapColour(100, 100, 100);

    // France > Burgundy > Dijon (drawn in the upper colour); France > Brittany > Rennes, Brittany drawn in its own colour.
    private static AttributeDefinition Realms()
    {
        LinkKind[] kinds = { new LinkKind("lk-sub", "Substate", true), new LinkKind("lk-vassal", "Vassal", false) };
        return AttributeDefinition.MakeStates("at-s", "Realms", kinds, new[]
        {
            new PoliticalState("st-france", "France", Grey, null, null),
            new PoliticalState("st-burgundy", "Burgundy", Grey, "st-france", "lk-sub"),
            new PoliticalState("st-dijon", "Dijon", Grey, "st-burgundy", "lk-sub"),
            new PoliticalState("st-brittany", "Brittany", Grey, "st-france", "lk-vassal"),
            new PoliticalState("st-rennes", "Rennes", Grey, "st-brittany", "lk-sub"),
        });
    }

    private static CharacterBook Book()
    {
        AttributeDefinition system = AttributeDefinition.MakeCategory("at-system", "System", new[]
        {
            new CategoryChoice("cs-monarchy", "Monarchy", Grey),
            new CategoryChoice("cs-republic", "Republic", Grey),
        });
        return CharacterBook.Empty
            .WithStateAttribute(system)
            .WithStateAttribute(AttributeDefinition.MakeNumber("at-army", "Army", new NumberScale(0, 100, Grey, Grey)))
            .WithStateValue("st-france", "at-system", null, AttributeValue.FromChoice("cs-monarchy"))
            .WithStateValue("st-burgundy", "at-system", null, AttributeValue.FromChoice("cs-republic"))
            .WithStateValue("st-burgundy", "at-army", null, AttributeValue.FromNumber(12))
            .WithAdded(new Character("ch-philip", "Philip"))
            .WithFunction(new StateFunction("fn-duke", "st-burgundy", "Duke") { IsHeadOfState = true })
            .WithHolding(new Holding("hd-1", "ch-philip", "fn-duke"))
            .WithRelationKind(new RelationKind("rk-ally", "Alliance", Grey))
            .WithRelation(new StateRelation("rl-1", "rk-ally", "st-burgundy", "st-brittany"));
    }

    [Theory]
    [InlineData("st-dijon", "depth-0", false, "st-burgundy")]
    [InlineData("st-dijon", "depth-0", true, "st-dijon")]
    [InlineData("st-dijon", "depth-1", false, "st-dijon")]
    [InlineData("st-dijon", "depth-2", false, null)]
    [InlineData("st-burgundy", "depth-0", true, "st-burgundy")]
    [InlineData("st-france", "depth-0", false, null)]
    [InlineData("st-brittany", "depth-0", false, null)]  // drawn in its own colour: it is the state shown
    [InlineData("st-rennes", "depth-0", false, "st-rennes")]
    [InlineData("st-dijon", "state-value:at-system", false, "st-burgundy")]
    [InlineData("st-dijon", "state-value:1:at-system", false, "st-dijon")]
    [InlineData("st-dijon", "rulers", false, "st-burgundy")]
    [InlineData("st-dijon", "holders:Duke", false, "st-dijon")]  // Burgundy's duke colours it
    [InlineData("st-burgundy", "holders:Duke", false, null)]
    [InlineData("st-dijon", "holders:Nobody", false, "st-burgundy")]
    [InlineData("st-dijon", "relations:st-burgundy", false, "st-dijon")]  // the chosen state
    [InlineData("st-dijon", "relations:st-brittany", false, "st-dijon")]  // Burgundy is its ally
    [InlineData("st-dijon", "relations", false, "st-burgundy")]  // nobody chosen
    [InlineData("st-dijon", null, true, null)]
    [InlineData(null, "depth-0", true, null)]
    [InlineData("st-gone", "depth-0", true, null)]
    public void The_substate_is_the_one_under_the_state_shown(string? own, string? mode, bool lowest, string? expected)
    {
        Assert.Equal(expected, SubstateNames.SubstateOf(Realms(), own, Book(), mode, lowest, 0)?.Id);
    }

    [Theory]
    [InlineData("depth-0", "", "Burgundy")]
    [InlineData("depth-0", "at-army,at-system,at-gone", "Burgundy\nRepublic\nArmy: 12")]  // in the order of the attributes
    [InlineData("state-value:at-system", "", "Burgundy\nRepublic")]
    [InlineData("state-value:at-system", "at-system", "Burgundy\nRepublic")]  // not twice
    [InlineData("rulers", "at-army", "Burgundy\nPhilip\nArmy: 12")]
    public void The_words_follow_the_map_mode_then_the_ticked_attributes(string mode, string ticked, string expected)
    {
        PoliticalState burgundy = Realms().FindState("st-burgundy")!;
        List<string> ids = new List<string>(ticked.Split(',', System.StringSplitOptions.RemoveEmptyEntries));
        Assert.Equal(expected, SubstateNames.TextOf(Realms(), burgundy, Book(), mode, ids, double.NegativeInfinity, StateNameStyle.Default));
    }

    [Fact]
    public void A_state_without_values_is_only_named_and_a_line_break_in_a_name_is_a_space()
    {
        PoliticalState dijon = Realms().FindState("st-dijon")!;
        Assert.Equal("Dijon", SubstateNames.TextOf(Realms(), dijon, Book(), "state-value:at-system", new[] { "at-army" }, 0, StateNameStyle.Default));
        Assert.Equal("Old Dijon", SubstateNames.TextOf(Realms(), new PoliticalState("st-x", "Old\nDijon", Grey, null, null), Book(), "depth-0", new string[0], 0, StateNameStyle.Default));
    }
}
