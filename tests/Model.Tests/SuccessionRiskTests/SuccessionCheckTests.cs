// SuccessionCheckTests.cs
//
// WHAT: "Succession risks" (subset 1.17): each warning on the smallest family
// that causes it, and that a plain succession causes none.
//
// THE WORLD: two kingdoms, Arles and Berne; Arles has a vassal, Coire. King
// Alric of Arles (1000 to 1050) reigns from 1020. Each test adds his family.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.SuccessionRisks;
using Worldbuilder.Model.Time;
using Xunit;

namespace Worldbuilder.Model.Tests.SuccessionRiskTests;

public sealed class SuccessionCheckTests
{
    private static CancellationToken Stop
    {
        get { return TestContext.Current.CancellationToken; }
    }

    private static readonly MapColour Grey = new MapColour(100, 100, 100);

    private static Character Person(string id, Sex sex, double? birth, double? death, string? father = null, string? lineage = null)
    {
        return new Character(id, char.ToUpperInvariant(id[0]) + id[1..])
        {
            Sex = sex,
            Birth = birth == null ? CharacterDate.Unknown : new CharacterDate(birth.Value, ""),
            Death = death == null ? CharacterDate.Unknown : new CharacterDate(death.Value, ""),
            FatherId = father,
            LineageId = lineage,
        };
    }

    // The king and his family, with the rulers of the three states.
    private static CharacterBook World(params Character[] family)
    {
        List<Character> people = new List<Character> { Person("alric", Sex.Male, 1000, 1050, "odo", "ln-a"), Person("odo", Sex.Male, 970, 1020, null, "ln-a") };
        people.AddRange(family);
        Lineage[] houses =
        {
            new Lineage("ln-a", "Ash", Grey), new Lineage("ln-branch", "Birch", Grey) { FirstParentId = "ln-a" }, new Lineage("ln-far", "Cedar", Grey),
        };
        return new CharacterBook(people, new List<Marriage>(), houses)
            .WithFunction(new StateFunction("fn-arles", "st-arles", "King") { IsHeadOfState = true })
            .WithFunction(new StateFunction("fn-berne", "st-berne", "King") { IsHeadOfState = true })
            .WithFunction(new StateFunction("fn-coire", "st-coire", "Duke") { IsHeadOfState = true })
            .WithFunction(new StateFunction("fn-bishop", "st-berne", "Bishop"))
            .WithHolding(new Holding("hd-alric", "alric", "fn-arles") { Start = 1020 });
    }

    // Coire is under Arles, until 1040 when "free" is asked for.
    private static TimedAttributes States(bool coireFreeFrom1040 = false)
    {
        StateLinkChange[] changes = coireFreeFrom1040 ? new[] { new StateLinkChange("dt-1040", null, null) } : new StateLinkChange[0];
        PoliticalState[] states =
        {
            new PoliticalState("st-arles", "Arles", Grey, null, null, title: "Kingdom of"),
            new PoliticalState("st-berne", "Berne", Grey, null, null),
            new PoliticalState("st-coire", "Coire", Grey, "st-arles", "lk-vassal", linkChanges: changes),
        };
        AttributeDefinition attribute = AttributeDefinition.MakeStates("at-states", "States", new[] { new LinkKind("lk-vassal", "Vassal", false) }, states);
        return new TimedAttributes(AttributeBook.Empty.WithNewAttribute(attribute), Timeline.From(new[] { new HistoryDate("dt-1040", "1040", 1040) }), ChangeLog.Empty);
    }

    // The warnings of the end of Alric's reign, as "Title: text".
    private static List<string> AfterAlric(CharacterBook book, SuccessionLaw? law = null, TimedAttributes? timed = null)
    {
        CheckChoices choices = CheckChoices.Usual with { Law = law ?? new SuccessionLaw() };
        Succession found = SuccessionCheck.InHistory(book, timed ?? States(), choices, Stop).Single(one => one.Seat.Before.Id == "alric" && one.Office.Id == "fn-arles");
        return found.Warnings.Select(warning => warning.Title + ": " + warning.Text).ToList();
    }

    [Fact]
    public void A_grown_son_of_the_same_house_gives_no_warning()
    {
        CharacterBook book = World(
            Person("hugh", Sex.Male, 1025, 1080, "alric", "ln-a"), Person("ada", Sex.Female, 1022, 1080, "alric", "ln-a"), Person("gale", Sex.Male, 1027, 1080, "alric", "ln-a"));
        Assert.Empty(AfterAlric(book));
        Assert.Empty(AfterAlric(book.WithHolding(new Holding("hd-hugh", "hugh", "fn-arles") { Start = 1050 })));
    }

    [Fact]
    public void Nobody_left_is_a_crisis()
    {
        Assert.Equal(new[] { "No heir: Nobody alive can inherit from Alric." }, AfterAlric(World(Person("hugh", Sex.Male, 1025, 1049, "alric"))));
    }

    [Theory]
    [InlineData(1034, true)]   // 16 in 1050: of age
    [InlineData(1035, false)]
    public void An_heir_under_the_age_of_majority_is_a_child(int birth, bool ofAge)
    {
        List<string> warnings = AfterAlric(World(Person("hugh", Sex.Male, birth, 1080, "alric")));
        Assert.Equal(ofAge ? new string[0] : new[] { "Child heir: Hugh is aged 15." }, warnings);
    }

    [Fact]
    public void A_ruler_of_another_realm_is_a_foreign_heir()
    {
        CharacterBook book = World(Person("hugh", Sex.Male, 1025, 1080, "alric"));
        Assert.Equal(new[] { "Foreign ruler: Hugh already rules Berne." },
            AfterAlric(book.WithHolding(new Holding("hd-2", "hugh", "fn-berne") { Start = 1045 })));
        Assert.Equal(new[] { "Office abroad: Hugh is Bishop in Berne." },
            AfterAlric(book.WithHolding(new Holding("hd-2", "hugh", "fn-bishop") { Start = 1045 })));
        Assert.Empty(AfterAlric(book.WithHolding(new Holding("hd-2", "hugh", "fn-berne") { Start = 1040, End = 1045 })));  // no longer
    }

    [Fact]
    public void A_vassal_is_foreign_only_once_free()
    {
        CharacterBook book = World(Person("hugh", Sex.Male, 1025, 1080, "alric")).WithHolding(new Holding("hd-2", "hugh", "fn-coire") { Start = 1045 });
        Assert.Empty(AfterAlric(book));
        Assert.Equal(new[] { "Foreign ruler: Hugh already rules Coire." }, AfterAlric(book, timed: States(coireFreeFrom1040: true)));
    }

    [Fact]
    public void A_union_that_already_exists_is_not_announced_again()
    {
        CharacterBook book = World(Person("hugh", Sex.Male, 1025, 1080, "alric"))
            .WithHolding(new Holding("hd-2", "alric", "fn-berne") { Start = 1030 })
            .WithHolding(new Holding("hd-3", "hugh", "fn-berne") { Start = 1050 });
        Assert.Empty(AfterAlric(book));
    }

    [Fact]
    public void The_husband_or_wife_who_rules_abroad_is_named_while_they_are_married()
    {
        CharacterBook book = World(Person("hugh", Sex.Male, 1025, 1080, "alric"), Person("bertha", Sex.Female, 1026, 1080))
            .WithHolding(new Holding("hd-2", "bertha", "fn-berne") { Start = 1045 });
        Marriage marriage = new Marriage("mg-1", "hugh", "bertha") { Married = new CharacterDate(1046, "") };
        Assert.Equal(new[] { "Foreign marriage: Hugh is married to Bertha, who rules Berne." }, AfterAlric(book.WithMarriage(marriage)));
        Assert.Empty(AfterAlric(book.WithMarriage(marriage with { Divorced = new CharacterDate(1049, "") })));
    }

    [Theory]
    [InlineData("ln-far", 1)]
    [InlineData("ln-branch", 0)]  // a branch of the same house
    [InlineData(null, 0)]         // not known
    public void Another_house_is_a_foreign_inheritance(string? house, int expected)
    {
        List<string> warnings = AfterAlric(World(Person("hugh", Sex.Male, 1025, 1080, "alric", house)));
        Assert.Equal(expected, warnings.Count);
        Assert.All(warnings, warning => Assert.Equal("Other dynasty: Hugh is of Cedar, not Ash.", warning));
    }

    [Fact]
    public void A_daughter_and_a_brother_are_rivals_and_the_brother_may_be_a_foreign_king()
    {
        CharacterBook book = World(Person("ada", Sex.Female, 1022, 1080, "alric"), Person("bran", Sex.Male, 1003, 1070, "odo"))
            .WithHolding(new Holding("hd-2", "bran", "fn-berne") { Start = 1040 });
        Assert.Equal(new[]
        {
            "Foreign claim: Bran, who has a rival claim, rules Berne.",
            "Rival claim: Bran, brother, aged 47, would inherit if only men counted.",
        }, AfterAlric(book));

        // The other way round under "men only": the brother inherits, the daughter claims.
        List<string> menOnly = AfterAlric(book, new SuccessionLaw { Sexes = SuccessionSexes.MenOnly });
        Assert.Equal(new[] { "Foreign ruler: Bran already rules Berne.", "Rival claim: Ada, daughter, aged 28, would inherit if women counted too." }, menOnly);

        // Alike: nobody disputes a daughter.
        Assert.Empty(AfterAlric(book, new SuccessionLaw { Sexes = SuccessionSexes.Alike }));
    }

    [Fact]
    public void The_child_of_a_dead_elder_son_has_the_second_son_as_a_rival()
    {
        CharacterBook book = World(
            Person("edric", Sex.Male, 1022, 1045, "alric"), Person("fern", Sex.Male, 1030, 1080, "edric"),
            Person("gale", Sex.Male, 1025, 1080, "alric"), Person("dena", Sex.Female, 1021, 1080, "alric"));
        Assert.Equal(new[] { "Rival claim: Gale, son, aged 25, would inherit as a closer relative." }, AfterAlric(book));
        Assert.Empty(AfterAlric(book, new SuccessionLaw { Rule = SuccessionRule.ClosestRelative, Sexes = SuccessionSexes.Alike }));
    }

    [Fact]
    public void A_child_born_out_of_wedlock_is_a_rival_only_without_other_children()
    {
        Character hob = Person("hob", Sex.Male, 1020, 1090, "alric") with { OutOfWedlock = true };
        Character bran = Person("bran", Sex.Male, 1003, 1070, "odo");
        Assert.Equal(new[] { "Rival claim: Hob, son, aged 30, would inherit if birth out of wedlock did not count." }, AfterAlric(World(hob, bran)));
        Assert.Empty(AfterAlric(World(hob, bran, Person("hugh", Sex.Male, 1025, 1080, "alric"))));
        Assert.Equal(2, AfterAlric(World(hob)).Count);  // no heir, and the rival
    }

    [Fact]
    public void Cousins_are_distant_and_nephews_are_not()
    {
        Character dead = Person("dan", Sex.Male, 1005, 1040, "odo");
        Assert.Empty(AfterAlric(World(dead, Person("nigel", Sex.Male, 1025, 1080, "dan"))));
        CharacterBook book = World(dead, Person("nigel", Sex.Male, 1025, 1049, "dan"), Person("otto", Sex.Male, 1030, 1080, "nigel"));
        Assert.Equal(new[] { "Distant heir: Otto is only a great-nephew." }, AfterAlric(book));
    }

    [Fact]
    public void Twins_and_unknown_births_are_equal_claims()
    {
        Character hugh = Person("hugh", Sex.Male, 1025, 1080, "alric");
        Character son = Person("ivo", Sex.Male, 1045, 1090, "hugh");  // he stands between the twins in the line
        Assert.Equal(new[] { "Equal claims: Hugh and Gale were born in the same year." },
            AfterAlric(World(hugh, son, Person("gale", Sex.Male, 1025, 1080, "alric"))));
        Assert.Equal(new[] { "Equal claims: Hugh and Gale: nobody knows who is the elder." },
            AfterAlric(World(hugh, son, Person("gale", Sex.Male, null, 1080, "alric"))));
        Assert.Empty(AfterAlric(World(hugh, Person("ada", Sex.Female, 1025, 1080, "alric"))));  // men first: no doubt
    }

    [Fact]
    public void An_heir_passed_over_and_an_empty_throne_are_seen_in_history()
    {
        CharacterBook book = World(Person("hugh", Sex.Male, 1025, 1080, "alric", "ln-a"), Person("bran", Sex.Male, 1003, 1070, "odo", "ln-a"),
            Person("zeno", Sex.Male, 1000, 1070, null, "ln-far"));
        Assert.Equal(new[] { "Heir passed over: Bran took office, not Hugh (number 2 in line)." },
            AfterAlric(book.WithHolding(new Holding("hd-2", "bran", "fn-arles") { Start = 1050 })));
        Assert.Equal(new[]
        {
            "Other dynasty: Zeno is of Cedar, not Ash.",
            "Heir passed over: Zeno took office, not Hugh (not in line).",
            "Empty throne: Nobody held the office from 1050 to 1053.",
        }, AfterAlric(book.WithHolding(new Holding("hd-2", "zeno", "fn-arles") { Start = 1053 })));
        Assert.Empty(AfterAlric(book.WithHolding(new Holding("hd-2", "hugh", "fn-arles") { Start = 1051 })));
    }

    [Fact]
    public void One_year_looks_at_those_in_office_then_and_finds_the_heir_of_two_realms()
    {
        CharacterBook book = World(Person("hugh", Sex.Male, 1025, 1080, "alric") with { MotherId = "bertha" }, Person("bertha", Sex.Female, 1002, 1060))
            .WithHolding(new Holding("hd-2", "bertha", "fn-berne") { Start = 1030 });
        List<Succession> in1045 = SuccessionCheck.InYear(book, States(), CheckChoices.Usual, 1045, Stop);
        Assert.Equal(new[] { "alric", "bertha" }, in1045.Select(one => one.Seat.Before.Id));
        Assert.Equal("Hugh is also the heir of Berne.", Assert.Single(in1045[0].Warnings).Text);
        Assert.Equal("Hugh is also the heir of Arles.", Assert.Single(in1045[1].Warnings).Text);
        Assert.True(in1045[0].Warnings[0].IsForeign);
        Assert.Empty(SuccessionCheck.InYear(book, States(), CheckChoices.Usual, 1100, Stop));
        Assert.Equal("Child heir", SuccessionCheck.InYear(book, States(), CheckChoices.Usual, 1035, Stop)[0].Warnings.Last().Title);
    }

    [Fact]
    public void A_later_ruler_without_a_first_year_does_not_come_before_their_birth()
    {
        CharacterBook book = World(Person("hugh", Sex.Male, 1025, 1080, "alric"), Person("zeno", Sex.Male, 1100, 1150))
            .WithHolding(new Holding("hd-2", "hugh", "fn-arles") { Start = 1050 })
            .WithHolding(new Holding("hd-3", "zeno", "fn-arles"));
        Assert.Empty(AfterAlric(book));
        Succession afterHugh = SuccessionCheck.InHistory(book, States(), CheckChoices.Usual, Stop).Single(one => one.Seat.Before.Id == "hugh");
        Assert.Equal("Nobody held the office from 1080 to 1100.", afterHugh.Warnings.Last().Text);
    }

    [Fact]
    public void A_co_ruler_is_the_heir_of_the_other_and_an_empty_throne_of_two_seats_is_seen()
    {
        CharacterBook book = World(Person("hugh", Sex.Male, 1022, 1080, "alric"), Person("zeno", Sex.Male, 1060, 1120))
            .WithFunctionChanged(new StateFunction("fn-arles", "st-arles", "King") { IsHeadOfState = true, Seats = 2 })
            .WithHolding(new Holding("hd-2", "hugh", "fn-arles") { Start = 1040 })
            .WithHolding(new Holding("hd-3", "zeno", "fn-arles") { Start = 1090 });
        Assert.Empty(AfterAlric(book));
        Succession afterHugh = SuccessionCheck.InHistory(book, States(), CheckChoices.Usual, Stop).Single(one => one.Seat.Before.Id == "hugh");
        Assert.Equal(new[] { WarningKind.NoHeir, WarningKind.EmptyThrone }, afterHugh.Warnings.Select(warning => warning.Kind));
    }

    [Fact]
    public void Whoever_took_the_throne_later_is_judged_at_the_time_they_came()
    {
        CharacterBook book = World(Person("hugh", Sex.Male, 1025, 1080, "alric")).WithHolding(new Holding("hd-2", "hugh", "fn-arles") { Start = 1055 });
        List<string> until1052 = AfterAlric(book.WithHolding(new Holding("hd-3", "hugh", "fn-berne") { Start = 1040, End = 1052 }));
        Assert.DoesNotContain(until1052, warning => warning.StartsWith("Foreign", StringComparison.Ordinal));
        List<string> from1052 = AfterAlric(book.WithHolding(new Holding("hd-3", "hugh", "fn-berne") { Start = 1052 }));
        Assert.Contains("Foreign ruler: Hugh already rules Berne.", from1052);
    }

    [Fact]
    public void False_rivals_are_left_out()
    {
        // A great-grandson in the direct line against the king's brother: not the dispute of "a closer relative".
        CharacterBook direct = World(Person("edric", Sex.Male, 1015, 1045, "alric"), Person("fern", Sex.Male, 1025, 1048, "edric"),
            Person("gale", Sex.Male, 1030, 1090, "fern"), Person("bran", Sex.Male, 1003, 1070, "odo"));
        Assert.Empty(AfterAlric(direct));

        // Under "men only", a daughter born in wedlock still means that the child born outside is not alone.
        CharacterBook daughter = World(Person("ada", Sex.Female, 1022, 1080, "alric"), Person("bran", Sex.Male, 1003, 1070, "odo"),
            Person("hob", Sex.Male, 1020, 1090, "alric") with { OutOfWedlock = true });
        Assert.DoesNotContain(AfterAlric(daughter, new SuccessionLaw { Sexes = SuccessionSexes.MenOnly }), warning => warning.Contains("Hob", StringComparison.Ordinal));

        // A half-brother through the mother comes after the father's whole line, whatever his age.
        CharacterBook half = World(Person("bran", Sex.Male, 1003, 1070, "odo") with { MotherId = "olga" }, Person("olga", Sex.Female, 975, 1030),
            Person("carl", Sex.Male, null, 1070) with { MotherId = "olga" });
        half = half.WithChanged(half.Find("alric")! with { MotherId = "olga" });
        Assert.Empty(AfterAlric(half));
    }

    [Fact]
    public void Two_holdings_that_end_with_one_death_are_one_succession()
    {
        CharacterBook book = World(Person("hugh", Sex.Male, 1025, 1080, "alric")).WithHolding(new Holding("hd-2", "alric", "fn-arles") { Start = 1030 });
        Assert.Single(SuccessionCheck.InHistory(book, States(), CheckChoices.Usual, Stop));
    }

    [Fact]
    public void Other_offices_count_only_when_asked_and_states_that_are_gone_never()
    {
        CharacterBook book = World(Person("hugh", Sex.Male, 1025, 1080, "alric"))
            .WithFunction(new StateFunction("fn-council", "st-arles", "Council") { Seats = 2 })
            .WithFunction(new StateFunction("fn-gone", "st-gone", "King") { IsHeadOfState = true })
            .WithHolding(new Holding("hd-2", "alric", "fn-gone") { Start = 1020 })
            .WithHolding(new Holding("hd-3", "alric", "fn-council") { Start = 1020 })
            .WithHolding(new Holding("hd-4", "hugh", "fn-council") { Start = 1045 });
        Assert.Single(SuccessionCheck.InHistory(book, States(), CheckChoices.Usual, Stop));
        List<Succession> all = SuccessionCheck.InHistory(book, States(), CheckChoices.Usual with { RulersOnly = false }, Stop);
        Assert.Equal(3, all.Count);
        Succession council = all.Single(one => one.Office.Id == "fn-council" && one.Seat.Before.Id == "alric");
        Assert.Null(council.Heir);   // his son already has the other seat
        Assert.Null(council.Taker);  // several seats: nobody can say who took his
    }

    [Fact]
    public void Someone_who_goes_on_in_office_leaves_nothing_to_inherit()
    {
        CharacterBook book = World(Person("hugh", Sex.Male, 1025, 1080, "alric"))
            .WithHoldingChanged(new Holding("hd-alric", "alric", "fn-arles") { Start = 1020, End = 1030 })
            .WithHolding(new Holding("hd-2", "alric", "fn-arles") { Start = 1030 });
        Assert.Equal(1050, Assert.Single(SuccessionCheck.InHistory(book, States(), CheckChoices.Usual, Stop)).Seat.At);
    }

    // 20 states of 20 rulers each, all of one family of 1,000 people.
    [Fact]
    public void A_large_world_is_checked_quickly()
    {
        List<Character> people = new List<Character> { Person("root", Sex.Male, 0, 60) };
        for (int i = 0; i < 1000; i++)
        {
            Character father = people[i / 2];
            double birth = father.Birth.Number!.Value + 25;
            people.Add(Person("p" + i, i % 3 == 0 ? Sex.Female : Sex.Male, birth, birth + 50, father.Id));
        }

        CharacterBook book = new CharacterBook(people, new List<Marriage>(), new List<Lineage>());
        List<PoliticalState> states = new List<PoliticalState>();
        for (int s = 0; s < 20; s++)
        {
            states.Add(new PoliticalState("st-" + s, "State " + s, Grey, null, null));
            book = book.WithFunction(new StateFunction("fn-" + s, "st-" + s, "King") { IsHeadOfState = true });
            for (int r = 0; r < 20; r++)
            {
                Character ruler = people[1 + (s * 20) + r];
                book = book.WithHolding(new Holding("hd-" + s + "-" + r, ruler.Id, "fn-" + s) { Start = ruler.Birth.Number + 20 });
            }
        }

        TimedAttributes timed = new TimedAttributes(AttributeBook.Empty.WithNewAttribute(AttributeDefinition.MakeStates("at-s", "States", new LinkKind[0], states)), Timeline.Empty, ChangeLog.Empty);
        Stopwatch watch = Stopwatch.StartNew();
        List<Succession> found = SuccessionCheck.InHistory(book, timed, CheckChoices.Usual, Stop);
        TestContext.Current.TestOutputHelper?.WriteLine(watch.ElapsedMilliseconds + " ms for " + found.Count);
        Assert.InRange(found.Count, 200, 400);
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(30), "took " + watch.Elapsed);
    }
}
