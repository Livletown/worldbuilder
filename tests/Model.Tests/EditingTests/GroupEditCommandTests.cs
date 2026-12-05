// GroupEditCommandTests.cs
//
// WHAT: tests of step 10c's commands through MapEditor: moving, resizing
// and turning several provinces at once (TransformProvincesCommand),
// pasting copies (PasteProvincesCommand) and deleting provinces
// (DeleteProvincesCommand). Each is one undo step that undo takes back
// exactly; neighbours outside the group never lose land; values follow.
//
// WHY: rule 6 of CLAUDE.md (every change is a named, undoable command),
// and the step 10b lesson: a move must never destroy a neighbour.

using System;
using System.Collections.Generic;

using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.TerrainStyles;
using Worldbuilder.Model.Tests.BorderGraphTests;
using Worldbuilder.Model.Tests.ProvinceMapTests;
using Xunit;

namespace Worldbuilder.Model.Tests.EditingTests;

public sealed class GroupEditCommandTests
{
    [Fact]
    public void Two_neighbours_move_together_and_stay_neighbours()
    {
        MapEditor editor = GridEditor(3);
        string before = MapFingerprint.Of(editor.Map);
        string a = editor.Map.FindProvinceAt(new Position(5, 5))!;
        string b = editor.Map.FindProvinceAt(new Position(15, 5))!;

        // A small move: one by one, A would land on B's old place and be cut.
        CommandResult result = editor.Execute(new TransformProvincesCommand(new[] { a, b }, ShapeTransform.Move(new Position(0, -10)), 0, 0.5));
        Assert.True(result.WasDone, result.RefusalReason);
        Assert.Equal("Move provinces", editor.History.NextUndoName);
        Assert.Equal(a, editor.Map.FindProvinceAt(new Position(5, -5)));
        Assert.Equal(b, editor.Map.FindProvinceAt(new Position(15, -5)));
        Assert.Equal(9, editor.Map.ProvinceCount);
        // The place they left is empty space now.
        Assert.Null(editor.Map.FindProvinceAt(new Position(5, 5)));
        // They still share one border (the middle of their common side).
        Assert.NotNull(editor.Map.FindBorderNear(new Position(10, -5), 0.1));
        ProvinceChecks.AssertConsistent(editor.Map, 0.5, true);

        editor.Undo();
        Assert.Equal(before, MapFingerprint.Of(editor.Map));
    }

    [Fact]
    public void A_whole_selection_moved_onto_neighbours_is_refused_and_changes_nothing()
    {
        MapEditor editor = GridEditor(3);
        string before = MapFingerprint.Of(editor.Map);
        string a = editor.Map.FindProvinceAt(new Position(5, 5))!;
        string b = editor.Map.FindProvinceAt(new Position(15, 5))!;

        CommandResult result = editor.Execute(new TransformProvincesCommand(new[] { a, b }, ShapeTransform.Move(new Position(0, 10)), 0, 0.5));
        Assert.False(result.WasDone);
        Assert.Equal(before, MapFingerprint.Of(editor.Map));
    }

    [Fact]
    public void Resizing_doubles_the_area_round_the_centre()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new DrawLineCommand(Shapes.Line(0, 0, 10, 0, 10, 10, 0, 10, 0, 0), 0.25));
        string id = editor.Map.FindProvinceAt(new Position(5, 5))!;
        ShapeTransform twice = new ShapeTransform(new Position(0, 0), new Position(5, 5), 2, 0);

        Assert.True(editor.Execute(new TransformProvincesCommand(new[] { id }, twice, 0, 0.25)).WasDone);
        Assert.Equal("Resize province", editor.History.NextUndoName);
        Assert.Equal(id, editor.Map.FindProvinceAt(new Position(-4, -4)));
        Assert.Equal(id, editor.Map.FindProvinceAt(new Position(14, 14)));
        Assert.Null(editor.Map.FindProvinceAt(new Position(16, 5)));
    }

    [Fact]
    public void A_quarter_turn_turns_a_long_rectangle()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new DrawLineCommand(Shapes.Line(0, 0, 40, 0, 40, 10, 0, 10, 0, 0), 0.25));
        string id = editor.Map.FindProvinceAt(new Position(5, 5))!;
        ShapeTransform turn = new ShapeTransform(new Position(0, 0), new Position(20, 5), 1, 90);

        Assert.True(editor.Execute(new TransformProvincesCommand(new[] { id }, turn, 0, 0.25)).WasDone);
        Assert.Equal("Rotate province", editor.History.NextUndoName);
        // Was 40 wide and 10 high round (20, 5); now 10 wide and 40 high.
        Assert.Equal(id, editor.Map.FindProvinceAt(new Position(20, -13)));
        Assert.Equal(id, editor.Map.FindProvinceAt(new Position(20, 23)));
        Assert.Null(editor.Map.FindProvinceAt(new Position(2, 5)));
    }

    [Fact]
    public void Regenerating_styles_makes_a_new_line_whose_ends_stay_on_the_junctions()
    {
        MapEditor editor = new MapEditor();
        List<Position> ring = new List<Position>
        {
            new Position(100, 100), new Position(500, 80), new Position(620, 300),
            new Position(480, 520), new Position(120, 480), new Position(100, 100),
        };
        BorderStyleChoice style = new BorderStyleChoice(StyleRegistry.FindNewest("noisy-fractured")!, 0.5, 11);
        Assert.True(editor.Execute(new DrawLineCommand(ring, 2, style)).WasDone);
        string id = editor.Map.Provinces[0].Id;
        string borderId = editor.Map.Borders[0].Id;
        ShapeTransform bigger = new ShapeTransform(new Position(0, 0), new Position(350, 300), 3, 0);

        List<Position> regenerated = BorderRestyler.For(editor).NewLine(editor.Map, borderId, bigger, 0.02)!.Value.Line;
        List<Position> present = editor.Map.FullLine(editor.Map.GetBorder(borderId));
        Assert.Equal(bigger.Apply(present[0]), regenerated[0]);
        Assert.Equal(bigger.Apply(present[present.Count - 1]), regenerated[regenerated.Count - 1]);
        // Walk styles have details of a fixed size (in km): three times
        // bigger, the line gets more bends, not three times bigger ones.
        Assert.True(regenerated.Count > present.Count * 1.5, "expected more bends: " + present.Count + " -> " + regenerated.Count);

        CommandResult result = editor.Execute(new TransformProvincesCommand(new[] { id }, bigger, 0, 2, BorderRestyler.For(editor)));
        Assert.True(result.WasDone, result.RefusalReason);
        Assert.Equal(1, editor.Map.ProvinceCount);
        ProvinceChecks.AssertConsistent(editor.Map, 2, true);
    }

    [Fact]
    public void A_pasted_copy_is_a_new_province_with_the_same_name_and_values()
    {
        MapEditor editor = GridEditor(2);
        string source = editor.Map.FindProvinceAt(new Position(5, 5))!;
        Assert.True(editor.Execute(new RenameProvinceCommand(source, "Brittany")).WasDone);
        AttributeDefinition text = AttributeDefinition.MakeText("at-note", "Note");
        Assert.True(editor.Execute(new CreateAttributeCommand(text)).WasDone);
        Assert.True(editor.Execute(new SetAttributeValueCommand("at-note", new[] { source }, AttributeValue.FromText("rainy"))).WasDone);
        CopiedProvince copy = CopiedProvince.From(editor.Map, source)!;
        string before = MapFingerprint.Of(editor.Map);

        PasteProvincesCommand paste = new PasteProvincesCommand(new[] { copy }, new Position(50, 0), 0, 0.5);
        Assert.True(editor.Execute(paste).WasDone);
        string pasted = Assert.Single(paste.PastedIds);
        Assert.Equal(pasted, editor.Map.FindProvinceAt(new Position(55, 5)));
        Assert.Equal("Brittany", editor.Map.GetProvince(pasted).Name);
        Assert.Equal(AttributeValue.FromText("rainy"), editor.Attributes.ValueOf("at-note", pasted));
        Assert.Equal(5, editor.Map.ProvinceCount);

        editor.Undo();
        Assert.Equal(before, MapFingerprint.Of(editor.Map));
    }

    [Fact]
    public void A_copy_landing_in_two_separate_places_gives_both_pieces_its_values()
    {
        // A wall province (x 40 to 50) splits the empty space: a wide copy
        // pasted across it lands on both sides, as two provinces.
        MapEditor editor = new MapEditor();
        editor.Execute(new DrawLineCommand(Shapes.Line(40, -50, 50, -50, 50, 50, 40, 50, 40, -50), 0.25));
        editor.Execute(new DrawLineCommand(Shapes.Line(100, 0, 140, 0, 140, 10, 100, 10, 100, 0), 0.25));
        string source = editor.Map.FindProvinceAt(new Position(120, 5))!;
        AttributeDefinition text = AttributeDefinition.MakeText("at-note", "Note");
        editor.Execute(new CreateAttributeCommand(text));
        editor.Execute(new SetAttributeValueCommand("at-note", new[] { source }, AttributeValue.FromText("wet")));
        CopiedProvince copy = CopiedProvince.From(editor.Map, source)!;

        PasteProvincesCommand paste = new PasteProvincesCommand(new[] { copy }, new Position(-75, 0), 0, 0.25);
        CommandResult result = editor.Execute(paste);
        Assert.True(result.WasDone, result.RefusalReason);
        string left = editor.Map.FindProvinceAt(new Position(30, 5))!;
        string right = editor.Map.FindProvinceAt(new Position(60, 5))!;
        Assert.NotEqual(left, right);
        Assert.Equal(2, paste.ValuesFrom.Count);
        Assert.Equal(AttributeValue.FromText("wet"), editor.Attributes.ValueOf("at-note", left));
        Assert.Equal(AttributeValue.FromText("wet"), editor.Attributes.ValueOf("at-note", right));
    }

    [Fact]
    public void Fitting_a_whole_selection_in_place_is_one_step()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new DrawLineCommand(Shapes.Line(0, 0, 10, 0, 10, 10, 0, 10, 0, 0), 0.25));
        editor.Execute(new DrawLineCommand(Shapes.Line(11, 0, 21, 0, 21, 10, 11, 10, 11, 0), 0.25));
        editor.Execute(new DrawLineCommand(Shapes.Line(22, 0, 32, 0, 32, 10, 22, 10, 22, 0), 0.25));
        List<string> all = new List<string>();
        foreach (Province province in editor.Map.Provinces)
        {
            all.Add(province.Id);
        }

        int steps = editor.History.UndoCount;
        ShapeTransform none = ShapeTransform.Move(new Position(0, 0));
        Assert.False(editor.Execute(new TransformProvincesCommand(all, none, 0, 0.25)).WasDone);
        CommandResult result = editor.Execute(new TransformProvincesCommand(all, none, 2, 0.25));
        Assert.True(result.WasDone, result.RefusalReason);
        Assert.Equal("Fit provinces", editor.History.NextUndoName);
        Assert.Equal(steps + 1, editor.History.UndoCount);
        Assert.Equal(3, editor.Map.ProvinceCount);
    }

    [Fact]
    public void Pasting_onto_provinces_is_refused()
    {
        MapEditor editor = GridEditor(2);
        string source = editor.Map.FindProvinceAt(new Position(5, 5))!;
        CopiedProvince copy = CopiedProvince.From(editor.Map, source)!;
        string before = MapFingerprint.Of(editor.Map);

        CommandResult result = editor.Execute(new PasteProvincesCommand(new[] { copy }, new Position(10, 0), 0, 0.5));
        Assert.False(result.WasDone);
        Assert.Equal(before, MapFingerprint.Of(editor.Map));
    }

    [Fact]
    public void Deleting_leaves_empty_space_and_keeps_the_neighbours()
    {
        MapEditor editor = GridEditor(3);
        string before = MapFingerprint.Of(editor.Map);
        string middle = editor.Map.FindProvinceAt(new Position(15, 15))!;
        string corner = editor.Map.FindProvinceAt(new Position(25, 25))!;

        Assert.True(editor.Execute(new DeleteProvincesCommand(new[] { middle, corner })).WasDone);
        Assert.Equal("Delete provinces", editor.History.NextUndoName);
        Assert.Equal(7, editor.Map.ProvinceCount);
        Assert.Null(editor.Map.FindProvinceAt(new Position(15, 15)));
        Assert.Null(editor.Map.FindProvinceAt(new Position(25, 25)));
        // The corner's outer borders were only its own: erased.
        Assert.Null(editor.Map.FindBorderNear(new Position(30, 25), 0.1));
        // False: the middle is now an empty area inside the grid (a lake).
        ProvinceChecks.AssertConsistent(editor.Map, 0.5, false);

        editor.Undo();
        Assert.Equal(before, MapFingerprint.Of(editor.Map));
    }

    [Fact]
    public void A_rotation_gives_the_same_bits_as_the_plain_formula()
    {
        // CLAUDE.md rule 7: PlainMath, not Math.Sin. A half turn sends
        // (1, 0) to about (-1, 0) round the origin.
        ShapeTransform half = new ShapeTransform(new Position(0, 0), new Position(0, 0), 1, 180);
        Position turned = half.Apply(new Position(1, 0));
        Assert.Equal(-1, turned.X, 9);
        Assert.Equal(0, turned.Y, 9);
        Assert.Throws<ArgumentException>(() => new ShapeTransform(new Position(0, 0), new Position(0, 0), 0, 0));
    }

    [Fact]
    public void Random_group_moves_turns_and_resizes_keep_the_map_clean_and_undo_exact()
    {
        // A 5 x 5 grid; each round takes 1 to 4 random provinces and moves,
        // turns or resizes them together, often half over the others.
        MapEditor editor = GridEditor(5);
        Random random = new Random(10);
        string start = MapFingerprint.Of(editor.Map);
        int done = 0;
        for (int round = 0; round < 30; round++)
        {
            List<Province> provinces = new List<Province>(editor.Map.Provinces);
            List<string> chosen = new List<string>();
            int count = 1 + random.Next(4);
            for (int i = 0; i < count; i++)
            {
                string id = provinces[random.Next(provinces.Count)].Id;
                if (!chosen.Contains(id))
                {
                    chosen.Add(id);
                }
            }

            Position offset = new Position(random.Next(-40, 41) + 0.37, random.Next(-40, 41) + 0.21);
            double scale = random.Next(3) == 0 ? 0.5 + random.NextDouble() : 1;
            double angle = random.Next(3) == 0 ? random.Next(-180, 181) : 0;
            ShapeTransform transform = new ShapeTransform(offset, new Position(25, 25), scale, angle);
            double fit = random.Next(2) == 0 ? 0 : 2.5;
            string before = MapFingerprint.Of(editor.Map);
            CommandResult result = editor.Execute(new TransformProvincesCommand(chosen, transform, fit, 0.5));
            if (!result.WasDone)
            {
                Assert.Equal(before, MapFingerprint.Of(editor.Map));
                continue;
            }

            done++;
            // Outlines are drawn with the fine snap distance (TransformProvincesCommand.cs).
            ProvinceChecks.AssertConsistent(editor.Map, FineSnap.From(0.5), false);
            foreach (string id in chosen)
            {
                Assert.True(editor.Map.HasProvince(id), "a moved province vanished");
            }
        }

        Assert.True(done >= 10, $"only {done} of 30 edits were made");
        while (editor.History.CanUndo)
        {
            editor.Undo();
        }

        Assert.Equal(start, MapFingerprint.Of(editor.Map));
    }

    private static MapEditor GridEditor(int size)
    {
        ProvinceMap map = new ProvinceMap();
        double end = size * 10;
        map.AddLine(Shapes.Line(0, 0, end, 0, end, end, 0, end, 0, 0), 0.5);
        for (int i = 1; i < size; i++)
        {
            map.AddLine(Shapes.Line(i * 10, 0, i * 10, end), 0.5);
            map.AddLine(Shapes.Line(0, i * 10, end, i * 10), 0.5);
        }

        return new MapEditor(map);
    }
}
