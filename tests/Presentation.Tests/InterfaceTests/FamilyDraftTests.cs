// FamilyDraftTests.cs
//
// WHAT: the group family part of the attribute window (FamilyDraft.cs):
// levels need names; levels are added at either end; editing keeps IDs and
// which group lies in which; removing a level puts the groups below it in
// the nearest larger group left, so nesting stays valid.

using Worldbuilder.Model.Attributes;
using Worldbuilder.Presentation.Interface;
using Xunit;

namespace Worldbuilder.Presentation.Tests.InterfaceTests;

public sealed class FamilyDraftTests
{
    private static readonly MapColour Grey = new MapColour(90, 90, 90);

    // Area < Region < Empire: Léon in Brittany in France.
    private static AttributeDefinition Geography()
    {
        return AttributeDefinition.MakeGroups("at-geo", "Geography",
            new[] { new GroupLevel("lv-area", "Area"), new GroupLevel("lv-region", "Region"), new GroupLevel("lv-empire", "Empire") },
            new[]
            {
                new ProvinceGroup("gr-leon", "Léon", Grey, "lv-area", "gr-brittany"),
                new ProvinceGroup("gr-brittany", "Brittany", Grey, "lv-region", "gr-france"),
                new ProvinceGroup("gr-france", "France", Grey, "lv-empire", null),
            });
    }

    [Fact]
    public void A_family_needs_named_levels()
    {
        AttributeDraft draft = new AttributeDraft { Name = "Church", Kind = AttributeKind.Groups };
        Assert.Equal("Add at least one level (for example Region).", draft.FindProblem());
        LevelDraft diocese = draft.AddLevel(true);
        Assert.Equal("Give level 1 a name (for example Area or Region).", draft.FindProblem());
        diocese.Name = "Diocese";
        draft.AddLevel(false).Name = "Parish";
        GroupDraft quimper = draft.AddGroup(diocese.Id);
        quimper.Name = "Quimper";
        Assert.Null(draft.FindProblem());

        quimper.ColourText = "blue";
        Assert.Contains("is not a colour", draft.FindProblem());
        quimper.ColourText = "#123456";

        AttributeDefinition built = draft.Build(null);
        Assert.Equal(new[] { "Parish", "Diocese" }, new[] { built.Levels[0].Name, built.Levels[1].Name });
        Assert.Equal("Quimper", built.Groups[0].Name);
        Assert.Equal(diocese.Id, built.Groups[0].LevelId);
    }

    [Fact]
    public void Editing_keeps_ids_and_parents()
    {
        AttributeDefinition geography = Geography();
        AttributeDraft draft = AttributeDraft.From(geography);
        draft.Groups[0].Name = "Leon";
        AttributeDefinition built = draft.Build(geography);
        Assert.Equal("gr-brittany", built.FindGroup("gr-leon")!.ParentId);
        Assert.Equal("Leon", built.FindGroup("gr-leon")!.Name);
        Assert.Equal("gr-france", built.FindGroup("gr-brittany")!.ParentId);
    }

    [Fact]
    public void Removing_a_middle_level_links_areas_to_empires()
    {
        AttributeDefinition geography = Geography();
        AttributeDraft draft = AttributeDraft.From(geography);
        draft.RemoveLevel(draft.Levels[1]);
        Assert.Equal(2, draft.Groups.Count);
        AttributeDefinition built = draft.Build(geography);
        Assert.Equal("gr-france", built.FindGroup("gr-leon")!.ParentId);
    }

    [Fact]
    public void Removing_a_group_leaves_the_groups_inside_without_a_parent()
    {
        AttributeDefinition geography = Geography();
        AttributeDraft draft = AttributeDraft.From(geography);
        draft.Groups.RemoveAt(1); // Brittany
        AttributeDefinition built = draft.Build(geography);
        Assert.Null(built.FindGroup("gr-leon")!.ParentId);
    }
}
