// GroupFavouriteTests.cs
//
// WHAT: favourites and "last used" of groups (0.18.0, format 1.9): starring
// a group is one undoable command; putting provinces in a group makes it
// the most recently used, in the same undo step; and editing a group
// elsewhere (a new parent) keeps its star and counter.

using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Tests.BorderGraphTests;
using Xunit;

namespace Worldbuilder.Model.Tests.AttributeTests;

public sealed class GroupFavouriteTests
{
    // An editor with two square provinces and the Geography family of GroupFamilyTests.
    private static (MapEditor Editor, List<string> Ids) TwoProvinces()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new DrawLineCommand(Shapes.Line(0, 0, 100, 0, 100, 100, 0, 100, 0, 0), Shapes.Snap));
        editor.Execute(new DrawLineCommand(Shapes.Line(200, 0, 300, 0, 300, 100, 200, 100, 200, 0), Shapes.Snap));
        Assert.True(editor.Execute(new CreateAttributeCommand(GroupFamilyTests.Geography())).WasDone);
        List<string> ids = new List<string>
        {
            editor.Map.FindProvinceAt(new Position(50, 50))!,
            editor.Map.FindProvinceAt(new Position(250, 50))!,
        };
        return (editor, ids);
    }

    private static ProvinceGroup Group(MapEditor editor, string groupId)
    {
        return editor.Attributes.Find("at-geo")!.FindGroup(groupId)!;
    }

    [Fact]
    public void Starring_a_group_is_one_undo_step()
    {
        (MapEditor editor, _) = TwoProvinces();
        Assert.False(Group(editor, "gr-leon").Favourite);

        CommandResult result = editor.Execute(new FavouriteGroupCommand("at-geo", "gr-leon", true));
        Assert.True(result.WasDone);
        Assert.Equal("Add to favourites", result.CommandName);
        Assert.True(Group(editor, "gr-leon").Favourite);
        Assert.False(Group(editor, "gr-brittany").Favourite);

        editor.Undo();
        Assert.False(Group(editor, "gr-leon").Favourite);
    }

    [Fact]
    public void Starring_twice_or_a_missing_group_is_refused()
    {
        (MapEditor editor, _) = TwoProvinces();
        Assert.False(editor.Execute(new FavouriteGroupCommand("at-geo", "gr-leon", false)).WasDone);
        Assert.False(editor.Execute(new FavouriteGroupCommand("at-geo", "gr-nowhere", true)).WasDone);
        Assert.False(editor.Execute(new FavouriteGroupCommand("at-nothing", "gr-leon", true)).WasDone);
    }

    [Fact]
    public void Placing_provinces_makes_the_group_the_last_used_in_the_same_undo_step()
    {
        (MapEditor editor, List<string> ids) = TwoProvinces();
        Assert.Equal(0, Group(editor, "gr-leon").LastUsed);

        editor.Execute(new PlaceInGroupCommand("at-geo", new[] { ids[0] }, "lv-area", "gr-leon"));
        Assert.Equal(1, Group(editor, "gr-leon").LastUsed);
        editor.Execute(new PlaceInGroupCommand("at-geo", new[] { ids[1] }, "lv-region", "gr-brittany"));
        Assert.Equal(2, Group(editor, "gr-brittany").LastUsed);
        editor.Execute(new PlaceInGroupCommand("at-geo", new[] { ids[1] }, "lv-area", "gr-leon"));
        Assert.Equal(3, Group(editor, "gr-leon").LastUsed);

        // One undo takes back both the placing and the counter.
        editor.Undo();
        Assert.Equal(1, Group(editor, "gr-leon").LastUsed);
        Assert.Equal("gr-brittany", editor.Attributes.ValueOf("at-geo", ids[1])?.ChoiceId);
    }

    [Fact]
    public void Placing_provinces_already_in_the_group_is_not_a_use()
    {
        (MapEditor editor, List<string> ids) = TwoProvinces();
        editor.Execute(new PlaceInGroupCommand("at-geo", new[] { ids[0] }, "lv-area", "gr-leon"));
        editor.Execute(new PlaceInGroupCommand("at-geo", new[] { ids[0] }, "lv-area", "gr-leon"));
        Assert.Equal(1, Group(editor, "gr-leon").LastUsed);
    }

    [Fact]
    public void The_counter_never_overflows()
    {
        AttributeDefinition family = AttributeDefinition.MakeGroups("at-x", "X", new[] { new GroupLevel("lv-1", "Area") },
            new[] { new ProvinceGroup("gr-1", "A", new MapColour(1, 2, 3), "lv-1", null, null, false, int.MaxValue) });
        Assert.Equal(int.MaxValue, family.NextLastUsed());
    }

    [Fact]
    public void Taking_provinces_out_of_a_level_uses_no_group()
    {
        (MapEditor editor, List<string> ids) = TwoProvinces();
        editor.Execute(new PlaceInGroupCommand("at-geo", new[] { ids[0] }, "lv-area", "gr-leon"));
        editor.Execute(new PlaceInGroupCommand("at-geo", new[] { ids[0] }, "lv-area", null));
        Assert.Equal(1, Group(editor, "gr-leon").LastUsed);
        Assert.Equal(0, Group(editor, "gr-brittany").LastUsed);
    }

    [Fact]
    public void A_copy_with_a_new_parent_keeps_the_star_and_the_counter()
    {
        ProvinceGroup group = new ProvinceGroup("gr-1", "Léon", new MapColour(1, 2, 3), "lv-area", null, null, true, 5);
        ProvinceGroup moved = group.WithParent("gr-2");
        Assert.True(moved.Favourite);
        Assert.Equal(5, moved.LastUsed);
        Assert.False(group.SameAs(group.WithFavourite(false)));
        Assert.False(group.SameAs(group.WithLastUsed(6)));
        Assert.Equal(0, new ProvinceGroup("gr-3", "x", new MapColour(1, 2, 3), "lv-area", null, null, false, -4).LastUsed);
    }
}
