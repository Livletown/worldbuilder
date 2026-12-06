// LineageTreeLayoutTests.cs
//
// WHAT: the house view's layout (LineageTreeLayout, subset 1.9): older
// lineages above, younger below, a house of two lineages under both of
// its parents (its other parent shown as a "partner"), every line going
// downwards, no two boxes in the same place, the same result every time,
// and the size limit.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Xunit;

namespace Worldbuilder.Model.Tests.CharacterTests;

public sealed class LineageTreeLayoutTests
{
    private static Lineage Make(string id, string? first = null, string? second = null)
    {
        return new Lineage(id, id, new MapColour(1, 2, 3)) { FirstParentId = first, SecondParentId = second };
    }

    private static CharacterBook Book(params Lineage[] lineages)
    {
        return new CharacterBook(new List<Character>(), new List<Marriage>(), lineages);
    }

    private static Dictionary<string, LineageBox> ById(LineageTree tree)
    {
        Dictionary<string, LineageBox> boxes = new Dictionary<string, LineageBox>();
        foreach (LineageBox box in tree.Boxes)
        {
            boxes.Add(box.LineageId, box);
        }

        return boxes;
    }

    [Fact]
    public void Older_lineages_are_above_younger_ones_below_and_partners_beside()
    {
        // capet -> valois -> anjou; anjou + iso -> mix; capet -> bourbon (a cousin of valois, left out
        // when the view is around valois, since it is neither older nor younger).
        CharacterBook book = Book(Make("capet"), Make("valois", "capet"), Make("anjou", "valois"), Make("iso"),
            Make("mix", "anjou", "iso"), Make("bourbon", "capet"));
        LineageTree tree = LineageTreeLayout.Build(book, "valois");
        Dictionary<string, LineageBox> boxes = ById(tree);
        Assert.Equal("valois", tree.Boxes[0].LineageId);
        Assert.Equal(LineageRole.Focus, boxes["valois"].Role);
        Assert.Equal(0, boxes["valois"].Row);
        Assert.Equal(-1, boxes["capet"].Row);
        Assert.Equal(LineageRole.Older, boxes["capet"].Role);
        Assert.Equal(1, boxes["anjou"].Row);
        Assert.Equal(2, boxes["mix"].Row);
        Assert.Equal(LineageRole.Partner, boxes["iso"].Role);
        Assert.Equal(1, boxes["iso"].Row);   // just above the house it helped found
        Assert.False(boxes.ContainsKey("bourbon"));
        Assert.False(tree.CutShort);

        Assert.Equal(4, tree.Lines.Count);
        foreach (LineageLine line in tree.Lines)
        {
            Assert.True(boxes[line.OlderId].Row < boxes[line.YoungerId].Row);
            Assert.Equal(line.YoungerId == "mix", line.FromTwo);
        }
    }

    [Fact]
    public void A_house_of_two_branches_of_the_same_dynasty_is_drawn_once_below_both()
    {
        CharacterBook book = Book(Make("root"), Make("left", "root"), Make("right", "root"), Make("deep", "right"), Make("joined", "left", "deep"));
        LineageTree tree = LineageTreeLayout.Build(book, "root");
        Dictionary<string, LineageBox> boxes = ById(tree);
        Assert.Equal(5, tree.Boxes.Count);
        Assert.Equal(LineageRole.Younger, boxes["deep"].Role);
        Assert.Equal(3, boxes["joined"].Row);   // under its lower parent, "deep"
        HashSet<(double, int)> places = new HashSet<(double, int)>();
        foreach (LineageBox box in tree.Boxes)
        {
            Assert.True(places.Add((box.X, box.Row)), "two boxes in the same place");
        }

        Assert.Equal(tree.Boxes, LineageTreeLayout.Build(book, "root").Boxes);  // the same every time
    }

    [Fact]
    public void A_missing_lineage_gives_an_empty_view_and_a_huge_family_is_cut_short()
    {
        Assert.Empty(LineageTreeLayout.Build(Book(Make("a")), "ghost").Boxes);
        List<Lineage> many = new List<Lineage> { Make("root") };
        for (int i = 0; i < LineageTreeLayout.MaxBoxes + 20; i++)
        {
            many.Add(Make("b" + i, "root"));
        }

        LineageTree tree = LineageTreeLayout.Build(Book(many.ToArray()), "root");
        Assert.Equal(LineageTreeLayout.MaxBoxes, tree.Boxes.Count);
        Assert.True(tree.CutShort);
    }
}
