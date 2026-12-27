// SecondOfficesTests.cs
//
// WHAT: "Second offices" of Succession risks: who already held an office in another
// state when they took one.
//
// THE WORLD: France, its vassal Normandy, and England. William (1028 to 1087) takes
// the throne of England in 1066, after Harold; each test says what else he holds.

using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.SuccessionRisks;
using Worldbuilder.Model.Time;
using Xunit;

namespace Worldbuilder.Model.Tests.SuccessionRiskTests;

public sealed class SecondOfficesTests
{
    private static readonly MapColour Grey = new MapColour(100, 100, 100);

    private static Character Person(string id, double birth, double? death)
    {
        return new Character(id, char.ToUpperInvariant(id[0]) + id[1..])
        {
            Sex = Sex.Male, Birth = new CharacterDate(birth, ""), Death = death == null ? CharacterDate.Unknown : new CharacterDate(death.Value, ""),
        };
    }

    private static TimedAttributes States()
    {
        PoliticalState[] states =
        {
            new PoliticalState("st-france", "France", Grey, null, null), new PoliticalState("st-england", "England", Grey, null, null),
            new PoliticalState("st-normandy", "Normandy", Grey, "st-france", "lk-vassal"),
        };
        AttributeDefinition attribute = AttributeDefinition.MakeStates("at-states", "States", new[] { new LinkKind("lk-vassal", "Vassal", false) }, states);
        return new TimedAttributes(AttributeBook.Empty.WithNewAttribute(attribute), Timeline.Empty, ChangeLog.Empty);
    }

    private static CharacterBook World()
    {
        Character[] people = { Person("harold", 1020, 1066), Person("william", 1028, 1087), Person("robert", 1000, 1035), Person("philip", 1010, 1066) };
        return new CharacterBook(people, new List<Marriage>(), new List<Lineage>())
            .WithFunction(new StateFunction("fn-france", "st-france", "King") { IsHeadOfState = true })
            .WithFunction(new StateFunction("fn-england", "st-england", "King") { IsHeadOfState = true })
            .WithFunction(new StateFunction("fn-chancellor", "st-england", "Chancellor"))
            .WithFunction(new StateFunction("fn-normandy", "st-normandy", "Duke") { IsHeadOfState = true })
            .WithFunction(new StateFunction("fn-bishop", "st-normandy", "Bishop"))
            .WithFunction(new StateFunction("fn-council", "st-normandy", "Councillor") { Seats = 3 })
            .WithHolding(new Holding("hd-harold", "harold", "fn-england") { Start = 1050 })
            .WithHolding(new Holding("hd-william", "william", "fn-england") { Start = 1066 });
    }

    private static CharacterBook With(CharacterBook book, string who, string office, double? start, double? end = null)
    {
        return book.WithHolding(new Holding("hd-" + who + office + start, who, office) { Start = start, End = end });
    }

    // Every second office of the map, as "year office: title: text".
    private static string[] Found(CharacterBook book, bool rulersOnly = false)
    {
        CheckChoices choices = CheckChoices.Usual with { RulersOnly = rulersOnly };
        return SuccessionCheck.Of(book, States(), choices, TestContext.Current.CancellationToken)
            .SelectMany(one => one.SecondOffices.Select(second => one.TakenAt + " " + one.Office.Id + ": " + second.Title + ": " + second.Text)).ToArray();
    }

    [Fact]
    public void A_duke_who_becomes_king_elsewhere_is_found()
    {
        Assert.Equal(new[] { "1066 fn-england: Ruler elsewhere: William already ruled Normandy." }, Found(With(World(), "william", "fn-normandy", 1040)));
        Assert.Empty(Found(World()));
    }

    [Fact]
    public void A_vassal_who_inherits_from_the_overlord_is_found_though_no_foreigner()
    {
        CharacterBook book = With(With(With(World(), "philip", "fn-france", 1050), "william", "fn-france", 1066), "william", "fn-normandy", 1040);
        book = book.WithoutHolding("hd-william");
        Assert.Equal(new[] { "1066 fn-france: Ruler elsewhere: William already ruled Normandy." }, Found(book));
        Succession one = SuccessionCheck.Of(book, States(), CheckChoices.Usual, TestContext.Current.CancellationToken).Single();
        Assert.DoesNotContain(one.Warnings, warning => warning.Kind == WarningKind.ForeignRuler);
    }

    [Fact]
    public void Other_offices_count_too_councils_included_the_thrones_first()
    {
        CharacterBook book = With(With(With(World(), "william", "fn-bishop", 1050), "william", "fn-council", 1050), "william", "fn-normandy", 1055);
        Assert.Equal(new[]
        {
            "1066 fn-england: Ruler elsewhere: William already ruled Normandy.",
            "1066 fn-england: Office elsewhere: William was already Bishop in Normandy.",
            "1066 fn-england: Office elsewhere: William was already Councillor in Normandy.",
        }, Found(book));
    }

    [Fact]
    public void Rulers_only_is_about_the_office_taken_not_the_one_held()
    {
        CharacterBook king = With(World(), "william", "fn-bishop", 1050);
        Assert.Single(Found(king, rulersOnly: true));

        // The Duke becomes chancellor of England.
        CharacterBook chancellor = With(With(With(World().WithoutHolding("hd-william"), "william", "fn-normandy", 1040), "harold", "fn-chancellor", 1050), "william", "fn-chancellor", 1066);
        Assert.Single(Found(chancellor));
        Assert.Empty(Found(chancellor, rulersOnly: true));
    }

    [Fact]
    public void Two_offices_of_one_state_are_left_out()
    {
        Assert.Empty(Found(With(World(), "william", "fn-chancellor", 1050)));
    }

    [Fact]
    public void An_office_left_before_or_on_that_day_is_no_second_one()
    {
        Assert.Empty(Found(With(World(), "william", "fn-normandy", 1040, 1060)));
        Assert.Empty(Found(With(World(), "william", "fn-normandy", 1040, 1066)));
        Assert.Empty(Found(With(World(), "william", "fn-normandy", 1070)));  // only later
    }

    [Fact]
    public void Two_offices_that_pass_on_together_are_nothing_new()
    {
        CharacterBook both = With(With(World(), "harold", "fn-normandy", 1040), "william", "fn-normandy", 1066);
        Assert.Empty(Found(both));

        // Harold had given Normandy to William long before.
        CharacterBook given = With(With(World(), "harold", "fn-normandy", 1040, 1055), "william", "fn-normandy", 1055);
        Assert.Equal(new[] { "1066 fn-england: Ruler elsewhere: William already ruled Normandy." }, Found(given));
    }

    [Theory]
    [InlineData(1066, 1066)]
    [InlineData(1066, 1066.8)]  // one exact date and one whole year
    [InlineData(1066, 1067)]
    public void Two_offices_pass_on_together_with_rough_dates_too(double england, double normandy)
    {
        CharacterBook book = With(With(World().WithoutHolding("hd-william"), "harold", "fn-normandy", 1040), "william", "fn-england", england);
        book = With(book, "william", "fn-normandy", normandy).WithChanged(Person("harold", 1020, 1066.79));
        Assert.Empty(Found(book));
    }

    [Fact]
    public void The_second_office_counts_when_it_came_from_somebody_else_or_much_later()
    {
        // Harold held both; England stays empty until 1075.
        CharacterBook book = With(With(World().WithoutHolding("hd-william"), "harold", "fn-normandy", 1040), "william", "fn-england", 1075);
        string[] expected = { "1075 fn-england: Ruler elsewhere: William already ruled Normandy." };
        Assert.Equal(expected, Found(With(book, "william", "fn-normandy", 1066)));

        CharacterBook afterPhilip = With(book, "philip", "fn-normandy", 1066).WithChanged(Person("philip", 1010, 1070));
        Assert.Equal(expected, Found(With(afterPhilip, "william", "fn-normandy", 1070)));
    }

    [Fact]
    public void Co_rulers_and_offices_of_removed_states()
    {
        // Normandy has two dukes: William, and Philip who came after him.
        CharacterBook dukes = World().WithFunctionChanged(World().FindFunction("fn-normandy")! with { Seats = 2 });
        dukes = With(With(dukes, "william", "fn-normandy", 1040), "philip", "fn-normandy", 1060);
        Assert.Contains("1066 fn-england: Ruler elsewhere: William already ruled Normandy.", Found(dukes));

        CharacterBook gone = World().WithFunction(new StateFunction("fn-gone", "st-gone", "King") { IsHeadOfState = true });
        Assert.Empty(Found(With(gone, "william", "fn-gone", 1040)));
    }

    [Fact]
    public void Two_offices_taken_in_the_same_year_from_two_people_are_found()
    {
        CharacterBook book = With(With(World(), "philip", "fn-normandy", 1040), "william", "fn-normandy", 1066);
        Assert.Equal(new[]
        {
            "1066 fn-england: Ruler elsewhere: William came to rule Normandy at the same time.",
            "1066 fn-normandy: Ruler elsewhere: William came to rule England at the same time.",
        }, Found(book).Order());
    }

    [Fact]
    public void Missing_years_are_filled_in_from_the_others()
    {
        // No first year: he came when Robert died, in 1035.
        CharacterBook noStart = With(With(World(), "robert", "fn-normandy", 1027), "william", "fn-normandy", null);
        Assert.Single(Found(noStart), text => text.Contains("already ruled Normandy", System.StringComparison.Ordinal));

        // Nobody wrote when he left, but Philip followed him in 1060.
        CharacterBook noEnd = With(With(World(), "william", "fn-normandy", 1040), "philip", "fn-normandy", 1060);
        Assert.DoesNotContain(Found(noEnd.WithChanged(Person("william", 1028, null))), text => text.StartsWith("1066", System.StringComparison.Ordinal));
        Assert.DoesNotContain(Found(noEnd), text => text.StartsWith("1066", System.StringComparison.Ordinal));

        // The same for the one who left: Harold was no longer duke, so William has the two from two people.
        CharacterBook replaced = With(With(With(World(), "harold", "fn-normandy", 1040), "philip", "fn-normandy", 1060), "william", "fn-normandy", 1066);
        Assert.Equal(2, Found(replaced).Count(text => text.Contains("at the same time", System.StringComparison.Ordinal)));
    }

    [Fact]
    public void A_king_who_comes_back_has_inherited_nothing()
    {
        CharacterBook book = With(With(World(), "william", "fn-normandy", 1055), "william", "fn-england", 1040, 1050);
        Assert.DoesNotContain(Found(book), text => text.StartsWith("1066", System.StringComparison.Ordinal));
    }
}
