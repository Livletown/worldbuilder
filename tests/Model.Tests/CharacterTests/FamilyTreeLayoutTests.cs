// FamilyTreeLayoutTests.cs
//
// WHAT: the family tree's layout around one person (subset 1.9): parents
// above, grandparents spread so they never overlap, spouses to the right,
// siblings to the left, children centred below, each person once, dashed
// (adoptive) lines, and the size limit.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Characters;
using Xunit;

namespace Worldbuilder.Model.Tests.CharacterTests;

public sealed class FamilyTreeLayoutTests
{
    [Fact]
    public void Parents_go_above_spouses_right_siblings_left_children_below()
    {
        FamilyTree tree = FamilyTreeLayout.Build(CharacterBookTests.Family(), "ch-hugh", 2, 2);
        Assert.Equal(new TreeBox("ch-hugh", 0, 0, TreeRole.Focus), tree.Boxes[0]);
        Assert.Equal(new TreeBox("ch-robert", -0.5, -1, TreeRole.Ancestor), Box(tree, "ch-robert"));
        Assert.Equal(new TreeBox("ch-adela", 0.5, -1, TreeRole.Ancestor), Box(tree, "ch-adela"));
        Assert.Equal(new TreeBox("ch-matilda", 1, 0, TreeRole.Spouse), Box(tree, "ch-matilda"));
        Assert.Equal(new TreeBox("ch-william", -1, 0, TreeRole.Sibling), Box(tree, "ch-william"));
        Assert.Equal(new TreeBox("ch-odo", -2, 0, TreeRole.Sibling), Box(tree, "ch-odo"));
        Assert.Contains(new TreeLine("ch-robert", "ch-hugh", TreeLineKind.Birth), tree.Lines);
        Assert.Contains(new TreeLine("ch-robert", "ch-matilda", TreeLineKind.Adoptive), tree.Lines);
        Assert.Contains(new TreeLine("ch-hugh", "ch-matilda", TreeLineKind.Marriage), tree.Lines);
        Assert.Contains(new TreeLine("ch-robert", "ch-adela", TreeLineKind.Marriage), tree.Lines);
        Assert.False(tree.CutShort);
    }

    [Fact]
    public void Children_are_centred_under_their_parent_and_never_overlap()
    {
        FamilyTree tree = FamilyTreeLayout.Build(CharacterBookTests.Family(), "ch-robert", 0, 3);
        // Robert's children by birth: William 1055, Hugh 1058, Odo 1060, then Matilda (adopted, no birth).
        Assert.Equal(-1.5, Box(tree, "ch-william").X);
        Assert.Equal(-0.5, Box(tree, "ch-hugh").X);
        Assert.Equal(0.5, Box(tree, "ch-odo").X);
        Assert.Equal(1.5, Box(tree, "ch-matilda").X);
        Assert.All(new[] { "ch-william", "ch-hugh", "ch-odo", "ch-matilda" }, id => Assert.Equal(1, Box(tree, id).Row));
        Assert.Equal(TreeRole.Spouse, Box(tree, "ch-adela").Role);
        Assert.Equal(TreeRole.Descendant, Box(tree, "ch-matilda").Role);  // each person once
        AssertNoOverlap(tree);
    }

    [Fact]
    public void Grandparents_spread_out_and_a_wide_family_does_not_overlap()
    {
        // Four generations of ancestors, every one known, and three children with
        // three children each.
        List<Character> people = new List<Character>();
        AddWithAncestors(people, "ch-me", 4);
        for (int c = 0; c < 3; c++)
        {
            people.Add(new Character("ch-c" + c, "Child " + c) { FatherId = "ch-me" });
            for (int g = 0; g < 3; g++)
            {
                people.Add(new Character("ch-c" + c + "g" + g, "Grandchild") { FatherId = "ch-c" + c });
            }
        }

        FamilyTree tree = FamilyTreeLayout.Build(new CharacterBook(people, new List<Marriage>()), "ch-me", 4, 2);
        Assert.Equal(1 + 30 + 3 + 9, tree.Boxes.Count);
        AssertNoOverlap(tree);
        Assert.Equal(0, Box(tree, "ch-c1").X);  // the middle child sits under the person
        Assert.Equal(-1, Box(tree, "ch-c1g0").X);
    }

    [Fact]
    public void Generations_are_limited_and_the_size_limit_is_reported()
    {
        List<Character> people = new List<Character> { new Character("ch-root", "Root") };
        for (int i = 0; i < FamilyTreeLayout.MaxBoxes + 50; i++)
        {
            people.Add(new Character("ch-" + i, "Child " + i) { FatherId = "ch-root" });
        }

        CharacterBook book = new CharacterBook(people, new List<Marriage>());
        FamilyTree tree = FamilyTreeLayout.Build(book, "ch-root", 0, 1);
        Assert.Equal(FamilyTreeLayout.MaxBoxes, tree.Boxes.Count);
        Assert.True(tree.CutShort);
        Assert.Single(FamilyTreeLayout.Build(book, "ch-root", 0, 0).Boxes);
        Assert.Empty(FamilyTreeLayout.Build(book, "ch-unknown", 3, 3).Boxes);
    }

    // Adds the person, then their father and mother, up to the given number of generations above.
    private static void AddWithAncestors(List<Character> people, string id, int generations)
    {
        if (generations == 0)
        {
            people.Add(new Character(id, "Ancestor"));
            return;
        }

        people.Add(new Character(id, "Person") { FatherId = id + "f", MotherId = id + "m" });
        AddWithAncestors(people, id + "f", generations - 1);
        AddWithAncestors(people, id + "m", generations - 1);
    }

    private static TreeBox Box(FamilyTree tree, string id)
    {
        foreach (TreeBox box in tree.Boxes)
        {
            if (box.CharacterId == id)
            {
                return box;
            }
        }

        throw new InvalidOperationException(id + " is not in the tree");
    }

    // No two boxes of one row closer than one box width.
    private static void AssertNoOverlap(FamilyTree tree)
    {
        foreach (TreeBox a in tree.Boxes)
        {
            foreach (TreeBox b in tree.Boxes)
            {
                if (!ReferenceEquals(a, b) && a.Row == b.Row)
                {
                    Assert.True(Math.Abs(a.X - b.X) >= 1, a.CharacterId + " overlaps " + b.CharacterId);
                }
            }
        }
    }
}
