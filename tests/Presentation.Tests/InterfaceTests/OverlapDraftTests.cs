// OverlapDraftTests.cs
//
// WHAT: the attribute window's drafts with format 1.11 (found by the
// review of the project owner's requests after 0.18.0): tags, hidden,
// starred values and "Also in" survive a trip through the draft; unticking
// "groups may overlap" drops the other larger groups; a group whose main
// larger group is removed keeps its other one as main; a tag carried only
// by groups keeps their family in the Tag filter; moving an image is redone.

using System.Collections.Generic;
using Avalonia.Headless.XUnit;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Interface;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class OverlapDraftTests
{
    private static readonly MapColour Red = new MapColour(200, 0, 0);
    private static readonly MapColour Blue = new MapColour(0, 0, 200);

    // Léon lies in Brittany (main) and in Armorica (other).
    private static AttributeDefinition Overlapping()
    {
        return AttributeDefinition.MakeGroups("at-geo", "Geography",
            new[] { new GroupLevel("lv-area", "Area"), new GroupLevel("lv-region", "Region") },
            new[]
            {
                new ProvinceGroup("gr-leon", "Léon", Red, "lv-area", "gr-brittany", favourite: true,
                    otherParentIds: new[] { "gr-armorica" }, tags: new[] { "coast" }, hidden: true),
                new ProvinceGroup("gr-brittany", "Brittany", Blue, "lv-region", null),
                new ProvinceGroup("gr-armorica", "Armorica", Blue, "lv-region", null),
            },
            overlapping: true).WithLabels(new[] { "west" }, true);
    }

    [AvaloniaFact]
    public void A_family_goes_through_the_draft_unchanged()
    {
        AttributeDefinition family = Overlapping();
        AttributeDefinition again = AttributeDraft.From(family).Build(family);
        Assert.True(again.GroupsMayOverlap);
        Assert.True(again.Hidden);
        Assert.Equal(new[] { "west" }, again.Tags);
        ProvinceGroup leon = again.FindGroup("gr-leon")!;
        Assert.True(leon.SameAs(family.FindGroup("gr-leon")!));
    }

    [AvaloniaFact]
    public void Unticking_overlap_drops_the_other_larger_groups()
    {
        AttributeDefinition family = Overlapping();
        AttributeDraft draft = AttributeDraft.From(family);
        draft.GroupsMayOverlap = false;
        AttributeDefinition again = draft.Build(family);
        Assert.False(again.GroupsMayOverlap);
        Assert.Empty(again.FindGroup("gr-leon")!.OtherParentIds);
        Assert.Equal("gr-brittany", again.FindGroup("gr-leon")!.ParentId);
    }

    [AvaloniaFact]
    public void Removing_the_main_larger_group_makes_the_other_one_main()
    {
        AttributeDefinition family = Overlapping();
        AttributeDraft draft = AttributeDraft.From(family);
        draft.Groups.RemoveAll(group => group.Id == "gr-brittany");
        ProvinceGroup leon = draft.Build(family).FindGroup("gr-leon")!;
        Assert.Equal("gr-armorica", leon.ParentId);
        Assert.Empty(leon.OtherParentIds);
    }

    [AvaloniaFact]
    public void A_tag_carried_only_by_groups_keeps_their_family_in_the_filter()
    {
        AttributeBook book = AttributeBook.Empty.WithNewAttribute(Overlapping());
        List<MapModeEntry> coast = MapModeList.Build(book, true, "coast");
        Assert.Equal(3, coast.Count);  // "Provinces", then the family's two levels
        Assert.Single(MapModeList.Build(book, true, "mountains"));
    }

    [AvaloniaFact]
    public void Moving_an_image_is_undone_and_redone()
    {
        MapEditor editor = new MapEditor();
        BackgroundImage first = new BackgroundImage("old map.png", new BoundingBox(0, 0, 100, 100));
        BackgroundImage moved = new BackgroundImage("old map.png", new BoundingBox(50, 0, 150, 100));
        editor.SetBackground(first, "Add image");
        editor.SetBackground(moved, "Move image");
        Assert.Equal("Move image", editor.Undo());
        Assert.Equal(first.Area, editor.Background!.Area);
        Assert.Equal("Move image", editor.Redo());
        Assert.Equal(moved.Area, editor.Background!.Area);
    }
}
