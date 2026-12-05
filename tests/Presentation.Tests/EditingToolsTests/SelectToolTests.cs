// SelectToolTests.cs
//
// WHAT: tests of the selection tool (subset 3.2): click, Shift-click,
// clicking outside, merging the selection, and the selection after undo.
//
// WHY: merging is the second way to change provinces; a wrong selection
// would merge the wrong provinces.

using System.Collections.Generic;
using Avalonia.Headless.XUnit;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.EditingTools;
using Worldbuilder.Presentation.Rendering;
using Xunit;

namespace Worldbuilder.Presentation.Tests.EditingToolsTests;

public sealed class SelectToolTests
{
    private static readonly Position Left = new Position(150, 200);
    private static readonly Position Right = new Position(250, 200);
    private static readonly Position Outside = new Position(500, 500);

    [AvaloniaFact]
    public void Click_selects_one_and_shift_click_adds_or_removes()
    {
        (MapEditor editor, SelectTool select) = TwoProvinces();
        select.Pressed(Left, false);
        Assert.Single(select.Selected);

        select.Pressed(Right, true);
        Assert.Equal(2, select.Selected.Count);

        select.Pressed(Right, true);
        Assert.Single(select.Selected);

        select.Pressed(Right, false);
        Assert.Equal(new[] { editor.Map.FindProvinceAt(Right)! }, select.Selected);

        select.Pressed(Outside, false);
        Assert.Empty(select.Selected);
    }

    [AvaloniaFact]
    public void Merging_the_selection_keeps_the_first_clicked_and_undo_brings_both_back()
    {
        (MapEditor editor, SelectTool select) = TwoProvinces();
        string first = editor.Map.FindProvinceAt(Right)!;
        select.Pressed(Right, false);
        select.Pressed(Left, true);

        CommandResult result = select.MergeSelected();
        Assert.True(result.WasDone);
        Assert.Equal(1, editor.Map.ProvinceCount);
        Assert.Equal(first, editor.Map.Provinces[0].Id);
        Assert.Equal(new[] { first }, select.Selected);

        editor.Undo();
        Assert.Equal(2, editor.Map.ProvinceCount);
    }

    [AvaloniaFact]
    public void Merging_needs_two_provinces()
    {
        (MapEditor editor, SelectTool select) = TwoProvinces();
        List<string> messages = new List<string>();
        select.StatusMessage += (sender, message) => messages.Add(message);
        select.Pressed(Left, false);

        Assert.False(select.MergeSelected().WasDone);
        Assert.Equal(2, editor.Map.ProvinceCount);
        Assert.StartsWith("Not merged:", messages[0]);
    }

    [AvaloniaFact]
    public void Provinces_that_disappear_leave_the_selection()
    {
        (MapEditor editor, SelectTool select) = TwoProvinces();
        int changes = 0;
        select.SelectionChanged += (sender, e) => changes++;
        select.Pressed(Left, false);
        select.Pressed(Right, true);
        Assert.Equal(2, changes);

        // Undoing the split removes one of the two pieces: it leaves the
        // selection, and the other piece (the whole square again) stays.
        editor.Undo();
        Assert.Single(select.Selected);
        Assert.True(editor.Map.HasProvince(select.Selected[0]));
        Assert.Equal(3, changes);
    }

    // A square from (100, 100) to (300, 300) split down the middle.
    private static (MapEditor Editor, SelectTool Select) TwoProvinces()
    {
        MapView view = new MapView();
        MapEditor editor = new MapEditor();
        view.ShowMap(editor.Map);
        editor.Changed += (sender, changes) => view.ApplyChanges(changes);
        editor.Execute(new DrawLineCommand(new[]
        {
            new Position(100, 100), new Position(300, 100), new Position(300, 300), new Position(100, 300), new Position(100, 100),
        }, 1));
        editor.Execute(new DrawLineCommand(new[] { new Position(200, 50), new Position(200, 350) }, 1));
        SelectTool select = new SelectTool(view, editor);
        view.Tool = select;
        return (editor, select);
    }
}
