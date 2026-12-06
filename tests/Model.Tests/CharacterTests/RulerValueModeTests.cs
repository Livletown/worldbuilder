// RulerValueModeTests.cs
//
// WHAT: the "Rulers' <attribute>" map modes (format 1.16): one per
// character attribute after "Rulers' lineages" (hidden ones only when
// asked), the colour of each state's ruler's value at the number looked
// at, co-rulers with the same value in one colour and with different
// values as stripes, rulers without a value left out, the words of the
// status line and the legend.

using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Tests.AttributeTests;
using Xunit;

namespace Worldbuilder.Model.Tests.CharacterTests;

public sealed class RulerValueModeTests
{
    private const string FaithMode = "ruler-value:at-faith";

    // France (top), Burgundy (vassal, own colour), Dijon (substate of Burgundy), Paris (substate of France).
    private static readonly AttributeDefinition Realms = StateModelTests.Realms();

    // Robert rules France (Pagan, then Sun Church from 1080); Philip rules Burgundy (no faith).
    private static CharacterBook Book()
    {
        return CharacterAttributeTests.Book()
            .WithAdded(new Character("ch-philip", "Philip"))
            .WithCharacterAttribute(AttributeDefinition.MakeText("at-motto", "Motto").WithLabels(new string[0], true))
            .WithFunction(new StateFunction("fn-king", "st-france", "King of France") { IsHeadOfState = true, Seats = 2 })
            .WithFunction(new StateFunction("fn-duke", "st-burgundy", "Duke of Burgundy") { IsHeadOfState = true })
            .WithHolding(new Holding("hd-1", "ch-robert", "fn-king") { Start = 1000 })
            .WithHolding(new Holding("hd-2", "ch-philip", "fn-duke") { Start = 1000 });
    }

    [Fact]
    public void Each_character_attribute_gets_a_rulers_mode()
    {
        CharacterBook book = Book();
        Assert.Equal(new[] { "rulers", "rulers-lineage", FaithMode, "ruler-value:at-prestige", "ruler-value:at-motto" },
            FunctionMapModes.KeysOf(Realms, book));
        Assert.DoesNotContain("ruler-value:at-motto", FunctionMapModes.KeysOf(Realms, book, showHidden: false));
        Assert.True(FunctionMapModes.IsFunctionMode(FaithMode));
        Assert.Equal("States: rulers' Faith", FunctionMapModes.TitleOf(Realms, FaithMode, book));
        Assert.Equal("States: rulers' (attribute)", FunctionMapModes.TitleOf(Realms, FaithMode));
        Assert.Equal("at-faith", FunctionMapModes.CharacterAttributeOf(FaithMode, book)!.Id);
        Assert.Null(FunctionMapModes.CharacterAttributeOf("rulers", book));

        // No head of state anywhere: no rulers' modes at all.
        Assert.Empty(FunctionMapModes.KeysOf(Realms, CharacterAttributeTests.Book()));
    }

    [Fact]
    public void A_state_shows_its_rulers_value_at_the_number()
    {
        CharacterBook book = Book();
        List<Character> rulers = FunctionMapModes.HoldersShown(Realms, "st-paris", book, FaithMode, 1050);
        Assert.Equal("ch-robert", Assert.Single(rulers).Id);

        var pagan = Assert.Single(FunctionMapModes.MeaningOf(rulers, book, FaithMode, 1050));
        Assert.Equal(("v:cf-pagan", new MapColour(120, 80, 40), "Pagan"), pagan);
        Assert.Equal("Pagan", FunctionMapModes.ItemLabel(pagan.Key, FaithMode, book));
        var sun = Assert.Single(FunctionMapModes.MeaningOf(rulers, book, FaithMode, 1080));
        Assert.Equal("Sun Church", sun.Label);
        Assert.Equal("Robert (Sun Church)", FunctionMapModes.InWords(rulers, book, FaithMode, 1100));

        // Philip has no faith: Dijon (under Burgundy, a vassal in its own colour) stays grey.
        List<Character> duke = FunctionMapModes.HoldersShown(Realms, "st-dijon", book, FaithMode, 1050);
        Assert.Equal("ch-philip", Assert.Single(duke).Id);
        Assert.Empty(FunctionMapModes.MeaningOf(duke, book, FaithMode, 1050));
        Assert.Equal("Philip", FunctionMapModes.InWords(duke, book, FaithMode, 1050));
    }

    [Fact]
    public void Co_rulers_share_a_colour_or_give_stripes()
    {
        CharacterBook book = Book().WithAdded(new Character("ch-hugo", "Hugo"))
            .WithHolding(new Holding("hd-3", "ch-hugo", "fn-king") { Start = 1000 });
        List<Character> rulers = FunctionMapModes.HoldersShown(Realms, "st-paris", book, FaithMode, 1050);
        Assert.Equal(2, rulers.Count);
        Assert.Single(FunctionMapModes.MeaningOf(rulers, book, FaithMode, 1050));  // Hugo has no faith: left out

        book = book.WithCharacterValue("ch-hugo", "at-faith", null, AttributeValue.FromChoice("cf-pagan"));
        Assert.Single(FunctionMapModes.MeaningOf(rulers.ConvertAll(r => book.Find(r.Id)!), book, FaithMode, 1050));  // both Pagan: one colour
        Assert.Equal(2, FunctionMapModes.MeaningOf(rulers.ConvertAll(r => book.Find(r.Id)!), book, FaithMode, 1090).Count);  // Sun Church and Pagan
    }

    [Fact]
    public void The_legend_counts_provinces_per_value()
    {
        AttributeBook attributes = AttributeBook.Empty.WithNewAttribute(Realms)
            .WithValue("at-states", "pv-1", AttributeValue.FromState("st-paris"))
            .WithValue("at-states", "pv-2", AttributeValue.FromState("st-paris"))
            .WithValue("at-states", "pv-3", AttributeValue.FromState("st-dijon"));
        MapLegend legend = FunctionMapModes.LegendOf(attributes, "at-states", Book(), FaithMode, 1090, new[] { "pv-1", "pv-2", "pv-3" });
        Assert.Equal("States: rulers' Faith", legend.Title);
        Assert.Equal(new[] { "Sun Church", MapLegend.NoValueLabel }, new List<LegendEntry>(legend.Entries).ConvertAll(e => e.Label));
        Assert.Equal(new[] { 2, 1 }, new List<LegendEntry>(legend.Entries).ConvertAll(e => e.ProvinceCount));
    }
}
