// StateNamesTests.cs
//
// WHAT: short and long names of states (format 1.34): the long name made
// from the title or written by hand, a title taken off a name that begins
// with it, which names the map writes (also in the brackets of a vassal),
// and that changing, copying and pasting a state keep all its names.

using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.Labels;
using Worldbuilder.Model.MapDocument;
using Xunit;

namespace Worldbuilder.Model.Tests.AttributeTests;

public sealed class StateNamesTests
{
    private static readonly MapColour Red = new MapColour(200, 40, 40);

    // The Duchy of Burgundy, a vassal of the Kingdom of France; the USSR apart, named by hand.
    private static AttributeDefinition Realms()
    {
        LinkKind vassal = new LinkKind("lk-v", "Vassal", LinkColouring.OwnColour, true);
        return AttributeDefinition.MakeStates("at-s", "States", new[] { vassal }, new[]
        {
            new PoliticalState("st-france", "France", Red, null, null, title: "Kingdom of"),
            new PoliticalState("st-burgundy", "Burgundy", Red, "st-france", "lk-v", title: "Duchy of"),
            new PoliticalState("st-ussr", "USSR", Red, null, null, writtenLongName: "Union of Soviet Socialist Republics"),
        });
    }

    [Theory]
    [InlineData("France", "Kingdom of", "", "Kingdom of France")]
    [InlineData("France", "", "", "France")]
    [InlineData("USSR", "", "Union of Soviet Socialist Republics", "Union of Soviet Socialist Republics")]
    [InlineData("France", "Kingdom of", "French Republic", "French Republic")]  // written by hand wins
    [InlineData("Orléans", "Duché d'", "", "Duché d'Orléans")]
    [InlineData("Orléans", "Duché d\u2019", "", "Duché d\u2019Orléans")]
    [InlineData("France", "  ", "  ", "France")]
    [InlineData("", "Kingdom of", "", "")]  // no title alone
    public void The_long_name_is_made_from_the_title_or_written_by_hand(string name, string title, string written, string expected)
    {
        Assert.Equal(expected, StateNames.LongNameOf(name, title, written));
        Assert.Equal(expected, new PoliticalState("st-x", name, Red, null, null, title: title, writtenLongName: written).LongName);
    }

    [Theory]
    [InlineData("Kingdom of France", "Kingdom of", "France")]
    [InlineData("kingdom of France", "Kingdom of ", "France")]
    [InlineData("Duché d'Orléans", "Duché d'", "Orléans")]
    [InlineData("France", "Kingdom of", "France")]
    [InlineData("Kingdom of", "Kingdom of", "Kingdom of")]  // nothing would be left
    [InlineData("Empirea", "Empire", "Empirea")]            // not the title, only the same letters
    [InlineData("France", "", "France")]
    public void A_title_is_taken_off_a_name_that_begins_with_it(string name, string title, string expected)
    {
        Assert.Equal(expected, StateNames.WithoutTitle(name, title));
    }

    [Theory]
    [InlineData(StateNameForm.Short, StateNameForm.Short, "Burgundy\n(France)", "USSR")]
    [InlineData(StateNameForm.Long, StateNameForm.Short, "Duchy of Burgundy\n(France)", "Union of Soviet Socialist Republics")]
    [InlineData(StateNameForm.Short, StateNameForm.Long, "Burgundy\n(Kingdom of France)", "USSR")]
    [InlineData(StateNameForm.Long, StateNameForm.Long, "Duchy of Burgundy\n(Kingdom of France)", "Union of Soviet Socialist Republics")]
    public void The_map_writes_the_names_chosen_for_the_state_and_its_overlord(StateNameForm own, StateNameForm overlord, string burgundy, string ussr)
    {
        AttributeDefinition states = Realms();
        StateNameStyle style = new StateNameStyle { Own = own, Overlord = overlord };
        Assert.Equal(burgundy, StateColours.MapNameOf(states, states.FindState("st-burgundy")!, style));
        Assert.Equal(ussr, StateColours.MapNameOf(states, states.FindState("st-ussr")!, style));
    }

    [Fact]
    public void Every_copy_of_a_state_keeps_its_names()
    {
        PoliticalState state = new PoliticalState("st-x", "X", Red, null, null, title: "Duchy of", writtenLongName: "The X");
        PoliticalState[] copies =
        {
            state.WithName("Y"), state.WithColour(new MapColour(1, 2, 3)), state.WithLink("st-y", "lk-v"), state.WithFavourite(true),
            state.WithLastUsed(4), state.WithLabels(new[] { "draft" }, true), state.WithLinkChanges(new List<StateLinkChange>()),
        };
        foreach (PoliticalState copy in copies)
        {
            Assert.Equal("Duchy of", copy.Title);
            Assert.Equal("The X", copy.WrittenLongName);
        }

        Assert.False(state.SameAs(state.WithNames("X", "Duchy of", "")));
        Assert.False(state.SameAs(state.WithNames("X", "", "The X")));
        Assert.True(state.SameAs(state.WithNames("X", "Duchy of", "The X")));

        PoliticalState copied = AttributeCopies.Make(Realms(), "Copy", date => true).States[0];
        Assert.Equal("Kingdom of France", copied.LongName);
    }

    [Fact]
    public void The_command_changes_the_three_names_and_undo_brings_them_back()
    {
        MapEditor editor = new MapEditor(new ProvinceMap());
        Assert.True(editor.Execute(new CreateAttributeCommand(Realms())).WasDone);
        PoliticalState france = editor.Attributes.Find("at-s")!.FindState("st-france")!;
        Assert.True(editor.Execute(new ChangeStateCommand("at-s", france.WithNames("FR", "Empire of", "French Empire"))).WasDone);
        PoliticalState changed = editor.Attributes.Find("at-s")!.FindState("st-france")!;
        Assert.Equal(("FR", "Empire of", "French Empire"), (changed.Name, changed.Title, changed.WrittenLongName));

        PasteStatesCommand paste = new PasteStatesCommand(editor.Attributes.Find("at-s")!, editor.Characters, "at-s", new[] { "st-burgundy", "st-ussr" });
        Assert.True(editor.Execute(paste).WasDone);
        Assert.Equal("Duchy of", editor.Attributes.Find("at-s")!.FindState(paste.NewIds["st-burgundy"])!.Title);
        Assert.Equal("Union of Soviet Socialist Republics (copy)", editor.Attributes.Find("at-s")!.FindState(paste.NewIds["st-ussr"])!.LongName);

        editor.Undo();
        editor.Undo();
        Assert.Equal("Kingdom of France", editor.Attributes.Find("at-s")!.FindState("st-france")!.LongName);
    }

    [Fact]
    public void Two_looks_differ_when_their_state_names_do()
    {
        MapLook longNames = MapLook.Default with { StateNames = new StateNameStyle { Own = StateNameForm.Long } };
        Assert.False(longNames.SameAs(MapLook.Default));
        Assert.True((longNames with { StateNames = new StateNameStyle() }).SameAs(MapLook.Default));
    }
}
