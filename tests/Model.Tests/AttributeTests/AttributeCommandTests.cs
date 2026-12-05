// AttributeCommandTests.cs
//
// WHAT: the step 7 commands through MapEditor (the one door for changes):
// creating, changing and deleting attributes, setting values for several
// provinces, renaming a province; each one undo step. Also: a province cut
// in two gives its values to the new piece, and values of provinces that
// no longer exist are not saved.

using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Tests.BorderGraphTests;
using Xunit;

namespace Worldbuilder.Model.Tests.AttributeTests;

public sealed class AttributeCommandTests
{
    private static readonly Position[] Square = Shapes.Line(0, 0, 100, 0, 100, 100, 0, 100, 0, 0);
    private static readonly Position[] Cut = Shapes.Line(50, -10, 50, 110);

    private static AttributeValue Breton
    {
        get { return AttributeValue.FromChoice("ch-breton"); }
    }

    // An editor with one square province and the "Culture" attribute.
    private static (MapEditor Editor, string ProvinceId) SquareWithCulture()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new DrawLineCommand(Square, Shapes.Snap));
        Assert.True(editor.Execute(new CreateAttributeCommand(AttributeBookTests.Culture())).WasDone);
        return (editor, editor.Map.Provinces[0].Id);
    }

    [Fact]
    public void Creating_an_attribute_is_one_undo_step_and_raises_notices()
    {
        MapEditor editor = new MapEditor();
        int attributeNotices = 0;
        int changeNotices = 0;
        editor.AttributesChanged += (sender, e) => attributeNotices++;
        editor.Changed += (sender, e) => changeNotices++;

        CommandResult result = editor.Execute(new CreateAttributeCommand(AttributeBookTests.Culture()));
        Assert.True(result.WasDone);
        Assert.Single(editor.Attributes.Attributes);
        Assert.Equal("Create attribute", editor.History.NextUndoName);
        Assert.Equal(1, attributeNotices);
        Assert.Equal(1, changeNotices);
        Assert.Equal(1, editor.ChangeCount);

        editor.Undo();
        Assert.Empty(editor.Attributes.Attributes);
        editor.Redo();
        Assert.Single(editor.Attributes.Attributes);
        Assert.Equal(3, attributeNotices);

        // The same ID twice is refused, and changes nothing.
        Assert.False(editor.Execute(new CreateAttributeCommand(AttributeBookTests.Culture())).WasDone);
        Assert.Equal(1, editor.History.UndoCount);
    }

    [Fact]
    public void Setting_a_value_for_several_provinces_is_one_undo_step()
    {
        (MapEditor editor, string first) = SquareWithCulture();
        editor.Execute(new DrawLineCommand(Shapes.Line(200, 0, 300, 0, 300, 100, 200, 100, 200, 0), Shapes.Snap));
        string second = editor.Map.Provinces[0].Id == first ? editor.Map.Provinces[1].Id : editor.Map.Provinces[0].Id;

        Assert.True(editor.Execute(new SetAttributeValueCommand("at-culture", new[] { first, second }, Breton)).WasDone);
        Assert.Equal(Breton, editor.Attributes.ValueOf("at-culture", first));
        Assert.Equal(Breton, editor.Attributes.ValueOf("at-culture", second));

        // The same value again: nothing changed, no step.
        int steps = editor.History.UndoCount;
        Assert.False(editor.Execute(new SetAttributeValueCommand("at-culture", new[] { first }, Breton)).WasDone);
        Assert.Equal(steps, editor.History.UndoCount);

        editor.Undo();
        Assert.Null(editor.Attributes.ValueOf("at-culture", first));
        Assert.Null(editor.Attributes.ValueOf("at-culture", second));
    }

    [Fact]
    public void Wrong_values_and_missing_provinces_are_refused()
    {
        (MapEditor editor, string province) = SquareWithCulture();
        CommandResult wrongKind = editor.Execute(new SetAttributeValueCommand("at-culture", new[] { province }, AttributeValue.FromNumber(3)));
        CommandResult missing = editor.Execute(new SetAttributeValueCommand("at-culture", new[] { "pv-nowhere" }, Breton));
        CommandResult noAttribute = editor.Execute(new SetAttributeValueCommand("at-nothing", new[] { province }, Breton));
        Assert.False(wrongKind.WasDone);
        Assert.False(missing.WasDone);
        Assert.False(noAttribute.WasDone);
        Assert.Null(editor.Attributes.ValueOf("at-culture", province));
    }

    [Fact]
    public void Changing_and_deleting_attributes_can_be_undone_with_their_values()
    {
        (MapEditor editor, string province) = SquareWithCulture();
        editor.Execute(new SetAttributeValueCommand("at-culture", new[] { province }, Breton));

        AttributeDefinition renamed = AttributeBookTests.Culture().WithName("Language");
        Assert.True(editor.Execute(new ChangeAttributeCommand(renamed)).WasDone);
        Assert.Equal("Language", editor.Attributes.Find("at-culture")!.Name);
        Assert.False(editor.Execute(new ChangeAttributeCommand(AttributeDefinition.MakeText("at-culture", "X"))).WasDone);

        Assert.True(editor.Execute(new DeleteAttributeCommand("at-culture")).WasDone);
        Assert.Empty(editor.Attributes.Attributes);
        editor.Undo();
        Assert.Equal("Language", editor.Attributes.Find("at-culture")!.Name);
        Assert.Equal(Breton, editor.Attributes.ValueOf("at-culture", province));
        editor.Undo();
        Assert.Equal("Culture", editor.Attributes.Find("at-culture")!.Name);
    }

    [Fact]
    public void Renaming_a_province_is_an_undoable_map_command()
    {
        (MapEditor editor, string province) = SquareWithCulture();
        Assert.True(editor.Execute(new RenameProvinceCommand(province, "  Westmarch ")).WasDone);
        Assert.Equal("Westmarch", editor.Map.GetProvince(province).Name);
        Assert.False(editor.Execute(new RenameProvinceCommand(province, "Westmarch")).WasDone);
        Assert.False(editor.Execute(new RenameProvinceCommand("pv-nowhere", "X")).WasDone);
        editor.Undo();
        Assert.Equal("", editor.Map.GetProvince(province).Name);
    }

    [Fact]
    public void A_cut_province_gives_its_values_to_the_new_piece_and_undo_takes_them_back()
    {
        (MapEditor editor, string province) = SquareWithCulture();
        editor.Execute(new SetAttributeValueCommand("at-culture", new[] { province }, Breton));
        int notices = 0;
        editor.AttributesChanged += (sender, e) => notices++;

        Assert.True(editor.Execute(new DrawLineCommand(Cut, Shapes.Snap)).WasDone);
        Assert.Equal(2, editor.Map.ProvinceCount);
        foreach (Province piece in editor.Map.Provinces)
        {
            Assert.Equal(Breton, editor.Attributes.ValueOf("at-culture", piece.Id));
        }

        Assert.Equal(1, notices);
        string newPiece = editor.Map.Provinces[0].Id == province ? editor.Map.Provinces[1].Id : editor.Map.Provinces[0].Id;
        editor.Undo();
        Assert.Null(editor.Attributes.ValueOf("at-culture", newPiece));
        Assert.Equal(Breton, editor.Attributes.ValueOf("at-culture", province));
        editor.Redo();
        Assert.Equal(Breton, editor.Attributes.ValueOf("at-culture", newPiece));
    }

    [Fact]
    public void During_undo_listeners_see_shapes_and_values_that_belong_together()
    {
        (MapEditor editor, string province) = SquareWithCulture();
        editor.Execute(new SetAttributeValueCommand("at-culture", new[] { province }, Breton));
        editor.Execute(new DrawLineCommand(Cut, Shapes.Snap));
        bool checkedOnce = false;
        editor.Changed += (sender, changes) =>
        {
            // Every value in the book belongs to a province that exists now.
            foreach (string id in editor.Attributes.ValuesOf("at-culture").Keys)
            {
                Assert.True(editor.Map.HasProvince(id));
            }

            checkedOnce = true;
        };
        editor.Undo();
        Assert.True(checkedOnce);
    }

    [Fact]
    public void A_scale_too_wide_for_arithmetic_is_refused()
    {
        Assert.False(NumberScale.IsValid(-1e308, 1e308));
        Assert.True(NumberScale.IsValid(-1e300, 1e300));
    }

    [Fact]
    public void A_province_drawn_in_empty_space_gets_no_values()
    {
        (MapEditor editor, string province) = SquareWithCulture();
        editor.Execute(new SetAttributeValueCommand("at-culture", new[] { province }, Breton));
        editor.Execute(new DrawLineCommand(Shapes.Line(200, 0, 300, 0, 300, 100, 200, 100, 200, 0), Shapes.Snap));
        foreach (Province other in editor.Map.Provinces)
        {
            if (other.Id != province)
            {
                Assert.Null(editor.Attributes.ValueOf("at-culture", other.Id));
            }
        }
    }

    [Fact]
    public void Values_of_merged_away_provinces_are_not_saved_but_come_back_on_undo()
    {
        (MapEditor editor, string province) = SquareWithCulture();
        editor.Execute(new DrawLineCommand(Cut, Shapes.Snap));
        List<string> ids = new List<string>();
        foreach (Province piece in editor.Map.Provinces)
        {
            ids.Add(piece.Id);
        }

        editor.Execute(new SetAttributeValueCommand("at-culture", new[] { ids[1] }, Breton));
        Assert.True(editor.Execute(new MergeProvincesCommand(ids[0], new[] { ids[1] })).WasDone);
        Assert.Empty(editor.ToDocument().Attributes.ValuesOf("at-culture"));
        Assert.Null(editor.ToDocument().Attributes.ValueOf("at-culture", ids[0]));

        editor.Undo();
        Assert.Equal(Breton, editor.ToDocument().Attributes.ValueOf("at-culture", ids[1]));
    }

    [Fact]
    public void Attributes_survive_a_trip_through_a_document()
    {
        (MapEditor editor, string province) = SquareWithCulture();
        editor.Execute(new SetAttributeValueCommand("at-culture", new[] { province }, Breton));
        MapEditor reopened = new MapEditor(editor.ToDocument());
        Assert.Equal(Breton, reopened.Attributes.ValueOf("at-culture", province));
        Assert.False(reopened.History.CanUndo);
    }
}
