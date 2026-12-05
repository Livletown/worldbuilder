// FeatureBasicsTests.cs
//
// WHAT: tests of rivers and cities that change no province (step 7b): the
// features book, the city commands, renaming, undo and redo, the river
// magnet, the channel outline, and the picture saved to a file (no
// channel record in it).
//
// WHY: the map changes only through named, undoable commands (CLAUDE.md,
// rule 6), also for rivers and cities.

using System;
using System.Collections.Generic;

using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.TerrainStyles;
using Worldbuilder.Model.Tests.BorderGraphTests;
using Xunit;
using Map = Worldbuilder.Model.MapDocument.MapDocument;

namespace Worldbuilder.Model.Tests.FeatureTests;

public sealed class FeatureBasicsTests
{
    [Fact]
    public void Cities_are_added_moved_renamed_and_deleted_each_in_one_undo_step()
    {
        MapEditor editor = new MapEditor();
        int featureEvents = 0;
        editor.FeaturesChanged += (sender, e) => featureEvents++;
        City city = new City(StableIds.NewCityId(), "Kemper", new Position(10, 20));

        Assert.True(editor.Execute(new AddCityCommand(city)).WasDone);
        Assert.Equal("Add city", editor.History.NextUndoName);
        Assert.True(editor.Execute(new MoveCityCommand(city.Id, new Position(30, 40))).WasDone);
        Assert.True(editor.Execute(new RenameFeatureCommand(city.Id, "Quimper")).WasDone);
        Assert.Equal("Quimper", editor.Features.Cities[0].Name);
        Assert.Equal(new Position(30, 40), editor.Features.Cities[0].Position);

        Assert.True(editor.Execute(new DeleteCityCommand(city.Id)).WasDone);
        Assert.Empty(editor.Features.Cities);
        Assert.Equal(4, featureEvents);

        editor.Undo();
        Assert.Equal("Quimper", editor.Features.Cities[0].Name);
        editor.Undo();
        editor.Undo();
        Assert.Equal(new Position(10, 20), editor.Features.Cities[0].Position);
        editor.Undo();
        Assert.Empty(editor.Features.Cities);
        editor.Redo();
        Assert.Equal("Kemper", editor.Features.Cities[0].Name);
        Assert.Equal(9, featureEvents);
    }

    [Fact]
    public void Commands_that_change_nothing_are_refused_and_add_no_undo_step()
    {
        MapEditor editor = new MapEditor();
        City city = new City(StableIds.NewCityId(), "Brest", new Position(1, 1));
        editor.Execute(new AddCityCommand(city));
        int steps = editor.History.UndoCount;

        Assert.False(editor.Execute(new AddCityCommand(city)).WasDone);
        Assert.False(editor.Execute(new MoveCityCommand(city.Id, new Position(1, 1))).WasDone);
        Assert.False(editor.Execute(new RenameFeatureCommand(city.Id, "Brest")).WasDone);
        Assert.False(editor.Execute(new DeleteCityCommand("ct-none")).WasDone);
        Assert.False(editor.Execute(new MoveCityCommand(city.Id, new Position(double.NaN, 1))).WasDone);
        Assert.Equal(steps, editor.History.UndoCount);
    }

    [Fact]
    public void A_river_that_shapes_nothing_is_added_renamed_and_deleted_without_touching_provinces()
    {
        MapEditor editor = RiverShapingTests.Island();
        int provinceSteps = editor.Map.Borders.Count;
        River river = RiverShapingTests.NewRiver(Shapes.Line(50, -10, 50, 110), RiverEffects.None);

        Assert.True(editor.Execute(new AddRiverCommand(river, 1)).WasDone);
        Assert.Equal("Draw river", editor.History.NextUndoName);
        Assert.True(editor.Execute(new RenameFeatureCommand(river.Id, "Aulne")).WasDone);
        Assert.Equal("Aulne", editor.Features.Rivers[0].Name);
        Assert.True(editor.Execute(new DeleteRiverCommand(river.Id)).WasDone);
        Assert.Empty(editor.Features.Rivers);
        Assert.Equal(provinceSteps, editor.Map.Borders.Count);
        Assert.Equal(1, editor.Map.ProvinceCount);
    }

    [Fact]
    public void The_saved_picture_holds_the_features_without_channel_records()
    {
        MapEditor editor = RiverShapingTests.Island();
        River river = RiverShapingTests.NewRiver(Shapes.Line(50, -20, 50, 60), new RiverEffects(false, false, true, 10));
        editor.Execute(new AddRiverCommand(river, 1));
        editor.Execute(new AddCityCommand(new City(StableIds.NewCityId(), "Brest", new Position(20, 20))));

        Map document = editor.ToDocument();
        Assert.Single(document.Features.Rivers);
        Assert.Single(document.Features.Cities);
        Assert.Null(document.Features.Rivers[0].ShapingRecord);
        Assert.NotNull(editor.Features.Rivers[0].ShapingRecord);

        // Opened again: switching the channel off is refused with a clear reason.
        MapEditor reopened = new MapEditor(document);
        CommandResult off = reopened.Execute(new ChangeRiverEffectsCommand(river.Id, RiverEffects.None, 1));
        Assert.False(off.WasDone);
        Assert.Contains("before the map was last opened", off.RefusalReason);
    }

    [Fact]
    public void The_features_book_refuses_duplicate_ids_and_replaces_in_place()
    {
        City first = new City("ct-a", "A", new Position(0, 0));
        City second = new City("ct-b", "B", new Position(1, 1));
        MapFeatures features = MapFeatures.Empty.WithCity(first).WithCity(second);
        MapFeatures renamed = features.WithCity(first.WithName("A2"));
        Assert.Equal("A2", renamed.Cities[0].Name);
        Assert.Equal("ct-b", renamed.Cities[1].Id);
        Assert.Equal("A", features.Cities[0].Name);
        Assert.Throws<ArgumentException>(() => new MapFeatures(new List<River>(), new[] { first, first }));
    }

    [Fact]
    public void The_magnet_pulls_a_pen_line_onto_the_river_and_follows_its_bends()
    {
        River river = new River("rv-a", "", Shapes.Line(0, 0, 50, 5, 100, 0), null, new RiverEffects(true, false, false, 10));
        MapFeatures features = MapFeatures.Empty.WithRiver(river);

        List<Position> line = RiverMagnet.Pull(Shapes.Line(10, 2, 90, 2), features, 3, out bool pulled);
        Assert.True(pulled);
        Assert.Equal(3, line.Count);
        Assert.Equal(new Position(50, 5), line[1]);
        Assert.True(SegmentMath.DistanceToLine(line[0], river.Line) < 1e-9);
        Assert.True(SegmentMath.DistanceToLine(line[2], river.Line) < 1e-9);

        // Backwards along the river, too.
        List<Position> back = RiverMagnet.Pull(Shapes.Line(90, 2, 10, 2), features, 3, out _);
        Assert.Equal(new Position(50, 5), back[1]);

        // Far away, or with the magnet off: unchanged.
        List<Position> far = RiverMagnet.Pull(Shapes.Line(10, 30, 90, 30), features, 3, out bool farPulled);
        Assert.False(farPulled);
        Assert.Equal(Shapes.Line(10, 30, 90, 30), far);
        MapFeatures off = MapFeatures.Empty.WithRiver(river.WithEffects(RiverEffects.None, null));
        RiverMagnet.Pull(Shapes.Line(10, 2, 90, 2), off, 3, out bool offPulled);
        Assert.False(offPulled);
    }

    [Fact]
    public void The_channel_outline_is_closed_pointed_at_land_ends_and_full_width_at_sea_ends()
    {
        IReadOnlyList<Position> river = Shapes.Line(0, 0, 100, 0);
        List<Position> both = ChannelOutline.Make(river, 10, true, true);
        Assert.Equal(both[0], both[both.Count - 1]);
        Assert.Contains(new Position(0, 0), both);
        Assert.Contains(new Position(100, 0), both);
        Assert.Equal(10, Height(both), 6);

        List<Position> openStart = ChannelOutline.Make(river, 10, false, true);
        Assert.DoesNotContain(new Position(0, 0), openStart);
        Assert.Contains(new Position(0, 5), openStart);
        Assert.Contains(new Position(0, -5), openStart);
        Assert.Contains(new Position(100, 0), openStart);

        Assert.Throws<ArgumentException>(() => ChannelOutline.Make(river, 0, true, true));
        Assert.Empty(ChannelOutline.Make(Shapes.Line(5, 5, 5, 5), 1, true, true));
    }

    // Step 10b (the project owner's choice): the channel is an angular fjord:
    // few straight pieces, tapering from the mouth to a sharp tip on land.
    [Fact]
    public void The_channel_is_an_angular_fjord_that_tapers_to_its_tip()
    {
        // A wiggly river: 200 positions, wiggles 1 unit high, one big bend.
        List<Position> river = new List<Position>();
        for (int i = 0; i <= 200; i++)
        {
            double x = i;
            double y = (i <= 100 ? 0 : (i - 100) * 0.8) + (i % 2 == 0 ? 0.5 : -0.5);
            river.Add(new Position(x, y));
        }

        List<Position> outline = ChannelOutline.Make(river, 10, false, true);
        Assert.Equal(outline[0], outline[outline.Count - 1]);
        Assert.True(outline.Count < 12, "an angular channel has a few corners, not " + outline.Count);
        Assert.Contains(river[200], outline);

        // The taper: full at the mouth, 0 at the tip, in between in the middle, narrowing.
        Assert.Equal(1, ChannelOutline.Taper(0, 100, false, true), 12);
        Assert.Equal(0, ChannelOutline.Taper(100, 100, false, true), 12);
        // 0.5 ^ 0.75 = (0.5 ^ 3) ^ (1/4) = 0.125 ^ 0.25.
        Assert.Equal(System.Math.Sqrt(System.Math.Sqrt(0.125)), ChannelOutline.Taper(50, 100, false, true), 12);
        Assert.True(ChannelOutline.Taper(30, 100, false, true) > ChannelOutline.Taper(60, 100, false, true));
        Assert.Equal(1, ChannelOutline.Taper(50, 100, true, true), 12);
        Assert.Equal(1, ChannelOutline.Taper(80, 100, false, false), 12);
    }

    [Fact]
    public void A_channel_with_both_ends_on_land_is_widest_half_way_and_a_tiny_one_is_a_diamond()
    {
        // A gently bent river, both ends on land: tips at both ends, full width half way.
        IReadOnlyList<Position> river = Shapes.Line(0, 0, 60, 20, 120, 0);
        List<Position> outline = ChannelOutline.Make(river, 10, true, true);
        Assert.Contains(new Position(0, 0), outline);
        Assert.Contains(new Position(120, 0), outline);
        Assert.Empty(CrossingFinder.FindSelfCrossings(outline));
        Assert.True(Height(outline) > 25, "the channel should hold its full width near the middle bend");

        // A river shorter than the channel's width still gives a small closed diamond.
        List<Position> tiny = ChannelOutline.Make(Shapes.Line(0, 0, 4, 0), 10, true, true);
        Assert.Equal(tiny[0], tiny[tiny.Count - 1]);
        Assert.Equal(5, tiny.Count);
        Assert.Equal(10, Height(tiny), 6);
    }

    [Fact]
    public void A_styled_river_keeps_its_stroke_as_its_recipe_and_an_exact_one_has_none()
    {
        IReadOnlyList<Position> stroke = Shapes.Line(0, 0, 50, 10, 100, 0);
        TerrainStyle style = StyleRegistry.FindNewest("river")!;
        River styled = RiverMaker.Make("rv-a", "A", stroke, new BorderStyleChoice(style, 0.5, 42), RiverEffects.None);
        Assert.NotNull(styled.Recipe);
        Assert.Equal("rv-a", styled.Recipe!.BorderId);
        Assert.Equal(stroke, styled.Recipe.Guide);
        Assert.Equal(styled.Line, RiverMaker.Make("rv-a", "A", stroke, new BorderStyleChoice(style, 0.5, 42), RiverEffects.None).Line);

        River exact = RiverMaker.Make("rv-b", "B", stroke, null, RiverEffects.None);
        Assert.Null(exact.Recipe);
        Assert.Equal(stroke, exact.Line);
    }

    private static double Height(List<Position> outline)
    {
        double top = double.MaxValue;
        double bottom = double.MinValue;
        foreach (Position position in outline)
        {
            top = Math.Min(top, position.Y);
            bottom = Math.Max(bottom, position.Y);
        }

        return bottom - top;
    }
}
