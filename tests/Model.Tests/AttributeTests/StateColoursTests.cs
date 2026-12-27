// StateColoursTests.cs
//
// WHAT: how vassals and other lower states look on the map (format 1.33):
// striped with their upper state's colour, in a shade of it, or named with
// it; on which levels; through several links; in the legend; and that a
// copy of the attribute keeps the choice.

using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Attributes;
using Xunit;

namespace Worldbuilder.Model.Tests.AttributeTests;

public sealed class StateColoursTests
{
    private static readonly MapColour Blue = new MapColour(21, 101, 192);
    private static readonly MapColour Red = new MapColour(198, 40, 40);
    private static readonly MapColour Green = new MapColour(46, 125, 50);

    // Dijon under Burgundy under France, and Brittany under France.
    private static AttributeDefinition Realms(LinkKind burgundy, LinkKind dijon)
    {
        return AttributeDefinition.MakeStates("at-s", "Realms", burgundy.Id == dijon.Id ? new[] { burgundy } : new[] { burgundy, dijon }, new[]
        {
            new PoliticalState("st-france", "France", Blue, null, null),
            new PoliticalState("st-burgundy", "Burgundy", Red, "st-france", burgundy.Id),
            new PoliticalState("st-brittany", "Brittany", Red, "st-france", burgundy.Id),
            new PoliticalState("st-dijon", "Dijon", Green, "st-burgundy", dijon.Id),
        });
    }

    private static LinkKind Kind(string id, LinkColouring colouring, bool named = false)
    {
        return new LinkKind(id, "Vassal", colouring, named);
    }

    private static MapColour? ColourOf(AttributeDefinition states, string stateId, int level)
    {
        return AttributeColours.ColourOf(states, AttributeValue.FromState(stateId), StateLevels.KeyOf(level));
    }

    private static List<MapColour>? StripesOf(AttributeDefinition states, string stateId, int level)
    {
        return AttributeColours.StripesOf(states, AttributeValue.FromState(stateId), StateLevels.KeyOf(level));
    }

    [Fact]
    public void A_striped_vassal_keeps_its_colour_with_its_overlords_in_one_stripe_of_three()
    {
        LinkKind kind = Kind("lk-v", LinkColouring.OwnColourStriped);
        AttributeDefinition states = Realms(kind, kind);
        Assert.Equal(Red, ColourOf(states, "st-burgundy", 0));
        Assert.Equal(new[] { Red, Red, Blue }, StripesOf(states, "st-burgundy", 0));
        Assert.Equal(new[] { Green, Green, Red }, StripesOf(states, "st-dijon", 0));  // its own overlord's colour, not the top one's
        Assert.Null(StripesOf(states, "st-france", 0));

        // On its own level, a state has its plain colour.
        Assert.Null(StripesOf(states, "st-burgundy", 1));
        Assert.Equal(new[] { Green, Green, Red }, StripesOf(states, "st-dijon", 1));
        Assert.Null(AttributeColours.StripesOf(states, AttributeValue.FromState("st-dijon"), null));
        Assert.Null(AttributeColours.StripesOf(states, null, "depth-0"));
    }

    [Fact]
    public void A_shaded_vassal_is_near_its_overlords_colour_and_differs_from_its_neighbour()
    {
        LinkKind kind = Kind("lk-v", LinkColouring.UpperShade);
        AttributeDefinition states = Realms(kind, kind);
        MapColour burgundy = ColourOf(states, "st-burgundy", 0)!.Value;
        MapColour brittany = ColourOf(states, "st-brittany", 0)!.Value;
        Assert.Equal(StateColours.Shade(Blue, 1), burgundy);
        Assert.NotEqual(Blue, burgundy);
        Assert.NotEqual(burgundy, brittany);
        Assert.True(burgundy.Blue > burgundy.Red && brittany.Blue > brittany.Red, "both are still blue");
        Assert.Null(StripesOf(states, "st-burgundy", 0));

        // A vassal's vassal: a shade of the shade; on its overlord's level, of the overlord's own colour.
        Assert.Equal(StateColours.Shade(burgundy, 3), ColourOf(states, "st-dijon", 0));
        Assert.Equal(StateColours.Shade(Red, 3), ColourOf(states, "st-dijon", 1));
        Assert.Equal(Green, ColourOf(states, "st-dijon", 2));
        Assert.Equal(Red, ColourOf(states, "st-burgundy", 1));
    }

    [Fact]
    public void Under_a_substate_the_colour_is_the_one_the_map_shows_there()
    {
        // Burgundy is drawn as France, so its vassal Dijon takes France's blue on the top level.
        AttributeDefinition shaded = Realms(Kind("lk-sub", LinkColouring.UpperColour), Kind("lk-v", LinkColouring.UpperShade));
        Assert.Equal(StateColours.Shade(Blue, 3), ColourOf(shaded, "st-dijon", 0));
        AttributeDefinition striped = Realms(Kind("lk-sub", LinkColouring.UpperColour), Kind("lk-v", LinkColouring.OwnColourStriped));
        Assert.Equal(new[] { Green, Green, Blue }, StripesOf(striped, "st-dijon", 0));
    }

    [Theory]
    [InlineData(21, 101, 192)]
    [InlineData(255, 255, 255)]
    [InlineData(0, 0, 0)]
    [InlineData(255, 235, 59)]
    [InlineData(20, 20, 60)]
    public void The_six_shades_of_a_colour_all_differ_from_it_and_from_each_other(byte red, byte green, byte blue)
    {
        MapColour colour = new MapColour(red, green, blue);
        HashSet<MapColour> seen = new HashSet<MapColour> { colour };
        for (int i = 0; i < StateColours.ShadeCount; i++)
        {
            Assert.True(seen.Add(StateColours.Shade(colour, i)));
        }

        Assert.Equal(StateColours.Shade(colour, 0), StateColours.Shade(colour, StateColours.ShadeCount));
    }

    [Fact]
    public void The_name_says_the_overlord_only_when_the_kind_asks_for_it()
    {
        AttributeDefinition states = Realms(Kind("lk-v", LinkColouring.UpperShade, true), Kind("lk-sub", LinkColouring.UpperColour));
        Assert.Equal("Burgundy\n(France)", StateColours.MapNameOf(states, states.FindState("st-burgundy")!, StateNameStyle.Default));
        Assert.True(StateColours.IsNamedWithUpper(states, states.FindState("st-burgundy")!));
        Assert.Equal("Dijon", StateColours.MapNameOf(states, states.FindState("st-dijon")!, StateNameStyle.Default));
        Assert.Equal("France", StateColours.MapNameOf(states, states.FindState("st-france")!, StateNameStyle.Default));
        Assert.False(StateColours.IsNamedWithUpper(states, states.FindState("st-france")!));

        // A line break typed in a name makes no line of its own.
        AttributeDefinition broken = states.WithStates(states.LinkKinds, states.States.Select(state => state.WithName(state.Name + "\nx")).ToList());
        Assert.Equal("Burgundy x\n(France x)", StateColours.MapNameOf(broken, broken.FindState("st-burgundy")!, StateNameStyle.Default));

        List<PoliticalState> unnamed = new List<PoliticalState>();
        foreach (PoliticalState state in states.States)
        {
            unnamed.Add(state.Id == "st-france" || state.Id == "st-brittany" ? state.WithName(" ") : state);
        }

        AttributeDefinition blank = states.WithStates(states.LinkKinds, unnamed);
        Assert.Equal("Burgundy", StateColours.MapNameOf(blank, blank.FindState("st-burgundy")!, StateNameStyle.Default));  // no empty brackets
        Assert.Equal(" ", StateColours.MapNameOf(blank, blank.FindState("st-brittany")!, StateNameStyle.Default));
    }

    [Fact]
    public void The_legend_shows_the_shade_and_a_copy_keeps_the_choice()
    {
        LinkKind kind = Kind("lk-v", LinkColouring.UpperShade, true);
        AttributeDefinition states = Realms(kind, kind);
        AttributeBook book = AttributeBook.Empty.WithNewAttribute(states).WithValue("at-s", "pv-1", AttributeValue.FromState("st-burgundy"));
        LegendEntry line = Assert.Single(MapLegend.For(book, "at-s", "depth-0", new[] { "pv-1" }).Entries);
        Assert.Equal(StateColours.Shade(Blue, 1), line.Colour);
        Assert.Equal(Red, Assert.Single(MapLegend.For(book, "at-s", "depth-1", new[] { "pv-1" }).Entries).Colour);

        Assert.False(kind.SameAs(new LinkKind("lk-v", "Vassal", LinkColouring.UpperShade, false)));
        Assert.False(kind.SameAs(new LinkKind("lk-v", "Vassal", LinkColouring.OwnColour, true)));
        LinkKind copied = Assert.Single(AttributeCopies.Make(states, "Copy", date => true).LinkKinds);
        Assert.Equal(LinkColouring.UpperShade, copied.Colouring);
        Assert.True(copied.NamedWithUpper);
    }
}
