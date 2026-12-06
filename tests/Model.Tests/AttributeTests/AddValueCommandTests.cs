// AddValueCommandTests.cs
//
// WHAT: tests of AddChoiceCommand and AddGroupCommand (AddValueCommands.cs):
// each adds one value as one undo step, keeps every province's value, and
// refuses what would break the family's rules instead of throwing.
//
// WHY: the Paint row's "New value..." relies on them (after 0.23.0).

using System;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Tests.BorderGraphTests;
using Xunit;

namespace Worldbuilder.Model.Tests.AttributeTests;

public sealed class AddValueCommandTests
{
    private static readonly MapColour Blue = new MapColour(58, 123, 213);

    private static (MapEditor Editor, string Province) OneProvince()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new DrawLineCommand(Shapes.Line(0, 0, 100, 0, 100, 100, 0, 100, 0, 0), Shapes.Snap));
        return (editor, editor.Map.FindProvinceAt(new Position(50, 50))!);
    }

    // A family with two levels: areas inside regions, one region "Brittany".
    private static AttributeDefinition Geography()
    {
        return AttributeDefinition.MakeGroups("at-geo", "Geography",
            new[] { new GroupLevel("lv-area", "Area"), new GroupLevel("lv-region", "Region") },
            new[] { new ProvinceGroup("gr-brittany", "Brittany", Blue, "lv-region", null) });
    }

    [Fact]
    public void A_new_choice_is_added_at_the_end_and_undo_takes_it_away()
    {
        (MapEditor editor, string province) = OneProvince();
        CategoryChoice norman = new CategoryChoice("ch-norman", "Norman", Blue);
        editor.Execute(new CreateAttributeCommand(AttributeDefinition.MakeCategory("at-c", "Culture", new[] { norman })));
        editor.Execute(new SetAttributeValueCommand("at-c", new[] { province }, AttributeValue.FromChoice("ch-norman")));

        CommandResult result = editor.Execute(new AddChoiceCommand("at-c", new CategoryChoice("ch-breton", "Breton", Blue, favourite: true)));
        Assert.True(result.WasDone, result.RefusalReason);
        Assert.Equal("New value", editor.History.NextUndoName);
        AttributeDefinition culture = editor.Attributes.Find("at-c")!;
        Assert.Equal(2, culture.Choices.Count);
        Assert.Equal("Breton", culture.Choices[1].Name);
        Assert.True(culture.Choices[1].Favourite);
        Assert.Equal("ch-norman", editor.Attributes.ValueOf("at-c", province)!.ChoiceId);

        editor.Undo();
        Assert.Single(editor.Attributes.Find("at-c")!.Choices);
    }

    [Fact]
    public void A_choice_is_refused_for_another_kind_or_a_used_ID()
    {
        (MapEditor editor, string _) = OneProvince();
        editor.Execute(new CreateAttributeCommand(AttributeDefinition.MakeText("at-t", "Notes")));
        editor.Execute(new CreateAttributeCommand(AttributeDefinition.MakeCategory("at-c", "Culture", new[] { new CategoryChoice("ch-1", "One", Blue) })));
        Assert.False(editor.Execute(new AddChoiceCommand("at-t", new CategoryChoice("ch-2", "Two", Blue))).WasDone);
        Assert.False(editor.Execute(new AddChoiceCommand("at-c", new CategoryChoice("ch-1", "Again", Blue))).WasDone);
        Assert.False(editor.Execute(new AddChoiceCommand("at-gone", new CategoryChoice("ch-3", "Three", Blue))).WasDone);
    }

    [Fact]
    public void A_new_group_may_lie_in_a_group_of_the_level_just_above()
    {
        (MapEditor editor, string _) = OneProvince();
        editor.Execute(new CreateAttributeCommand(Geography()));

        ProvinceGroup leon = new ProvinceGroup("gr-leon", "Léon", Blue, "lv-area", "gr-brittany");
        CommandResult result = editor.Execute(new AddGroupCommand("at-geo", leon));
        Assert.True(result.WasDone, result.RefusalReason);
        Assert.Equal("New group", editor.History.NextUndoName);
        Assert.Equal("gr-brittany", editor.Attributes.Find("at-geo")!.FindGroup("gr-leon")!.ParentId);

        // A region with no larger group: the top level has none above it.
        Assert.True(editor.Execute(new AddGroupCommand("at-geo", new ProvinceGroup("gr-normandy", "Normandy", Blue, "lv-region", null))).WasDone);
        editor.Undo();
        editor.Undo();
        Assert.Single(editor.Attributes.Find("at-geo")!.Groups);
    }

    [Fact]
    public void A_group_is_refused_when_its_larger_group_or_level_is_wrong()
    {
        (MapEditor editor, string _) = OneProvince();
        editor.Execute(new CreateAttributeCommand(Geography()));
        editor.Execute(new AddGroupCommand("at-geo", new ProvinceGroup("gr-leon", "Léon", Blue, "lv-area", null)));

        // Larger group on the same level, a missing larger group, a missing level, a used ID.
        Assert.False(editor.Execute(new AddGroupCommand("at-geo", new ProvinceGroup("gr-a", "A", Blue, "lv-area", "gr-leon"))).WasDone);
        Assert.False(editor.Execute(new AddGroupCommand("at-geo", new ProvinceGroup("gr-b", "B", Blue, "lv-area", "gr-gone"))).WasDone);
        Assert.False(editor.Execute(new AddGroupCommand("at-geo", new ProvinceGroup("gr-c", "C", Blue, "lv-gone", null))).WasDone);
        Assert.False(editor.Execute(new AddGroupCommand("at-geo", new ProvinceGroup("gr-leon", "Again", Blue, "lv-area", null))).WasDone);
        // A region inside a region: there is no level above the top one.
        Assert.False(editor.Execute(new AddGroupCommand("at-geo", new ProvinceGroup("gr-d", "D", Blue, "lv-region", "gr-brittany"))).WasDone);
        Assert.Equal(2, editor.Attributes.Find("at-geo")!.Groups.Count);
    }

    [Fact]
    public void A_group_with_dated_moves_or_several_parents_cannot_be_given()
    {
        ProvinceGroup twoParents = new ProvinceGroup("gr-x", "X", Blue, "lv-area", "gr-brittany", otherParentIds: new[] { "gr-other" });
        Assert.Throws<ArgumentException>(() => new AddGroupCommand("at-geo", twoParents));
    }
}
