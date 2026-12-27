// FamilyTreeGrowthTests.cs
//
// WHAT: the family tree that grows (subset 1.9, 0.72.0): opening someone
// adds their relatives and keeps everyone already shown, folding hides only
// those reached through them, reaching shows the relatives in between, no
// two boxes overlap, and each family gets its own height for its lines.

using System;
using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Characters;
using Xunit;

namespace Worldbuilder.Model.Tests.CharacterTests;

public sealed class FamilyTreeGrowthTests
{
    // Hugh marries Emma. Emma's parents are Odo and Clara, her brother Guy
    // has a wife, Ida, whose father is Walter. Hugh's father is Robert.
    private static CharacterBook TwoHouses()
    {
        return new CharacterBook(
            new List<Character>
            {
                new Character("robert", "Robert") { Birth = new CharacterDate(1000, "") },
                new Character("hugh", "Hugh") { FatherId = "robert", Birth = new CharacterDate(1030, "") },
                new Character("odo", "Odo"),
                new Character("clara", "Clara"),
                new Character("guy", "Guy") { FatherId = "odo", MotherId = "clara", Birth = new CharacterDate(1029, "") },
                new Character("emma", "Emma") { FatherId = "odo", MotherId = "clara", Birth = new CharacterDate(1033, "") },
                new Character("walter", "Walter"),
                new Character("ida", "Ida") { FatherId = "walter" },
                new Character("anna", "Anna") { FatherId = "hugh", MotherId = "emma" },
                new Character("stranger", "Stranger"),
            },
            new List<Marriage>
            {
                new Marriage("m1", "hugh", "emma"),
                new Marriage("m2", "odo", "clara"),
                new Marriage("m3", "guy", "ida"),
            });
    }

    [Fact]
    public void Opening_a_wife_adds_her_family_and_keeps_her_husbands()
    {
        CharacterBook book = TwoHouses();
        FamilyTreeGrowth growth = new FamilyTreeGrowth("hugh");
        GrownTree before = growth.Build(book, 3, 3);
        Assert.Equal(new[] { "anna", "emma", "hugh", "robert" }, Ids(before));
        Assert.Equal(3, before.HiddenRelatives("emma"));  // Odo, Clara and Guy
        Assert.Equal(0, before.HiddenRelatives("hugh"));

        GrownTree after = growth.With(TreeStepKind.Open, "emma").Build(book, 3, 3);
        Assert.Equal(new[] { "anna", "clara", "emma", "guy", "hugh", "odo", "robert" }, Ids(after));
        Assert.Equal("hugh", after.Tree.Boxes[0].CharacterId);
        Assert.Equal(-1, Box(after, "odo").Row);
        Assert.Equal(0, Box(after, "guy").Row);
        Assert.True(Box(after, "robert").X < Box(after, "odo").X);
        Assert.True(Box(after, "odo").X < Box(after, "clara").X);
        Assert.True(Box(after, "emma").X < Box(after, "guy").X);  // away from her husband
        Assert.Equal(0, after.HiddenRelatives("emma"));
        Assert.Equal(1, after.HiddenRelatives("guy"));
        AssertNoOverlap(after);
    }

    [Fact]
    public void Folding_hides_only_those_reached_through_the_person()
    {
        CharacterBook book = TwoHouses();
        FamilyTreeGrowth growth = new FamilyTreeGrowth("hugh").With(TreeStepKind.Open, "emma").With(TreeStepKind.Open, "guy");
        GrownTree open = growth.Build(book, 3, 3);
        Assert.True(open.Shows("ida"));
        Assert.Equal(4, open.ReachedThrough("emma"));  // Odo, Clara, Guy, and Ida through Guy
        Assert.Equal(1, open.ReachedThrough("guy"));

        GrownTree folded = growth.With(TreeStepKind.Fold, "emma").Build(book, 3, 3);
        Assert.Equal(new[] { "anna", "emma", "hugh", "robert" }, Ids(folded));

        // Opened again: her own relatives, not those of her brother.
        GrownTree again = growth.With(TreeStepKind.Fold, "emma").With(TreeStepKind.Open, "emma").Build(book, 3, 3);
        Assert.True(again.Shows("guy"));
        Assert.False(again.Shows("ida"));

        // The start person can be folded too, and never leaves.
        Assert.Equal(new[] { "hugh" }, Ids(growth.With(TreeStepKind.Fold, "hugh").Build(book, 3, 3)));
    }

    [Fact]
    public void Reaching_someone_shows_the_relatives_in_between()
    {
        CharacterBook book = TwoHouses();
        FamilyTreeGrowth growth = new FamilyTreeGrowth("robert");
        GrownTree reached = growth.With(TreeStepKind.Reach, "walter").Build(book, 0, 1);
        Assert.Equal(new[] { "emma", "guy", "hugh", "ida", "robert", "walter" }, Ids(reached));
        AssertNoOverlap(reached);

        // Nobody ties the stranger to them: nothing changes.
        Assert.Equal(new[] { "hugh", "robert" }, Ids(growth.With(TreeStepKind.Reach, "stranger").Build(book, 0, 1)));
    }

    [Fact]
    public void Older_brothers_and_sisters_never_come_between_husband_and_wife()
    {
        // Mary, the youngest, stands right of her husband; then her parents show her elder brothers.
        List<Character> people = new List<Character> { new Character("john", "John"), new Character("father", "Father") };
        foreach ((string id, double born) in new[] { ("first", 1000.0), ("second", 1001.0), ("mary", 1002.0) })
        {
            people.Add(new Character(id, id) { FatherId = "father", Birth = new CharacterDate(born, "") });
        }

        CharacterBook book = new CharacterBook(people, new List<Marriage> { new Marriage("m", "john", "mary") });
        GrownTree tree = new FamilyTreeGrowth("john").With(TreeStepKind.Reach, "father").With(TreeStepKind.Open, "father").Build(book, 0, 0);
        string[] row = tree.Tree.Boxes.Where(box => box.Row == 0).OrderBy(box => box.X).Select(box => box.CharacterId).ToArray();
        Assert.Equal(new[] { "john", "mary", "first", "second" }, row);
    }

    [Fact]
    public void The_steps_follow_a_change_of_the_characters()
    {
        CharacterBook book = TwoHouses();
        FamilyTreeGrowth growth = new FamilyTreeGrowth("hugh").With(TreeStepKind.Open, "emma").With(TreeStepKind.Open, "guy");
        CharacterBook more = book.WithMany(new[] { new Character("new", "New") { FatherId = "guy" } }, new List<Marriage>());
        Assert.True(growth.Build(more, 3, 3).Shows("new"));

        GrownTree without = new FamilyTreeGrowth("gone").With(TreeStepKind.Open, "emma").Build(book, 3, 3);
        Assert.Empty(without.Tree.Boxes);
        Assert.False(without.Shows("emma"));
    }

    [Fact]
    public void Two_families_side_by_side_get_two_heights_only_where_their_lines_meet()
    {
        FamilyTree tree = new FamilyTree(
            new[]
            {
                new TreeBox("a", 0, 0, TreeRole.Focus), new TreeBox("b", 1, 0, TreeRole.Sibling), new TreeBox("c", 9, 0, TreeRole.Sibling),
                new TreeBox("a1", 0, 1, TreeRole.Descendant), new TreeBox("a2", 2, 1, TreeRole.Descendant),
                new TreeBox("b1", 3, 1, TreeRole.Descendant), new TreeBox("c1", 9, 1, TreeRole.Descendant),
            },
            new[]
            {
                new TreeLine("a", "a1", TreeLineKind.Birth), new TreeLine("a", "a2", TreeLineKind.Birth),
                new TreeLine("b", "b1", TreeLineKind.Birth), new TreeLine("c", "c1", TreeLineKind.Birth),
            },
            false);
        Dictionary<TreeLine, TreeLane> lanes = FamilyTreeLanes.Of(tree);
        Assert.Equal(new TreeLane(0, 2), lanes[tree.Lines[0]]);
        Assert.Equal(new TreeLane(0, 2), lanes[tree.Lines[1]]);
        Assert.Equal(new TreeLane(1, 2), lanes[tree.Lines[2]]);
        Assert.Equal(new TreeLane(0, 2), lanes[tree.Lines[3]]);
    }

    [Fact]
    public void A_large_grown_tree_never_overlaps_keeps_everyone_and_stops_at_the_limit()
    {
        CharacterBook book = ManyHouses(1500);
        FamilyTreeGrowth growth = new FamilyTreeGrowth("p0");
        GrownTree tree = growth.Build(book, 3, 3);
        for (int step = 0; step < 25; step++)
        {
            TreeBox? next = tree.Tree.Boxes.FirstOrDefault(box => tree.HiddenRelatives(box.CharacterId) > 0);
            if (next == null)
            {
                break;
            }

            string[] before = Ids(tree);
            growth = growth.With(TreeStepKind.Open, next.CharacterId);
            tree = growth.Build(book, 3, 3);
            Assert.True(tree.Tree.CutShort || tree.HiddenRelatives(next.CharacterId) == 0);
            Assert.Empty(before.Except(Ids(tree)));
            AssertNoOverlap(tree);
        }

        Assert.True(tree.Tree.Boxes.Count > 50);

        // More children than the tree can hold: it stops and says so.
        List<Character> crowd = new List<Character> { new Character("top", "Top") };
        for (int i = 0; i < 1100; i++)
        {
            crowd.Add(new Character("c" + i, "Child") { FatherId = "top" });
        }

        GrownTree full = new FamilyTreeGrowth("top").With(TreeStepKind.Open, "top").Build(new CharacterBook(crowd, new List<Marriage>()), 0, 0);
        Assert.True(full.Tree.CutShort);
        Assert.Equal(1000, full.Tree.Boxes.Count);

        // Folded: there is room again, and nothing to warn about.
        GrownTree folded = new FamilyTreeGrowth("top").With(TreeStepKind.Open, "top").With(TreeStepKind.Fold, "top")
            .Build(new CharacterBook(crowd, new List<Marriage>()), 0, 0);
        Assert.False(folded.Tree.CutShort);
    }

    // Generations of about 60 people: each one born of a couple of the generation before, and couples between them.
    private static CharacterBook ManyHouses(int count)
    {
        List<Character> people = new List<Character>();
        List<Marriage> marriages = new List<Marriage>();
        for (int i = 0; i < count; i++)
        {
            int generation = i / 60;
            Character person = new Character("p" + i, "Person " + i) { Birth = new CharacterDate(1000 + (generation * 25) + (i % 20), "") };
            if (generation > 0)
            {
                int father = ((generation - 1) * 60) + ((i * 7 % 30) * 2);  // the even ones are the husbands
                person = person with { FatherId = "p" + father, MotherId = "p" + (father + 1) };
            }

            people.Add(person);
            if (i % 2 == 1)
            {
                marriages.Add(new Marriage("m" + i, "p" + (i - 1), "p" + i));
            }
        }

        return new CharacterBook(people, marriages);
    }

    private static string[] Ids(GrownTree tree)
    {
        return tree.Tree.Boxes.Select(box => box.CharacterId).OrderBy(id => id, StringComparer.Ordinal).ToArray();
    }

    private static TreeBox Box(GrownTree tree, string id)
    {
        return tree.Tree.Boxes.Single(box => box.CharacterId == id);
    }

    private static void AssertNoOverlap(GrownTree tree)
    {
        foreach (IGrouping<int, TreeBox> row in tree.Tree.Boxes.GroupBy(box => box.Row))
        {
            double[] places = row.Select(box => box.X).OrderBy(x => x).ToArray();
            for (int i = 1; i < places.Length; i++)
            {
                Assert.True(places[i] - places[i - 1] > 0.999, "Two boxes overlap in row " + row.Key);
            }
        }
    }
}
