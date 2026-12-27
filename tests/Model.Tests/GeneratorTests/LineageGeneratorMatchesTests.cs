// LineageGeneratorMatchesTests.cs
//
// WHAT: the lineage generator marrying into families already in the map
// (LineageGeneratorMatches.cs in subset 1.10): only members of the ticked
// families, unmarried, of a fitting age and not too closely related; they
// are not changed; locked ones survive "Try again"; "Keep" adds the
// marriages but not the people chosen; nothing ticked gives the families of before.

using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.MapDocument;
using Xunit;

namespace Worldbuilder.Model.Tests.GeneratorTests;

public sealed class LineageGeneratorMatchesTests
{
    // Numbers that make many marriages, and nobody who dies before them.
    private static readonly LineageSettings Fertile = LineageSettings.Medieval with
    {
        Generations = 3, ChildrenMin = 3, ChildrenMax = 5, MarryPercent = 100, ChildDeathPercent = 0, OutOfWedlockPercent = 0, AdoptionPercent = 0,
    };

    // A founder of House Alding (1000), and two houses with a man and a
    // woman born every second year from 1000 to 1100, without parents.
    private static CharacterBook World()
    {
        List<Character> people = new List<Character>
        {
            new Character("ch-founder", "Aldric") { Sex = Sex.Male, Birth = new CharacterDate(1000, ""), LineageId = "ln-a" },
        };
        foreach (string house in new[] { "b", "c" })
        {
            for (int year = 1000; year <= 1100; year += 2)
            {
                people.Add(Member(house, year, Sex.Male));
                people.Add(Member(house, year, Sex.Female));
            }
        }

        return CharacterBook.Empty
            .WithCharacterAttribute(NameListChoiceTests.Culture())
            .WithMany(people, new List<Marriage>(), new List<Lineage>
            {
                new Lineage("ln-a", "Alding", new MapColour(200, 0, 0)),
                new Lineage("ln-b", "Beorning", new MapColour(0, 200, 0)),
                new Lineage("ln-c", "Carrow", new MapColour(0, 0, 200)),
            });
    }

    private static Character Member(string house, int year, Sex sex)
    {
        return new Character("ch-" + house + "-" + sex + "-" + year, "Somebody")
        {
            Sex = sex,
            Birth = new CharacterDate(year, ""),
            LineageId = "ln-" + house,
        };
    }

    private static LineageRequest Request(CharacterBook book, long seed, params string[] families)
    {
        return new LineageRequest(book, "ch-founder", Fertile, seed, NameListChoiceTests.Library()) { FamilyIds = families, FamiliesPercent = 100 };
    }

    [Fact]
    public void Spouses_come_from_the_ticked_families_only_and_fit()
    {
        CharacterBook book = World();
        for (long seed = 1; seed <= 10; seed++)
        {
            GeneratedFamily family = LineageGenerator.Generate(Request(book, seed, "ln-b"));
            Assert.NotEmpty(family.Joined);
            Assert.Equal(family.Joined.Count, family.Joined.Select(person => person.Id).Distinct().Count());
            foreach (Character spouse in family.Joined)
            {
                Assert.Equal("ln-b", spouse.LineageId);
                Assert.Same(book.Find(spouse.Id), family.Preview.Find(spouse.Id));  // unchanged
                Assert.DoesNotContain(family.People, person => person.Id == spouse.Id);
                Marriage marriage = Assert.Single(family.Preview.MarriagesOf(spouse.Id));
                Character other = family.Preview.Find(marriage.OtherThan(spouse.Id))!;
                Assert.NotEqual(spouse.Sex, other.Sex);
                Assert.NotEqual("ln-b", other.LineageId);
                Assert.InRange(marriage.Married.Number!.Value - spouse.Birth.Number!.Value, 16, 30);
                Assert.InRange(marriage.Married.Number!.Value - other.Birth.Number!.Value, 16, 30);
            }
        }
    }

    [Fact]
    public void The_same_seed_chooses_the_same_people_and_the_share_counts()
    {
        CharacterBook book = World();
        List<string> first = LineageGenerator.Generate(Request(book, 5, "ln-b", "ln-c")).Joined.Select(person => person.Id).ToList();
        List<string> again = LineageGenerator.Generate(Request(book, 5, "ln-b", "ln-c")).Joined.Select(person => person.Id).ToList();
        Assert.Equal(first, again);
        Assert.Empty(LineageGenerator.Generate(Request(book, 5, "ln-b", "ln-c") with { FamiliesPercent = 0 }).Joined);
        Assert.Empty(LineageGenerator.Generate(Request(book, 5)).Joined);
    }

    [Fact]
    public void Someone_with_a_spouse_or_without_a_birth_or_dead_as_a_child_is_never_chosen()
    {
        CharacterBook book = World();
        int before = LineageGenerator.UnmarriedMembers(book, new[] { "ln-b" }, 16).Count;
        book = book
            .WithMarriage(new Marriage("mg-1", "ch-b-Male-1000", "ch-b-Female-1000") { Divorced = new CharacterDate(1030, "") })
            .WithAdded(new Character("ch-child", "Child") { FatherId = "ch-b-Male-1002", MotherId = "ch-b-Female-1002" })
            .WithAdded(new Character("ch-bastard", "Bastard") { FatherId = "ch-b-Male-1004", MotherId = "ch-b-Female-1004", OutOfWedlock = true })
            .WithAdded(new Character("ch-undated", "Undated") { Sex = Sex.Male, LineageId = "ln-b" })
            .WithAdded(Member("b", 1201, Sex.Male) with { Death = new CharacterDate(1210, "") });  // died a child
        List<Character> after = LineageGenerator.UnmarriedMembers(book, new[] { "ln-b" }, 16);
        Assert.Equal(before - 4, after.Count);
        Assert.Contains(after, person => person.Id == "ch-b-Male-1004");
        Assert.DoesNotContain(after, person => person.Id == "ch-undated" || person.Birth.Number == 1201);
    }

    [Fact]
    public void Relatives_are_avoided()
    {
        // The founder's sister married into House Beorning: her children are
        // first cousins of the founder's children. They are the only ones to choose.
        CharacterBook book = CharacterBook.Empty
            .WithMany(new List<Character>
            {
                new Character("ch-old", "Old") { Sex = Sex.Male, Birth = new CharacterDate(970, "") },
                new Character("ch-founder", "Aldric") { Sex = Sex.Male, Birth = new CharacterDate(1000, ""), FatherId = "ch-old", LineageId = "ln-a" },
                new Character("ch-sister", "Edith") { Sex = Sex.Female, Birth = new CharacterDate(1001, ""), FatherId = "ch-old", LineageId = "ln-b" },
            }, new List<Marriage>(), new List<Lineage>
            {
                new Lineage("ln-a", "Alding", new MapColour(200, 0, 0)),
                new Lineage("ln-b", "Beorning", new MapColour(0, 200, 0)),
            });
        for (int year = 1018; year < 1045; year++)
        {
            book = book.WithAdded(Member("b", year, Sex.Male) with { MotherId = "ch-sister" })
                .WithAdded(Member("b", year, Sex.Female) with { MotherId = "ch-sister" });
        }

        bool cousinsMarried = false;
        for (long seed = 1; seed <= 10; seed++)
        {
            GeneratedFamily free = LineageGenerator.Generate(Request(book, seed, "ln-b"));
            cousinsMarried |= free.Joined.Count > 0;

            // Neither the founder's sister nor his nieces marry him, even when cousins may marry.
            Assert.DoesNotContain(free.Joined, person => free.SlotOf(person.Id) == GeneratedFamily.FounderSpouseSlot);
            foreach (Character person in free.Joined)
            {
                Assert.NotEqual("ch-sister", person.Id);
            }

            GeneratedFamily strict = LineageGenerator.Generate(Request(book, seed, "ln-b") with { AvoidedKinship = 2 });
            Assert.DoesNotContain(strict.Joined, person => !strict.SlotOf(person.Id)!.Contains('.'));  // the founder's children are first cousins
            Assert.Contains("found nobody", strict.Note);
        }

        Assert.True(cousinsMarried);
    }

    [Fact]
    public void A_locked_spouse_from_the_map_survives_try_again_and_is_not_given_twice()
    {
        CharacterBook book = World();
        GeneratedFamily first = LineageGenerator.Generate(Request(book, 3, "ln-b", "ln-c"));
        string slot = first.Joined.Select(person => first.SlotOf(person.Id)!).First(found => found.Contains('.'));
        for (long seed = 10; seed < 30; seed++)
        {
            GeneratedFamily next = LineageGenerator.Generate(Request(book, seed, "ln-b", "ln-c") with { Previous = first, Locked = new[] { slot } });
            Character kept = first.InSlot(slot)!;
            Assert.Equal(kept, next.InSlot(slot));
            Assert.Single(next.Joined, person => person.Id == kept.Id);
            Assert.Single(next.Preview.MarriagesOf(kept.Id));
            Assert.Equal(next.Joined.Count, next.Joined.Select(person => person.Id).Distinct().Count());
        }
    }

    [Fact]
    public void Children_who_join_a_family_of_the_map_take_its_values()
    {
        CharacterBook book = World().WithCharacterValue("ch-founder", "at-culture", null, AttributeValue.FromChoice("cu-runian"));
        foreach (Character member in book.MembersOf("ln-b"))
        {
            book = book.WithCharacterValue(member.Id, "at-culture", null, AttributeValue.FromChoice("cu-norman"));
        }

        GeneratedFamily family = LineageGenerator.Generate(Request(book, 8, "ln-b"));
        List<Character> beornings = family.People.Where(person => person.LineageId == "ln-b").ToList();
        Assert.NotEmpty(beornings);
        Assert.All(beornings, person => Assert.Equal("cu-norman", person.ValueAt("at-culture", 2000)!.ChoiceId));
        Assert.All(family.People.Where(person => person.LineageId == "ln-a"), person => Assert.Equal("cu-runian", person.ValueAt("at-culture", 2000)!.ChoiceId));
    }

    [Fact]
    public void Children_keep_the_founders_values_where_the_family_of_the_map_has_none()
    {
        CharacterBook book = World().WithCharacterValue("ch-founder", "at-culture", null, AttributeValue.FromChoice("cu-runian"));
        GeneratedFamily family = LineageGenerator.Generate(Request(book, 8, "ln-b"));
        Assert.Contains(family.People, person => person.LineageId == "ln-b");
        Assert.All(family.People, person => Assert.Equal("cu-runian", person.ValueAt("at-culture", 2000)!.ChoiceId));
    }

    [Fact]
    public void Keep_adds_only_the_new_people_and_every_marriage()
    {
        CharacterBook book = World();
        GeneratedFamily family = LineageGenerator.Generate(Request(book, 4, "ln-b"));
        CharacterEdit edit = new AddFamilyCommand(family.People, family.Marriages).Apply(book);
        Assert.Equal(book.Characters.Count + family.People.Count, edit.Book!.Characters.Count);
        Assert.Equal(family.Marriages.Count, edit.Book!.Marriages.Count);
    }
}
