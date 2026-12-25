// LineageGeneratorTests.cs
//
// WHAT: the lineage generator (subset 1.10, spec 5.2): the same seed makes
// the same family; the numbers are respected (generations, children per
// couple, lifespans, marriage ages, the mother's last child); a founder
// without a spouse gets one; locked people are kept by "Try again";
// children follow the lineage rule and take the founder's culture;
// "Keep" adds everything as one undo step.

using System;
using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Xunit;

namespace Worldbuilder.Model.Tests.GeneratorTests;

public sealed class LineageGeneratorTests
{
    private static CharacterBook FounderAlone()
    {
        CharacterBook book = CharacterBook.Empty
            .WithCharacterAttribute(NameListChoiceTests.Culture())
            .WithLineage(new Lineage("ln-1", "Aldings", new MapColour(200, 0, 0)))
            .WithAdded(new Character("ch-founder", "Aldric") { Sex = Sex.Male, Birth = new CharacterDate(1000, ""), LineageId = "ln-1" });
        return book.WithCharacterValue("ch-founder", "at-culture", null, AttributeValue.FromChoice("cu-runian"));
    }

    private static GeneratedFamily Make(CharacterBook book, LineageSettings settings, long seed)
    {
        return LineageGenerator.Generate(new LineageRequest(book, "ch-founder", settings, seed, NameListChoiceTests.Library()));
    }

    // What makes a family, without the random IDs: slot, name, sex, dates, mark.
    private static List<string> Shape(GeneratedFamily family)
    {
        return family.People.Select(person => family.SlotOf(person.Id) + " " + person.Name + " " + person.Sex + " "
            + person.Birth.Number + "-" + person.Death.Number + " " + person.OutOfWedlock + " " + person.AdoptiveParentIds.Count).ToList();
    }

    [Fact]
    public void The_same_seed_makes_the_same_family_and_another_seed_another()
    {
        CharacterBook book = FounderAlone();
        List<string> first = Shape(Make(book, LineageSettings.Medieval, 42));
        List<string> again = Shape(Make(book, LineageSettings.Medieval, 42));
        List<string> other = Shape(Make(book, LineageSettings.Medieval, 43));
        Assert.True(first.Count > 3);
        Assert.Equal(first, again);
        Assert.NotEqual(first, other);
    }

    [Fact]
    public void Families_noted_by_their_seed_stay_the_same_in_later_versions()
    {
        // The numbers are "fingerprints" (a sum over every word of the family)
        // taken from version 0.52.0. A change of the order of the random draws
        // changes them: then every seed a user wrote down gives another family.
        Assert.Equal(3958393142u, Fingerprint(LineageSettings.Medieval, 42));
        Assert.Equal(185464586u, Fingerprint(LineageSettings.Elves, 7));
        Assert.Equal(3215845569u, Fingerprint(LineageSettings.Modern with { Generations = 6, MarryPercent = 90 }, 3));
    }

    // One number for a whole family, worked out from its shape (the FNV-1a hash, as in CharacterColours.cs).
    private static uint Fingerprint(LineageSettings settings, long seed)
    {
        uint hash = 2166136261;
        foreach (char letter in string.Join("|", Shape(Make(FounderAlone(), settings, seed))))
        {
            hash ^= letter;
            hash = unchecked(hash * 16777619);
        }

        return hash;
    }

    [Fact]
    public void A_founder_without_a_spouse_gets_one_and_a_married_founder_keeps_theirs()
    {
        GeneratedFamily alone = Make(FounderAlone(), LineageSettings.Medieval, 1);
        Character spouse = alone.InSlot(GeneratedFamily.FounderSpouseSlot)!;
        Assert.Equal(Sex.Female, spouse.Sex);
        Assert.Contains(alone.Marriages, marriage => marriage.Joins("ch-founder") && marriage.Joins(spouse.Id));

        CharacterBook married = FounderAlone()
            .WithAdded(new Character("ch-wife", "Matilda") { Sex = Sex.Female, Birth = new CharacterDate(1002, "") })
            .WithMarriage(new Marriage("mg-1", "ch-founder", "ch-wife") { Married = new CharacterDate(1020, "") });
        GeneratedFamily family = Make(married, LineageSettings.Medieval with { ChildrenMin = 2 }, 1);
        Assert.Null(family.InSlot(GeneratedFamily.FounderSpouseSlot));
        Character first = family.InSlot("1")!;
        Assert.True(first.FatherId == "ch-founder" || first.AdoptiveParentIds.Contains("ch-founder"));
        Assert.True(first.Birth.Number > 1020);
    }

    [Fact]
    public void The_numbers_are_respected()
    {
        LineageSettings settings = new LineageSettings
        {
            Generations = 3, ChildrenMin = 0, ChildrenMax = 3, LifespanMin = 50, LifespanMax = 60,
            MarriageAgeMin = 20, MarriageAgeMax = 25, MarryPercent = 100, ChildDeathPercent = 0,
            OutOfWedlockPercent = 0, AdoptionPercent = 0, YearsBetweenChildrenMin = 2, YearsBetweenChildrenMax = 2, LastChildAge = 40,
        };
        for (long seed = 0; seed < 20; seed++)
        {
            GeneratedFamily family = Make(FounderAlone(), settings, seed);
            foreach (Character person in family.People)
            {
                string slot = family.SlotOf(person.Id)!;
                double life = person.Death.Number!.Value - person.Birth.Number!.Value;
                Assert.InRange(life, 50, 60.0 + 25);  // a spouse may live past 60 only to reach the wedding
                if (slot.EndsWith('s') || slot == "S")
                {
                    continue;
                }

                Assert.True(slot.Split('.').Length <= 3, "at most 3 generations: " + slot);
                int number = int.Parse(slot.Split('.').Last());
                Assert.InRange(number, 1, 3);
                Character mother = family.Preview.Find(person.MotherId)!;
                Assert.InRange(person.Birth.Number!.Value - mother.Birth.Number!.Value, 20, 40);
            }

            foreach (Marriage marriage in family.Marriages)
            {
                foreach (Character partner in new[] { family.Preview.Find(marriage.FirstId)!, family.Preview.Find(marriage.SecondId)! })
                {
                    Assert.InRange(marriage.Married.Number!.Value - partner.Birth.Number!.Value, 20, 25);
                }
            }
        }
    }

    [Fact]
    public void Children_follow_the_lineage_rule_and_take_the_founders_culture()
    {
        GeneratedFamily family = Make(FounderAlone(), LineageSettings.Medieval with { ChildrenMin = 3, AdoptionPercent = 0 }, 5);
        Character child = family.InSlot("1")!;
        Assert.Equal("ln-1", child.LineageId);
        Assert.Equal("cu-runian", child.ValueAt("at-culture", 2000)!.ChoiceId);
        Character spouse = family.InSlot("S")!;
        Assert.Null(spouse.LineageId);
        Assert.Equal("cu-runian", spouse.ValueAt("at-culture", 2000)!.ChoiceId);

        // Runian names only (the founder's culture names that list), or a parent's name.
        string[] runian = { "Aldric", "Edwin", "Osric", "Matilda", "Wenna" };
        Assert.All(family.People, person => Assert.Contains(person.Name, runian));
    }

    [Fact]
    public void Locked_people_and_their_forebears_are_kept_by_try_again()
    {
        LineageSettings settings = LineageSettings.Medieval with { ChildrenMin = 2, ChildDeathPercent = 0, MarryPercent = 100, AdoptionPercent = 0, OutOfWedlockPercent = 0 };
        GeneratedFamily first = Make(FounderAlone(), settings, 7);
        Character grandchild = first.InSlot("1.1")!;
        LineageRequest retry = new LineageRequest(FounderAlone(), "ch-founder", settings, 8, NameListChoiceTests.Library())
        {
            Previous = first,
            Locked = new[] { "1.1" },
        };
        GeneratedFamily second = LineageGenerator.Generate(retry);
        foreach (string slot in new[] { "1.1", "1", "1s", "S" })
        {
            Assert.Equal(first.InSlot(slot), second.InSlot(slot));
        }

        Assert.Equal(grandchild.Id, second.InSlot("1.1")!.Id);
        Assert.NotEqual(Shape(first), Shape(second));
    }

    [Fact]
    public void Expand_adds_the_forebears_and_their_spouses()
    {
        HashSet<string> kept = GeneratedFamily.Expand(new[] { "2.1.3" });
        string[] expected = { "2", "2.1", "2.1.3", "2.1s", "2s", "S" };
        Assert.Equal(expected, kept.OrderBy(slot => slot, StringComparer.Ordinal));
    }

    [Fact]
    public void A_huge_family_stops_at_the_limit_and_says_so()
    {
        LineageSettings settings = LineageSettings.Medieval with
        {
            Generations = 20, ChildrenMin = 6, ChildrenMax = 6, MarryPercent = 100, ChildDeathPercent = 0,
            YearsBetweenChildrenMin = 1, YearsBetweenChildrenMax = 1,
        };
        GeneratedFamily family = Make(FounderAlone(), settings, 3);
        Assert.InRange(family.People.Count, LineageGenerator.MostPeople - 2, LineageGenerator.MostPeople);
        Assert.Contains("Stopped at 5,000 people", family.Note);
    }

    [Fact]
    public void Without_name_lists_people_have_no_name_and_the_note_says_why()
    {
        GeneratedFamily family = LineageGenerator.Generate(new LineageRequest(FounderAlone(), "ch-founder", LineageSettings.Medieval, 1, NameLibrary.Empty));
        // Only a son named after the founder (an ancestor's name) can have a name.
        Assert.All(family.People, person => Assert.Contains(person.Name, new[] { "", "Aldric" }));
        Assert.Contains("Some people have no name", family.Note);
    }

    [Fact]
    public void Keep_adds_the_family_as_one_undo_step()
    {
        MapEditor editor = new MapEditor();
        Assert.True(editor.Execute(new AddCharacterCommand(new Character("ch-founder", "Aldric") { Sex = Sex.Male, Birth = new CharacterDate(1000, "") })).WasDone);
        GeneratedFamily family = Make(editor.Characters, LineageSettings.Medieval, 9);
        int before = editor.Characters.Characters.Count;
        Assert.True(editor.Execute(new AddFamilyCommand(family.People, family.Marriages)).WasDone);
        Assert.Equal(before + family.People.Count, editor.Characters.Characters.Count);
        editor.Undo();
        Assert.Equal(before, editor.Characters.Characters.Count);
        Assert.Empty(editor.Characters.Marriages);
    }

    [Fact]
    public void A_founder_who_died_a_child_has_no_descendants_and_the_note_says_why()
    {
        CharacterBook book = FounderAlone();
        book = book.WithChanged(book.Find("ch-founder")! with { Death = new CharacterDate(1008, "") });
        GeneratedFamily family = Make(book, LineageSettings.Medieval, 1);
        Assert.Empty(family.People);
        Assert.Contains("died before the youngest marriage age", family.Note);
    }

    [Fact]
    public void The_couple_is_the_founder_and_the_spouse_of_the_latest_wedding()
    {
        CharacterBook book = FounderAlone()
            .WithAdded(new Character("ch-second", "Wenna") { Sex = Sex.Female, Birth = new CharacterDate(1010, "") })
            .WithAdded(new Character("ch-first", "Matilda") { Sex = Sex.Female, Birth = new CharacterDate(1002, "") })
            .WithMarriage(new Marriage("mg-2", "ch-founder", "ch-second") { Married = new CharacterDate(1040, "") })
            .WithMarriage(new Marriage("mg-1", "ch-founder", "ch-first") { Married = new CharacterDate(1020, "") });
        GeneratedFamily family = Make(book, LineageSettings.Medieval with { ChildrenMin = 1, AdoptionPercent = 0, OutOfWedlockPercent = 0 }, 4);
        Assert.Equal("ch-second", family.InSlot("1")!.MotherId);
    }

    [Fact]
    public void Checked_settings_make_sense()
    {
        LineageSettings odd = new LineageSettings { Generations = 99, ChildrenMin = 4, ChildrenMax = 2, MarryPercent = 150, LifespanMin = -3, LastChildAge = 1 };
        LineageSettings fixedUp = odd.Checked();
        Assert.Equal(LineageSettings.MostGenerations, fixedUp.Generations);
        Assert.Equal(4, fixedUp.ChildrenMax);
        Assert.Equal(100, fixedUp.MarryPercent);
        Assert.Equal(1, fixedUp.LifespanMin);
        Assert.Equal(fixedUp.MarriageAgeMin, fixedUp.LastChildAge);
    }

    [Fact]
    public void Presets_are_saved_by_name_and_imports_keep_both()
    {
        LineagePresets presets = LineagePresets.Starting.WithSaved("elves", LineageSettings.Elves with { Generations = 2 });
        Assert.Equal(new[] { "Medieval", "elves", "Modern" }, presets.Names());  // replaced, under the name as typed
        Assert.Equal(2, presets.Find("Elves")!.Settings.Generations);
        presets = presets.WithImported(new[] { new LineagePreset("Elves", LineageSettings.Elves) });
        Assert.Equal(new[] { "Medieval", "elves", "Modern", "Elves (2)" }, presets.Names());
        Assert.Equal(new[] { "Medieval", "Modern", "Elves (2)" }, presets.Without("ELVES").Names());
    }
}
