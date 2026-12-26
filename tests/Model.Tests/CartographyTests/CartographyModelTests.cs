// CartographyModelTests.cs
//
// WHAT: the Cartography layer without a window (format 1.31): changes and
// undo, spreading symbols, decorating a whole map, coasts, and that every
// symbol of the palette really has drawings, all different.
// WHY: the layer must never change the map itself, and what the user draws
// must come back exactly with undo.

using System;
using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Cartography;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.InkDrawings;
using Worldbuilder.Model.MapDocument;
using Xunit;

namespace Worldbuilder.Model.Tests.CartographyTests;

public sealed class CartographyModelTests
{
    private static readonly Position[] Square =
    {
        new Position(0, 0), new Position(1000, 0), new Position(1000, 600), new Position(0, 600), new Position(0, 0),
    };

    private static MapEditor SquareMap()
    {
        MapEditor editor = new MapEditor();
        Assert.True(editor.Execute(new DrawLineCommand(Square, 1)).WasDone);
        return editor;
    }

    private static DrawnSymbol Symbol(string id, string kind, double x, double y)
    {
        return new DrawnSymbol(id, kind, new Position(x, y), 25, 0, false, ExtraFields.None);
    }

    [Fact]
    public void Drawings_are_added_changed_removed_and_undone_without_touching_the_map()
    {
        MapEditor editor = SquareMap();
        int changes = 0;
        editor.CartographyChanged += (sender, e) => changes++;
        Assert.True(editor.Execute(new ChangeDrawingsCommand("Draw", new Drawing[] { Symbol("a", "tree", 10, 10), Symbol("b", "ship", 20, 20) })).WasDone);
        Assert.True(editor.Execute(new ChangeDrawingsCommand("Move", new[] { Symbol("a", "tree", 99, 10) }, new[] { "b" })).WasDone);
        Assert.Equal(99, Assert.IsType<DrawnSymbol>(Assert.Single(editor.Cartography.Drawings)).Place.X);

        editor.Undo();
        Assert.Equal(new[] { "a", "b" }, editor.Cartography.Drawings.Select(drawing => drawing.Id));
        Assert.Equal(10, Assert.IsType<DrawnSymbol>(editor.Cartography.Find("a")).Place.X);
        editor.Redo();
        Assert.Null(editor.Cartography.Find("b"));
        Assert.Equal(4, changes);
        Assert.Equal(1, editor.Map.ProvinceCount);
        Assert.Same(editor.Cartography, editor.ToDocument().Cartography);
    }

    [Fact]
    public void Undo_does_not_switch_the_layer_on_or_off()
    {
        MapEditor editor = SquareMap();
        editor.Execute(new ChangeDrawingsCommand("Draw", new[] { Symbol("a", "tree", 10, 10) }));
        editor.SetCartographyLook(editor.Cartography.Look with { Shown = true });
        editor.Undo();
        Assert.True(editor.Cartography.Look.Shown);
        Assert.Empty(editor.Cartography.Drawings);
    }

    [Fact]
    public void Every_symbol_has_its_twelve_drawings_within_its_box()
    {
        foreach (SymbolKind kind in SymbolKind.All)
        {
            HashSet<string> different = new HashSet<string>();
            for (int variant = 0; variant < SymbolDrawings.VariantCount; variant++)
            {
                IReadOnlyList<InkStroke> strokes = SymbolDrawings.For(kind.Id, variant);
                Assert.True(strokes.Count > 0, kind.Id + " has no drawing");
                foreach (Position point in strokes.SelectMany(stroke => stroke.Points))
                {
                    Assert.True(Math.Abs(point.X) < 0.7 && point.Y > -kind.Height && point.Y < 0.55, kind.Id + " leaves its box at " + point);
                }

                different.Add(string.Join(" ", strokes.SelectMany(stroke => stroke.Points).Select(point => point.X + "," + point.Y)));
            }

            // Landscapes must not look stamped; a ship or an ornament may be the same each time.
            bool varied = kind.Group == SymbolGroup.Relief || kind.Id == "tree" || kind.Id == "fir" || kind.Id == "wood" || kind.Id == "hamlet";
            Assert.True(!varied || different.Count == SymbolDrawings.VariantCount, kind.Id + " repeats itself");
        }

        Assert.Empty(SymbolDrawings.For("from-a-newer-app", 0));
    }

    [Fact]
    public void Every_line_kind_draws_something()
    {
        foreach (LineKind kind in LineKind.All)
        {
            DrawnLine line = new DrawnLine("l", kind.Id, new[] { new Position(0, 0), new Position(200, 40) }, 25, ExtraFields.None);
            Assert.NotEmpty(LineDrawings.For(line));
        }
    }

    [Fact]
    public void A_brush_going_twice_over_the_same_place_does_not_double_the_forest()
    {
        SymbolKind tree = SymbolKind.Find("tree")!;
        SymbolScatter first = new SymbolScatter(new[] { tree }, 25, 1, Array.Empty<Drawing>(), 7);
        first.Brush(new Position(100, 100), 60, null);
        Assert.InRange(first.Placed.Count, 40, 400);
        Assert.All(first.Placed, symbol => Assert.True(SegmentMath.Distance(symbol.Place, new Position(100, 100)) <= 60));

        SymbolScatter second = new SymbolScatter(new[] { tree }, 25, 1, first.Placed, 8);
        second.Brush(new Position(100, 100), 60, null);
        Assert.True(second.Placed.Count < first.Placed.Count / 3, second.Placed.Count + " more trees");
    }

    [Fact]
    public void Decorating_keeps_the_land_on_land_and_the_ships_at_sea()
    {
        static bool IsLand(Position place)
        {
            return place.X >= 0 && place.X <= 1000 && place.Y >= 0 && place.Y <= 600;
        }

        BoundingBox land = new BoundingBox(0, 0, 1000, 600);
        IReadOnlyList<DrawnSymbol> relief = MapDecorator.Land(land, IsLand, 25, Array.Empty<Drawing>(), 3);
        Assert.InRange(relief.Count, 50, SymbolScatter.MostSymbols * 4);
        Assert.All(relief, symbol => Assert.True(IsLand(symbol.Place)));
        Assert.Contains(relief, symbol => symbol.Kind == "mountain");
        Assert.Equal(relief.Select(symbol => symbol.Place), MapDecorator.Land(land, IsLand, 25, Array.Empty<Drawing>(), 3).Select(symbol => symbol.Place));

        IReadOnlyList<DrawnSymbol> sea = MapDecorator.Sea(land.Grow(400), IsLand, 25, relief, 3);
        Assert.Single(sea, symbol => symbol.Kind == "compass");
        Assert.InRange(sea.Count, 5, 61);
        Assert.All(sea, symbol => Assert.False(IsLand(symbol.Place)));
        Assert.DoesNotContain(MapDecorator.Sea(land.Grow(400), IsLand, 25, sea, 4), symbol => symbol.Kind == "compass");
    }

    [Fact]
    public void Nothing_grows_in_a_lake_drawn_with_the_pen()
    {
        Position[] shore = { new Position(100, 100), new Position(700, 100), new Position(700, 500), new Position(100, 500) };
        DrawnLine lake = new DrawnLine("lake", "pen", shore, 25, ExtraFields.None) { Colour = "blue", Filled = true };
        BoundingBox land = new BoundingBox(0, 0, 800, 600);
        BoundingBox water = new BoundingBox(110, 110, 690, 490);
        Assert.Contains(MapDecorator.Land(land, land.Contains, 25, Array.Empty<Drawing>(), 3), symbol => water.Contains(symbol.Place));
        Assert.DoesNotContain(MapDecorator.Land(land, land.Contains, 25, new Drawing[] { lake }, 3), symbol => water.Contains(symbol.Place));
    }

    [Fact]
    public void Coasts_go_round_the_land_and_open_where_a_province_is_water()
    {
        MapEditor editor = SquareMap();
        editor.Execute(new DrawLineCommand(new[] { new Position(500, -10), new Position(500, 610) }, 1));
        Assert.Equal(2, editor.Map.ProvinceCount);
        List<Position> whole = Assert.Single(LandOutline.Of(editor.Map));
        Assert.Equal(1000, BoundingBox.Around(whole).MaxX - BoundingBox.Around(whole).MinX, 1);

        string water = editor.Map.FindProvinceAt(new Position(750, 300))!;
        List<Position> half = Assert.Single(LandOutline.Of(editor.Map, id => id != water));
        Assert.Equal(500, BoundingBox.Around(half).MaxX, 1);
    }

    [Fact]
    public void The_sheet_searches_the_coasts_again_only_when_told()
    {
        MapEditor editor = SquareMap();
        CartographySheet sheet = new CartographySheet();
        sheet.Update(editor.Map, editor.Cartography, editor.Features, null);
        object coasts = sheet.Coastlines;
        Assert.NotEmpty(sheet.CoastStrokes);
        Assert.NotEmpty(sheet.Frame);

        editor.Execute(new ChangeDrawingsCommand("Draw", new[] { Symbol("south", "tree", 10, 90), Symbol("north", "tree", 10, 10) }));
        sheet.Update(editor.Map, editor.Cartography, editor.Features, null);
        Assert.Same(coasts, sheet.Coastlines);
        Assert.Equal(new[] { "north", "south" }, sheet.Symbols.Select(symbol => symbol.Id));  // the nearer one covers the other

        sheet.ForgetCoasts();
        sheet.Update(editor.Map, editor.Cartography, editor.Features, null);
        Assert.NotSame(coasts, sheet.Coastlines);
    }

    [Fact]
    public void Each_frame_stays_within_its_room()
    {
        BoundingBox inner = new BoundingBox(0, 0, 1000, 600);
        Assert.Empty(FrameDrawings.Of(FrameChoice.None, inner, 25));
        foreach (FrameChoice choice in new[] { FrameChoice.Plain, FrameChoice.Degrees, FrameChoice.Ornate })
        {
            BoundingBox room = inner.Grow(FrameDrawings.RoomOf(choice) * 25);
            Assert.All(FrameDrawings.Of(choice, inner, 25).SelectMany(stroke => stroke.Points), point => Assert.True(room.Contains(point), choice + " " + point));
        }
    }

    [Fact]
    public void A_look_with_impossible_numbers_is_brought_back_in_range()
    {
        CartographyLook look = new CartographyLook { MapStrength = 400, UnitSize = double.NaN }.Checked();
        Assert.Equal(100, look.MapStrength);
        Assert.Equal(0, look.UnitSize);
    }

    [Fact]
    public void Odd_numbers_in_a_file_never_make_millions_of_strokes()
    {
        // A size of nearly nothing, and a ship a million times further than the land.
        MapEditor editor = SquareMap();
        CartographyBook book = new CartographyBook(CartographyLook.Default with { Shown = true, UnitSize = 1e-6, Frame = FrameChoice.Ornate, Sea = SeaChoice.Dots, WindLines = true },
            new Drawing[] { Symbol("far", "ship", 1e9, 1e9) });
        CartographySheet sheet = new CartographySheet();
        sheet.Update(editor.Map, book, MapFeatures.Empty, null);
        Assert.Equal(sheet.UsualUnit / 50, sheet.Unit, 9);
        Assert.InRange(sheet.CoastStrokes.Count, 0, 300000);
        Assert.InRange(sheet.Frame.Count, 1, 20000);

        DrawnLine thin = new DrawnLine("w", "wall", new List<Position> { new Position(0, 0), new Position(1e6, 0) }, 1e-6, ExtraFields.None);
        Assert.InRange(LineDrawings.For(thin).Count, 1, 11000);
    }

    [Fact]
    public void Cities_follow_the_style_of_most_symbols()
    {
        DrawnSymbol old = new DrawnSymbol("dr-1", "old-mountain", new Position(0, 0), 10, 0, false, ExtraFields.None);
        DrawnSymbol engraved = new DrawnSymbol("dr-2", "mountain", new Position(20, 0), 10, 0, false, ExtraFields.None);
        Assert.True(FeatureDrawings.AreMedieval(new[] { old }));
        Assert.False(FeatureDrawings.AreMedieval(new[] { old, engraved }));
        Assert.False(FeatureDrawings.AreMedieval(Array.Empty<Drawing>()));
    }
}
