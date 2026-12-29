// ConquestFinderTests.cs
//
// WHAT: how each kind of change is recognised between two dates (subset 1.27).

using System;
using System.Linq;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Conquests;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Time;
using Xunit;

namespace Worldbuilder.Model.Tests.ConquestTests;

public sealed class ConquestFinderTests
{
    [Fact]
    public void Land_taken_in_a_war_is_conquered_and_without_one_only_gained()
    {
        WarMap map = new WarMap(4, 1, 2);
        map.War("red", "blue", 1050, 1150);
        map.Give("red", 1100, "pv-2-0");
        map.Give("blue", 1300, "pv-0-0");

        ConquestView view = map.Compare(1000, 1300);
        LandChange taken = view.ChangeOf("pv-2-0")!;
        Assert.Equal((LandChangeKind.Conquered, "st-red", "st-blue", "dt-1100"), (taken.Kind, taken.GainerId, taken.LoserId, taken.SinceDateId));
        Assert.Equal("Conquered in a war: Red from Blue, Year 1100", view.Describe(taken));

        // The war was over for 150 years when Blue got this one.
        Assert.Equal(LandChangeKind.Ceded, view.ChangeOf("pv-0-0")!.Kind);
        Assert.Null(view.ChangeOf("pv-1-0"));
        Assert.Equal((1, 1), (view.Balances[0].ProvincesGained, view.Balances[0].ProvincesLost));
    }

    [Fact]
    public void A_state_taken_whole_is_annexed_even_in_a_war()
    {
        WarMap map = new WarMap(4, 1, 2);
        map.War("red", "blue", 1050, 1150);
        map.Give("red", 1100, "pv-2-0", "pv-3-0");
        Assert.All(map.Compare(1000, 1200).Changes, change => Assert.Equal(LandChangeKind.Annexed, change.Kind));
        Assert.Equal(2, map.Compare(1000, 1200).Changes.Count);
    }

    [Fact]
    public void A_change_of_overlord_counts_for_the_whole_land_of_the_vassal()
    {
        WarMap map = new WarMap(5, 1, 2);
        map.Give("green", null, "pv-4-0");
        map.Link("green", "red", 1100);
        map.Link("green", "blue", 1200);
        map.Link("green", null, 1300);

        LandChange vassal = Assert.Single(map.Compare(1000, 1100).Changes);
        Assert.Equal((LandChangeKind.Vassalised, "st-red", "st-green"), (vassal.Kind, vassal.GainerId, vassal.HolderAfterId));
        Assert.False(vassal.ChangesHolder);
        Assert.Equal(LandChangeKind.ChangedOverlord, Assert.Single(map.Compare(1100, 1200).Changes).Kind);
        LandChange freed = Assert.Single(map.Compare(1200, 1300).Changes);
        Assert.Equal((LandChangeKind.Independent, "st-blue"), (freed.Kind, freed.LoserId));

        // Under an overlord in between, but free at both ends: no change.
        Assert.Empty(map.Compare(1000, 1300).Changes);
        Assert.Equal((0, 1), (map.Compare(1000, 1100).Balances[0].ProvincesGained, map.Compare(1000, 1100).Balances[0].VassalProvincesGained));
    }

    [Fact]
    public void New_states_break_away_or_replace_and_empty_land_is_taken_or_left()
    {
        WarMap map = new WarMap(4, 1, 2);
        map.Give("", null, "pv-0-0");
        map.Give("red", 1100, "pv-0-0");         // empty land taken
        map.Give("green", 1100, "pv-3-0");       // breaks away from Blue
        ConquestView first = map.Compare(1000, 1100);
        Assert.Equal((LandChangeKind.Settled, LandChangeKind.Independent), (first.ChangeOf("pv-0-0")!.Kind, first.ChangeOf("pv-3-0")!.Kind));

        map.Give("grey", 1200, "pv-0-0", "pv-1-0");  // Red vanishes, Grey stands in its place
        map.Give("", 1200, "pv-3-0");
        ConquestView second = map.Compare(1100, 1200);
        Assert.Equal((LandChangeKind.Replaced, LandChangeKind.Abandoned), (second.ChangeOf("pv-0-0")!.Kind, second.ChangeOf("pv-3-0")!.Kind));
    }

    [Fact]
    public void A_war_with_the_overlord_makes_a_conquest()
    {
        WarMap map = new WarMap(5, 1, 2);
        map.Give("green", null, "pv-2-0", "pv-3-0");
        map.Link("green", "blue", null);
        map.War("blue", "red", 1050, null);
        map.Give("red", 1100, "pv-2-0");
        Assert.Equal(LandChangeKind.Conquered, map.Compare(1000, 1200).ChangeOf("pv-2-0")!.Kind);
    }

    [Fact]
    public void A_war_between_an_overlord_and_its_vassal_makes_a_conquest_both_ways()
    {
        foreach ((string taker, string province) in new[] { ("red", "pv-3-0"), ("green", "pv-1-0") })
        {
            WarMap map = new WarMap(5, 1, 3);
            map.Give("green", null, "pv-3-0", "pv-4-0");
            map.Link("green", "red", null);
            map.War("red", "green", 1050, 1150);
            map.Give(taker, 1100, province);
            Assert.Equal(LandChangeKind.Conquered, map.Compare(1000, 1200).ChangeOf(province)!.Kind);
        }
    }

    [Fact]
    public void A_state_born_between_the_two_dates_conquers_like_any_other()
    {
        WarMap map = new WarMap(5, 1, 2);
        map.Give("", null, "pv-4-0");
        map.Give("green", 1100, "pv-4-0");
        map.War("green", "blue", 1150, null);
        map.Give("green", 1200, "pv-3-0");
        Assert.Equal(LandChangeKind.Conquered, map.Compare(1000, 1300).ChangeOf("pv-3-0")!.Kind);
    }

    [Fact]
    public void Dates_the_wrong_way_round_give_an_empty_view()
    {
        WarMap map = new WarMap(3, 1, 1);
        map.Give("red", 1100, "pv-1-0");
        Assert.False(map.Compare(1200, 1000).IsForward);
        Assert.False(map.Compare(1100, 1100).IsForward);
        Assert.False(map.Compare(null, null).IsForward);
        Assert.Empty(map.Compare(1200, 1000).Changes);
        Assert.Single(map.Compare(null, 1300).Changes);
    }

    [Fact]
    public void The_legend_and_the_colours_follow_the_choices()
    {
        WarMap map = new WarMap(4, 1, 2);
        map.War("red", "blue", 1050, 1150);
        map.Give("red", 1100, "pv-2-0");
        ConquestView who = map.Compare(1000, 1200);
        Assert.Equal(new MapColour(200, 0, 0), ConquestPalette.ColourOf(who, "pv-2-0"));
        Assert.Equal(new MapColour(0, 0, 200), ConquestPalette.StripesOf(who, "pv-2-0")![2]);
        Assert.Null(ConquestPalette.StripesOf(who, "pv-0-0"));
        Assert.Contains(ConquestPalette.LegendOf(who).Entries, line => line.Label.Contains("Red", StringComparison.Ordinal) && line.ProvinceCount == 1);

        ConquestView how = map.Compare(1000, 1200, choices => choices with { ColourBy = ConquestColours.How });
        Assert.Equal(LandChangeKinds.ColourOf(LandChangeKind.Conquered), ConquestPalette.ColourOf(how, "pv-2-0"));
        Assert.Contains(ConquestPalette.LegendOf(how).Entries, line => line.Label == "Conquered in a war" && line.ProvinceCount == 1);

        // Hidden, or of another state than the one looked at: pale as the rest.
        ConquestView hidden = map.Compare(1000, 1200, choices => choices with { HiddenKinds = new[] { LandChangeKind.Conquered }, ShowFronts = false });
        Assert.Equal(ConquestPalette.ColourOf(who, "pv-1-0"), ConquestPalette.ColourOf(hidden, "pv-2-0"));
        Assert.Contains("hidden", ConquestPalette.LegendOf(hidden).Note, StringComparison.Ordinal);
        ConquestView other = map.Compare(1000, 1200, choices => choices with { FocusStateId = "st-green" });
        Assert.False(other.Shows(other.ChangeOf("pv-2-0")!));
    }

    [Fact]
    public void When_goes_from_the_first_date_to_the_last_one()
    {
        WarMap map = new WarMap(6, 1, 1);
        map.Give("red", 1100, "pv-1-0");
        map.Give("red", 1200, "pv-2-0");
        map.Give("red", 1300, "pv-3-0");
        ConquestView view = map.Compare(1000, 1300, choices => choices with { ColourBy = ConquestColours.When });
        Assert.Equal(new[] { "dt-1100", "dt-1200", "dt-1300" }, view.DatesOfChanges);
        Assert.Equal(new[] { "Year 1100", "Year 1200", "Year 1300" }, ConquestPalette.LegendOf(view).Entries.Take(3).Select(line => line.Label));
        Assert.Equal(3, Enumerable.Range(1, 3).Select(column => ConquestPalette.ColourOf(view, $"pv-{column}-0")).Distinct().Count());
    }

    [Fact]
    public void Wars_are_guessed_from_the_names_of_the_kinds()
    {
        CharacterBook book = CharacterBook.Empty;
        string[] names = { "War", "Guerre civile", "Civil war", "Warm friendship", "Alliance", "Warsaw pact", "KRIEG" };
        for (int i = 0; i < names.Length; i++)
        {
            MapEditor editor = new MapEditor();
            Assert.True(editor.Execute(new AddRelationKindCommand(new RelationKind("rk-" + i, names[i], new MapColour(1, 2, 3)))).WasDone);
            bool isWar = WarList.GuessWarKinds(editor.Characters).Count == 1;
            Assert.Equal(i is 0 or 1 or 2 or 6, isWar);
        }

        Assert.Empty(WarList.GuessWarKinds(book));
    }

    [Fact]
    public void One_attribute_alone_is_as_in_the_whole_book()
    {
        WarMap map = new WarMap(3, 2, 1);
        map.Give("red", 1100, "pv-1-0");
        map.Give("green", 1200, "pv-1-1");
        foreach (string? date in new[] { null, "dt-1000", "dt-1100", "dt-1200" })
        {
            AttributeBook whole = map.Editor.Timed.StateAt(date);
            AttributeBook alone = map.Editor.Timed.OneAttributeAt(date, WarMap.States);
            Assert.All(map.Editor.Map.Provinces, province => Assert.Equal(whole.ValueOf(WarMap.States, province.Id), alone.ValueOf(WarMap.States, province.Id)));
            Assert.Single(alone.Attributes);
        }
    }
}
