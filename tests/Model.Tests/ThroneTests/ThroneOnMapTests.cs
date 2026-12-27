// ThroneOnMapTests.cs
//
// WHAT: the history of a throne on a map that already has people: they are
// never changed, they can take the throne, and what is impossible is said in
// plain words (ThroneCheck.cs). And the events drawn by EventSuggester.cs.

using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.MainLines;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.ThroneHistories;
using Xunit;

namespace Worldbuilder.Model.Tests.ThroneTests;

public sealed class ThroneOnMapTests
{
    private const string King = "fn-king";

    private static LineSettings Settings { get; } =
        new LineSettings(LineageSettings.Medieval, NameLibrary.Empty, null, new SuccessionLaw(), PeopleAround.SpousesAndChildren);

    private static Character Person(string id, Sex sex, double? birth, double? death, string? father = null, string? house = null)
    {
        return new Character(id, id)
        {
            Sex = sex,
            Birth = birth == null ? CharacterDate.Unknown : new CharacterDate(birth, ""),
            Death = death == null ? CharacterDate.Unknown : new CharacterDate(death, ""),
            FatherId = father,
            LineageId = house,
        };
    }

    // King Alric (980 to 1000) and his sons Bran and Cole; Wulf of another house; Eve, whose dates are not known.
    private static CharacterBook Map()
    {
        Character[] people =
        {
            Person("alric", Sex.Male, 940, 1000, null, "ln-a"),
            Person("bran", Sex.Male, 970, 1022, "alric", "ln-a"),
            Person("cole", Sex.Male, 975, 1040, "alric", "ln-a"),
            Person("wulf", Sex.Male, 1050, 1101, null, "ln-w"),
            Person("eve", Sex.Female, null, null),
            Person("undying", Sex.Male, 1050, null, null, null),
        };
        Lineage[] houses = { new Lineage("ln-a", "Ash", new MapColour(1, 2, 3)), new Lineage("ln-w", "Wolf", new MapColour(4, 5, 6)) };
        return new CharacterBook(people, new List<Marriage>(), houses)
            .WithFunction(new StateFunction(King, "st-a", "King"))
            .WithHolding(new Holding("hd-1", "alric", King) { Start = 980 });
    }

    private static ThroneRequest Ask(ThronePlan plan, long seed = 1)
    {
        return new ThroneRequest(Map(), plan, Settings, seed);
    }

    private static ThroneHistory Make(ThroneRequest request)
    {
        return ThroneMaker.Make(request, TestContext.Current.CancellationToken);
    }

    private static string RulerAt(ThroneHistory history, double year)
    {
        return Assert.Single(history.Preview.HoldersAt(King, year)).Id;
    }

    [Fact]
    public void The_heir_of_the_last_king_goes_on_and_the_map_does_not_change()
    {
        for (int seed = 1; seed <= 20; seed++)
        {
            ThroneHistory history = Make(Ask(new ThronePlan(King, 1000, 1150) { First = FirstRuler.HeirOfTheLast }, seed));
            Assert.Equal("bran", RulerAt(history, 1000));
            Assert.Equal("bran", RulerAt(history, 1021));
            foreach (Character person in Map().Characters)
            {
                Character after = history.Preview.Find(person.Id)!;
                Assert.Equal((person.YearsText, person.LineageId, person.FatherId), (after.YearsText, after.LineageId, after.FatherId));
            }
        }
    }

    [Fact]
    public void A_house_or_a_person_of_the_map_takes_the_throne()
    {
        ThronePlan plan = new ThronePlan(King, 1000, 1150)
        {
            Events = new[] { ThroneEvent.Of(ThroneEventKind.Coup, 1080) with { Taker = ThroneTaker.DynastyOfMap, TakerDynastyId = "ln-w" } },
        };
        ThroneHistory history = Make(Ask(plan));
        Assert.True(history.Outcomes[0].Worked, history.Outcomes[0].Words);
        Assert.Equal("wulf", RulerAt(history, 1080));
        Assert.NotEmpty(history.Additions.Claims);

        // A person without a year of death: their reign gets an end, they do not.
        ThroneEvent coup = ThroneEvent.Of(ThroneEventKind.Coup, 1080) with { Taker = ThroneTaker.PersonOfMap, TakerPersonId = "undying" };
        history = Make(Ask(plan with { Events = new[] { coup } }));
        Assert.Equal("undying", RulerAt(history, 1080));
        Assert.True(history.Preview.Find("undying")!.Death.IsUnknown);
        Assert.NotNull(history.Additions.Holdings.Single(holding => holding.CharacterId == "undying").End);

        // Nobody of the house lives in 1010: said afterwards, and the history goes on.
        history = Make(Ask(plan with { Events = new[] { plan.Events[0] with { Year = 1120 } } }));
        Assert.False(history.Outcomes[0].Worked);
        Assert.Contains("Nobody of this dynasty is alive", history.Outcomes[0].Words, System.StringComparison.Ordinal);
    }

    [Fact]
    public void What_is_impossible_is_said_beforehand()
    {
        Assert.Contains("alric holds this office", ThroneCheck.Problem(Ask(new ThronePlan(King, 990, 1100))), System.StringComparison.Ordinal);
        Assert.Contains("after the first", ThroneCheck.Problem(Ask(new ThronePlan(King, 1100, 1100))), System.StringComparison.Ordinal);
        ThronePlan person = new ThronePlan(King, 1000, 1100) { First = FirstRuler.PersonOfMap, FirstPersonId = "eve" };
        Assert.Contains("no year of birth", ThroneCheck.Problem(Ask(person)), System.StringComparison.Ordinal);
        Assert.Contains("not alive", ThroneCheck.Problem(Ask(person with { FirstPersonId = "wulf" })), System.StringComparison.Ordinal);
        Assert.Null(ThroneCheck.Problem(Ask(person with { FirstPersonId = "cole" })));

        ThroneEvent child = ThroneEvent.Of(ThroneEventKind.ChildRuler, 1050);
        ThroneEvent twin = ThroneEvent.Of(ThroneEventKind.Coup, 1050);
        ThronePlan plan = new ThronePlan(King, 1000, 1100) { Events = new[] { child, twin } };
        Assert.Contains("Two events", ThroneCheck.Problem(Ask(plan), child), System.StringComparison.Ordinal);
        ThroneRequest elected = Ask(plan with { Events = new[] { child } });
        elected = elected with { Settings = Settings with { Law = new SuccessionLaw { Rule = SuccessionRule.ElectedFromDynasty } } };
        Assert.Contains("names no heir", ThroneCheck.Problem(elected, child), System.StringComparison.Ordinal);
        ThroneEvent returns = twin with { Fate = LawfulFate.Returns, FateYear = 1040 };
        Assert.Contains("returns in a year after", ThroneCheck.Problem(Ask(plan with { Events = new[] { returns } }), returns), System.StringComparison.Ordinal);
    }

    [Fact]
    public void A_new_office_its_law_and_its_rulers_are_added_in_one_step()
    {
        StateFunction office = new StateFunction("fn-new", "st-b", "Queen") { IsHeadOfState = true };
        ThronePlan plan = new ThronePlan(office.Id, 900, 1000) { NewOffice = office, SaveLaw = true, LastStillRules = true, FirstDynastyName = "Marl" };
        ThroneHistory history = Make(Ask(plan));
        CharacterEdit edit = new AddGeneratedPeopleCommand(history.Additions, "Generate rulers").Apply(Map());
        Assert.NotNull(edit.Book);
        Assert.NotNull(edit.Book.FindFunction("fn-new")!.Law);
        Assert.Equal("Marl", edit.Book.Lineages[^1].Name);
        Assert.Single(edit.Book.HoldersAt("fn-new", 1000));  // still rules
    }

    [Fact]
    public void Suggested_events_are_possible_and_work()
    {
        int missed = 0;
        int all = 0;
        for (int seed = 1; seed <= 25; seed++)
        {
            ThroneRequest request = Ask(new ThronePlan(King, 1000, 1500), seed);
            List<ThroneEvent> events = EventSuggester.Suggest(request, EventSuggester.UsualCount(request), new SeededRandom(seed));
            Assert.InRange(events.Count, 4, 7);
            request = request with { Plan = request.Plan with { Events = events } };
            Assert.All(events, one => Assert.Null(ThroneCheck.Problem(request, one)));
            ThroneHistory history = Make(request);
            all += history.Outcomes.Count;
            missed += history.Outcomes.Count(outcome => !outcome.Worked);
        }

        Assert.True(missed * 20 <= all, missed + " of " + all + " events did not work.");
    }

    // A history on a map of 5000 people who are all related takes a few seconds at most.
    [Fact]
    public void A_large_family_does_not_make_it_slow()
    {
        List<Character> people = new List<Character>(Map().Characters);
        for (int i = 0; i < 5000; i++)
        {
            string father = i < 5 ? "cole" : "old-" + ((i - 5) / 5);
            people.Add(Person("old-" + i, Sex.Male, 1000, 1010, father, "ln-a"));
        }

        CharacterBook large = new CharacterBook(people, new List<Marriage>(), Map().Lineages)
            .WithFunction(new StateFunction(King, "st-a", "King")).WithHolding(new Holding("hd-1", "alric", King) { Start = 980 });
        Stopwatch watch = Stopwatch.StartNew();
        Make(new ThroneRequest(large, new ThronePlan(King, 1000, 1300) { First = FirstRuler.HeirOfTheLast }, Settings, 3));
        Assert.True(watch.Elapsed.TotalSeconds < 20, watch.Elapsed.ToString());
    }
}
