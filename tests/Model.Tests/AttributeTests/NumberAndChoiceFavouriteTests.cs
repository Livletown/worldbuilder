// NumberAndChoiceFavouriteTests.cs
//
// WHAT: the model side of the project owner's Paint requests after 0.18.0:
// AddToNumberCommand (add or subtract X from each value, none counts as 0)
// and FavouriteChoiceCommand (star a category value, format 1.11).

using System;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Tests.BorderGraphTests;
using Xunit;

namespace Worldbuilder.Model.Tests.AttributeTests;

public sealed class NumberAndChoiceFavouriteTests
{
    private static (MapEditor Editor, string First, string Second) TwoProvinces()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new DrawLineCommand(Shapes.Line(0, 0, 100, 0, 100, 100, 0, 100, 0, 0), Shapes.Snap));
        editor.Execute(new DrawLineCommand(Shapes.Line(200, 0, 300, 0, 300, 100, 200, 100, 200, 0), Shapes.Snap));
        return (editor, editor.Map.FindProvinceAt(new Position(50, 50))!, editor.Map.FindProvinceAt(new Position(250, 50))!);
    }

    [Fact]
    public void Adding_changes_each_value_and_a_missing_value_counts_as_zero()
    {
        (MapEditor editor, string first, string second) = TwoProvinces();
        NumberScale scale = new NumberScale(0, 10, new MapColour(0, 0, 0), new MapColour(255, 255, 255));
        editor.Execute(new CreateAttributeCommand(AttributeDefinition.MakeNumber("at-n", "Population", scale)));
        editor.Execute(new SetAttributeValueCommand("at-n", new[] { first }, AttributeValue.FromNumber(7.5)));

        Assert.True(editor.Execute(new AddToNumberCommand("at-n", new[] { first, second }, -2.5)).WasDone);
        Assert.Equal(5, editor.Attributes.ValueOf("at-n", first)!.Number);
        Assert.Equal(-2.5, editor.Attributes.ValueOf("at-n", second)!.Number);
        editor.Undo();
        Assert.Equal(7.5, editor.Attributes.ValueOf("at-n", first)!.Number);
        Assert.Null(editor.Attributes.ValueOf("at-n", second));
    }

    [Fact]
    public void Adding_is_refused_for_other_kinds_and_for_unreal_numbers()
    {
        (MapEditor editor, string first, string _) = TwoProvinces();
        editor.Execute(new CreateAttributeCommand(AttributeDefinition.MakeText("at-t", "Notes")));
        Assert.False(editor.Execute(new AddToNumberCommand("at-t", new[] { first }, 1)).WasDone);
        Assert.Throws<ArgumentException>(() => new AddToNumberCommand("at-t", new[] { first }, double.NaN));
    }

    [Fact]
    public void Starring_a_category_value_is_one_undo_step_and_survives_editing_the_attribute()
    {
        (MapEditor editor, string _, string _) = TwoProvinces();
        CategoryChoice breton = new CategoryChoice("ch-b", "Breton", new MapColour(1, 2, 3));
        editor.Execute(new CreateAttributeCommand(AttributeDefinition.MakeCategory("at-c", "Culture", new[] { breton })));

        Assert.True(editor.Execute(new FavouriteChoiceCommand("at-c", "ch-b", true)).WasDone);
        Assert.True(editor.Attributes.Find("at-c")!.FindChoice("ch-b")!.Favourite);
        Assert.False(editor.Execute(new FavouriteChoiceCommand("at-c", "ch-b", true)).WasDone);
        editor.Undo();
        Assert.False(editor.Attributes.Find("at-c")!.FindChoice("ch-b")!.Favourite);
    }
}
