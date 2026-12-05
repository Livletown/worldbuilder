// GroupFamilyTests.cs
//
// WHAT: group families (step 7 part B): the nesting rules checked when a
// family is built, "which group of this level is a province in?", the
// map colours per level, and the command that places provinces in groups
// (rules 1 to 3 of PlaceInGroupCommand.cs), with undo.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Tests.BorderGraphTests;
using Xunit;

namespace Worldbuilder.Model.Tests.AttributeTests;

public sealed class GroupFamilyTests
{
    private static readonly MapColour Red = new MapColour(200, 0, 0);
    private static readonly MapColour Blue = new MapColour(0, 0, 200);
    private static readonly MapColour Green = new MapColour(0, 200, 0);

    // Family "Geography": Area < Region < Empire, with the area Léon in the region Brittany.
    internal static AttributeDefinition Geography()
    {
        return AttributeDefinition.MakeGroups("at-geo", "Geography",
            new[] { new GroupLevel("lv-area", "Area"), new GroupLevel("lv-region", "Region"), new GroupLevel("lv-empire", "Empire") },
            new[]
            {
                new ProvinceGroup("gr-leon", "Léon", Red, "lv-area", "gr-brittany"),
                new ProvinceGroup("gr-brittany", "Brittany", Blue, "lv-region", null),
            });
    }

    // An editor with three square provinces side by side and the Geography family.
    private static (MapEditor Editor, List<string> Ids) ThreeProvinces()
    {
        MapEditor editor = new MapEditor();
        for (int i = 0; i < 3; i++)
        {
            int x = i * 200;
            editor.Execute(new DrawLineCommand(Shapes.Line(x, 0, x + 100, 0, x + 100, 100, x, 100, x, 0), Shapes.Snap));
        }

        Assert.True(editor.Execute(new CreateAttributeCommand(Geography())).WasDone);
        List<string> ids = new List<string>();
        for (int i = 0; i < 3; i++)
        {
            ids.Add(editor.Map.FindProvinceAt(new Position(i * 200 + 50, 50))!);
        }

        return (editor, ids);
    }

    [Fact]
    public void A_group_reaches_its_larger_groups_through_its_parents()
    {
        AttributeDefinition geography = Geography();
        Assert.Equal("gr-leon", geography.GroupAtLevel("gr-leon", "lv-area")!.Id);
        Assert.Equal("gr-brittany", geography.GroupAtLevel("gr-leon", "lv-region")!.Id);
        Assert.Null(geography.GroupAtLevel("gr-leon", "lv-empire"));
        Assert.Null(geography.GroupAtLevel("gr-brittany", "lv-area"));
        Assert.Null(geography.GroupAtLevel("gr-missing", "lv-area"));
        Assert.Equal(1, geography.LevelIndex("lv-region"));
        Assert.Equal(-1, geography.LevelIndex("lv-nothing"));
    }

    [Fact]
    public void Each_level_shows_the_colour_of_the_group_on_that_level()
    {
        AttributeDefinition geography = Geography();
        AttributeValue inLeon = AttributeValue.FromGroup("gr-leon");
        Assert.Equal(Red, AttributeColours.ColourOf(geography, inLeon, "lv-area"));
        Assert.Equal(Blue, AttributeColours.ColourOf(geography, inLeon, "lv-region"));
        Assert.Null(AttributeColours.ColourOf(geography, inLeon, "lv-empire"));
        Assert.Equal("Brittany", AttributeColours.Describe(geography, inLeon, "lv-region"));
        Assert.Equal("(none)", AttributeColours.Describe(geography, inLeon, "lv-empire"));
        Assert.Equal("Léon", AttributeColours.Describe(geography, inLeon));
        Assert.False(AttributeValue.FromGroup("gr-missing").Fits(geography));
        Assert.False(AttributeValue.FromChoice("gr-leon").Fits(geography));
    }

    [Fact]
    public void Families_that_break_the_nesting_rules_cannot_be_built()
    {
        GroupLevel area = new GroupLevel("lv-area", "Area");
        GroupLevel region = new GroupLevel("lv-region", "Region");
        GroupLevel empire = new GroupLevel("lv-empire", "Empire");
        ProvinceGroup france = new ProvinceGroup("gr-france", "France", Green, "lv-empire", null);

        // No level at all.
        Assert.Throws<ArgumentException>(() => AttributeDefinition.MakeGroups("at-g", "G", new GroupLevel[0], new ProvinceGroup[0]));

        // Two levels with one ID; two groups with one ID; a group on a missing level.
        Assert.Throws<ArgumentException>(() => AttributeDefinition.MakeGroups("at-g", "G", new[] { area, new GroupLevel("lv-area", "Other") }, new ProvinceGroup[0]));
        Assert.Throws<ArgumentException>(() => AttributeDefinition.MakeGroups("at-g", "G", new[] { empire }, new[] { france, france }));
        Assert.Throws<ArgumentException>(() => AttributeDefinition.MakeGroups("at-g", "G", new[] { area }, new[] { france }));

        // A parent two levels up, a parent on the same level, a missing parent.
        ProvinceGroup skipping = new ProvinceGroup("gr-leon", "Léon", Red, "lv-area", "gr-france");
        Assert.Throws<ArgumentException>(() => AttributeDefinition.MakeGroups("at-g", "G", new[] { area, region, empire }, new[] { france, skipping }));
        ProvinceGroup sameLevel = new ProvinceGroup("gr-x", "X", Red, "lv-empire", "gr-france");
        Assert.Throws<ArgumentException>(() => AttributeDefinition.MakeGroups("at-g", "G", new[] { empire }, new[] { france, sameLevel }));
        ProvinceGroup orphan = new ProvinceGroup("gr-y", "Y", Red, "lv-area", "gr-nowhere");
        Assert.Throws<ArgumentException>(() => AttributeDefinition.MakeGroups("at-g", "G", new[] { area, region }, new[] { orphan }));
    }

    [Fact]
    public void Renaming_a_family_keeps_its_levels_and_groups()
    {
        AttributeDefinition renamed = Geography().WithName("Lands");
        Assert.Equal(3, renamed.Levels.Count);
        Assert.Equal(2, renamed.Groups.Count);
        Assert.True(Geography().SameAs(Geography()));
        Assert.False(Geography().SameAs(Geography().WithFamily(Geography().Levels, new ProvinceGroup[0])));
        Assert.Throws<InvalidOperationException>(() => AttributeBookTests.Culture().WithFamily(Geography().Levels, new ProvinceGroup[0]));
    }

    [Fact]
    public void Placing_provinces_in_an_area_also_puts_them_in_its_region()
    {
        (MapEditor editor, List<string> ids) = ThreeProvinces();
        Assert.True(editor.Execute(new PlaceInGroupCommand("at-geo", new[] { ids[0], ids[1] }, "lv-area", "gr-leon")).WasDone);
        Assert.Equal("Place in group", editor.History.NextUndoName);
        AttributeDefinition family = editor.Attributes.Find("at-geo")!;
        AttributeValue? value = editor.Attributes.ValueOf("at-geo", ids[1]);
        Assert.Equal("Brittany", AttributeColours.Describe(family, value, "lv-region"));
        Assert.Null(editor.Attributes.ValueOf("at-geo", ids[2]));

        editor.Undo();
        Assert.Null(editor.Attributes.ValueOf("at-geo", ids[0]));
    }

    [Fact]
    public void Choosing_a_region_for_a_province_in_an_area_moves_the_whole_area()
    {
        (MapEditor editor, List<string> ids) = ThreeProvinces();
        editor.Execute(new PlaceInGroupCommand("at-geo", new[] { ids[0], ids[1] }, "lv-area", "gr-leon"));

        // Rule 2: a new region "Normandy" for one province of Léon moves Léon (both provinces) into it.
        ProvinceGroup normandy = new ProvinceGroup("gr-normandy", "Normandy", Green, "lv-region", null);
        PlaceInGroupCommand moveLeon = new PlaceInGroupCommand("at-geo", new[] { ids[0] }, "lv-region", "gr-normandy", normandy);
        Assert.True(editor.Execute(moveLeon).WasDone);
        Assert.Equal(new[] { "Léon" }, moveLeon.MovedGroups);
        Assert.Equal("New group", editor.History.NextUndoName);
        AttributeDefinition family = editor.Attributes.Find("at-geo")!;
        Assert.Equal("gr-normandy", family.FindGroup("gr-leon")!.ParentId);
        Assert.Equal("Normandy", AttributeColours.Describe(family, editor.Attributes.ValueOf("at-geo", ids[1]), "lv-region"));

        // One undo removes Normandy and puts Léon back in Brittany.
        editor.Undo();
        family = editor.Attributes.Find("at-geo")!;
        Assert.Null(family.FindGroup("gr-normandy"));
        Assert.Equal("gr-brittany", family.FindGroup("gr-leon")!.ParentId);
    }

    [Fact]
    public void A_province_without_an_area_goes_straight_into_a_region_and_keeps_it_when_given_an_area()
    {
        (MapEditor editor, List<string> ids) = ThreeProvinces();

        // Rule 1: no group yet, so the region becomes its own group.
        Assert.True(editor.Execute(new PlaceInGroupCommand("at-geo", new[] { ids[2] }, "lv-region", "gr-brittany")).WasDone);
        Assert.Equal(AttributeValue.FromGroup("gr-brittany"), editor.Attributes.ValueOf("at-geo", ids[2]));

        // Rule 1 again: a new area without a parent goes into the province's region.
        ProvinceGroup cornouaille = new ProvinceGroup("gr-cornouaille", "Cornouaille", Red, "lv-area", null);
        Assert.True(editor.Execute(new PlaceInGroupCommand("at-geo", new[] { ids[2] }, "lv-area", "gr-cornouaille", cornouaille)).WasDone);
        AttributeDefinition family = editor.Attributes.Find("at-geo")!;
        Assert.Equal("gr-brittany", family.FindGroup("gr-cornouaille")!.ParentId);
        Assert.Equal("Brittany", AttributeColours.Describe(family, editor.Attributes.ValueOf("at-geo", ids[2]), "lv-region"));
    }

    [Fact]
    public void Placing_an_area_in_an_empire_needs_its_region_first()
    {
        (MapEditor editor, List<string> ids) = ThreeProvinces();
        ProvinceGroup lonely = new ProvinceGroup("gr-lonely", "Lonely", Red, "lv-area", null);
        editor.Execute(new PlaceInGroupCommand("at-geo", new[] { ids[0] }, "lv-area", "gr-lonely", lonely));
        ProvinceGroup france = new ProvinceGroup("gr-france", "France", Green, "lv-empire", null);

        // Rule 3: Lonely is in no region, so it cannot be placed in an empire.
        CommandResult refused = editor.Execute(new PlaceInGroupCommand("at-geo", new[] { ids[0] }, "lv-empire", "gr-france", france));
        Assert.False(refused.WasDone);
        Assert.Contains("'Lonely' is in no Region", refused.RefusalReason);
        Assert.Null(editor.Attributes.Find("at-geo")!.FindGroup("gr-france"));

        // Léon is in Brittany, so Brittany goes into France.
        editor.Execute(new PlaceInGroupCommand("at-geo", new[] { ids[1] }, "lv-area", "gr-leon"));
        Assert.True(editor.Execute(new PlaceInGroupCommand("at-geo", new[] { ids[1] }, "lv-empire", "gr-france", france)).WasDone);
        Assert.Equal("gr-france", editor.Attributes.Find("at-geo")!.FindGroup("gr-brittany")!.ParentId);
    }

    [Fact]
    public void Leaving_a_level_takes_the_province_or_its_area_out()
    {
        (MapEditor editor, List<string> ids) = ThreeProvinces();
        editor.Execute(new PlaceInGroupCommand("at-geo", new[] { ids[0] }, "lv-area", "gr-leon"));

        // Leaving the region takes the area Léon out of Brittany (rule 2 with no group).
        Assert.True(editor.Execute(new PlaceInGroupCommand("at-geo", new[] { ids[0] }, "lv-region", null)).WasDone);
        Assert.Equal("Leave group", editor.History.NextUndoName);
        Assert.Null(editor.Attributes.Find("at-geo")!.FindGroup("gr-leon")!.ParentId);

        // Leaving the area takes the province out of the area only: it stays in the area's region.
        editor.Execute(new PlaceInGroupCommand("at-geo", new[] { ids[0] }, "lv-region", "gr-brittany"));
        Assert.True(editor.Execute(new PlaceInGroupCommand("at-geo", new[] { ids[0] }, "lv-area", null)).WasDone);
        Assert.Equal(AttributeValue.FromGroup("gr-brittany"), editor.Attributes.ValueOf("at-geo", ids[0]));

        // "None" for the area again: it has no area, so nothing changes.
        Assert.False(editor.Execute(new PlaceInGroupCommand("at-geo", new[] { ids[0] }, "lv-area", null)).WasDone);

        // Leaving the region: now out of the family.
        Assert.True(editor.Execute(new PlaceInGroupCommand("at-geo", new[] { ids[0] }, "lv-region", null)).WasDone);
        Assert.Null(editor.Attributes.ValueOf("at-geo", ids[0]));
    }

    [Fact]
    public void Provinces_in_different_regions_cannot_share_a_new_area()
    {
        (MapEditor editor, List<string> ids) = ThreeProvinces();
        ProvinceGroup normandy = new ProvinceGroup("gr-normandy", "Normandy", Green, "lv-region", null);
        editor.Execute(new PlaceInGroupCommand("at-geo", new[] { ids[0] }, "lv-region", "gr-brittany"));
        editor.Execute(new PlaceInGroupCommand("at-geo", new[] { ids[1] }, "lv-region", "gr-normandy", normandy));

        ProvinceGroup border = new ProvinceGroup("gr-border", "Border", Red, "lv-area", null);
        CommandResult refused = editor.Execute(new PlaceInGroupCommand("at-geo", new[] { ids[0], ids[1] }, "lv-area", "gr-border", border));
        Assert.False(refused.WasDone);
        Assert.Contains("different groups of the level 'Region'", refused.RefusalReason);
    }

    [Fact]
    public void A_province_directly_in_an_empire_needs_a_region_before_an_area()
    {
        (MapEditor editor, List<string> ids) = ThreeProvinces();
        ProvinceGroup france = new ProvinceGroup("gr-france", "France", Green, "lv-empire", null);
        editor.Execute(new PlaceInGroupCommand("at-geo", new[] { ids[0] }, "lv-empire", "gr-france", france));

        // Léon lies in Brittany, which is in no empire: France would be lost, so it is refused.
        CommandResult refused = editor.Execute(new PlaceInGroupCommand("at-geo", new[] { ids[0] }, "lv-area", "gr-leon"));
        Assert.False(refused.WasDone);
        Assert.Contains("'France' has no Region yet", refused.RefusalReason);

        // A new region (with no empire yet) goes into France; then a new area of that region keeps France.
        ProvinceGroup anjou = new ProvinceGroup("gr-anjou", "Anjou", Blue, "lv-region", null);
        Assert.True(editor.Execute(new PlaceInGroupCommand("at-geo", new[] { ids[0] }, "lv-region", "gr-anjou", anjou)).WasDone);
        Assert.Equal("gr-france", editor.Attributes.Find("at-geo")!.FindGroup("gr-anjou")!.ParentId);
        ProvinceGroup saumur = new ProvinceGroup("gr-saumur", "Saumur", Red, "lv-area", null);
        Assert.True(editor.Execute(new PlaceInGroupCommand("at-geo", new[] { ids[0] }, "lv-area", "gr-saumur", saumur)).WasDone);
        AttributeDefinition family = editor.Attributes.Find("at-geo")!;
        Assert.Equal("France", AttributeColours.Describe(family, editor.Attributes.ValueOf("at-geo", ids[0]), "lv-empire"));
    }

    [Fact]
    public void Places_that_no_longer_exist_are_refused()
    {
        (MapEditor editor, List<string> ids) = ThreeProvinces();
        Assert.False(editor.Execute(new PlaceInGroupCommand("at-none", new[] { ids[0] }, "lv-area", "gr-leon")).WasDone);
        Assert.False(editor.Execute(new PlaceInGroupCommand("at-geo", new[] { ids[0] }, "lv-none", "gr-leon")).WasDone);
        Assert.False(editor.Execute(new PlaceInGroupCommand("at-geo", new[] { ids[0] }, "lv-area", "gr-none")).WasDone);
        Assert.False(editor.Execute(new PlaceInGroupCommand("at-geo", new[] { "pv-none" }, "lv-area", "gr-leon")).WasDone);
        Assert.Throws<ArgumentException>(() => new PlaceInGroupCommand("at-geo", new string[0], "lv-area", "gr-leon"));
    }

    [Fact]
    public void A_province_cut_in_two_keeps_its_group_in_both_pieces()
    {
        (MapEditor editor, List<string> ids) = ThreeProvinces();
        editor.Execute(new PlaceInGroupCommand("at-geo", new[] { ids[0] }, "lv-area", "gr-leon"));
        editor.Execute(new DrawLineCommand(Shapes.Line(50, -10, 50, 110), Shapes.Snap));
        string left = editor.Map.FindProvinceAt(new Position(25, 50))!;
        string right = editor.Map.FindProvinceAt(new Position(75, 50))!;
        Assert.NotEqual(left, right);
        Assert.Equal(AttributeValue.FromGroup("gr-leon"), editor.Attributes.ValueOf("at-geo", left));
        Assert.Equal(AttributeValue.FromGroup("gr-leon"), editor.Attributes.ValueOf("at-geo", right));
    }

    [Fact]
    public void Removing_an_area_keeps_its_provinces_in_the_region()
    {
        (MapEditor editor, List<string> ids) = ThreeProvinces();
        editor.Execute(new PlaceInGroupCommand("at-geo", new[] { ids[0] }, "lv-area", "gr-leon"));
        AttributeDefinition family = editor.Attributes.Find("at-geo")!;
        AttributeDefinition withoutLeon = family.WithFamily(family.Levels, new[] { family.FindGroup("gr-brittany")! });
        Assert.True(editor.Execute(new ChangeAttributeCommand(withoutLeon)).WasDone);
        Assert.Equal(AttributeValue.FromGroup("gr-brittany"), editor.Attributes.ValueOf("at-geo", ids[0]));
    }

    [Fact]
    public void A_region_holds_the_provinces_of_its_areas_and_its_own()
    {
        (MapEditor editor, List<string> ids) = ThreeProvinces();
        editor.Execute(new PlaceInGroupCommand("at-geo", new[] { ids[0] }, "lv-area", "gr-leon"));
        editor.Execute(new PlaceInGroupCommand("at-geo", new[] { ids[1] }, "lv-region", "gr-brittany"));
        List<string> expected = new List<string> { ids[0], ids[1] };
        expected.Sort(StringComparer.Ordinal);
        Assert.Equal(expected, editor.Attributes.ProvincesInGroup("at-geo", "gr-brittany"));
        Assert.Equal(new[] { ids[0] }, editor.Attributes.ProvincesInGroup("at-geo", "gr-leon"));
        Assert.Empty(editor.Attributes.ProvincesInGroup("at-geo", "gr-none"));
        Assert.Empty(editor.Attributes.ProvincesInGroup("at-none", "gr-leon"));
    }
}
