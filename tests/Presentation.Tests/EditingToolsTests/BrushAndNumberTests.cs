// BrushAndNumberTests.cs
//
// WHAT: the project owner's requests after 0.18.0 for the Paint tool and
// the eraser: a round brush (every province, or every border, under a
// circle round the cursor), and painting numbers with Add or Subtract.
//
// WHY: a brush must reach all it covers and nothing more, and adding must
// change each province's own value. The view's zoom is 1 pixel per map
// unit, so screen and map positions are the same numbers here.

using Avalonia.Headless.XUnit;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.EditingTools;
using Worldbuilder.Presentation.Rendering;
using Xunit;

namespace Worldbuilder.Presentation.Tests.EditingToolsTests;

public sealed class BrushAndNumberTests
{
    [AvaloniaFact]
    public void A_brush_at_the_middle_of_four_provinces_paints_all_four_and_the_point_only_one()
    {
        (MapView view, MapEditor editor) = Grid();
        CategoryChoice breton = new CategoryChoice("ch-b", "Breton", new MapColour(10, 20, 30));
        editor.Execute(new CreateAttributeCommand(AttributeDefinition.MakeCategory("at-c", "Culture", new[] { breton })));
        PaintTool paint = new PaintTool(view, editor) { AttributeId = "at-c", Value = AttributeValue.FromChoice("ch-b"), ValueChosen = true };

        paint.Pressed(new Position(190, 190), false);
        Assert.Single(paint.Marked);
        paint.Released(new Position(190, 190));

        paint.BrushPixels = 30;
        paint.Pressed(new Position(200, 200), false);
        Assert.Equal(4, paint.Marked.Count);
        paint.Released(new Position(200, 200));
        foreach (Province province in editor.Map.Provinces)
        {
            Assert.Equal(AttributeValue.FromChoice("ch-b"), editor.Attributes.ValueOf("at-c", province.Id));
        }
    }

    [AvaloniaFact]
    public void Painting_with_Add_and_Subtract_changes_each_province_by_the_number()
    {
        (MapView view, MapEditor editor) = Grid();
        editor.Execute(new CreateAttributeCommand(AttributeDefinition.MakeNumber("at-p", "Population",
            new NumberScale(0, 1000, new MapColour(0, 0, 0), new MapColour(255, 255, 255)))));
        string first = editor.Map.FindProvinceAt(new Position(150, 150))!;
        string second = editor.Map.FindProvinceAt(new Position(250, 150))!;
        editor.Execute(new SetAttributeValueCommand("at-p", new[] { first }, AttributeValue.FromNumber(1000)));
        PaintTool paint = new PaintTool(view, editor)
        {
            AttributeId = "at-p", Value = AttributeValue.FromNumber(250), ValueChosen = true, NumberMode = PaintNumberMode.Add,
        };

        paint.Pressed(new Position(150, 150), false);
        paint.Moved(new Position(250, 150), true);
        paint.Released(new Position(250, 150));
        Assert.Equal(1250, editor.Attributes.ValueOf("at-p", first)!.Number);
        Assert.Equal(250, editor.Attributes.ValueOf("at-p", second)!.Number);  // no value counts as 0
        Assert.Equal("Add to value", editor.History.NextUndoName);

        paint.NumberMode = PaintNumberMode.Subtract;
        paint.Pressed(new Position(150, 150), false);
        paint.Released(new Position(150, 150));
        Assert.Equal(1000, editor.Attributes.ValueOf("at-p", first)!.Number);
        editor.Undo();
        Assert.Equal(1250, editor.Attributes.ValueOf("at-p", first)!.Number);
    }

    [AvaloniaFact]
    public void The_eraser_brush_erases_every_border_in_its_circle_in_one_step()
    {
        (MapView view, MapEditor editor) = Grid();
        int steps = editor.History.UndoCount;
        EraserTool eraser = new EraserTool(view, editor) { Mode = EraserMode.Brush, BrushPixels = 20 };

        // Near the middle: the four inner borders meet at (200, 200).
        eraser.Pressed(new Position(205, 205), false);
        Assert.Equal(4, eraser.Marked.Count);
        eraser.Released(new Position(205, 205));
        Assert.Equal(1, editor.Map.ProvinceCount);
        Assert.Equal(steps + 1, editor.History.UndoCount);
    }

    [AvaloniaFact]
    public void A_small_eraser_brush_far_from_borders_erases_nothing()
    {
        (MapView view, MapEditor editor) = Grid();
        EraserTool eraser = new EraserTool(view, editor) { Mode = EraserMode.Brush, BrushPixels = 10 };
        eraser.Pressed(new Position(150, 150), false);
        eraser.Released(new Position(150, 150));
        Assert.Equal(4, editor.Map.ProvinceCount);
    }

    private static (MapView View, MapEditor Editor) Grid()
    {
        MapView view = new MapView();
        MapEditor editor = new MapEditor();
        view.ShowMap(editor.Map);
        editor.Changed += (sender, changes) => view.ApplyChanges(changes);
        editor.Execute(new DrawLineCommand(new[]
        {
            new Position(100, 100), new Position(300, 100), new Position(300, 300), new Position(100, 300), new Position(100, 100),
        }, 1));
        editor.Execute(new DrawLineCommand(new[] { new Position(200, 100), new Position(200, 300) }, 1));
        editor.Execute(new DrawLineCommand(new[] { new Position(100, 200), new Position(300, 200) }, 1));
        Assert.Equal(4, editor.Map.ProvinceCount);
        return (view, editor);
    }
}
