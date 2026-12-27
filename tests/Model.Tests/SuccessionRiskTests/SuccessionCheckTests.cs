// SuccessionCheckTests.cs
//
// WHAT: "Succession risks" (subset 1.17): each warning on the smallest family
// that causes it, and that a plain succession causes none; which successions of
// the map are looked at; the law of each office.
//
// THE WORLD: two kingdoms, Arles and Berne; Arles has a vassal, Coire. King
// Alric of Arles (1000 to 1050) reigns from 1020. Each test adds his family and
// says who took the throne after him.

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

    // The same, once somebody has taken the throne of Arles.
    private static CharacterBook Took(CharacterBook book, string who, double start = 1050)
    {
        return book.WithHolding(new Holding("hd-next", who, "fn-arles") { Start = start });
    }

    // The succession after Alric.
    private static Succession After(CharacterBook book, SuccessionLaw? law = null, TimedAttributes? timed = null)
    {
        CheckChoices choices = CheckChoices.Usual with { UsualLaw = law ?? new SuccessionLaw() };
        return SuccessionCheck.Of(book, timed ?? States(), choices, Stop).Single(one => one.Seat.Before.Id == "alric" && one.Office.Id == "fn-arles");
    }

    // Its warnings, as "Title: text".
    private static List<string> AfterAlric(CharacterBook book, SuccessionLaw? law = null, TimedAttributes? timed = null)
    {
        return After(book, law, timed).Warnings.Select(warning => warning.Title + ": " + warning.Text).ToList();
    }

    [Fact]
    public void A_grown_son_of_the_same_house_gives_no_warning()
    {
        CharacterBook book = World(
            Person("hugh", Sex.Male, 1025, 1080, "alric", "ln-a"), Person("ada", Sex.Female, 1022, 1080, "alric", "ln-a"), Person("gale", Sex.Male, 1027, 1080, "alric", "ln-a"));
        Assert.Empty(AfterAlric(Took(book, "hugh")));
    }

    [Fact]
    public void A_ruler_whom_nobody_has_followed_yet_is_not_judged()
    {
        Assert.Empty(SuccessionCheck.Of(World(Person("hugh", Sex.Male, 1025, 1080, "alric")), States(), CheckChoices.Usual, Stop));
    }

    [Fact]
    public void Nobody_left_is_a_crisis()
    {
        CharacterBook book = World(Person("hugh", Sex.Male, 1025, 1049, "alric"), Person("zeno", Sex.Male, 1010, 1080));
        Assert.Equal(new[] { "No heir: Nobody alive could inherit from Alric." }, AfterAlric(Took(book, "zeno")));

        CharacterBook noDynasty = book.WithChanged(book.Find("alric")! with { LineageId = null });
        Assert.Equal(new[] { "No heir: Alric belonged to no dynasty." }, AfterAlric(Took(noDynasty, "zeno"), new SuccessionLaw { Rule = SuccessionRule.EldestOfDynasty }));
    }

    [Theory]
    [InlineData(1034, 1050, null)]   // 16: of age
    [InlineData(1035, 1050, "15")]
    [InlineData(1035, 1051, null)]   // of age when he came, a year later
    public void Whoever_comes_under_the_age_of_majority_is_a_child(int birth, int start, string? age)
    {
        List<string> warnings = AfterAlric(Took(World(Person("hugh", Sex.Male, birth, 1080, "alric")), "hugh", start));
        Assert.Equal(age == null ? new string[0] : new[] { "Child heir: Hugh came to office aged " + age + "." }, warnings);
    }

    [Fact]
    public void A_ruler_of_another_realm_is_a_foreign_heir()
    {
        CharacterBook book = Took(World(Person("hugh", Sex.Male, 1025, 1080, "alric")), "hugh");
        Assert.Equal(new[] { "Foreign ruler: Hugh already ruled Berne." },
            AfterAlric(book.WithHolding(new Holding("hd-2", "hugh", "fn-berne") { Start = 1045 })));
        Assert.Equal(new[] { "Office abroad: Hugh was Bishop in Berne." },
            AfterAlric(book.WithHolding(new Holding("hd-2", "hugh", "fn-bishop") { Start = 1045 })));
        Assert.Empty(AfterAlric(book.WithHolding(new Holding("hd-2", "hugh", "fn-berne") { Start = 1040, End = 1045 })));  // no longer
    }

    [Fact]
    public void A_vassal_is_foreign_only_once_free()
    {
        CharacterBook book = Took(World(Person("hugh", Sex.Male, 1025, 1080, "alric")), "hugh").WithHolding(new Holding("hd-2", "hugh", "fn-coire") { Start = 1045 });
        Assert.Empty(AfterAlric(book));
        Assert.Equal(new[] { "Foreign ruler: Hugh already ruled Coire." }, AfterAlric(book, timed: States(coireFreeFrom1040: true)));
    }

    [Fact]
    public void A_union_that_already_exists_is_not_announced_again()
    {
        CharacterBook book = Took(World(Person("hugh", Sex.Male, 1025, 1080, "alric")), "hugh")
            .WithHolding(new Holding("hd-2", "alric", "fn-berne") { Start = 1030 })
            .WithHolding(new Holding("hd-3", "hugh", "fn-berne") { Start = 1050 });
        Assert.Empty(AfterAlric(book));
    }

    [Fact]
    public void The_husband_or_wife_who_rules_abroad_is_named_while_they_are_married()
    {
        CharacterBook book = Took(World(Person("hugh", Sex.Male, 1025, 1080, "alric"), Person("bertha", Sex.Female, 1026, 1080)), "hugh")
            .WithHolding(new Holding("hd-2", "bertha", "fn-berne") { Start = 1045 });
        Marriage marriage = new Marriage("mg-1", "hugh", "bertha") { Married = new CharacterDate(1046, "") };
        Assert.Equal(new[] { "Foreign marriage: Hugh was married to Bertha, who ruled Berne." }, AfterAlric(book.WithMarriage(marriage)));
        Assert.Empty(AfterAlric(book.WithMarriage(marriage with { Divorced = new CharacterDate(1049, "") })));
    }

    [Theory]
    [InlineData("ln-far", 1)]
    [InlineData("ln-branch", 0)]  // a branch of the same house
    [InlineData(null, 0)]         // not known
    public void Another_house_is_a_foreign_inheritance(string? house, int expected)
    {
        List<string> warnings = AfterAlric(Took(World(Person("hugh", Sex.Male, 1025, 1080, "alric", house)), "hugh"));
        Assert.Equal(expected, warnings.Count);
        Assert.All(warnings, warning => Assert.Equal("Other dynasty: Hugh was of Cedar, not Ash.", warning));
    }

    [Fact]
    public void A_daughter_and_a_brother_are_rivals_and_the_brother_may_be_a_foreign_king()
    {
        CharacterBook book = World(Person("ada", Sex.Female, 1022, 1080, "alric"), Person("bran", Sex.Male, 1003, 1070, "odo"))
            .WithHolding(new Holding("hd-2", "bran", "fn-berne") { Start = 1040 });
        Assert.Equal(new[]
        {
            "Foreign claim: Bran, who had a rival claim, ruled Berne.",
            "Rival claim: Bran, brother, aged 47, would have inherited if only men counted.",
        }, AfterAlric(Took(book, "ada")));

        // The brother takes the throne against the law: his claim explains it, and is not written twice.
        Assert.Equal(new[]
        {
            "Foreign ruler: Bran already ruled Berne.",
            "Heir passed over: Bran took office, not Ada (number 2 in line; the first if only men counted).",
        }, AfterAlric(Took(book, "bran")));

        // Under "men only" it is his by right, and the daughter claims.
        SuccessionLaw menOnly = new SuccessionLaw { Sexes = SuccessionSexes.MenOnly };
        Assert.Equal(new[] { "Foreign ruler: Bran already ruled Berne.", "Rival claim: Ada, daughter, aged 28, would have inherited if women counted too." },
            AfterAlric(Took(book, "bran"), menOnly));

        // Ada takes it against that law: the lawful heir ruled Berne.
        Assert.Equal(new[] { "Foreign claim: Bran, the lawful heir, ruled Berne.", "Heir passed over: Ada took office, not Bran (not in line; the first if women counted too)." },
            AfterAlric(Took(book, "ada"), menOnly));

        // Alike: nobody disputes a daughter.
        Assert.Empty(AfterAlric(Took(book, "ada"), new SuccessionLaw { Sexes = SuccessionSexes.Alike }));
    }

    [Fact]
    public void The_child_of_a_dead_elder_son_has_the_second_son_as_a_rival()
    {
        CharacterBook book = Took(World(
            Person("edric", Sex.Male, 1022, 1045, "alric"), Person("fern", Sex.Male, 1030, 1080, "edric"),
            Person("gale", Sex.Male, 1025, 1080, "alric"), Person("dena", Sex.Female, 1021, 1080, "alric")), "fern");
        Assert.Equal(new[] { "Rival claim: Gale, son, aged 25, would have inherited as a closer relative." }, AfterAlric(book));
        SuccessionLaw closest = new SuccessionLaw { Rule = SuccessionRule.ClosestRelative, Sexes = SuccessionSexes.Alike };
        Assert.Equal(new[] { "Heir passed over: Fern took office, not Dena (number 3 in line)." }, AfterAlric(book, closest));
    }

    [Fact]
    public void A_child_born_out_of_wedlock_is_a_rival_only_without_other_children()
    {
        Character hob = Person("hob", Sex.Male, 1020, 1090, "alric") with { OutOfWedlock = true };
        Character bran = Person("bran", Sex.Male, 1003, 1070, "odo");
        Assert.Equal(new[] { "Rival claim: Hob, son, aged 30, would have inherited if birth out of wedlock did not count." }, AfterAlric(Took(World(hob, bran), "bran")));
        Assert.Empty(AfterAlric(Took(World(hob, bran, Person("hugh", Sex.Male, 1025, 1080, "alric")), "hugh")));
        Assert.Equal(new[] { "No heir: Nobody alive could inherit from Alric." }, AfterAlric(Took(World(hob), "hob")));
    }

    [Fact]
    public void Cousins_are_distant_and_nephews_are_not()
    {
        Character dead = Person("dan", Sex.Male, 1005, 1040, "odo");
        Assert.Empty(AfterAlric(Took(World(dead, Person("nigel", Sex.Male, 1025, 1080, "dan")), "nigel")));
        CharacterBook book = World(dead, Person("nigel", Sex.Male, 1025, 1049, "dan"), Person("otto", Sex.Male, 1030, 1080, "nigel"));
        Assert.Equal(new[] { "Distant heir: Otto was only a great-nephew." }, AfterAlric(Took(book, "otto")));
    }

    [Fact]
    public void Twins_and_unknown_births_are_equal_claims()
    {
        Character hugh = Person("hugh", Sex.Male, 1025, 1080, "alric");
        Character son = Person("ivo", Sex.Male, 1045, 1090, "hugh");  // he stands between the twins in the line
        Assert.Equal(new[] { "Equal claims: Hugh and Gale were born in the same year." },
            AfterAlric(Took(World(hugh, son, Person("gale", Sex.Male, 1025, 1080, "alric")), "hugh")));
        Assert.Equal(new[] { "Equal claims: Hugh and Gale: nobody knows who was the elder." },
            AfterAlric(Took(World(hugh, son, Person("gale", Sex.Male, null, 1080, "alric")), "hugh")));
        Assert.Empty(AfterAlric(Took(World(hugh, Person("ada", Sex.Female, 1025, 1080, "alric")), "hugh")));  // men first: no doubt
    }

    [Fact]
    public void An_heir_passed_over_and_an_empty_throne_are_seen()
    {
        CharacterBook book = World(Person("hugh", Sex.Male, 1025, 1080, "alric", "ln-a"), Person("bran", Sex.Male, 1003, 1070, "odo", "ln-a"),
            Person("zeno", Sex.Male, 1000, 1070, null, "ln-far"));
        Assert.Equal(new[] { "Heir passed over: Bran took office, not Hugh (number 2 in line)." }, AfterAlric(Took(book, "bran")));
        Assert.Equal(new[]
        {
            "Other dynasty: Zeno was of Cedar, not Ash.",
            "Heir passed over: Zeno took office, not Hugh (not in line).",
            "Empty throne: Nobody held the office from 1050 to 1053.",
        }, AfterAlric(Took(book, "zeno", 1053)));
        Assert.Empty(AfterAlric(Took(book, "hugh", 1051)));
    }

    [Fact]
    public void The_law_of_the_office_comes_before_the_usual_one()
    {
        CharacterBook book = Took(World(Person("ada", Sex.Female, 1022, 1080, "alric"), Person("hugh", Sex.Male, 1025, 1080, "alric")), "ada");
        Assert.Contains(AfterAlric(book), warning => warning.StartsWith("Heir passed over", StringComparison.Ordinal));
        SuccessionLaw alike = new SuccessionLaw { Sexes = SuccessionSexes.Alike };
        CharacterBook own = book.WithFunctionChanged(book.FindFunction("fn-arles")! with { Law = alike });
        Assert.Empty(AfterAlric(own));
        Assert.Equal(alike, After(own).Law);
    }

    [Fact]
    public void An_election_has_no_heir_but_has_candidates()
    {
        CharacterBook book = World(Person("hugh", Sex.Male, 1025, 1080, "alric", "ln-a"), Person("bran", Sex.Male, 1003, 1070, "odo", "ln-a"),
            Person("zeno", Sex.Male, 1000, 1070, null, "ln-far"), Person("yves", Sex.Male, null, null));
        SuccessionLaw elected = new SuccessionLaw { Rule = SuccessionRule.ElectedFromDynasty, YoungestAge = 16 };
        Assert.Empty(AfterAlric(Took(book, "bran"), elected));
        Assert.Null(After(Took(book, "bran"), elected).Heir);
        Assert.Equal(new[] { "Other dynasty: Zeno was of Cedar, not Ash.", "Not a candidate: Zeno could not be elected under the law." }, AfterAlric(Took(book, "zeno"), elected));
        Assert.Empty(AfterAlric(Took(book, "yves"), new SuccessionLaw { Rule = SuccessionRule.ElectedFromEveryone }));  // no year of birth: nothing can be said
        Assert.Empty(AfterAlric(Took(book, "zeno"), new SuccessionLaw { Rule = SuccessionRule.Stranger }));  // another dynasty is the rule there
    }

    [Fact]
    public void A_later_ruler_without_a_first_year_does_not_come_before_their_birth()
    {
        CharacterBook book = Took(World(Person("hugh", Sex.Male, 1025, 1080, "alric"), Person("zeno", Sex.Male, 1100, 1150)), "hugh")
            .WithHolding(new Holding("hd-3", "zeno", "fn-arles"));
        Assert.Empty(AfterAlric(book));
        Succession afterHugh = SuccessionCheck.Of(book, States(), CheckChoices.Usual, Stop).Single(one => one.Seat.Before.Id == "hugh");
        Assert.Equal("Nobody held the office from 1080 to 1100.", afterHugh.Warnings.Last().Text);
    }

    [Fact]
    public void Co_rulers_who_stay_take_nobodys_seat()
    {
        CharacterBook book = World(Person("hugh", Sex.Male, 1022, 1080, "alric"), Person("gale", Sex.Male, 1024, 1060, "alric"), Person("ivo", Sex.Male, 1055, 1120, "hugh"))
            .WithFunctionChanged(new StateFunction("fn-arles", "st-arles", "King") { IsHeadOfState = true, Seats = 2 })
            .WithHolding(new Holding("hd-2", "hugh", "fn-arles") { Start = 1040 });
        Assert.Empty(SuccessionCheck.Of(book, States(), CheckChoices.Usual, Stop));  // Hugh reigns on alone

        // Gale joins his brother: he follows Alric, and Hugh, who had a seat, was not passed over.
        CharacterBook joined = book.WithHolding(new Holding("hd-3", "gale", "fn-arles") { Start = 1050 });
        Assert.Empty(AfterAlric(joined));

        // Ivo comes at the death of Hugh, not in the seat that Alric left long ago.
        CharacterBook later = book.WithHolding(new Holding("hd-3", "ivo", "fn-arles") { Start = 1080 });
        Assert.Equal("hugh", Assert.Single(SuccessionCheck.Of(later, States(), CheckChoices.Usual, Stop)).Seat.Before.Id);
    }

    [Fact]
    public void Whoever_took_the_throne_later_is_judged_at_the_time_they_came()
    {
        CharacterBook book = Took(World(Person("hugh", Sex.Male, 1025, 1080, "alric")), "hugh", 1055);
        List<string> until1052 = AfterAlric(book.WithHolding(new Holding("hd-3", "hugh", "fn-berne") { Start = 1040, End = 1052 }));
        Assert.DoesNotContain(until1052, warning => warning.StartsWith("Foreign", StringComparison.Ordinal));
        List<string> from1052 = AfterAlric(book.WithHolding(new Holding("hd-3", "hugh", "fn-berne") { Start = 1052 }));
        Assert.Contains("Foreign ruler: Hugh already ruled Berne.", from1052);
    }

    [Fact]
    public void False_rivals_are_left_out()
    {
        // A great-grandson in the direct line against the king's brother: not the dispute of "a closer relative".
        CharacterBook direct = World(Person("edric", Sex.Male, 1015, 1045, "alric"), Person("fern", Sex.Male, 1025, 1048, "edric"),
            Person("gale", Sex.Male, 1030, 1090, "fern"), Person("bran", Sex.Male, 1003, 1070, "odo"));
        Assert.Empty(AfterAlric(Took(direct, "gale")));

        // Under "men only", a daughter born in wedlock still means that the child born outside is not alone.
        CharacterBook daughter = World(Person("ada", Sex.Female, 1022, 1080, "alric"), Person("bran", Sex.Male, 1003, 1070, "odo"),
            Person("hob", Sex.Male, 1020, 1090, "alric") with { OutOfWedlock = true });
        Assert.DoesNotContain(AfterAlric(Took(daughter, "bran"), new SuccessionLaw { Sexes = SuccessionSexes.MenOnly }), warning => warning.Contains("Hob", StringComparison.Ordinal));

        // A half-brother through the mother comes after the father's whole line, whatever his age.
        CharacterBook half = World(Person("bran", Sex.Male, 1003, 1070, "odo") with { MotherId = "olga" }, Person("olga", Sex.Female, 975, 1030),
            Person("carl", Sex.Male, null, 1070) with { MotherId = "olga" });
        half = half.WithChanged(half.Find("alric")! with { MotherId = "olga" });
        Assert.Empty(AfterAlric(Took(half, "bran")));
    }

    [Fact]
    public void Two_holdings_of_one_person_that_touch_are_one_reign_and_a_return_is_judged_only_by_the_gap()
    {
        CharacterBook book = Took(World(Person("hugh", Sex.Male, 1025, 1080, "alric")), "hugh")
            .WithHoldingChanged(new Holding("hd-alric", "alric", "fn-arles") { Start = 1020, End = 1030 });
        CharacterBook goesOn = book.WithHolding(new Holding("hd-2", "alric", "fn-arles") { Start = 1030 });
        Assert.Equal(1050, Assert.Single(SuccessionCheck.Of(goesOn, States(), CheckChoices.Usual, Stop)).Seat.At);

        CharacterBook back = book.WithHolding(new Holding("hd-2", "alric", "fn-arles") { Start = 1035 });
        List<Succession> found = SuccessionCheck.Of(back, States(), CheckChoices.Usual, Stop);
        Assert.Equal(new[] { "alric", "hugh" }, found.Select(one => one.Taker.Id));
        Assert.Equal("Nobody held the office from 1030 to 1035.", Assert.Single(found[0].Warnings).Text);
    }

    [Fact]
    public void Someone_without_any_date_does_not_hide_the_one_who_really_came_before()
    {
        CharacterBook book = Took(World(Person("hugh", Sex.Male, 1025, 1080, "alric"), Person("yves", Sex.Male, null, null)), "hugh")
            .WithFunctionChanged(new StateFunction("fn-arles", "st-arles", "King") { IsHeadOfState = true, Seats = 1 })
            .WithHolding(new Holding("hd-2", "yves", "fn-arles"));
        Assert.Equal("hugh", After(book).Taker.Id);
    }

    // Every succession of the map, as "1050 alric > hugh: Child heir".
    private static string[] AllOf(CharacterBook book, SuccessionLaw? law = null)
    {
        return SuccessionCheck.Of(book, States(), CheckChoices.Usual with { UsualLaw = law ?? new SuccessionLaw() }, Stop)
            .Select(one => one.TakenAt + " " + one.Seat.Before.Id + " > " + one.Taker.Id + ": " + string.Join(", ", one.Warnings.Select(warning => warning.Title))).ToArray();
    }

    [Fact]
    public void Missing_first_and_last_years_are_filled_in_from_the_neighbours()
    {
        // Three kings with only their births and deaths.
        CharacterBook kings = World(Person("hugh", Sex.Male, 1025, 1080, "alric"), Person("ivo", Sex.Male, 1060, 1100, "hugh"))
            .WithHoldingChanged(new Holding("hd-alric", "alric", "fn-arles"))
            .WithHolding(new Holding("hd-2", "hugh", "fn-arles")).WithHolding(new Holding("hd-3", "ivo", "fn-arles"));
        Assert.Equal(new[] { "1050 alric > hugh: ", "1080 hugh > ivo: " }, AllOf(kings));

        // An old king without a last year does not hide Alric from Hugh, who came a year late.
        CharacterBook old = Took(World(Person("hugh", Sex.Male, 1025, 1080, "alric"), Person("olaf", Sex.Male, null, null)), "hugh", 1051)
            .WithHolding(new Holding("hd-2", "olaf", "fn-arles") { Start = 990 });
        Assert.Equal(new[] { "1020 olaf > alric: No heir", "1051 alric > hugh: " }, AllOf(old));
    }

    [Fact]
    public void The_heir_of_the_day_the_throne_was_taken_is_lawful_too()
    {
        // The first heir died while the throne was empty.
        CharacterBook died = World(Person("hugh", Sex.Male, 1022, 1052, "alric"), Person("gale", Sex.Male, 1025, 1090, "alric"));
        Assert.Equal(new[] { "1053 alric > gale: Empty throne" }, AllOf(Took(died, "gale", 1053)));

        // A son born after his father's death.
        CharacterBook born = World(Person("hugh", Sex.Male, 1051, 1090, "alric"), Person("bran", Sex.Male, 1003, 1070, "odo"));
        Assert.Equal(new[] { "1051 alric > hugh: Child heir" }, AllOf(Took(born, "hugh", 1051)));
    }

    [Fact]
    public void Whoever_left_the_office_alive_is_out_of_the_line_and_a_return_is_no_inheritance()
    {
        CharacterBook brothers = Took(World(Person("hugh", Sex.Male, 1022, 1090, "alric"), Person("gale", Sex.Male, 1025, 1060, "alric"), Person("ivo", Sex.Male, 1028, 1090, "alric")), "gale", 1052)
            .WithHolding(new Holding("hd-2", "hugh", "fn-arles") { Start = 1050, End = 1052 })
            .WithHolding(new Holding("hd-3", "ivo", "fn-arles") { Start = 1060 });
        Assert.Equal(new[] { "1050 alric > hugh: ", "1052 hugh > gale: ", "1060 gale > ivo: " }, AllOf(brothers));

        CharacterBook usurper = World(Person("zeno", Sex.Male, 1000, 1042), Person("zed", Sex.Male, 1020, 1080, "zeno"))
            .WithHoldingChanged(new Holding("hd-alric", "alric", "fn-arles") { Start = 1020, End = 1040 })
            .WithHolding(new Holding("hd-2", "zeno", "fn-arles") { Start = 1040, End = 1042 })
            .WithHolding(new Holding("hd-3", "alric", "fn-arles") { Start = 1042 });
        Assert.Equal(new[] { "1040 alric > zeno: No heir", "1042 zeno > alric: " }, AllOf(usurper));
    }

    [Fact]
    public void A_partner_chosen_years_later_is_not_the_heir_of_the_first_co_ruler()
    {
        CharacterBook book = World(Person("hugh", Sex.Male, 1022, 1080, "alric"), Person("ivo", Sex.Male, 1055, 1120, "hugh"))
            .WithFunctionChanged(new StateFunction("fn-arles", "st-arles", "King") { IsHeadOfState = true, Seats = 2 })
            .WithHolding(new Holding("hd-2", "hugh", "fn-arles") { Start = 1040 })
            .WithHolding(new Holding("hd-3", "ivo", "fn-arles") { Start = 1075 });
        Assert.Empty(AllOf(book));
    }

    [Fact]
    public void A_missing_birth_proves_nothing_against_a_relative()
    {
        CharacterBook book = Took(World(Person("hugh", Sex.Male, null, 1080, "alric", "ln-a"), Person("gale", Sex.Male, 1025, 1080, "odo", "ln-a")), "hugh");
        Assert.Equal(new[] { "1050 alric > hugh: " }, AllOf(book, new SuccessionLaw { YoungestAge = 14 }));
        Assert.Equal(new[] { "1050 alric > hugh: " }, AllOf(book, new SuccessionLaw { Rule = SuccessionRule.EldestOfDynasty }));
        CharacterBook stranger = Took(World(Person("yves", Sex.Male, null, 1080), Person("gale", Sex.Male, 1025, 1080, "odo", "ln-a")), "yves");
        Assert.Equal(new[] { "1050 alric > yves: Heir passed over" }, AllOf(stranger, new SuccessionLaw { YoungestAge = 14 }));
    }

    [Fact]
    public void Other_offices_count_only_when_asked_and_councils_and_lost_states_never()
    {
        CharacterBook book = Took(World(Person("hugh", Sex.Male, 1025, 1080, "alric")), "hugh")
            .WithFunction(new StateFunction("fn-council", "st-arles", "Council") { Seats = 2 })
            .WithFunction(new StateFunction("fn-judge", "st-arles", "Judge"))
            .WithFunction(new StateFunction("fn-gone", "st-gone", "King") { IsHeadOfState = true });
        foreach (string office in new[] { "fn-council", "fn-judge", "fn-gone" })
        {
            book = book.WithHolding(new Holding("hd-a" + office, "alric", office) { Start = 1020 }).WithHolding(new Holding("hd-h" + office, "hugh", office) { Start = 1050 });
        }

        Assert.Single(SuccessionCheck.Of(book, States(), CheckChoices.Usual, Stop));
        List<Succession> all = SuccessionCheck.Of(book, States(), CheckChoices.Usual with { RulersOnly = false }, Stop);
        Assert.Equal(new[] { "fn-arles", "fn-judge" }, all.Select(one => one.Office.Id));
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
        List<Succession> found = SuccessionCheck.Of(book, timed, CheckChoices.Usual, Stop);
        TestContext.Current.TestOutputHelper?.WriteLine(watch.ElapsedMilliseconds + " ms for " + found.Count);
        Assert.InRange(found.Count, 200, 400);
        Assert.True(watch.Elapsed < TimeSpan.FromSeconds(30), "took " + watch.Elapsed);
    }
}
