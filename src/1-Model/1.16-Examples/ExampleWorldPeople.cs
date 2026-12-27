// ExampleWorldPeople.cs
//
// WHAT: the people of the example world: three dynasties, their families and
// their faiths.
// WHY APART: to keep each file short (ExampleWorld.cs explains the whole).

using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Model.Examples;

/// <summary>The people.</summary>
public static partial class ExampleWorld
{
    private static Character Person(string id, string name, Sex sex, int birth, int? death, string dynasty, string? father = null, string? mother = null)
    {
        return new Character(id, name)
        {
            Sex = sex, Birth = new CharacterDate(birth, ""), Death = new CharacterDate(death, ""), LineageId = dynasty, FatherId = father, MotherId = mother,
        };
    }

    private static void AddDynasties(MapEditor editor)
    {
        Do(editor.Execute(new AddLineageCommand(new Lineage("ln-val", "Valmere", new MapColour(170, 70, 60)) { Label = "House", Founded = new CharacterDate(940, "") })));
        Do(editor.Execute(new AddLineageCommand(new Lineage("ln-est", "Estval", new MapColour(80, 120, 160)) { Label = "House" })));
        Do(editor.Execute(new AddLineageCommand(new Lineage("ln-old", "Oldwood", new MapColour(110, 150, 90)) { Label = "House", FirstParentId = "ln-val", Founded = new CharacterDate(1062, "") })));
    }

    private static void AddFaiths(MapEditor editor)
    {
        AttributeDefinition faith = AttributeDefinition.MakeCategory("at-faith", "Faith", new[]
        {
            new CategoryChoice("cf-sun", "Sun Temple", new MapColour(225, 170, 60)),
            new CategoryChoice("cf-old", "Old Gods", new MapColour(90, 130, 100)),
            new CategoryChoice("cf-moon", "Moon Cult", new MapColour(120, 110, 165)),
        });
        Do(editor.Execute(new AddCharacterAttributeCommand(faith)));
    }

    // Three generations, and those they married. Father and son are both an Aldric:
    // the app writes Aldric I “The Old” and Aldric II by itself.
    private static void AddFamily(MapEditor editor)
    {
        Character[] people =
        {
            Person("ch-1", "Aldric", Sex.Male, 965, 1031, "ln-val") with { Nickname = "The Old" },
            Person("ch-2", "Matilda", Sex.Female, 972, 1040, "ln-est"),
            Person("ch-3", "Aldric", Sex.Male, 994, 1060, "ln-val", "ch-1", "ch-2"),
            Person("ch-4", "Rowena", Sex.Female, 998, 1071, "ln-val", "ch-1", "ch-2"),
            Person("ch-5", "Edith", Sex.Female, 1000, 1066, "ln-est"),
            Person("ch-6", "Harold", Sex.Male, 1024, 1090, "ln-val", "ch-3", "ch-5") with { Nickname = "The Bold" },
            Person("ch-7", "Osric", Sex.Male, 1028, 1084, "ln-old", "ch-3", "ch-5"),
            Person("ch-8", "Wenna", Sex.Female, 1033, 1101, "ln-val", "ch-3", "ch-5"),
            Person("ch-9", "Leofric", Sex.Male, 1021, 1079, "ln-est"),
        };
        foreach (Character person in people)
        {
            Do(editor.Execute(new AddCharacterCommand(person)));
        }
    }

    private static void AddMarriages(MapEditor editor)
    {
        Do(editor.Execute(new AddMarriageCommand(new Marriage("mg-1", "ch-1", "ch-2") { Married = new CharacterDate(990, "") })));
        Do(editor.Execute(new AddMarriageCommand(new Marriage("mg-2", "ch-3", "ch-5") { Married = new CharacterDate(1020, "") })));
        Do(editor.Execute(new AddMarriageCommand(new Marriage("mg-3", "ch-9", "ch-8") { Married = new CharacterDate(1052, "") })));
        Do(editor.Execute(new SetCharacterValueCommand("ch-6", "at-faith", null, AttributeValue.FromChoice("cf-old"))));
        Do(editor.Execute(new SetCharacterValueCommand("ch-6", "at-faith", 1066, AttributeValue.FromChoice("cf-sun"))));
        Do(editor.Execute(new SetCharacterValueCommand("ch-9", "at-faith", null, AttributeValue.FromChoice("cf-moon"))));
    }
}
