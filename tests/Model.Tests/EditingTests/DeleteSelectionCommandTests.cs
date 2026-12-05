// DeleteSelectionCommandTests.cs
//
// WHAT: tests of DeleteSelectionCommand (subset 1.5): provinces, lone
// lines, rivers and cities deleted together in ONE undo step; undo gives
// back the exact map; out-of-date IDs are skipped; a border that is no
// longer lone is never erased; a water channel gives its land back.
//
// WHY: this is the command behind "erase many at once" (Select + Delete,
// and the Eraser's Rectangle and Lasso modes). Losing map data by accident
// is the worst a delete can do, so undo must give back exactly the same map.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Tests.BorderGraphTests;
using Worldbuilder.Model.Tests.FeatureTests;
using Worldbuilder.Model.Tests.ProvinceMapTests;
using Xunit;

namespace Worldbuilder.Model.Tests.EditingTests;

public sealed class DeleteSelectionCommandTests
{
    [Fact]
    public void Provinces_lone_lines_rivers_and_cities_go_in_one_step_and_undo_brings_them_all_back()
    {
        // One square province, a lone line beside it, a river and a city.
        MapEditor editor = RiverShapingTests.Island();
        editor.Execute(new DrawLineCommand(Shapes.Line(200, 0, 300, 0, 300, 50), 1));
        River river = RiverShapingTests.NewRiver(Shapes.Line(400, 0, 400, 100), RiverEffects.None);
        editor.Execute(new AddRiverCommand(river, 1));
        City city = new City(StableIds.NewCityId(), "Kemper", new Position(50, 50));
        editor.Execute(new AddCityCommand(city));
        string province = editor.Map.Provinces[0].Id;
        List<string> lone = editor.Map.FindLoneBorderIds();
        Assert.NotEmpty(lone);
        string before = MapFingerprint.Of(editor.Map);
        int steps = editor.History.UndoCount;

        CommandResult result = editor.Execute(new DeleteSelectionCommand(new[] { province }, lone, new[] { river.Id }, new[] { city.Id }));

        Assert.True(result.WasDone, result.RefusalReason);
        Assert.Equal(steps + 1, editor.History.UndoCount);
        Assert.Equal("Delete selection", editor.History.NextUndoName);
        Assert.Equal(0, editor.Map.ProvinceCount);
        Assert.Empty(editor.Map.FindLoneBorderIds());
        Assert.Empty(editor.Features.Rivers);
        Assert.Empty(editor.Features.Cities);

        editor.Undo();
        Assert.Equal(before, MapFingerprint.Of(editor.Map));
        Assert.NotNull(editor.Features.FindRiver(river.Id));
        Assert.NotNull(editor.Features.FindCity(city.Id));
    }

    [Fact]
    public void Only_lone_lines_can_be_erased_without_touching_the_provinces()
    {
        MapEditor editor = RiverShapingTests.Island();
        editor.Execute(new DrawLineCommand(Shapes.Line(200, 0, 300, 0), 1));
        List<string> lone = editor.Map.FindLoneBorderIds();

        CommandResult result = editor.Execute(new DeleteSelectionCommand(new string[0], lone, new string[0], new string[0]));

        Assert.True(result.WasDone, result.RefusalReason);
        Assert.Equal(1, editor.Map.ProvinceCount);
        Assert.Empty(editor.Map.FindLoneBorderIds());
    }

    [Fact]
    public void A_border_that_is_no_longer_lone_is_never_erased()
    {
        // A province's border passed as a "lone line" (an out-of-date
        // selection): it is skipped, so the province stays whole.
        MapEditor editor = RiverShapingTests.Island();
        List<string> provinceBorders = new List<string>();
        foreach (BorderStep step in editor.Map.Provinces[0].Rings[0].Steps)
        {
            provinceBorders.Add(step.BorderId);
        }

        CommandResult result = editor.Execute(new DeleteSelectionCommand(new string[0], provinceBorders, new string[0], new string[0]));

        Assert.False(result.WasDone);
        Assert.Equal(1, editor.Map.ProvinceCount);
    }

    [Fact]
    public void Ids_that_no_longer_exist_are_skipped_and_only_nothing_at_all_is_refused()
    {
        MapEditor editor = RiverShapingTests.Island();
        City city = new City(StableIds.NewCityId(), "Brest", new Position(10, 10));
        editor.Execute(new AddCityCommand(city));

        CommandResult some = editor.Execute(new DeleteSelectionCommand(new[] { "pv-gone" }, new[] { "bd-gone" }, new[] { "rv-gone" }, new[] { city.Id }));
        Assert.True(some.WasDone, some.RefusalReason);
        Assert.Empty(editor.Features.Cities);
        Assert.Equal(1, editor.Map.ProvinceCount);

        CommandResult none = editor.Execute(new DeleteSelectionCommand(new[] { "pv-gone" }, new string[0], new string[0], new string[0]));
        Assert.False(none.WasDone);
    }

    [Fact]
    public void A_water_channel_gives_its_land_back_before_the_river_goes()
    {
        MapEditor editor = RiverShapingTests.Island();
        string before = MapFingerprint.Of(editor.Map);
        River river = RiverShapingTests.NewRiver(Shapes.Line(50, -20, 50, 60), new RiverEffects(false, false, true, 10));
        Assert.True(editor.Execute(new AddRiverCommand(river, 1)).WasDone);
        Assert.NotEqual(before, MapFingerprint.Of(editor.Map));

        DeleteSelectionCommand command = new DeleteSelectionCommand(new string[0], new string[0], new[] { river.Id }, new string[0]);
        CommandResult result = editor.Execute(command);

        Assert.True(result.WasDone, result.RefusalReason);
        Assert.Null(command.KeptShape);
        Assert.Empty(editor.Features.Rivers);
        Assert.Equal(before, MapFingerprint.Of(editor.Map));
    }

    [Fact]
    public void A_province_and_the_channel_river_carved_into_it_go_together()
    {
        MapEditor editor = RiverShapingTests.Island();
        River river = RiverShapingTests.NewRiver(Shapes.Line(50, -20, 50, 60), new RiverEffects(false, false, true, 10));
        Assert.True(editor.Execute(new AddRiverCommand(river, 1)).WasDone);
        string carved = MapFingerprint.Of(editor.Map);
        string province = editor.Map.Provinces[0].Id;

        CommandResult result = editor.Execute(new DeleteSelectionCommand(new[] { province }, new string[0], new[] { river.Id }, new string[0]));

        Assert.True(result.WasDone, result.RefusalReason);
        Assert.Equal(0, editor.Map.ProvinceCount);
        Assert.Empty(editor.Map.FindLoneBorderIds());
        Assert.Empty(editor.Features.Rivers);
        editor.Undo();
        Assert.Equal(carved, MapFingerprint.Of(editor.Map));
        Assert.Single(editor.Features.Rivers);
    }

    [Theory]
    [InlineData(25.0)]  // the left half selected
    [InlineData(75.0)]  // the right half selected
    public void With_a_split_river_only_the_selected_half_goes_and_the_other_half_stays_whole(double selectedX)
    {
        // A splitting river cuts the island in two halves; the user selects
        // one half and the river. The other half must stay exactly as it is.
        MapEditor editor = RiverShapingTests.Island();
        River river = RiverShapingTests.NewRiver(Shapes.Line(50, -10, 50, 110), new RiverEffects(false, true, false, 10));
        Assert.True(editor.Execute(new AddRiverCommand(river, 1)).WasDone);
        Assert.Equal(2, editor.Map.ProvinceCount);
        string selectedHalf = editor.Map.FindProvinceAt(new Position(selectedX, 50))!;
        double otherX = 100 - selectedX;
        string otherHalf = editor.Map.FindProvinceAt(new Position(otherX, 50))!;

        CommandResult result = editor.Execute(new DeleteSelectionCommand(new[] { selectedHalf }, new string[0], new[] { river.Id }, new string[0]));

        Assert.True(result.WasDone, result.RefusalReason);
        Assert.Equal(1, editor.Map.ProvinceCount);
        Assert.Equal(otherHalf, editor.Map.FindProvinceAt(new Position(otherX, 50)));
        Assert.Null(editor.Map.FindProvinceAt(new Position(selectedX, 50)));
        Assert.Empty(editor.Features.Rivers);
        Assert.Empty(editor.Map.FindLoneBorderIds());
    }

    [Fact]
    public void A_split_river_alone_joins_its_two_halves_again()
    {
        // As when the river's split is switched off (RiverShapingTests): one
        // province of the whole area again (the junctions where the river
        // met the coast stay, so the fingerprint is not the same).
        MapEditor editor = RiverShapingTests.Island();
        River river = RiverShapingTests.NewRiver(Shapes.Line(50, -10, 50, 110), new RiverEffects(false, true, false, 10));
        Assert.True(editor.Execute(new AddRiverCommand(river, 1)).WasDone);
        Assert.Equal(2, editor.Map.ProvinceCount);

        CommandResult result = editor.Execute(new DeleteSelectionCommand(new string[0], new string[0], new[] { river.Id }, new string[0]));

        Assert.True(result.WasDone, result.RefusalReason);
        Assert.Equal(1, editor.Map.ProvinceCount);
        Assert.Equal(10000, ProvinceChecks.Area(editor.Map, editor.Map.Provinces[0].Id), 6);
        Assert.Empty(editor.Features.Rivers);
    }

    [Fact]
    public void An_empty_command_cannot_be_made()
    {
        Assert.Throws<ArgumentException>(() => new DeleteSelectionCommand(new string[0], new string[0], new string[0], new string[0]));
    }
}
