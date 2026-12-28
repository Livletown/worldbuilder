// FirstRulerChildrenTests.cs
//
// WHAT: a first ruler who is on the map without children gets some, married or not, and
// one of them inherits; or none when the user wants none. Then: which successions of
// the map these children contradict (ContradictedSuccessions, subset 1.17).
//
// THE FAMILY: King Alaric (970 to 1030) begins to rule in 1000. He may have a wife and a brother, Bruno.

using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.SuccessionRisks;
using Worldbuilder.Model.ThroneHistories;
using Worldbuilder.Model.Time;
using Xunit;

namespace Worldbuilder.Model.Tests.ThroneTests;

public sealed class FirstRulerChildrenTests
{
    private static readonly MapColour Grey = new MapColour(100, 100, 100);

    private static Character Person(string id, string name, Sex sex, double birth, double? death, string? father = null)
    {
        return new Character(id, name)
        {
            Sex = sex, Birth = new CharacterDate(birth, ""), Death = death == null ? CharacterDate.Unknown : new CharacterDate(death.Value, ""), FatherId = father,
            LineageId = id == "ch-wife" ? null : "ln-1",
        };
    }

    private static CharacterBook Map(bool married, bool brother, double death = 1030)
    {
        List<Character> people = new List<Character> { Person("ch-father", "Otto", Sex.Male, 940, 1000), Person("ch-king", "Alaric", Sex.Male, 970, death, "ch-father") };
        List<Marriage> marriages = new List<Marriage>();
        if (brother)
        {
            people.Add(Person("ch-brother", "Bruno", Sex.Male, 975, 1050, "ch-father"));
        }

        if (married)
        {
            people.Add(Person("ch-wife", "Clara", Sex.Female, 975, 1040));
            marriages.Add(new Marriage("ma-1", "ch-king", "ch-wife") { Married = new CharacterDate(995, "") });
        }

        return new CharacterBook(people, marriages, new[] { new Lineage("ln-1", "Alding", Grey) })
            .WithFunction(new StateFunction("fn-king", "st-a", "King") { IsHeadOfState = true })
            .WithFunction(new StateFunction("fn-duke", "st-b", "Duke") { IsHeadOfState = true })
            .WithFunction(new StateFunction("fn-chancellor", "st-b", "Chancellor"));
    }

    private static ThroneHistory Make(CharacterBook map, long seed, bool childless = false, SuccessionLaw? law = null, params ThroneEvent[] events)
    {
        ThroneRequest request = ThroneMakerTests.Ask(seed, law, events);
        ThronePlan plan = request.Plan with { First = FirstRuler.PersonOfMap, FirstPersonId = "ch-king", Until = 1150, ChildlessFirstId = childless ? "ch-king" : null };
        return ThroneMakerTests.Make(request with { Book = map, Plan = plan });
    }

    private static Character Second(ThroneHistory history)
    {
        return history.Preview.Find(history.Spans.Where(span => span.Rules).ElementAt(1).PersonId)!;
    }

    [Theory]
    [InlineData(true, true, SuccessionSexes.MenFirst)]
    [InlineData(true, false, SuccessionSexes.MenFirst)]
    [InlineData(false, true, SuccessionSexes.MenFirst)]
    [InlineData(true, true, SuccessionSexes.MenOnly)]
    [InlineData(false, true, SuccessionSexes.MenOnly)]
    [InlineData(true, true, SuccessionSexes.Alike)]
    public void A_child_inherits_although_there_is_a_brother(bool married, bool brother, SuccessionSexes sexes)
    {
        for (int seed = 1; seed <= 20; seed++)
        {
            ThroneHistory history = Make(Map(married, brother), seed, law: new SuccessionLaw { Sexes = sexes });
            Assert.Equal("ch-king", Second(history).FatherId);
            Assert.Equal("ch-king", history.FirstWithoutChildren);
            ThroneMakerTests.CheckPeople(history, 90);
            if (married)
            {
                Assert.All(history.Preview.ChildrenOf("ch-king", adoptive: false), child => Assert.True(child.OutOfWedlock || child.MotherId == "ch-wife"));
            }
        }
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(false, false)]
    public void No_child_is_made_when_the_user_wants_none(bool married, bool brother)
    {
        for (int seed = 1; seed <= 20; seed++)
        {
            ThroneHistory history = Make(Map(married, brother), seed, childless: true);
            Assert.Empty(history.Preview.ChildrenOf("ch-king", adoptive: false));
            Assert.Equal("ln-1", Second(history).LineageId);
            Assert.True(!brother || Second(history).Id == "ch-brother");
            history = Make(Map(married, brother), seed, true, null, ThroneEvent.Of(ThroneEventKind.Coup, 1020) with { Taker = ThroneTaker.Relative });
            Assert.Empty(history.Preview.ChildrenOf("ch-king", adoptive: false));
        }
    }

    // The law decides: where brothers come first, a brother inherits, and the children are made all the same.
    [Fact]
    public void A_law_that_prefers_brothers_is_followed()
    {
        for (int seed = 1; seed <= 10; seed++)
        {
            Assert.Equal("ch-brother", Second(Make(Map(true, true), seed, law: new SuccessionLaw { Rule = SuccessionRule.BrothersFirst })).Id);
        }
    }

    // Children who are on the map already are those the user wants.
    [Fact]
    public void A_ruler_with_children_on_the_map_gets_no_others()
    {
        CharacterBook map = Map(true, true).WithAdded(Person("ch-son", "Dietrich", Sex.Male, 998, 1060, "ch-king") with { MotherId = "ch-wife" });
        ThroneHistory history = Make(map, 1);
        Assert.Null(history.FirstWithoutChildren);
        Assert.Equal("ch-son", Second(history).Id);
        Assert.Single(history.Preview.ChildrenOf("ch-king", adoptive: false));
    }

    private static List<string> Contradicted(CharacterBook map, ThroneHistory history)
    {
        PoliticalState[] states = { new PoliticalState("st-a", "Arles", Grey, null, null), new PoliticalState("st-b", "Berne", Grey, null, null) };
        AttributeDefinition attribute = AttributeDefinition.MakeStates("at-states", "States", new LinkKind[0], states);
        TimedAttributes timed = new TimedAttributes(AttributeBook.Empty.WithNewAttribute(attribute), Timeline.Empty, ChangeLog.Empty);
        return ContradictedSuccessions.Of(map, history.Preview, timed, "ch-king", TestContext.Current.CancellationToken);
    }

    private static CharacterBook WithHolders(CharacterBook map, string office, string first, double from, string second, double then)
    {
        return map.WithHolding(new Holding("hd-1", first, office) { Start = from, End = then }).WithHolding(new Holding("hd-2", second, office) { Start = then });
    }

    [Fact]
    public void The_duchy_that_went_to_the_brother_is_named()
    {
        CharacterBook map = WithHolders(Map(true, true), "fn-duke", "ch-king", 1000, "ch-brother", 1030);
        ThroneHistory history = Make(map, 1);
        string one = Assert.Single(Contradicted(map, history));
        Assert.StartsWith("Duke, 1030: Bruno inherited it from Alaric. ", one);
        Assert.Contains("With the new children, it should have gone to ", one);

        // Without children nothing is contradicted.
        Assert.Empty(Contradicted(map, Make(map, 1, childless: true)));
    }

    [Fact]
    public void Offices_that_nobody_inherits_and_older_successions_are_not_contradicted()
    {
        // A chancellor is named: the office has no law. With a law of its own, it is inherited.
        CharacterBook map = WithHolders(Map(true, true), "fn-chancellor", "ch-king", 1000, "ch-brother", 1030);
        Assert.Empty(Contradicted(map, Make(map, 1)));
        map = map.WithFunctionChanged(map.FindFunction("fn-chancellor")!.WithLaw(new SuccessionLaw()));
        Assert.Single(Contradicted(map, Make(map, 1)));

        // The king took the duchy before he had children.
        map = WithHolders(Map(true, true), "fn-duke", "ch-father", 980, "ch-king", 1000);
        Assert.Empty(Contradicted(map, Make(map, 1)));

        // It was no lawful succession before either: the brother was there, and a stranger took it.
        map = Map(true, true).WithAdded(Person("ch-other", "Emil", Sex.Male, 990, 1060) with { LineageId = null });
        map = WithHolders(map, "fn-duke", "ch-king", 1000, "ch-other", 1030);
        Assert.Empty(Contradicted(map, Make(map, 1)));
    }

    // The mother's family counts too: her uncle took her father's duchy, because she had no child.
    [Fact]
    public void The_duchy_of_the_mothers_family_is_named()
    {
        CharacterBook map = Map(true, true);
        map = map.WithAdded(Person("ch-grand", "Hugo", Sex.Male, 910, 970) with { LineageId = null });
        map = map.WithAdded(Person("ch-duke", "Konrad", Sex.Male, 945, 1025, "ch-grand") with { LineageId = null });
        map = map.WithAdded(Person("ch-uncle", "Ludwig", Sex.Male, 950, 1033, "ch-grand") with { LineageId = null });
        map = map.WithChanged(map.Find("ch-wife")! with { FatherId = "ch-duke", Death = new CharacterDate(1020, "") });
        map = WithHolders(map, "fn-duke", "ch-duke", 980, "ch-uncle", 1025);
        Assert.StartsWith("Duke, 1025: Ludwig inherited it from Konrad. ", Assert.Single(Contradicted(map, Make(map, 1))));
    }

    // The duchy was empty from 1000 to 1032, when King Alaric was dead: his child is the heir, not himself.
    [Fact]
    public void After_an_empty_time_the_heir_of_the_day_it_was_taken_is_named()
    {
        CharacterBook map = Map(true, true).WithHolding(new Holding("hd-1", "ch-father", "fn-duke") { Start = 980, End = 1000 })
            .WithHolding(new Holding("hd-2", "ch-brother", "fn-duke") { Start = 1032 });
        string one = Assert.Single(Contradicted(map, Make(map, 1)));
        Assert.StartsWith("Duke, 1032: Bruno inherited it from Otto. ", one);
        Assert.DoesNotContain("Alaric", one);
    }

    // The queen who was his wife rules after him: she has no child of his either.
    [Fact]
    public void A_widow_who_rules_has_no_child_of_the_childless_king()
    {
        for (int seed = 1; seed <= 30; seed++)
        {
            ThroneHistory history = Make(Map(true, false), seed, true, new SuccessionLaw { Rule = SuccessionRule.ElectedFromEveryone, Sexes = SuccessionSexes.WomenOnly });
            Assert.Empty(history.Preview.ChildrenOf("ch-king", adoptive: false));
        }
    }

    // Dead at 32: a child king is an event of its own, so the brother inherits, and no child is made only to die.
    [Fact]
    public void A_ruler_who_dies_young_gets_no_children()
    {
        ThroneHistory history = Make(Map(true, true, death: 1002), 1);
        Assert.Empty(history.Preview.ChildrenOf("ch-king", adoptive: false));
        Assert.Equal("ch-brother", Second(history).Id);
    }

    [Fact]
    public void A_note_says_why_a_mother_is_not_known()
    {
        CharacterBook map = Map(true, true);
        map = map.WithChanged(map.Find("ch-wife")! with { Birth = CharacterDate.Unknown });
        ThroneHistory history = Make(map, 1);
        Assert.Equal("ch-king", Second(history).FatherId);
        Assert.Contains(history.Notes, note => note.StartsWith("The other parent of the child of Alaric is not known", System.StringComparison.Ordinal));
    }

    // An event about a child wins over "no children", and the contradiction is found all the same.
    [Fact]
    public void An_event_about_a_child_makes_one_for_a_childless_ruler()
    {
        CharacterBook map = WithHolders(Map(true, true), "fn-duke", "ch-king", 1000, "ch-brother", 1030);
        ThroneHistory history = Make(map, 1, true, null, ThroneEvent.Of(ThroneEventKind.ChildRuler, 1030) with { HeirAge = 6 });
        Assert.Equal("ch-king", Second(history).FatherId);
        Assert.Single(Contradicted(map, history));
    }
}
