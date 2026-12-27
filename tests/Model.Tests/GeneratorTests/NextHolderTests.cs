// NextHolderTests.cs
//
// WHAT: the "next holder" generator: which seat waits (Vacancy.cs), the line of
// succession for each rule (BloodLine.cs, NextHolder.cs), the people made up
// when nobody is left (HeirMaker.cs), and the one-step command.
//
// THE FAMILY: old King Alric (1000 to 1050) has a father, Odo, a brother, Bran (with a son,
// Cole), and three children: Dena (1022), Edric (1025, dead in 1045, with a
// daughter Fern) and Gale (1030); and Hob, out of wedlock (1020).

using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.MapDocument;
using Xunit;

namespace Worldbuilder.Model.Tests.GeneratorTests;

public sealed class NextHolderTests
{
    private static Character Person(string id, Sex sex, double? birth, double? death, string? father = null, string? lineage = "ln-a")
    {
        return new Character(id, id)
        {
            Sex = sex,
            Birth = birth == null ? CharacterDate.Unknown : new CharacterDate(birth.Value, ""),
            Death = death == null ? CharacterDate.Unknown : new CharacterDate(death.Value, ""),
            FatherId = father,
            LineageId = lineage,
        };
    }

    private static CharacterBook Family()
    {
        Character[] people =
        {
            Person("odo", Sex.Male, 975, 1030),
            Person("alric", Sex.Male, 1000, 1050, "odo"),
            Person("bran", Sex.Male, 1003, 1070, "odo"),
            Person("cole", Sex.Male, 1028, 1080, "bran"),
            Person("hob", Sex.Male, 1020, 1090, "alric") with { OutOfWedlock = true },
            Person("dena", Sex.Female, 1022, 1080, "alric"),
            Person("edric", Sex.Male, 1025, 1045, "alric"),
            Person("fern", Sex.Female, 1044, 1100, "edric"),
            Person("gale", Sex.Male, 1030, 1085, "alric"),
            Person("stranger", Sex.Male, 990, 1060, null, null),
            Person("undated", Sex.Male, null, null, null),
        };
        return new CharacterBook(people, new List<Marriage>(), new[] { new Lineage("ln-a", "Ash", new MapColour(1, 2, 3)) })
            .WithFunction(new StateFunction("fn-king", "st-a", "King"))
            .WithFunction(new StateFunction("fn-council", "st-a", "Council") { Seats = 3 })
            .WithHolding(new Holding("hd-1", "alric", "fn-king") { Start = 1030 });
    }

    private static string Line(CharacterBook book, SuccessionLaw law, int seed = 1)
    {
        Vacancy vacancy = Vacancy.Find(book, "fn-king").Found!;
        return string.Join(" ", NextHolder.LineOf(book, vacancy, law, new SeededRandom(seed)).Select(person => person.Id));
    }

    private static NewPeople Medieval { get; } = new NewPeople(LineageSettings.Medieval, NameLibrary.Empty, null);

    [Theory]
    [InlineData(SuccessionRule.EldestChild, SuccessionSexes.Alike, "dena fern gale bran cole")]
    [InlineData(SuccessionRule.EldestChild, SuccessionSexes.MenFirst, "fern gale dena bran cole")]  // the dead Edric's daughter stands for him
    [InlineData(SuccessionRule.EldestChild, SuccessionSexes.MenOnly, "gale bran cole")]
    [InlineData(SuccessionRule.EldestChild, SuccessionSexes.WomenFirst, "dena fern gale bran cole")]
    [InlineData(SuccessionRule.YoungestChild, SuccessionSexes.Alike, "gale fern dena bran cole")]
    [InlineData(SuccessionRule.ClosestRelative, SuccessionSexes.Alike, "dena gale bran fern cole")]
    [InlineData(SuccessionRule.BrothersFirst, SuccessionSexes.MenFirst, "bran gale dena cole fern")]
    [InlineData(SuccessionRule.EldestOfDynasty, SuccessionSexes.Alike, "bran dena cole gale fern")]
    [InlineData(SuccessionRule.EldestOfDynasty, SuccessionSexes.WomenOnly, "dena fern")]
    [InlineData(SuccessionRule.Stranger, SuccessionSexes.Alike, "")]
    public void Each_rule_gives_its_line(SuccessionRule rule, SuccessionSexes sexes, string expected)
    {
        Assert.Equal(expected, Line(Family(), new SuccessionLaw { Rule = rule, Sexes = sexes }));
    }

    [Fact]
    public void Age_and_wedlock_leave_people_out_or_let_them_in()
    {
        SuccessionLaw law = new SuccessionLaw { Sexes = SuccessionSexes.Alike };
        Assert.Equal("dena gale bran cole", Line(Family(), law with { YoungestAge = 16 }));  // Fern is 6
        Assert.Equal("hob dena fern gale bran cole", Line(Family(), law with { OutOfWedlock = true }));
    }

    [Fact]
    public void Adopted_children_count_only_when_the_law_says_so()
    {
        CharacterBook book = Family().WithAdded(Person("ivo", Sex.Male, 1010, 1100) with { AdoptiveParentIds = new[] { "alric" } });
        SuccessionLaw law = new SuccessionLaw { Sexes = SuccessionSexes.Alike };
        Assert.StartsWith("dena fern gale", Line(book, law with { Adopted = false }));
        Assert.DoesNotContain("ivo", Line(book, law with { Adopted = false }));
        Assert.Contains("ivo", Line(book, law));
    }

    [Fact]
    public void An_election_draws_among_those_who_were_there()
    {
        HashSet<string> elected = new HashSet<string>();
        for (int seed = 1; seed <= 100; seed++)
        {
            elected.Add(Line(Family(), new SuccessionLaw { Rule = SuccessionRule.ElectedFromEveryone, Sexes = SuccessionSexes.MenOnly, YoungestAge = 16 }, seed).Split(' ')[0]);
        }

        // Out of wedlock counts in no election among everyone; someone without dates is never drawn.
        Assert.Equal(new[] { "bran", "cole", "gale", "hob", "stranger" }, elected.Order());
    }

    [Fact]
    public void Someone_added_elsewhere_does_not_change_who_is_elected()
    {
        SuccessionLaw law = new SuccessionLaw { Rule = SuccessionRule.ElectedFromEveryone };
        CharacterBook more = Family().WithAdded(Person("new", Sex.Male, 1000, 1080, null, null));
        for (int seed = 1; seed <= 100; seed++)
        {
            Assert.Equal(Line(Family(), law, seed), Line(more, law, seed).Replace(" new", "").Replace("new ", ""));
        }
    }

    [Fact]
    public void Relatives_who_married_each_other_count_by_their_nearest_way()
    {
        // Ulf is the king's grandson through Dena (2 steps) and his great-grandson through Edric (3 steps).
        CharacterBook book = Family().WithAdded(Person("dena-husband", Sex.Male, 1040, 1100, "edric"))
            .WithAdded(Person("ulf", Sex.Male, 1049, 1100, "dena-husband") with { MotherId = "dena" });
        SuccessionLaw law = new SuccessionLaw { Rule = SuccessionRule.ClosestRelative, Sexes = SuccessionSexes.MenFirst };
        Assert.Equal("dena gale bran dena-husband fern ulf cole", Line(book, law));
        Assert.Equal("bran gale dena cole dena-husband ulf fern", Line(book, law with { Rule = SuccessionRule.BrothersFirst }));
    }

    [Fact]
    public void The_husband_of_a_holder_of_unknown_sex_is_the_father()
    {
        CharacterBook book = Family().WithAdded(Person("robin", Sex.Unknown, 1000, 1080)).WithAdded(Person("husband", Sex.Male, 1000, 1080, null, null))
            .WithMarriage(new Marriage("mr-1", "robin", "husband") { Married = new CharacterDate(1021, "") })
            .WithHolding(new Holding("hd-2", "robin", "fn-king") { Start = 1050 });
        Character heir = NextHolder.Invent(book, Vacancy.Find(book, "fn-king").Found!, new SuccessionLaw(), Medieval, new SeededRandom(1)).Person;
        Assert.Equal("husband", heir.FatherId);
        Assert.Equal("robin", heir.MotherId);
    }

    [Fact]
    public void The_seat_waits_after_the_last_one_who_left()
    {
        CharacterBook book = Family();
        Assert.Equal(new Vacancy("fn-king", book.Find("alric")!, 1050), Vacancy.Find(book, "fn-king").Found);

        // An abdication: the end counts, not the death; Alric, still alive, does not follow himself.
        CharacterBook abdicated = book.WithHoldingChanged(book.FindHolding("hd-1")! with { End = 1040 });
        Assert.Equal(1040, Vacancy.Find(abdicated, "fn-king").Found!.At);
        Assert.DoesNotContain("alric", Line(abdicated, new SuccessionLaw { Rule = SuccessionRule.ElectedFromEveryone }));

        CharacterBook replaced = book.WithHolding(new Holding("hd-2", "undated", "fn-king") { Start = 1050 });
        Assert.Contains("still in office", Vacancy.Find(replaced, "fn-king").Problem);
        Assert.Contains("Nobody", Vacancy.Find(book, "fn-council").Problem);
    }

    [Fact]
    public void A_council_is_filled_seat_after_seat()
    {
        CharacterBook book = Family()
            .WithHolding(new Holding("c-1", "odo", "fn-council") { Start = 1000 })       // dies 1030
            .WithHolding(new Holding("c-2", "bran", "fn-council") { Start = 1010 })      // dies 1070
            .WithHolding(new Holding("c-3", "stranger", "fn-council") { Start = 1010 }); // dies 1060
        Appointments made = NextHolder.Appoint(book, "fn-council", null, 3, new SuccessionLaw { Rule = SuccessionRule.Stranger }, Medieval, new SeededRandom(3));
        Assert.Equal(1030, made.Holdings[0].Start);
        Assert.Equal(3, made.Holdings.Count);
        Assert.True(made.Holdings[1].Start <= made.Holdings[2].Start);
        CharacterEdit edit = new AppointHoldersCommand(made.People, made.Holdings).Apply(book);
        Assert.Null(edit.RefusalReason);
    }

    [Fact]
    public void A_new_heir_is_a_child_of_the_holder_alive_and_old_enough()
    {
        CharacterBook book = Family().WithAdded(Person("wife", Sex.Female, 1004, 1060, null, null)).WithMarriage(new Marriage("mr-1", "alric", "wife") { Married = new CharacterDate(1021, "") });
        Vacancy vacancy = Vacancy.Find(book, "fn-king").Found!;
        SuccessionLaw law = new SuccessionLaw { YoungestAge = 10 };
        for (int seed = 1; seed <= 200; seed++)
        {
            Character heir = NextHolder.Invent(book, vacancy, law, Medieval, new SeededRandom(seed)).Person;
            Assert.Equal("alric", heir.FatherId);
            Assert.Equal("wife", heir.MotherId);
            Assert.Equal("ln-a", heir.LineageId);
            Assert.Equal(Sex.Male, heir.Sex);
            Assert.InRange(heir.Birth.Number!.Value, 1021, 1040);
            Assert.True(LifeSpan.IsAliveAt(heir, 1050));
            Assert.InRange(heir.Death.Number!.Value - heir.Birth.Number.Value, 40, 75);
            Assert.Equal("son", KinWords.Of(book, heir, vacancy.Before));
        }
    }

    [Fact]
    public void A_queen_is_the_mother_and_a_holder_dead_as_a_child_leaves_a_distant_relative()
    {
        CharacterBook book = Family().WithHolding(new Holding("hd-2", "dena", "fn-king") { Start = 1050 });
        Character heir = NextHolder.Invent(book, Vacancy.Find(book, "fn-king").Found!, new SuccessionLaw(), Medieval, new SeededRandom(1)).Person;
        Assert.Equal("dena", heir.MotherId);
        Assert.Null(heir.FatherId);

        CharacterBook young = Family().WithAdded(Person("boy", Sex.Male, 1045, 1052, null))
            .WithHolding(new Holding("hd-2", "boy", "fn-king") { Start = 1050 });
        Character relative = NextHolder.Invent(young, Vacancy.Find(young, "fn-king").Found!, new SuccessionLaw(), Medieval, new SeededRandom(1)).Person;
        Assert.Empty(relative.AllParentIds());
        Assert.Equal("ln-a", relative.LineageId);
        Assert.InRange(LifeSpan.AgeAt(relative, 1052)!.Value, 16, 30);
    }

    [Fact]
    public void Twenty_holders_follow_each_other_and_one_undo_step_adds_them()
    {
        for (int seed = 1; seed <= 30; seed++)
        {
            CharacterBook book = Family();
            Appointments made = NextHolder.Appoint(book, "fn-king", null, 20, new SuccessionLaw(), Medieval, new SeededRandom(seed));
            Assert.Equal("", made.Problem);
            Assert.Equal(20, made.Holdings.Count);
            Assert.Equal("fern", made.Holdings[0].CharacterId);
            CharacterEdit edit = new AppointHoldersCommand(made.People, made.Holdings).Apply(book);
            Assert.Null(edit.RefusalReason);

            // Nobody holds the throne twice, and it is never empty nor shared.
            Assert.Equal(20, made.Holdings.Select(holding => holding.CharacterId).Distinct().Count());
            for (double year = 1030; year < made.Holdings[^1].Start; year++)
            {
                Assert.Single(edit.Book!.HoldersAt("fn-king", year));
            }
        }
    }

    [Fact]
    public void Appointing_stops_at_someone_without_a_death()
    {
        CharacterBook book = Family();
        Appointments made = NextHolder.Appoint(book, "fn-king", book.Find("undated"), 5, new SuccessionLaw(), Medieval, new SeededRandom(1));
        Assert.Single(made.Holdings);
        Assert.Contains("undated is still in office", made.Problem);
    }
}
