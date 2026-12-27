// SuccessionTreeTests.cs
//
// WHAT: the tree of the holders of an office (SuccessionFamilies.cs,
// TreeFamilies.cs): every holder is there once, related holders in one family
// with the people between them, the others side by side, and the steps "+", "−"
// and "Go to" work in each family.

using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Characters;
using Xunit;

namespace Worldbuilder.Model.Tests.CharacterTests;

public sealed class SuccessionTreeTests
{
    private static Character Person(string id, double birth, string? father = null, string? mother = null)
    {
        return new Character(id, id) { Birth = new CharacterDate(birth, ""), Death = new CharacterDate(birth + 50, ""), FatherId = father, MotherId = mother };
    }

    // Kings: a (1), his grandson c (2) through b, then x (3) of another family, his son y (4).
    // The brother d of c and the wife w of y never held the office.
    private static CharacterBook Kings()
    {
        Character[] people =
        {
            Person("a", 1000), Person("b", 1020, "a"), Person("c", 1040, "b"), Person("d", 1042, "b"),
            Person("x", 1070), Person("y", 1090, "x"), Person("w", 1092), Person("lone", 1000),
        };
        return new CharacterBook(people, new[] { new Marriage("m-1", "y", "w") }, new List<Lineage>())
            .WithFunction(new StateFunction("fn", "st", "King"))
            .WithHolding(new Holding("h-1", "a", "fn") { Start = 1020 })
            .WithHolding(new Holding("h-2", "c", "fn") { Start = 1050, End = 1060 })
            .WithHolding(new Holding("h-3", "x", "fn") { Start = 1090 })
            .WithHolding(new Holding("h-4", "y", "fn") { Start = 1120 });
    }

    private static TreeBox Box(GrownTree tree, string id)
    {
        return Assert.Single(tree.Tree.Boxes, box => box.CharacterId == id);
    }

    [Fact]
    public void Related_holders_stand_together_with_those_between_them()
    {
        GrownTree tree = FamilyTreeGrowth.OfOffice("fn").Build(Kings(), 3, 3);
        Assert.Equal(new[] { "a", "b", "c", "x", "y" }, tree.Tree.Boxes.Select(box => box.CharacterId).Order());
        Assert.Equal(0, Box(tree, "a").Row);
        Assert.Equal(2, Box(tree, "c").Row);

        // The other family begins at the right, on the line of the king before.
        Assert.Equal(2, Box(tree, "x").Row);
        Assert.Equal(3, Box(tree, "y").Row);
        Assert.True(Box(tree, "x").X > Box(tree, "c").X + 1);
        Assert.Equal(3, tree.Tree.Lines.Count);
    }

    [Fact]
    public void The_steps_work_in_every_family()
    {
        CharacterBook book = Kings();
        FamilyTreeGrowth start = FamilyTreeGrowth.OfOffice("fn");
        Assert.Equal(1, start.Build(book, 3, 3).HiddenRelatives("y"));
        GrownTree opened = start.With(TreeStepKind.Open, "y").With(TreeStepKind.Open, "b").Build(book, 3, 3);
        Assert.True(opened.Shows("w"));
        Assert.True(opened.Shows("d"));
        Assert.False(start.With(TreeStepKind.Open, "y").With(TreeStepKind.Fold, "y").Build(book, 3, 3).Shows("w"));
        Assert.True(start.With(TreeStepKind.Reach, "w").Build(book, 3, 3).Shows("w"));
        Assert.False(start.With(TreeStepKind.Reach, "lone").Build(book, 3, 3).Shows("lone"));
    }

    [Fact]
    public void Brothers_are_joined_by_their_parent()
    {
        CharacterBook book = Kings().WithHolding(new Holding("h-5", "d", "fn") { Start = 1060, End = 1065 }).WithoutHolding("h-1");
        GrownTree tree = FamilyTreeGrowth.OfOffice("fn").Build(book, 3, 3);
        Assert.True(tree.Shows("b"));
        Assert.Equal(Box(tree, "c").Row, Box(tree, "d").Row);
    }

    [Fact]
    public void A_later_holder_can_join_two_earlier_ones()
    {
        // A chain p0 ... p20: p0 and p20 are too far apart, p10 is the link between them.
        List<Character> people = new List<Character>();
        for (int i = 0; i <= 20; i++)
        {
            people.Add(Person("p" + i, 1000 + (20 * i), i == 0 ? null : "p" + (i - 1)));
        }

        CharacterBook book = new CharacterBook(people, new List<Marriage>(), new List<Lineage>())
            .WithFunction(new StateFunction("fn", "st", "Abbot") { Seats = 3 })
            .WithHolding(new Holding("h-1", "p0", "fn") { Start = 1 })
            .WithHolding(new Holding("h-2", "p20", "fn") { Start = 2 });
        Assert.Equal(2, SuccessionFamilies.Group(book, SuccessionFamilies.HoldersOf(book, "fn")).Count);
        Assert.Equal(2, FamilyTreeGrowth.OfOffice("fn").Build(book, 3, 3).Tree.Boxes.Count);
        book = book.WithHolding(new Holding("h-3", "p10", "fn") { Start = 3 });
        Assert.Single(SuccessionFamilies.Group(book, SuccessionFamilies.HoldersOf(book, "fn")));
        Assert.Equal(21, FamilyTreeGrowth.OfOffice("fn").Build(book, 3, 3).Tree.Boxes.Count);
    }

    [Fact]
    public void Marks_give_the_number_and_the_years_and_nobody_is_an_empty_tree()
    {
        CharacterBook book = Kings().WithHolding(new Holding("h-5", "x", "fn") { Start = 1070, End = 1080 });
        Dictionary<string, string> marks = SuccessionFamilies.MarksOf(book, "fn");
        Assert.Equal("1 · 1020 to 1050", marks["a"]);
        Assert.Equal("3, 4 · 1070 to 1080, 1090 to 1120", marks["x"]);
        Assert.False(marks.ContainsKey("b"));

        // A typed end after the death: the death counts.
        CharacterBook late = book.WithHoldingChanged(book.FindHolding("h-1")! with { End = 1100 });
        Assert.Equal("1 · 1020 to 1050", SuccessionFamilies.MarksOf(late, "fn")["a"]);
        Assert.Empty(FamilyTreeGrowth.OfOffice("none").With(TreeStepKind.Open, "a").Build(book, 3, 3).Tree.Boxes);
    }

    [Fact]
    public void A_long_line_of_holders_listed_from_its_far_end_is_drawn_quickly()
    {
        // The first person holds the office first, then the others from the end of the line to its beginning.
        List<Character> people = new List<Character>();
        for (int i = 0; i < 900; i++)
        {
            people.Add(Person("p" + i, 1000 + i, i == 0 ? null : "p" + (i - 1)));
        }

        CharacterBook book = new CharacterBook(people, new List<Marriage>(), new List<Lineage>())
            .WithFunction(new StateFunction("fn", "st", "King") { Seats = 100 })
            .WithHolding(new Holding("h0", "p0", "fn") { Start = 1 });
        for (int i = 1; i < 100; i++)
        {
            book = book.WithHolding(new Holding("h" + i, "p" + ((100 - i) * 9), "fn") { Start = 1 + i });
        }

        System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
        GrownTree tree = FamilyTreeGrowth.OfOffice("fn").Build(book, 3, 3);
        Assert.Equal(100, SuccessionFamilies.HoldersOf(book, "fn").Count(tree.Shows));
        TestContext.Current.TestOutputHelper?.WriteLine(watch.Elapsed.ToString());
        Assert.True(watch.Elapsed.TotalSeconds < 20, "took " + watch.Elapsed);
    }

    [Fact]
    public void A_hundred_holders_among_five_thousand_people_are_drawn_quickly()
    {
        List<Character> people = new List<Character>();
        for (int i = 0; i < 5000; i++)
        {
            people.Add(Person("p" + i, 1000 + (i / 10), i < 10 ? null : "p" + (i / 3)));
        }

        CharacterBook book = new CharacterBook(people, new List<Marriage>(), new List<Lineage>()).WithFunction(new StateFunction("fn", "st", "King") { Seats = 100 });
        for (int i = 0; i < 100; i++)
        {
            book = book.WithHolding(new Holding("h" + i, "p" + (i * 37), "fn") { Start = 1000 + i });
        }

        System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
        GrownTree tree = FamilyTreeGrowth.OfOffice("fn").Build(book, 3, 3);
        Assert.Equal(100, SuccessionFamilies.HoldersOf(book, "fn").Count(tree.Shows));
        Assert.True(watch.Elapsed.TotalSeconds < 10, "took " + watch.Elapsed);
        TestContext.Current.TestOutputHelper?.WriteLine(watch.Elapsed.ToString());
    }
}
