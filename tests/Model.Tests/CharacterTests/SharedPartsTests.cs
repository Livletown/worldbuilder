// SharedPartsTests.cs
//
// WHAT: the parts of a map given to another map (SharedParts) and their
// import (ImportSharedPartsCommand, CharacterBook.WithAllOf):
//   - the shared parts hold the characters and every States attribute with
//     the dates of their dated links, and nothing else (no other attribute,
//     no value, no unused date);
//   - an import adds the characters and the States attributes (as new
//     attributes, or into a chosen one), adds missing dates and reuses
//     existing ones, in one undo step;
//   - refused: an empty file, IDs that clash ("keep both copies" needs the
//     new IDs the storage set gives), a missing chosen attribute.

using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.TerrainStyles;
using Worldbuilder.Model.Time;
using Xunit;

using Map = Worldbuilder.Model.MapDocument.MapDocument;

namespace Worldbuilder.Model.Tests.CharacterTests;

public sealed class SharedPartsTests
{
    private static readonly MapColour Blue = new MapColour(0, 0, 200);
    private static readonly MapColour Red = new MapColour(200, 0, 0);

    // A map with Owner (a category), States (France; Burgundy a vassal until
    // "year" (1477), then alone), the dates 1066 (unused) and "year", and two characters.
    private static Map Source(string prefix, int year = 1477, LinkColouring vassals = LinkColouring.OwnColour)
    {
        AttributeDefinition states = AttributeDefinition.MakeStates(prefix + "at-states", "States",
            new[] { new LinkKind(prefix + "lk-vassal", "Vassal", vassals, false) },
            new[]
            {
                new PoliticalState(prefix + "st-france", "France", Blue, null, null),
                new PoliticalState(prefix + "st-burgundy", "Burgundy", Red, prefix + "st-france", prefix + "lk-vassal",
                    linkChanges: new[] { new StateLinkChange(prefix + "dt-1477", null, null) }),
            });
        AttributeDefinition owner = AttributeDefinition.MakeCategory(prefix + "at-owner", "Owner",
            new[] { new CategoryChoice(prefix + "cc-1", "Runios", Blue) });
        Timeline timeline = Timeline.From(new[]
        {
            new HistoryDate(prefix + "dt-1066", "Year 1066", 1066),
            new HistoryDate(prefix + "dt-1477", "Year " + year, year),
        });
        CharacterBook characters = CharacterBook.Empty.WithAdded(new Character(prefix + "ch-robert", "Robert"))
            .WithAdded(new Character(prefix + "ch-hugh", "Hugh") { FatherId = prefix + "ch-robert" })
            .WithFunction(new StateFunction(prefix + "fn-king", prefix + "st-france", "King"))
            .WithFlag(prefix + "st-france", null, "flag-111111111111.svg");
        return new Map(new List<MapPoint>(), new List<Border>(), new List<BorderRecipe>(), new List<Province>(),
            attributes: AttributeBook.Empty.WithNewAttribute(owner).WithNewAttribute(states), timeline: timeline, characters: characters);
    }

    [Fact]
    public void The_shared_parts_are_the_characters_and_the_states_with_the_dates_they_need()
    {
        Map shared = SharedParts.Of(Source(""));
        Assert.Single(shared.Attributes.Attributes);
        Assert.Equal("at-states", shared.Attributes.Attributes[0].Id);
        Assert.Equal(new[] { "dt-1477" }, new List<HistoryDate>(shared.Time.Timeline.Dates).ConvertAll(date => date.Id));
        Assert.Equal(2, shared.Characters.Characters.Count);
        Assert.Single(shared.Characters.Functions);
        Assert.False(SharedParts.IsEmpty(shared));
        Assert.True(SharedParts.IsEmpty(Map.CreateEmpty()));
    }

    [Fact]
    public void An_import_adds_characters_states_and_missing_dates_in_one_undo_step()
    {
        // The file's date (1480) is new here; its 1066 is not shared (unused).
        MapEditor editor = new MapEditor(Source("a-"));
        Map shared = SharedParts.Of(Source("b-", 1480));
        Assert.True(editor.Execute(new ImportSharedPartsCommand(shared, null)).WasDone);
        Assert.NotNull(editor.Timed.Starting.Find("a-at-states"));
        Assert.NotNull(editor.Timed.Starting.Find("b-at-states"));
        Assert.Equal(4, editor.Characters.Characters.Count);
        Assert.Equal("b-ch-robert", editor.Characters.Find("b-ch-hugh")!.FatherId);
        Assert.NotNull(editor.Timed.Timeline.Find("b-dt-1477"));
        Assert.Null(editor.Timed.Timeline.Find("b-dt-1066"));
        Assert.Equal(2, editor.Characters.Flags.Count);

        editor.Undo();
        Assert.Null(editor.Timed.Starting.Find("b-at-states"));
        Assert.Equal(2, editor.Characters.Characters.Count);
        Assert.Null(editor.Timed.Timeline.Find("b-dt-1477"));
    }

    [Fact]
    public void An_import_into_a_chosen_states_attribute_adds_its_states_and_kinds_there()
    {
        MapEditor editor = new MapEditor(Source("a-"));
        Assert.True(editor.Execute(new ImportSharedPartsCommand(SharedParts.Of(Source("b-", 1480)), "a-at-states")).WasDone);
        AttributeDefinition states = editor.Timed.Starting.Find("a-at-states")!;
        Assert.Equal(4, states.States.Count);

        // The file's "Vassal" (same name and drawing) became this map's "Vassal".
        Assert.Single(states.LinkKinds);
        Assert.Equal("a-lk-vassal", states.FindState("b-st-burgundy")!.KindId);
        Assert.Null(editor.Timed.Starting.Find("b-at-states"));

        // Burgundy of the file is still a vassal of the file's France until 1477.
        Assert.Equal("b-st-france", states.FindState("b-st-burgundy")!.UpperId);
    }

    [Fact]
    public void An_imported_kind_of_link_that_looks_different_stays_a_kind_of_its_own()
    {
        MapEditor editor = new MapEditor(Source("a-"));
        Map shared = SharedParts.Of(Source("b-", 1480, LinkColouring.OwnColourStriped));
        Assert.True(editor.Execute(new ImportSharedPartsCommand(shared, "a-at-states")).WasDone);
        AttributeDefinition states = editor.Timed.Starting.Find("a-at-states")!;
        Assert.Equal(2, states.LinkKinds.Count);
        Assert.Equal("b-lk-vassal", states.FindState("b-st-burgundy")!.KindId);
        Assert.Equal(LinkColouring.OwnColourStriped, states.FindLinkKind("b-lk-vassal")!.Colouring);
    }

    [Fact]
    public void An_import_whose_ids_clash_or_with_a_missing_target_or_with_nothing_is_refused()
    {
        MapEditor editor = new MapEditor(Source(""));
        Assert.False(editor.Execute(new ImportSharedPartsCommand(SharedParts.Of(Source("")), null)).WasDone);
        Assert.False(editor.Execute(new ImportSharedPartsCommand(SharedParts.Of(Source("b-", 1480)), "at-owner")).WasDone);

        // A date with this map's number under another ID (the storage set gives it this map's ID instead).
        Assert.False(editor.Execute(new ImportSharedPartsCommand(SharedParts.Of(Source("b-")), null)).WasDone);
        Assert.False(editor.Execute(new ImportSharedPartsCommand(Map.CreateEmpty(), null)).WasDone);
        Assert.Equal(2, editor.Characters.Characters.Count);
    }

    [Fact]
    public void Two_books_put_together_keep_everything_of_both()
    {
        CharacterBook first = Source("a-").Characters;
        CharacterBook both = first.WithAllOf(Source("b-").Characters);
        Assert.Equal(4, both.Characters.Count);
        Assert.Equal(2, both.Functions.Count);
        Assert.Same(first, first.WithAllOf(CharacterBook.Empty));
        Assert.Throws<System.ArgumentException>(() => first.WithAllOf(first));
    }
}
