// RiverShapingTests.cs
//
// WHAT: tests of rivers that change province shapes (step 7b): a river that
// splits provinces, a water channel (a fjord, a strait), switching these
// off again, deleting rivers, undo and redo, and the refusals.
//
// WHY: a channel removes land and must give back exactly the same land when
// switched off, or refuse clearly; undo must always give back the exact map.
// The test map: one square province of land (0,0)-(100,100) in the sea.

using System;
using System.Collections.Generic;

using FantasyMap.Model.Geometry;
using FantasyMap.Model.MapDocument;
using FantasyMap.Model.Tests.BorderGraphTests;
using FantasyMap.Model.Tests.EditingTests;
using FantasyMap.Model.Tests.ProvinceMapTests;
using Xunit;

namespace FantasyMap.Model.Tests.FeatureTests;

public sealed class RiverShapingTests
{
    private const double Snap = 1;

    [Fact]
    public void A_splitting_river_cuts_the_land_and_switching_it_off_joins_it_again()
    {
        MapEditor editor = Island();
        River river = NewRiver(Shapes.Line(50, -10, 50, 110), new RiverEffects(false, true, false, 10));

        CommandResult result = editor.Execute(new AddRiverCommand(river, Snap));
        Assert.True(result.WasDone, result.RefusalReason);
        Assert.Equal(2, editor.Map.ProvinceCount);
        // The parts of the river out at sea leave no lone lines behind.
        Assert.Empty(editor.Map.FindLoneBorderIds());
        ProvinceChecks.AssertConsistent(editor.Map, Snap, false);

        CommandResult off = editor.Execute(new ChangeRiverEffectsCommand(river.Id, RiverEffects.None, Snap));
        Assert.True(off.WasDone, off.RefusalReason);
        Assert.Equal(1, editor.Map.ProvinceCount);
        Assert.Equal(10000, ProvinceChecks.Area(editor.Map, editor.Map.Provinces[0].Id), 6);
        ProvinceChecks.AssertConsistent(editor.Map, Snap, false);
    }

    [Fact]
    public void A_fjord_channel_carves_water_into_the_coast_and_switching_it_off_gives_back_the_exact_land()
    {
        MapEditor editor = Island();
        string original = MapFingerprint.Of(editor.Map);
        River river = NewRiver(Shapes.Line(50, -20, 50, 60), new RiverEffects(false, false, true, 10));

        CommandResult result = editor.Execute(new AddRiverCommand(river, Snap));
        Assert.True(result.WasDone, result.RefusalReason);
        string carved = MapFingerprint.Of(editor.Map);

        // Still one province, wrapped round the fjord; the fjord is water.
        Assert.Equal(1, editor.Map.ProvinceCount);
        Assert.Null(editor.Map.FindProvinceAt(new Position(50, 30)));
        Assert.NotNull(editor.Map.FindProvinceAt(new Position(40, 30)));
        Assert.NotNull(editor.Map.FindProvinceAt(new Position(50, 80)));
        Assert.Empty(editor.Map.FindLoneBorderIds());
        ProvinceChecks.AssertConsistent(editor.Map, Snap, false);
        Assert.NotNull(editor.Features.FindRiver(river.Id)!.ChannelRecord);

        CommandResult off = editor.Execute(new ChangeRiverEffectsCommand(river.Id, RiverEffects.None, Snap));
        Assert.True(off.WasDone, off.RefusalReason);
        Assert.Equal(original, MapFingerprint.Of(editor.Map));

        // Undo and redo walk back and forth exactly.
        editor.Undo();
        Assert.Equal(carved, MapFingerprint.Of(editor.Map));
        editor.Undo();
        Assert.Equal(original, MapFingerprint.Of(editor.Map));
        Assert.Empty(editor.Features.Rivers);
        editor.Redo();
        Assert.Equal(carved, MapFingerprint.Of(editor.Map));
        Assert.Single(editor.Features.Rivers);
    }

    [Fact]
    public void A_channel_right_across_the_land_makes_a_strait_between_two_provinces()
    {
        MapEditor editor = Island();
        River river = NewRiver(Shapes.Line(50, -20, 50, 120), new RiverEffects(false, false, true, 10));

        Assert.True(editor.Execute(new AddRiverCommand(river, Snap)).WasDone);
        Assert.Equal(2, editor.Map.ProvinceCount);
        Assert.Null(editor.Map.FindProvinceAt(new Position(50, 50)));
        Assert.Empty(editor.Map.FindLoneBorderIds());
        ProvinceChecks.AssertConsistent(editor.Map, Snap, false);
    }

    [Fact]
    public void A_channel_inside_the_land_makes_a_lake_shaped_hole()
    {
        MapEditor editor = Island();
        River river = NewRiver(Shapes.Line(20, 50, 80, 50), new RiverEffects(false, false, true, 6));

        Assert.True(editor.Execute(new AddRiverCommand(river, Snap)).WasDone);
        Assert.Equal(1, editor.Map.ProvinceCount);
        Assert.Null(editor.Map.FindProvinceAt(new Position(50, 50)));
        Assert.Equal(2, editor.Map.Provinces[0].Rings.Count);
        ProvinceChecks.AssertConsistent(editor.Map, Snap, false);
    }

    [Fact]
    public void A_channel_too_wide_for_its_bends_is_refused_and_changes_nothing()
    {
        MapEditor editor = Island();
        string original = MapFingerprint.Of(editor.Map);
        // A hairpin bend 4 units wide cannot hold a channel 10 units wide.
        River river = NewRiver(Shapes.Line(10, 30, 90, 30, 90, 34, 10, 34), new RiverEffects(false, false, true, 10));

        CommandResult result = editor.Execute(new AddRiverCommand(river, Snap));
        Assert.False(result.WasDone);
        Assert.Contains("too wide", result.RefusalReason);
        Assert.Equal(original, MapFingerprint.Of(editor.Map));
        Assert.Empty(editor.Features.Rivers);
    }

    [Fact]
    public void A_channel_whose_land_was_edited_since_cannot_be_switched_off_but_the_river_can_be_deleted()
    {
        MapEditor editor = Island();
        River river = NewRiver(Shapes.Line(50, -20, 50, 60), new RiverEffects(false, false, true, 10));
        Assert.True(editor.Execute(new AddRiverCommand(river, Snap)).WasDone);
        // A line across the whole island also cuts the channel's banks.
        Assert.True(editor.Execute(new DrawLineCommand(Shapes.Line(-10, 40, 110, 40), Snap)).WasDone);
        string edited = MapFingerprint.Of(editor.Map);

        CommandResult off = editor.Execute(new ChangeRiverEffectsCommand(river.Id, RiverEffects.None, Snap));
        Assert.False(off.WasDone);
        Assert.Contains("changed since", off.RefusalReason);
        Assert.Equal(edited, MapFingerprint.Of(editor.Map));

        DeleteRiverCommand delete = new DeleteRiverCommand(river.Id, Snap);
        Assert.True(editor.Execute(delete).WasDone);
        Assert.NotNull(delete.LeftWater);
        Assert.Empty(editor.Features.Rivers);
        Assert.Equal(edited, MapFingerprint.Of(editor.Map));
    }

    [Fact]
    public void Deleting_a_channel_river_gives_back_the_land_in_one_undo_step()
    {
        MapEditor editor = Island();
        string original = MapFingerprint.Of(editor.Map);
        River river = NewRiver(Shapes.Line(50, -20, 50, 60), new RiverEffects(false, false, true, 10));
        Assert.True(editor.Execute(new AddRiverCommand(river, Snap)).WasDone);
        string carved = MapFingerprint.Of(editor.Map);

        DeleteRiverCommand delete = new DeleteRiverCommand(river.Id, Snap);
        Assert.True(editor.Execute(delete).WasDone);
        Assert.Null(delete.LeftWater);
        Assert.Equal(original, MapFingerprint.Of(editor.Map));

        editor.Undo();
        Assert.Equal(carved, MapFingerprint.Of(editor.Map));
        Assert.Single(editor.Features.Rivers);
    }

    [Fact]
    public void Switching_from_split_to_channel_and_changing_the_width_work_in_one_step_each()
    {
        MapEditor editor = Island();
        River river = NewRiver(Shapes.Line(50, -20, 50, 120), new RiverEffects(false, true, false, 10));
        Assert.True(editor.Execute(new AddRiverCommand(river, Snap)).WasDone);
        Assert.Equal(2, editor.Map.ProvinceCount);

        Assert.True(editor.Execute(new ChangeRiverEffectsCommand(river.Id, new RiverEffects(false, true, true, 10), Snap)).WasDone);
        Assert.Null(editor.Map.FindProvinceAt(new Position(50, 50)));
        Assert.NotNull(editor.Map.FindProvinceAt(new Position(43, 50)));

        Assert.True(editor.Execute(new ChangeRiverEffectsCommand(river.Id, new RiverEffects(false, true, true, 20), Snap)).WasDone);
        Assert.Null(editor.Map.FindProvinceAt(new Position(43, 50)));
        Assert.Equal(2, editor.Map.ProvinceCount);
        ProvinceChecks.AssertConsistent(editor.Map, Snap, false);

        // Back to split only: the land comes back, cut along the river.
        Assert.True(editor.Execute(new ChangeRiverEffectsCommand(river.Id, new RiverEffects(false, true, false, 20), Snap)).WasDone);
        Assert.NotNull(editor.Map.FindProvinceAt(new Position(43, 50)));
        Assert.Equal(2, editor.Map.ProvinceCount);
        ProvinceChecks.AssertConsistent(editor.Map, Snap, false);
    }

    [Fact]
    public void Switching_only_the_magnet_changes_no_shape()
    {
        MapEditor editor = Island();
        River river = NewRiver(Shapes.Line(50, -20, 50, 60), new RiverEffects(false, false, true, 10));
        Assert.True(editor.Execute(new AddRiverCommand(river, Snap)).WasDone);
        string carved = MapFingerprint.Of(editor.Map);

        CommandResult result = editor.Execute(new ChangeRiverEffectsCommand(river.Id, new RiverEffects(true, false, true, 10), Snap));
        Assert.True(result.WasDone);
        Assert.Equal(carved, MapFingerprint.Of(editor.Map));
        Assert.True(editor.Features.Rivers[0].Effects.Magnet);
        Assert.NotNull(editor.Features.Rivers[0].ChannelRecord);
    }

    // One square province of land, (0,0)-(100,100), with sea all round.
    internal static MapEditor Island()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new DrawLineCommand(Shapes.Line(0, 0, 100, 0, 100, 100, 0, 100, 0, 0), Snap));
        return editor;
    }

    internal static River NewRiver(IReadOnlyList<Position> line, RiverEffects effects)
    {
        return new River(StableIds.NewRiverId(), "Test river", line, null, effects);
    }
}
