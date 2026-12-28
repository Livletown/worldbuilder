// FamilyLinkTests.cs
//
// WHAT: the ways to link two people (subset 1.26): each kind is found when the years allow it,
// what is made is possible for many seeds, and the people of the map keep what they have.

using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.FamilyLinks;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.MainLines;
using Worldbuilder.Model.MapDocument;
using Xunit;

namespace Worldbuilder.Model.Tests.FamilyLinkTests;

public sealed class FamilyLinkTests
{
    private static readonly LineSettings Settings = new LineSettings(LineageSettings.Medieval, NameLibrary.Empty, null, new SuccessionLaw(), PeopleAround.Nobody);

    private static Character Person(string id, Sex sex, double? birth, double? death, string? dynasty = null, string? father = null, string? mother = null)
    {
        return new Character(id, id)
        {
            Sex = sex,
            Birth = birth == null ? CharacterDate.Unknown : new CharacterDate(birth, ""),
            Death = death == null ? CharacterDate.Unknown : new CharacterDate(death, ""),
            LineageId = dynasty,
            FatherId = father,
            MotherId = mother,
        };
    }

    private static Marriage Wedding(string id, string one, string other, double? year)
    {
        return new Marriage(id, one, other) { Married = year == null ? CharacterDate.Unknown : new CharacterDate(year, "") };
    }

    private static CharacterBook Book(IEnumerable<Character> people, params Marriage[] marriages)
    {
        return new CharacterBook(people, marriages, new[] { new Lineage("ln-a", "Ash", new MapColour(1, 2, 3)), new Lineage("ln-b", "Birch", new MapColour(3, 2, 1)) });
    }

    // Two families: Robert, his sister Ada and their parents; Hugh alone; Olaf, two generations later.
    private static CharacterBook Map()
    {
        return Book(
            new[]
            {
                Person("Edwin", Sex.Male, 1000, 1060, "ln-a"),
                Person("Maud", Sex.Female, 1004, 1062),
                Person("Robert", Sex.Male, 1030, 1090, "ln-a", "Edwin", "Maud"),
                Person("Ada", Sex.Female, 1033, 1095, "ln-a", "Edwin", "Maud"),
                Person("Hugh", Sex.Male, 1032, 1088, "ln-b"),
                Person("Bertha", Sex.Female, 1034, 1099, "ln-b"),
                Person("Olaf", Sex.Male, 1092, 1150, "ln-b"),
                Person("Sven", Sex.Male, 1058, 1110, "ln-a"),
            },
            Wedding("mg-1", "Edwin", "Maud", 1025));
    }

    private static LinkRequest Request(CharacterBook book, string one, string other, long seed = 1)
    {
        return new LinkRequest(book, one, other, Settings, seed);
    }

    private static LinksFound Find(CharacterBook book, string one, string other, long seed = 1)
    {
        return LinkFinder.Find(Request(book, one, other, seed), TestContext.Current.CancellationToken);
    }

    [Fact]
    public void Two_men_of_two_families_are_linked_by_a_sister()
    {
        LinksFound found = Find(Map(), "Robert", "Hugh");
        Assert.Null(found.Today);
        LinkProposal sister = found.Proposals.Single(one => one.Idea == new LinkIdea(LinkRecipe.Wedding, "Ada", "Hugh"));
        Assert.Equal("Ada (sister of Robert) marries Hugh", sister.Title);
        Assert.Equal("Hugh is the husband of Ada, the sister of Robert", sister.After);
        Assert.Equal((FamilyLinkKind.Marriage, 3, 0), (sister.Kind, sister.Steps, sister.NewPeople));
        Assert.Equal(new PossibleYears(1049, 1087), sister.Years);
        LinkMade made = LinkMaker.Make(Request(Map(), "Robert", "Hugh"), sister.Idea, 1060, TestContext.Current.CancellationToken)!;
        Assert.Empty(made.Additions.People);
        Assert.Equal(1060, made.Additions.Marriages.Single().Married.Number);
        Assert.Null(LinkMaker.Make(Request(Map(), "Robert", "Hugh"), sister.Idea, 1088, TestContext.Current.CancellationToken));  // Hugh is dead
    }

    [Fact]
    public void A_man_and_a_woman_have_every_kind_of_link()
    {
        LinksFound found = Find(Map(), "Robert", "Bertha");
        Assert.Equal("", found.WhyNoWedding);
        Assert.Equal("Robert marries Bertha", found.Proposals[0].Title);
        Assert.Contains(found.Proposals, one => one.Kind == FamilyLinkKind.ChildTogether);
        Assert.Contains(found.Proposals, one => one.Kind == FamilyLinkKind.CommonAncestor);
        Assert.Equal(found.Proposals.Select(one => one.Kind).OrderBy(kind => kind), found.Proposals.Select(one => one.Kind));
        Assert.Equal(found.Proposals.Count, found.Proposals.Select(one => one.Title).Distinct().Count());
        Assert.All(found.Proposals.GroupBy(one => one.Kind), kind => Assert.True(kind.Count() <= LinkFinder.MostOfAKind));
    }

    [Fact]
    public void People_of_two_centuries_are_linked_by_a_line_of_new_people()
    {
        LinksFound found = Find(Map(), "Robert", "Olaf");
        Assert.Equal("Robert dies in 1090, before Olaf is grown up.", found.WhyNoWedding);
        LinkProposal line = found.Proposals.Single(one => one.Idea == new LinkIdea(LinkRecipe.Descendants, "Robert", "Olaf"));
        Assert.Equal(FamilyLinkKind.Descent, line.Kind);
        for (int seed = 1; seed <= 20; seed++)
        {
            LinkMade made = LinkMaker.Make(Request(Map(), "Robert", "Olaf", seed), line.Idea, null, TestContext.Current.CancellationToken)!;
            Character mother = made.Preview.Find(made.Preview.Find("Olaf")!.MotherId)!;
            Assert.Equal("ln-a", mother.LineageId);  // Olaf is a Birch: he descends from an Ash by a daughter
            Assert.Equal("ln-b", made.Preview.Find(made.Preview.Find("Olaf")!.FatherId)!.LineageId);
        }
    }

    [Fact]
    public void A_father_is_only_offered_when_the_dynasty_follows()
    {
        // Sven is an Ash: Robert can be his father. Olaf is a Birch: no Ash can.
        CharacterBook book = Map();
        LinkProposal father = Find(book, "Robert", "Sven").Proposals.Single(one => one.Idea == new LinkIdea(LinkRecipe.Parent, "Robert", "Sven"));
        Assert.Equal(("Sven becomes a child of Robert", FamilyLinkKind.Descent, 1), (father.Title, father.Kind, father.NewPeople));
        Assert.DoesNotContain(Find(book, "Sven", "Olaf").Proposals, one => one.Idea.Recipe == LinkRecipe.Parent && one.Idea.OneId == "Sven");
    }

    // Whatever the link and the seed: possible ages, one marriage at a time, dynasties by the law, and the map unchanged.
    [Fact]
    public void Everything_made_is_possible()
    {
        // In-laws (Hugh, by Ada), a divorce (Robert and Bertha), a wedding after the birth of a possible son (Sven).
        CharacterBook book = Map().WithMarriage(Wedding("mg-2", "Ada", "Hugh", 1055)).WithMarriage(Wedding("mg-3", "Robert", "Bertha", 1053) with { Divorced = new CharacterDate(1056, "") });
        book = Book(book.Characters.Append(Person("Joan", Sex.Female, 1036, 1100)), book.Marriages.Append(Wedding("mg-4", "Robert", "Joan", 1070)).ToArray());
        string[] ids = book.Characters.Select(person => person.Id).ToArray();
        int seed = 0;
        HashSet<LinkRecipe> seen = new HashSet<LinkRecipe>();
        for (int i = 0; i < ids.Length; i++)
        {
            for (int j = i + 1; j < ids.Length; j++)
            {
                foreach (LinkProposal proposal in Find(book, ids[i], ids[j]).Proposals)
                {
                    LinkMade? made = LinkMaker.Make(Request(book, ids[i], ids[j], ++seed), proposal.Idea, null, TestContext.Current.CancellationToken);
                    Assert.True(made != null, proposal.Title);
                    seen.Add(proposal.Idea.Recipe);
                    CheckPeople(book, made, proposal.Title);
                    Assert.NotEqual(KnownLink.Between(book, ids[i], ids[j])?.Words, proposal.After);  // something changed between them
                }
            }
        }

        Assert.Equal(System.Enum.GetValues<LinkRecipe>().Length, seen.Count);
    }

    [Fact]
    public void Nobody_is_offered_a_wedding_with_a_close_relative()
    {
        Assert.Empty(Find(Map(), "Robert", "Ada").Proposals);  // brother and sister: nothing is closer

        // Brothers-in-law: neither the same parents nor an adoption, which would make a brother of Ada's husband.
        CharacterBook inLaws = Map().WithMarriage(Wedding("mg-2", "Ada", "Hugh", 1055));
        LinksFound found = Find(inLaws, "Robert", "Hugh");
        Assert.DoesNotContain(found.Proposals, one => one.Kind == FamilyLinkKind.Adoption);
        Assert.DoesNotContain(found.Proposals, one => one.Steps == 2 && one.Kind == FamilyLinkKind.CommonAncestor);
    }

    [Fact]
    public void Divorced_people_can_marry_again()
    {
        CharacterBook book = Map().WithMarriage(Wedding("mg-2", "Robert", "Bertha", 1053) with { Divorced = new CharacterDate(1060, "") });
        LinksFound found = Find(book, "Robert", "Bertha");
        Assert.Equal("Bertha is the former wife of Robert", found.Today!.Words);
        LinkProposal again = found.Proposals[0];
        Assert.Equal(("Robert marries Bertha", "Bertha is the wife of Robert", 1061), (again.Title, again.After, again.Years!.First));
    }

    [Fact]
    public void A_son_born_long_before_a_wedding_gets_another_mother()
    {
        CharacterBook book = Book(Map().Characters.Append(Person("Joan", Sex.Female, 1036, 1100)), Wedding("mg-1", "Edwin", "Maud", 1025), Wedding("mg-2", "Robert", "Joan", 1070));
        LinkMade made = LinkMaker.Make(Request(book, "Robert", "Sven"), new LinkIdea(LinkRecipe.Parent, "Robert", "Sven"), null, TestContext.Current.CancellationToken)!;
        Assert.NotEqual("Joan", made.Preview.Find("Sven")!.MotherId);
        Assert.Single(made.Additions.People);
    }

    [Fact]
    public void The_list_is_the_same_for_every_seed_and_each_way_can_be_made()
    {
        LinksFound first = Find(Map(), "Robert", "Bertha", 1);
        Assert.Equal(first.Proposals, Find(Map(), "Robert", "Bertha", 77).Proposals);
        foreach (LinkProposal way in first.Proposals)
        {
            for (int seed = 2; seed < 8; seed++)
            {
                Assert.NotNull(LinkMaker.Make(Request(Map(), "Robert", "Bertha", seed), way.Idea, null, TestContext.Current.CancellationToken));
            }
        }
    }

    [Fact]
    public void A_child_together_is_not_born_beside_another_one()
    {
        CharacterBook book = Book(Map().Characters.Concat(new[] { 1052, 1054, 1056 }.Select(year => Person("C" + year, Sex.Male, year, 1100, null, null, "Bertha"))), Wedding("mg-1", "Edwin", "Maud", 1025));
        for (int seed = 1; seed <= 30; seed++)
        {
            LinkMade made = LinkMaker.Make(Request(book, "Robert", "Bertha", seed), new LinkIdea(LinkRecipe.ChildTogether, "Robert", "Bertha"), null, TestContext.Current.CancellationToken)!;
            Assert.DoesNotContain(book.ChildrenOf("Bertha", false), other => System.Math.Abs(other.Birth.Number!.Value - made.Additions.People[0].Birth.Number!.Value) <= 1);
        }
    }

    private static void CheckPeople(CharacterBook before, LinkMade made, string title)
    {
        CharacterBook after = made.Preview;
        LineageSettings numbers = LineageSettings.Medieval;
        foreach (Character old in before.Characters)
        {
            Character now = after.Find(old.Id)!;
            Assert.Equal((old.Name, old.YearsText, old.LineageId, old.Sex), (now.Name, now.YearsText, now.LineageId, now.Sex));
            Assert.True(old.FatherId == null || old.FatherId == now.FatherId, title);
            Assert.True(old.MotherId == null || old.MotherId == now.MotherId, title);
        }

        foreach (Character child in after.Characters)
        {
            foreach (Character parent in new[] { after.Find(child.FatherId), after.Find(child.MotherId) }.OfType<Character>())
            {
                double age = child.Birth.Number!.Value - parent.Birth.Number!.Value;
                Assert.True(age > numbers.MarriageAgeMin && age <= (parent.Sex == Sex.Female ? numbers.LastChildAge : 80), title + ": a parent aged " + age);
                Assert.True(parent.Death.Number >= child.Birth.Number - 1, title + ": a dead parent");
            }

            Marriage? wedding = after.MarriagesOf(child.FatherId ?? "").Find(one => one.Joins(child.MotherId ?? ""));
            Assert.True(child.OutOfWedlock || !(wedding?.Married.Number > child.Birth.Number), title + ": born before the wedding of the parents");

            string? byLaw = LineageInheritance.LineageOfChild(after, child.FatherId, child.MotherId, child.Birth.Number);
            Assert.True(byLaw == null || child.LineageId == null || byLaw == child.LineageId, title + ": dynasty of " + child.Id);
        }

        foreach (Character person in after.Characters)
        {
            double free = double.NegativeInfinity;
            foreach (Marriage marriage in after.MarriagesOf(person.Id))
            {
                Assert.True(marriage.Married.Number >= free, title + ": two marriages at once");
                Dictionary<string, int> ancestors = Kinship.AncestorsOf(after, person.Id, int.MaxValue);
                Assert.False(Kinship.AreCloseKin(ancestors, Kinship.AncestorsOf(after, marriage.OtherThan(person.Id), int.MaxValue)), title + ": married to a relative");
                Assert.True(marriage.Married.Number >= person.Birth.Number + numbers.MarriageAgeMin && marriage.Married.Number < person.Death.Number, title + ": wedding");
                free = marriage.Divorced.Number ?? System.Math.Min(person.Death.Number!.Value, after.Find(marriage.OtherThan(person.Id))!.Death.Number!.Value);
            }
        }
    }

    [Fact]
    public void Nobody_marries_twice_at_the_same_time()
    {
        // Hugh marries Joan in 1070, on the map: before, he would be married to Bertha when he does.
        CharacterBook book = Book(
            new[]
            {
                Person("Hugh", Sex.Male, 1032, 1088), Person("Joan", Sex.Female, 1050, 1080), Person("Bertha", Sex.Female, 1034, 1099),
                Person("Dora", Sex.Female, 1034, 1069), Person("Wulf", Sex.Male, 1030, 1099), Person("Child", Sex.Male, 1060, 1099, null, "Wulf", "Dora"),
            },
            Wedding("mg-1", "Hugh", "Joan", 1070));
        LineageSettings numbers = LineageSettings.Medieval;
        PossibleYears? Years(string one, string other) => WeddingWindow.Between(book, book.Find(one)!, book.Find(other)!, numbers).Years;
        Assert.Equal(new PossibleYears(1081, 1087), Years("Hugh", "Bertha"));
        Assert.Equal(new PossibleYears(1070, 1098), Years("Wulf", "Bertha"));  // after Dora, whose child he has
        Assert.Null(Years("Hugh", "Dora"));  // Dora is with Wulf until she dies
        Assert.Contains("is married to Wulf", WeddingWindow.Between(book, book.Find("Hugh")!, book.Find("Dora")!, numbers).Problem, System.StringComparison.Ordinal);
    }

    [Fact]
    public void The_link_of_today_is_said_in_words()
    {
        CharacterBook book = Map().WithMarriage(Wedding("mg-2", "Ada", "Hugh", 1055));
        Assert.Equal("Hugh is the husband of Ada, the sister of Robert", KnownLink.Between(book, "Robert", "Hugh")!.Words);
        Assert.Equal("Robert is the brother of Ada, the wife of Hugh", KnownLink.Between(book, "Hugh", "Robert")!.Words);
        Assert.Equal("Ada is the sister of Robert", KnownLink.Between(book, "Robert", "Ada")!.Words);
        Assert.Null(KnownLink.Between(book, "Robert", "Olaf"));
        CharacterBook adopted = book.WithAdoption(new AdoptionLink("Olaf", "Hugh"));
        Assert.Equal("Olaf is the adoptive son of Hugh", KnownLink.Between(adopted, "Hugh", "Olaf")!.Words);
    }

    [Theory]
    [InlineData(0, 1, "son")]
    [InlineData(0, 4, "great-great-grandson")]
    [InlineData(3, 0, "great-grandfather")]
    [InlineData(1, 1, "brother")]
    [InlineData(1, 3, "great-nephew")]
    [InlineData(2, 1, "uncle")]
    [InlineData(2, 2, "first cousin")]
    [InlineData(2, 3, "first cousin once removed")]
    [InlineData(4, 3, "second cousin once removed")]
    [InlineData(9, 0, "7-times-great-grandfather")]
    public void Every_blood_relative_has_a_word(int up, int down, string word)
    {
        Assert.Equal(word, BloodWords.Of(up, down, Sex.Male));
    }

    [Fact]
    public void What_cannot_be_looked_for_is_said()
    {
        CharacterBook book = Book(new[] { Person("Robert", Sex.Male, 1030, 1090), Person("Hugh", Sex.Male, null, null) });
        Assert.Equal("Choose two people.", LinkFinder.ProblemWith(book, "Robert", null));
        Assert.Equal("Choose two different people.", LinkFinder.ProblemWith(book, "Robert", "Robert"));
        Assert.Equal("Hugh has no year of birth: give them one first.", LinkFinder.ProblemWith(book, "Robert", "Hugh"));
        Assert.Throws<System.ArgumentException>(() => Find(book, "Robert", "Hugh"));
    }

    [Fact]
    public void A_link_without_new_people_is_kept_as_one_step()
    {
        MapEditor editor = Examples.ExampleWorld.Build();
        LinkRequest request = Request(editor.Characters, "ch-9", "ch-7");
        LinkIdea adoption = new LinkIdea(LinkRecipe.Adoption, "ch-9", "ch-7");
        LinkMade made = LinkMaker.Make(request, adoption, null, TestContext.Current.CancellationToken)!;
        CharacterBook before = editor.Characters;
        Assert.True(editor.Execute(new AddGeneratedPeopleCommand(made.Additions, "Link two people")).WasDone);
        Assert.Contains("ch-9", editor.Characters.Find("ch-7")!.AdoptiveParentIds);
        editor.Undo();
        Assert.Same(before, editor.Characters);
    }

    // One family of a few thousand people, all related: the list must still come at once.
    [Fact]
    public void Two_members_of_a_huge_family_do_not_take_long()
    {
        List<Character> people = new List<Character>();
        for (int i = 0; i < 4000; i++)
        {
            int generation = i / 200;
            string? father = generation == 0 ? null : "p" + (((generation - 1) * 200) + (i % 100 * 2));
            people.Add(Person("p" + i, i % 2 == 0 ? Sex.Male : Sex.Female, (generation * 28) + 100, (generation * 28) + 160, i % 200 < 100 ? "ln-a" : null, father));
        }

        System.Diagnostics.Stopwatch watch = System.Diagnostics.Stopwatch.StartNew();
        LinksFound found = Find(Book(people), "p3900", "p3851");
        TestContext.Current.TestOutputHelper!.WriteLine(watch.ElapsedMilliseconds + " ms, " + found.Proposals.Count + " ways");
        Assert.True(watch.Elapsed.TotalSeconds < 20);
        Assert.NotEmpty(found.Proposals);
    }
}
