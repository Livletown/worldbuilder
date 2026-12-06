// OverlapAndTagTests.cs
//
// WHAT: format 1.10 in the model (the project owner's requests after
// 0.18.0): overlapping group families (a group in several larger groups:
// its provinces belong to each, stripes, legend counts) and tags with
// hiding (HideByTagCommand, one undo step).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Tests.BorderGraphTests;
using Xunit;

namespace Worldbuilder.Model.Tests.AttributeTests;

public sealed class OverlapAndTagTests
{
    private static readonly MapColour Red = new MapColour(200, 0, 0);
    private static readonly MapColour Blue = new MapColour(0, 0, 200);
    private static readonly MapColour Green = new MapColour(0, 150, 0);

    // Léon lies in Brittany (main) and in Armorica (other); Rennes only in Brittany.
    private static AttributeDefinition Overlapping()
    {
        return AttributeDefinition.MakeGroups("at-geo", "Geography",
            new[] { new GroupLevel("lv-area", "Area"), new GroupLevel("lv-region", "Region") },
            new[]
            {
                new ProvinceGroup("gr-leon", "Léon", Red, "lv-area", "gr-brittany", otherParentIds: new[] { "gr-armorica" }),
                new ProvinceGroup("gr-rennes", "Rennes", Red, "lv-area", "gr-brittany"),
                new ProvinceGroup("gr-brittany", "Brittany", Blue, "lv-region", null, tags: new[] { "west" }),
                new ProvinceGroup("gr-armorica", "Armorica", Green, "lv-region", null, tags: new[] { "old", "west" }),
            },
            overlapping: true);
    }

    [Fact]
    public void A_group_in_two_larger_groups_reaches_both_the_main_one_first()
    {
        AttributeDefinition family = Overlapping();
        List<ProvinceGroup> regions = family.GroupsAtLevel("gr-leon", "lv-region");
        Assert.Equal(new[] { "gr-brittany", "gr-armorica" }, regions.ConvertAll(group => group.Id));
        Assert.Equal("gr-brittany", family.GroupAtLevel("gr-leon", "lv-region")!.Id);
        Assert.Single(family.GroupsAtLevel("gr-rennes", "lv-region"));

        List<MapColour>? stripes = AttributeColours.StripesOf(family, AttributeValue.FromGroup("gr-leon"), "lv-region");
        Assert.Equal(new[] { Blue, Green }, stripes);
        Assert.Null(AttributeColours.StripesOf(family, AttributeValue.FromGroup("gr-rennes"), "lv-region"));
    }

    [Fact]
    public void Other_parents_are_refused_without_the_switch_and_on_a_wrong_level()
    {
        GroupLevel[] levels = { new GroupLevel("lv-area", "Area"), new GroupLevel("lv-region", "Region") };
        ProvinceGroup region = new ProvinceGroup("gr-r", "R", Blue, "lv-region", null);
        ProvinceGroup region2 = new ProvinceGroup("gr-r2", "R2", Blue, "lv-region", null);
        ProvinceGroup area = new ProvinceGroup("gr-a", "A", Red, "lv-area", "gr-r", otherParentIds: new[] { "gr-r2" });
        Assert.Throws<ArgumentException>(() => AttributeDefinition.MakeGroups("at", "G", levels, new[] { region, region2, area }));
        Assert.NotNull(AttributeDefinition.MakeGroups("at", "G", levels, new[] { region, region2, area }, overlapping: true));

        ProvinceGroup wrong = new ProvinceGroup("gr-b", "B", Red, "lv-area", "gr-r", otherParentIds: new[] { "gr-a" });
        Assert.Throws<ArgumentException>(() => AttributeDefinition.MakeGroups("at", "G", levels, new[] { region, area, wrong }, overlapping: true));
        ProvinceGroup twice = new ProvinceGroup("gr-c", "C", Red, "lv-area", "gr-r", otherParentIds: new[] { "gr-r" });
        Assert.Throws<ArgumentException>(() => AttributeDefinition.MakeGroups("at", "G", levels, new[] { region, twice }, overlapping: true));
    }

    [Fact]
    public void Provinces_of_a_shared_group_belong_to_each_larger_group_and_count_in_each_legend_line()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new DrawLineCommand(Shapes.Line(0, 0, 100, 0, 100, 100, 0, 100, 0, 0), Shapes.Snap));
        string province = editor.Map.Provinces[0].Id;
        editor.Execute(new CreateAttributeCommand(Overlapping()));
        editor.Execute(new SetAttributeValueCommand("at-geo", new[] { province }, AttributeValue.FromGroup("gr-leon")));

        Assert.Equal(new[] { province }, editor.Attributes.ProvincesInGroup("at-geo", "gr-brittany"));
        Assert.Equal(new[] { province }, editor.Attributes.ProvincesInGroup("at-geo", "gr-armorica"));
        MapLegend legend = MapLegend.For(editor.Attributes, "at-geo", "lv-region", new[] { province });
        Assert.All(legend.Entries, entry => Assert.Equal(1, entry.ProvinceCount));
    }

    [Fact]
    public void Moving_a_group_under_one_of_its_other_parents_keeps_it_named_once()
    {
        ProvinceGroup leon = Overlapping().FindGroup("gr-leon")!;
        ProvinceGroup moved = leon.WithParent("gr-armorica");
        Assert.Equal("gr-armorica", moved.ParentId);
        Assert.Empty(moved.OtherParentIds);
        Assert.Empty(leon.WithParent(null).OtherParentIds);
    }

    [Fact]
    public void Hiding_a_tag_hides_every_tagged_group_and_attribute_in_one_undo_step()
    {
        MapEditor editor = new MapEditor();
        editor.Execute(new CreateAttributeCommand(Overlapping()));
        editor.Execute(new CreateAttributeCommand(AttributeDefinition.MakeText("at-notes", "Notes").WithLabels(new[] { "Old" }, false)));
        Assert.Equal(new List<string> { "old", "west" }, editor.Attributes.AllTags());

        Assert.True(editor.Execute(new HideByTagCommand("OLD", true)).WasDone);
        Assert.True(editor.Attributes.Find("at-notes")!.Hidden);
        Assert.True(editor.Attributes.Find("at-geo")!.FindGroup("gr-armorica")!.Hidden);
        Assert.False(editor.Attributes.Find("at-geo")!.FindGroup("gr-brittany")!.Hidden);
        Assert.False(editor.Execute(new HideByTagCommand("old", true)).WasDone);  // already hidden

        editor.Undo();
        Assert.False(editor.Attributes.Find("at-notes")!.Hidden);
    }

    [Fact]
    public void Tags_are_cleaned_and_survive_a_rename()
    {
        Assert.Equal(new[] { "Draft", "coast" }, TagList.Clean(new[] { " Draft", "draft", "", "coast" }));
        Assert.Equal(new[] { "a", "b" }, TagList.FromText("a, b,,"));
        AttributeDefinition notes = AttributeDefinition.MakeText("at-n", "Notes").WithLabels(new[] { "x" }, true);
        AttributeDefinition renamed = notes.WithName("Remarks");
        Assert.Equal(new[] { "x" }, renamed.Tags);
        Assert.True(renamed.Hidden);
        Assert.False(renamed.SameAs(notes.WithLabels(new[] { "x" }, false).WithName("Remarks")));
    }
}
