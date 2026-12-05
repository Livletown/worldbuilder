// MapEditorTests.cs
//
// WHAT: tests of MapEditor and its commands (subset 1.5): drawing,
// merging, undo, redo, the history's rules, recipes set aside and put back,
// and the change notices.
//
// WHY: the editor is the only door through which the map changes; if it
// loses a step or gives back a wrong map, every tool built on it is wrong.

using System;
using System.Collections.Generic;

using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.TerrainStyles;
using Worldbuilder.Model.Tests.BorderGraphTests;
using Xunit;

using Map = Worldbuilder.Model.MapDocument.MapDocument;

namespace Worldbuilder.Model.Tests.EditingTests;

public sealed class MapEditorTests
{
    private static readonly Position[] Square = Shapes.Line(0, 0, 100, 0, 100, 100, 0, 100, 0, 0);
    private static readonly Position[] AcrossTheMiddle = Shapes.Line(50, -10, 50, 110);

    [Fact]
    public void Drawing_then_undo_then_redo()
    {
        MapEditor editor = new MapEditor();
        CommandResult result = editor.Execute(new DrawLineCommand(Square, 1));
        Assert.True(result.WasDone);
        Assert.Equal(1, editor.Map.ProvinceCount);
        string drawn = MapFingerprint.Of(editor.Map);

        Assert.True(editor.History.CanUndo);
        Assert.Equal("Draw line", editor.History.NextUndoName);
        Assert.Equal("Draw line", editor.Undo());
        Assert.Equal(0, editor.Map.ProvinceCount);
        Assert.False(editor.History.CanUndo);
        Assert.True(editor.History.CanRedo);

        Assert.Equal("Draw line", editor.Redo());
        Assert.Equal(drawn, MapFingerprint.Of(editor.Map));
        Assert.Null(editor.Redo());
    }

    [Fact]
    public void A_new_command_clears_the_redo_list()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new DrawLineCommand(Square, 1));
        editor.Execute(new DrawLineCommand(AcrossTheMiddle, 1));
        editor.Undo();
        Assert.True(editor.History.CanRedo);

        editor.Execute(new DrawLineCommand(Shapes.Line(-10, 50, 110, 50), 1));
        Assert.False(editor.History.CanRedo);
        Assert.Equal(2, editor.History.UndoCount);
        Assert.Equal(2, editor.Map.ProvinceCount);
    }

    [Fact]
    public void A_refused_command_adds_no_step_and_says_why()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new DrawLineCommand(Square, 1));
        editor.Execute(new DrawLineCommand(Shapes.Line(200, 0, 300, 0, 300, 100, 200, 100, 200, 0), 1));
        IReadOnlyList<Province> provinces = editor.Map.Provinces;

        // Two squares far apart share no border.
        CommandResult result = editor.Execute(new MergeProvincesCommand(provinces[0].Id, new[] { provinces[1].Id }));
        Assert.False(result.WasDone);
        Assert.Contains("do not share a border", result.RefusalReason);
        Assert.Equal(2, editor.History.UndoCount);
        Assert.Equal(2, editor.Map.ProvinceCount);
    }

    [Fact]
    public void A_line_that_changes_nothing_adds_no_step()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new DrawLineCommand(Square, 1));

        // Drawing the same square again, exactly on top, adds nothing new.
        CommandResult result = editor.Execute(new DrawLineCommand(Square, 1));
        Assert.False(result.WasDone);
        Assert.Equal(1, editor.History.UndoCount);
    }

    [Fact]
    public void Merging_several_provinces_is_one_undo_step()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new DrawLineCommand(Square, 1));
        editor.Execute(new DrawLineCommand(Shapes.Line(25, -10, 25, 110), 1));
        editor.Execute(new DrawLineCommand(Shapes.Line(50, -10, 50, 110), 1));
        editor.Execute(new DrawLineCommand(Shapes.Line(75, -10, 75, 110), 1));
        Assert.Equal(4, editor.Map.ProvinceCount);
        string fourStrips = MapFingerprint.Of(editor.Map);

        // The two outer strips are not neighbours of the left one until the
        // middle ones are absorbed: the command must try them again.
        string left = editor.Map.FindProvinceAt(new Position(10, 50))!;
        List<string> others = new List<string>
        {
            editor.Map.FindProvinceAt(new Position(90, 50))!,
            editor.Map.FindProvinceAt(new Position(60, 50))!,
            editor.Map.FindProvinceAt(new Position(40, 50))!,
        };
        CommandResult result = editor.Execute(new MergeProvincesCommand(left, others));
        Assert.True(result.WasDone);
        Assert.Equal(1, editor.Map.ProvinceCount);
        Assert.Equal(left, editor.Map.Provinces[0].Id);

        editor.Undo();
        Assert.Equal(fourStrips, MapFingerprint.Of(editor.Map));
    }

    [Fact]
    public void Changed_is_raised_with_what_changed()
    {
        MapEditor editor = new MapEditor();
        List<ProvinceChanges> notices = new List<ProvinceChanges>();
        editor.Changed += (sender, changes) => notices.Add(changes);

        editor.Execute(new DrawLineCommand(Square, 1));
        editor.Execute(new DrawLineCommand(AcrossTheMiddle, 1));
        editor.Undo();

        Assert.Equal(3, notices.Count);
        Assert.Single(notices[0].AddedProvinceIds);
        Assert.Single(notices[1].AddedProvinceIds);
        Assert.Single(notices[1].ChangedProvinceIds);

        // Undoing the split removes the piece that was added and changes the other back.
        Assert.Equal(notices[1].AddedProvinceIds, notices[2].RemovedProvinceIds);
        Assert.Equal(notices[1].ChangedProvinceIds, notices[2].ChangedProvinceIds);
    }

    [Fact]
    public void Recipes_of_cut_borders_are_set_aside_and_come_back_on_undo()
    {
        // A map with one square province whose border has a recipe.
        MapEditor drawing = new MapEditor();
        drawing.Execute(new DrawLineCommand(Square, 1));
        Map plain = drawing.ToDocument();
        Border border = plain.Borders[0];
        BorderRecipe recipe = new BorderRecipe(border.Id, Square, "coast-smooth", 1, 0.5, 42);
        Map withRecipe = new Map(plain.Points, plain.Borders, new[] { recipe }, plain.Provinces);
        MapEditor editor = new MapEditor(withRecipe);

        editor.Execute(new DrawLineCommand(AcrossTheMiddle, 1));
        // The whole recipe is set aside; the pieces get their part of it
        // (RecipePieces.cs, fix of the stretched details when resizing).
        int pieces = editor.ToDocument().Recipes.Count;
        Assert.True(pieces >= 1);
        foreach (BorderRecipe piece in editor.ToDocument().Recipes)
        {
            Assert.NotSame(recipe, piece);
            Assert.Equal("coast-smooth", piece.StyleName);
        }

        editor.Undo();
        Assert.Same(recipe, editor.ToDocument().FindRecipe(border.Id));
        Assert.Single(editor.ToDocument().Recipes);
        editor.Redo();
        Assert.Equal(pieces, editor.ToDocument().Recipes.Count);
        Assert.DoesNotContain(recipe, editor.ToDocument().Recipes);
    }

    [Fact]
    public void ToDocument_gives_the_map_as_it_is_now()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new DrawLineCommand(Square, 1));
        editor.Execute(new DrawLineCommand(AcrossTheMiddle, 1));
        Map document = editor.ToDocument();
        Assert.Equal(2, document.Provinces.Count);
        Assert.Equal(MapFingerprint.Of(editor.Map), MapFingerprint.Of(document.Points, document.Borders, document.Provinces));

        // Opening the document again gives the same map.
        MapEditor reopened = new MapEditor(document);
        Assert.Equal(MapFingerprint.Of(editor.Map), MapFingerprint.Of(reopened.Map));
    }

    [Fact]
    public void A_command_that_fails_half_way_leaves_the_map_unchanged()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new DrawLineCommand(Square, 1));
        string before = MapFingerprint.Of(editor.Map);

        Assert.Throws<InvalidOperationException>(() => editor.Execute(new FailingCommand()));
        Assert.Equal(before, MapFingerprint.Of(editor.Map));
        Assert.Equal(1, editor.History.UndoCount);

        // Recording was stopped: the next command works normally.
        Assert.True(editor.Execute(new DrawLineCommand(AcrossTheMiddle, 1)).WasDone);
    }

    [Fact]
    public void The_history_forgets_the_oldest_steps_beyond_its_limit()
    {
        MapEditor editor = new MapEditor();
        for (int i = 0; i < CommandHistory.MaxSteps + 5; i++)
        {
            // Small separate squares, so every line really changes the map.
            double x = (i % 50) * 10;
            double y = (i / 50) * 10;
            editor.Execute(new DrawLineCommand(Shapes.Line(x, y, x + 5, y, x + 5, y + 5, x, y + 5, x, y), 0.5));
        }

        Assert.Equal(CommandHistory.MaxSteps, editor.History.UndoCount);
    }

    [Fact]
    public void Commands_check_their_inputs()
    {
        Assert.Throws<ArgumentException>(() => new DrawLineCommand(Shapes.Line(0, 0), 1));
        Assert.Throws<ArgumentException>(() => new DrawLineCommand(Square, 0));
        Assert.Throws<ArgumentException>(() => new MergeProvincesCommand("pv-a", new[] { "pv-a" }));
        Assert.Throws<ArgumentException>(() => new MergeProvincesCommand("pv-a", new string[0]));
    }

    // A command that changes the map, then fails.
    private sealed class FailingCommand : IMapCommand
    {
        public string Name
        {
            get { return "Fail"; }
        }

        public string? Apply(ProvinceMap map)
        {
            map.AddLine(AcrossTheMiddle, 1);
            throw new InvalidOperationException("Failed on purpose.");
        }
    }
}
