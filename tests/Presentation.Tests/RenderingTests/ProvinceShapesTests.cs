// ProvinceShapesTests.cs
//
// WHAT: checks the renderer's prepared provinces: their outlines, and that
// after edits (splits, islands, merges) the partial rebuild gives exactly
// what a full rebuild gives. Also checks picking against the model's own
// FindProvinceAt.
// WHY: "only edited provinces are rebuilt" is a speed promise; it must
// never cost correctness (an old outline left on screen after an edit).

using System;
using System.Collections.Generic;
using Avalonia.Headless.XUnit;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Rendering;
using Xunit;

namespace Worldbuilder.Presentation.Tests.RenderingTests;

/// <summary>Tests of ProvinceShapes and ProvincePicker.</summary>
public sealed class ProvinceShapesTests
{
    [AvaloniaFact]
    public void Every_province_is_prepared_with_its_outline()
    {
        ProvinceMap map = DemoMap.Build(6, 4);
        ProvinceShapes shapes = new ProvinceShapes(map);
        Assert.Equal(24, shapes.Count);
        foreach (Province province in map.Provinces)
        {
            IReadOnlyList<IReadOnlyList<Position>> outlines = shapes.OutlinesOf(province.Id);
            Assert.Single(outlines);

            // 4 borders of 16 positions each, each junction once: 4 x 15.
            Assert.Equal(60, outlines[0].Count);
        }

        BoundingBox box = shapes.MapBox()!.Value;
        Assert.InRange(box.MaxX, 600 - 20, 600 + 20);
    }

    [AvaloniaFact]
    public void Picking_agrees_with_the_model()
    {
        ProvinceMap map = DemoMap.Build(10, 8);
        ProvincePicker picker = new ProvincePicker(new ProvinceShapes(map));
        AssertPickingAgrees(map, picker, new Random(3), 2000);
    }

    [AvaloniaFact]
    public void Simplified_outlines_use_only_positions_of_the_full_outline()
    {
        ProvinceMap map = DemoMap.Build(3, 3);
        ProvinceShapes shapes = new ProvinceShapes(map);
        foreach (Province province in map.Provinces)
        {
            HashSet<Position> full = new HashSet<Position>(shapes.OutlinesOf(province.Id)[0]);
            BorderLines lines = new BorderLines(map);
            List<Position> coarse = BorderLines.RingOutline(province.Rings[0], id => lines.LineAt(id, 3));
            Assert.True(coarse.Count >= 4);
            Assert.True(coarse.Count < full.Count);
            Assert.All(coarse, p => Assert.Contains(p, full));
            Assert.NotNull(shapes.GeometryAt(province.Id, 3));
        }
    }

    [AvaloniaFact]
    public void After_random_edits_the_partial_rebuild_matches_a_full_rebuild()
    {
        ProvinceMap map = DemoMap.Build(8, 6);
        ProvinceShapes shapes = new ProvinceShapes(map);
        Random random = new Random(5);
        int[] levels = { -2, 0, 3, 5 };
        for (int round = 0; round < 25; round++)
        {
            // Make drawable shapes at several levels BEFORE the edit, so a
            // stale one would be caught below.
            foreach (Province province in map.Provinces)
            {
                shapes.GeometryAt(province.Id, levels[round % levels.Length]);
            }

            ProvinceChanges changes = round % 3 == 2 ? RandomMerge(map, random) : RandomLine(map, random, round % 4 == 1);
            int rebuilt = shapes.Update(changes);
            Assert.True(changes.WasRefused || rebuilt > 0 || ChangedNothing(changes));
            AssertSameAsFresh(map, shapes);
        }

        AssertPickingAgrees(map, new ProvincePicker(shapes), random, 1000);
    }

    [AvaloniaFact]
    public void After_random_commands_undos_and_redos_the_shapes_match_a_full_rebuild()
    {
        // Step 4: undo and redo send their own change reports; the shapes
        // must follow them exactly as they follow ordinary edits.
        MapEditor editor = new MapEditor(DemoMap.Build(8, 6));
        ProvinceShapes shapes = new ProvinceShapes(editor.Map);
        editor.Changed += (sender, changes) => shapes.Update(changes);
        Random random = new Random(9);
        for (int round = 0; round < 40; round++)
        {
            int choice = random.Next(5);
            if (choice == 0)
            {
                editor.Undo();
            }
            else if (choice == 1)
            {
                editor.Redo();
            }
            else if (choice == 2)
            {
                IReadOnlyList<Province> provinces = editor.Map.Provinces;
                Province chosen = provinces[random.Next(provinces.Count)];
                BorderStep side = chosen.Rings[0].Steps[random.Next(chosen.Rings[0].Steps.Count)];
                string? neighbour = editor.Map.ProvinceOnLeftOf(new BorderStep(side.BorderId, !side.Reversed));
                if (neighbour != null && neighbour != chosen.Id)
                {
                    editor.Execute(new MergeProvincesCommand(chosen.Id, new[] { neighbour }));
                }
            }
            else
            {
                double x = 20 + (random.NextDouble() * 700);
                double y = 20 + (random.NextDouble() * 500);
                Position[] line = choice == 3
                    ? Square(x, y, 15 + (random.NextDouble() * 40))
                    : new[] { new Position(x, y), new Position(x + 150, y + 80), new Position(x + 300, y - 20) };
                editor.Execute(new DrawLineCommand(line, 0.5));
            }

            AssertSameAsFresh(editor.Map, shapes);
        }
    }

    [AvaloniaFact]
    public void Island_is_picked_instead_of_the_province_around_it()
    {
        ProvinceMap map = DemoMap.Build(2, 1);
        ProvinceShapes shapes = new ProvinceShapes(map);
        string outer = map.FindProvinceAt(new Position(50, 50))!;
        ProvinceChanges changes = map.AddLine(Square(40, 40, 20), 0.5);
        shapes.Update(changes);
        string island = map.FindProvinceAt(new Position(50, 50))!;
        Assert.NotEqual(outer, island);

        ProvincePicker picker = new ProvincePicker(shapes);
        Assert.Equal(island, picker.FindAt(new Position(50, 50)));
        Assert.Equal(outer, picker.FindAt(new Position(30, 30)));
        Assert.Equal(2, shapes.OutlinesOf(outer).Count);
    }

    private static void AssertSameAsFresh(ProvinceMap map, ProvinceShapes shapes)
    {
        ProvinceShapes fresh = new ProvinceShapes(map);
        Assert.Equal(fresh.Count, shapes.Count);
        foreach (Province province in map.Provinces)
        {
            Assert.True(shapes.Has(province.Id));
            Assert.Same(province, shapes.ProvinceOf(province.Id));
            IReadOnlyList<IReadOnlyList<Position>> expected = fresh.OutlinesOf(province.Id);
            IReadOnlyList<IReadOnlyList<Position>> actual = shapes.OutlinesOf(province.Id);
            Assert.Equal(expected.Count, actual.Count);
            for (int i = 0; i < expected.Count; i++)
            {
                Assert.Equal(expected[i], actual[i]);
            }

            foreach (int level in new[] { -2, 0, 3, 5 })
            {
                Assert.Equal(fresh.GeometryAt(province.Id, level).Bounds, shapes.GeometryAt(province.Id, level).Bounds);
            }
        }
    }

    private static void AssertPickingAgrees(ProvinceMap map, ProvincePicker picker, Random random, int count)
    {
        BoundingBox box = new ProvinceShapes(map).MapBox()!.Value.Grow(30);
        for (int i = 0; i < count; i++)
        {
            Position p = new Position(
                box.MinX + (random.NextDouble() * (box.MaxX - box.MinX)),
                box.MinY + (random.NextDouble() * (box.MaxY - box.MinY)));
            Assert.Equal(map.FindProvinceAt(p), picker.FindAt(p));
        }
    }

    // A straight line across part of the map, or a small closed square.
    private static ProvinceChanges RandomLine(ProvinceMap map, Random random, bool closed)
    {
        double x = 20 + (random.NextDouble() * 700);
        double y = 20 + (random.NextDouble() * 500);
        if (closed)
        {
            return map.AddLine(Square(x, y, 15 + (random.NextDouble() * 40)), 0.5);
        }

        double angle = random.NextDouble() * Math.PI;
        double length = 100 + (random.NextDouble() * 300);
        Position end = new Position(x + (Math.Cos(angle) * length), y + (Math.Sin(angle) * length));
        return map.AddLine(new[] { new Position(x, y), new Position((x + end.X) / 2, ((y + end.Y) / 2) + 7), end }, 0.5);
    }

    private static ProvinceChanges RandomMerge(ProvinceMap map, Random random)
    {
        IReadOnlyList<Province> provinces = map.Provinces;
        Province chosen = provinces[random.Next(provinces.Count)];
        BorderStep side = chosen.Rings[0].Steps[random.Next(chosen.Rings[0].Steps.Count)];
        string? neighbour = map.ProvinceOnLeftOf(new BorderStep(side.BorderId, !side.Reversed));
        return neighbour == null ? RandomLine(map, random, false) : map.MergeProvinces(chosen.Id, neighbour);
    }

    private static bool ChangedNothing(ProvinceChanges changes)
    {
        return changes.AddedProvinceIds.Count == 0 && changes.ChangedProvinceIds.Count == 0
            && changes.RemovedProvinceIds.Count == 0 && changes.Borders.ChangedNothing;
    }

    private static Position[] Square(double x, double y, double size)
    {
        return new[]
        {
            new Position(x, y), new Position(x + size, y), new Position(x + size, y + size),
            new Position(x, y + size), new Position(x, y),
        };
    }
}
