// WikiExampleWorld.cs (for WikiPictures.cs)
//
// WHAT: builds the small world shown in the pictures of the wiki: two islands,
// attributes, dates, three states with their people, texts and a timeline.
// WHY IN CODE and not a map file: every line says what it adds, and the
// world always follows the app as it is now. It is made only with commands,
// the same ones the windows use.

using System;
using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Chronicle;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.Islands;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Time;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Tests.InterfaceTests;
using Xunit;

namespace Worldbuilder.Presentation.Tests.WikiTests;

/// <summary>The example world of the wiki (see the file header).</summary>
internal static class WikiExampleWorld
{
    private const double SnapDistance = 6;

    /// <summary>The middle of the large island.</summary>
    internal static readonly Position Middle = new Position(620, 480);

    /// <summary>Fills an open, empty map.</summary>
    /// <param name="session">The open map.</param>
    internal static void Fill(EditingSession session)
    {
        MapEditor editor = session.Editor;
        AddLand(editor);
        AddDates(editor);
        AddAttributes(editor);
        AddRegions(editor);
        AddStates(session);
        AddPeople(editor);
        AddOffices(editor);
        AddRelations(editor);
        AddTexts(editor);
    }

    /// <summary>The provinces whose middle fits a test.</summary>
    /// <param name="editor">The map.</param>
    /// <param name="fits">The test on the middle of a province.</param>
    /// <returns>Their IDs.</returns>
    internal static List<string> Where(MapEditor editor, Func<Position, bool> fits)
    {
        List<string> found = new List<string>();
        foreach (Province province in editor.Map.Provinces)
        {
            if (fits(CentreOf(editor, province)))
            {
                found.Add(province.Id);
            }
        }

        return found;
    }

    private static Position CentreOf(MapEditor editor, Province province)
    {
        IEnumerable<Position> outline = province.Rings[0].Steps.SelectMany(step => editor.Map.FullLine(editor.Map.GetBorder(step.BorderId)));
        BoundingBox box = BoundingBox.Around(outline);
        return new Position((box.MinX + box.MaxX) / 2, (box.MinY + box.MaxY) / 2);
    }

    private static void Do(CommandResult result)
    {
        Assert.True(result.WasDone, result.RefusalReason);
    }

    // The large island, a small one, a river and four cities.
    private static void AddLand(MapEditor editor)
    {
        IslandSettings large = new IslandSettings { Radius = 360, Provinces = 34, Elongation = 0.25, Seed = 4 };
        Do(editor.Execute(new AddIslandsCommand(IslandPlanner.Plan(editor.Map, Middle, large, SnapDistance))));
        IslandSettings small = new IslandSettings { Radius = 120, Provinces = 5, Seed = 9 };
        Do(editor.Execute(new AddIslandsCommand(IslandPlanner.Plan(editor.Map, new Position(1290, 330), small, SnapDistance))));

        string[] names = { "Aldmoor", "Brackwater", "Carrow", "Dunhollow", "Eastmarch", "Fenwick", "Greyfell", "Highmere", "Ironvale", "Kestrel", "Longdale", "Marrow" };
        int number = 0;
        foreach (Province province in editor.Map.Provinces.ToList())
        {
            string name = number < names.Length ? names[number] : names[number % names.Length] + " " + (number / names.Length + 1);
            Do(editor.Execute(new RenameProvinceCommand(province.Id, name)));
            number++;
        }

        Position[] line = { new Position(560, 300), new Position(600, 400), new Position(570, 500), new Position(640, 600), new Position(650, 730) };
        Do(editor.Execute(new AddRiverCommand(new River("rv-1", "Silverrun", line, null, RiverEffects.None), SnapDistance)));
        Do(editor.Execute(new AddCityCommand(new City("ct-1", "Valmere", new Position(520, 450)))));
        Do(editor.Execute(new AddCityCommand(new City("ct-2", "Estport", new Position(850, 520)))));
        Do(editor.Execute(new AddCityCommand(new City("ct-3", "Northwatch", new Position(660, 270)))));
        Do(editor.Execute(new AddCityCommand(new City("ct-4", "Saltholm", new Position(1290, 330)))));
    }

    private static void AddDates(MapEditor editor)
    {
        Do(editor.Execute(new AddDateCommand(new HistoryDate("dt-1000", "Year 1000", 1000))));
        Do(editor.Execute(new AddDateCommand(new HistoryDate("dt-1066", "Year 1066, the Crossing", 1066))));
        Do(editor.Execute(new AddDateCommand(new HistoryDate("dt-1204", "Year 1204", 1204))));
    }

    private static void AddAttributes(MapEditor editor)
    {
        AttributeDefinition terrain = AttributeDefinition.MakeCategory("at-terrain", "Terrain", new[]
        {
            new CategoryChoice("ch-plains", "Plains", new MapColour(196, 200, 120)),
            new CategoryChoice("ch-forest", "Forest", new MapColour(96, 140, 84)),
            new CategoryChoice("ch-hills", "Hills", new MapColour(186, 150, 100)),
            new CategoryChoice("ch-mountains", "Mountains", new MapColour(140, 124, 116)),
        });
        Do(editor.Execute(new CreateAttributeCommand(terrain)));
        Set(editor, "at-terrain", p => true, AttributeValue.FromChoice("ch-plains"));
        Set(editor, "at-terrain", p => p.X < 480, AttributeValue.FromChoice("ch-forest"));
        Set(editor, "at-terrain", p => p.X > 760, AttributeValue.FromChoice("ch-hills"));
        Set(editor, "at-terrain", p => p.Y < 330, AttributeValue.FromChoice("ch-mountains"));

        AttributeDefinition culture = AttributeDefinition.MakeCategory("at-culture", "Culture", new[]
        {
            new CategoryChoice("ch-westron", "Westron", new MapColour(92, 130, 170)),
            new CategoryChoice("ch-estvalais", "Estvalais", new MapColour(190, 90, 70)),
            new CategoryChoice("ch-norse", "Norrish", new MapColour(130, 110, 160)),
        });
        Do(editor.Execute(new CreateAttributeCommand(culture)));
        Set(editor, "at-culture", p => true, AttributeValue.FromChoice("ch-westron"));
        Set(editor, "at-culture", p => p.X > 680, AttributeValue.FromChoice("ch-estvalais"));
        Set(editor, "at-culture", p => p.Y < 360, AttributeValue.FromChoice("ch-norse"));

        NumberScale scale = new NumberScale(0, 60000, new MapColour(245, 235, 200), new MapColour(160, 60, 30));
        Do(editor.Execute(new CreateAttributeCommand(AttributeDefinition.MakeNumber("at-population", "Population", scale))));
        foreach (Province province in editor.Map.Provinces.ToList())
        {
            Position centre = CentreOf(editor, province);
            double people = Math.Round(Math.Max(2000, 60000 - (120 * Math.Sqrt(Math.Pow(centre.X - 520, 2) + Math.Pow(centre.Y - 450, 2)))) / 500) * 500;
            Do(editor.Execute(new SetAttributeValueCommand("at-population", new[] { province.Id }, AttributeValue.FromNumber(people))));
        }
    }

    // Nested groups: two regions, five counties.
    private static void AddRegions(MapEditor editor)
    {
        GroupLevel region = new GroupLevel("lv-region", "Region");
        GroupLevel county = new GroupLevel("lv-county", "County");
        ProvinceGroup[] groups =
        {
            new ProvinceGroup("gr-west", "The Westlands", new MapColour(120, 150, 110), region.Id, null),
            new ProvinceGroup("gr-east", "The Eastlands", new MapColour(200, 160, 90), region.Id, null),
            new ProvinceGroup("gr-woods", "Oldwood", new MapColour(90, 130, 90), county.Id, "gr-west"),
            new ProvinceGroup("gr-river", "Riverlands", new MapColour(110, 150, 170), county.Id, "gr-west"),
            new ProvinceGroup("gr-coast", "Goldcoast", new MapColour(220, 180, 100), county.Id, "gr-east"),
            new ProvinceGroup("gr-isles", "The Isles", new MapColour(170, 120, 150), county.Id, "gr-east"),
        };
        Do(editor.Execute(new CreateAttributeCommand(AttributeDefinition.MakeGroups("at-lands", "Lands", new[] { county, region }, groups))));
        Place(editor, "gr-woods", p => p.X < 480);
        Place(editor, "gr-river", p => p.X >= 480 && p.X < 700);
        Place(editor, "gr-coast", p => p.X >= 700 && p.X < 1100);
        Place(editor, "gr-isles", p => p.X >= 1100);
    }

    private static void Place(MapEditor editor, string groupId, Func<Position, bool> fits)
    {
        Do(editor.Execute(new PlaceInGroupCommand("at-lands", Where(editor, fits), "lv-county", groupId)));
    }

    private static void AddStates(EditingSession session)
    {
        MapEditor editor = session.Editor;
        LinkKind[] kinds = { new LinkKind("lk-sub", "Substate", true), new LinkKind("lk-vassal", "Vassal", false) };
        PoliticalState[] states =
        {
            new PoliticalState("st-valmere", "Kingdom of Valmere", new MapColour(170, 70, 60), null, null),
            new PoliticalState("st-oldwood", "Duchy of Oldwood", new MapColour(110, 150, 90), "st-valmere", "lk-sub"),
            new PoliticalState("st-estval", "Estval", new MapColour(80, 120, 160), null, null),
            new PoliticalState("st-saltholm", "County of Saltholm", new MapColour(215, 175, 85), "st-estval", "lk-vassal"),
        };
        Do(editor.Execute(new CreateAttributeCommand(AttributeDefinition.MakeStates("at-states", "States", kinds, states))));
        Set(editor, "at-states", p => p.X < 700, AttributeValue.FromState("st-valmere"));
        Set(editor, "at-states", p => p.X < 480, AttributeValue.FromState("st-oldwood"));
        Set(editor, "at-states", p => p.X >= 700, AttributeValue.FromState("st-estval"));
        Set(editor, "at-states", p => p.X >= 1100, AttributeValue.FromState("st-saltholm"));

        AttributeDefinition system = AttributeDefinition.MakeCategory("at-system", "Political system", new[]
        {
            new CategoryChoice("cs-feudal", "Feudal monarchy", new MapColour(140, 80, 120)),
            new CategoryChoice("cs-republic", "Republic", new MapColour(90, 140, 150)),
        });
        Do(editor.Execute(new AddStateAttributeCommand(system)));
        Do(editor.Execute(new SetStateValueCommand("st-valmere", "at-system", null, AttributeValue.FromChoice("cs-feudal"))));
        Do(editor.Execute(new SetStateValueCommand("st-estval", "at-system", null, AttributeValue.FromChoice("cs-feudal"))));
        Do(editor.Execute(new SetStateValueCommand("st-estval", "at-system", 1204, AttributeValue.FromChoice("cs-republic"))));
        Do(editor.Execute(new SetStateFlagCommand("st-valmere", null, session.ImportFlag(FlagsWindowTests.CrossFlag, ".svg"))));
    }

    private static Character Person(string id, string name, Sex sex, int birth, int? death, string dynasty, string? father = null, string? mother = null)
    {
        return new Character(id, name)
        {
            Sex = sex, Birth = new CharacterDate(birth, ""), Death = new CharacterDate(death, ""), LineageId = dynasty, FatherId = father, MotherId = mother,
        };
    }

    private static void AddPeople(MapEditor editor)
    {
        Do(editor.Execute(new AddLineageCommand(new Lineage("ln-val", "Valmere", new MapColour(170, 70, 60)) { Label = "House", Founded = new CharacterDate(940, "") })));
        Do(editor.Execute(new AddLineageCommand(new Lineage("ln-est", "Estval", new MapColour(80, 120, 160)) { Label = "House" })));
        Do(editor.Execute(new AddLineageCommand(new Lineage("ln-old", "Oldwood", new MapColour(110, 150, 90)) { Label = "House", FirstParentId = "ln-val", Founded = new CharacterDate(1062, "") })));

        AttributeDefinition faith = AttributeDefinition.MakeCategory("at-faith", "Faith", new[]
        {
            new CategoryChoice("cf-sun", "Sun Temple", new MapColour(225, 170, 60)),
            new CategoryChoice("cf-old", "Old Gods", new MapColour(90, 130, 100)),
            new CategoryChoice("cf-moon", "Moon Cult", new MapColour(120, 110, 165)),
        });
        Do(editor.Execute(new AddCharacterAttributeCommand(faith)));

        Character[] people =
        {
            Person("ch-1", "Aldric the Old", Sex.Male, 965, 1031, "ln-val"),
            Person("ch-2", "Matilda", Sex.Female, 972, 1040, "ln-est"),
            Person("ch-3", "Edwin", Sex.Male, 994, 1060, "ln-val", "ch-1", "ch-2"),
            Person("ch-4", "Rowena", Sex.Female, 998, 1071, "ln-val", "ch-1", "ch-2"),
            Person("ch-5", "Edith", Sex.Female, 1000, 1066, "ln-est"),
            Person("ch-6", "Harold", Sex.Male, 1024, 1090, "ln-val", "ch-3", "ch-5"),
            Person("ch-7", "Osric", Sex.Male, 1028, 1084, "ln-old", "ch-3", "ch-5"),
            Person("ch-8", "Wenna", Sex.Female, 1033, 1101, "ln-val", "ch-3", "ch-5"),
            Person("ch-9", "Leofric", Sex.Male, 1021, 1079, "ln-est"),
        };
        foreach (Character person in people)
        {
            Do(editor.Execute(new AddCharacterCommand(person)));
        }

        Do(editor.Execute(new AddMarriageCommand(new Marriage("mg-1", "ch-1", "ch-2") { Married = new CharacterDate(990, "") })));
        Do(editor.Execute(new AddMarriageCommand(new Marriage("mg-2", "ch-3", "ch-5") { Married = new CharacterDate(1020, "") })));
        Do(editor.Execute(new AddMarriageCommand(new Marriage("mg-3", "ch-9", "ch-8") { Married = new CharacterDate(1052, "") })));
        Do(editor.Execute(new SetCharacterValueCommand("ch-6", "at-faith", null, AttributeValue.FromChoice("cf-old"))));
        Do(editor.Execute(new SetCharacterValueCommand("ch-6", "at-faith", 1066, AttributeValue.FromChoice("cf-sun"))));
        Do(editor.Execute(new SetCharacterValueCommand("ch-9", "at-faith", null, AttributeValue.FromChoice("cf-moon"))));
    }

    // Kings, and a council of sixteen seats coloured by faith.
    private static void AddOffices(MapEditor editor)
    {
        Do(editor.Execute(new AddFunctionCommand(new StateFunction("fn-king", "st-valmere", "King of Valmere") { IsHeadOfState = true })));
        Do(editor.Execute(new AddFunctionCommand(new StateFunction("fn-prince", "st-estval", "Prince of Estval") { IsHeadOfState = true })));
        Do(editor.Execute(new AddHoldingCommand(new Holding("hd-1", "ch-1", "fn-king") { Start = 990, End = 1031 })));
        Do(editor.Execute(new AddHoldingCommand(new Holding("hd-2", "ch-3", "fn-king") { Start = 1031, End = 1060 })));
        Do(editor.Execute(new AddHoldingCommand(new Holding("hd-3", "ch-6", "fn-king") { Start = 1060, End = 1090 })));
        Do(editor.Execute(new AddHoldingCommand(new Holding("hd-4", "ch-9", "fn-prince") { Start = 1045 })));

        ParliamentLook byFaith = new ParliamentLook { ColourBy = ParliamentLook.ByValueOf("at-faith") };
        Do(editor.Execute(new AddFunctionCommand(new StateFunction("fn-council", "st-valmere", "Great Council") { Seats = 40, Parliament = byFaith })));
        string[] faiths = { "cf-sun", "cf-sun", "cf-old", "cf-moon", "cf-sun", "cf-old" };
        for (int i = 0; i < 36; i++)
        {
            string id = "ch-m" + i;
            Do(editor.Execute(new AddCharacterCommand(new Character(id, "Councillor " + (i + 1)) { Birth = new CharacterDate(1025, ""), Tags = new[] { "council" } })));
            Do(editor.Execute(new SetCharacterValueCommand(id, "at-faith", null, AttributeValue.FromChoice(faiths[i % faiths.Length]))));
            Do(editor.Execute(new AddHoldingCommand(new Holding("hd-m" + i, id, "fn-council") { Start = 1050 })));
        }
    }

    private static void AddRelations(MapEditor editor)
    {
        Do(editor.Execute(new AddRelationKindCommand(new RelationKind("rk-alliance", "Alliance", new MapColour(90, 140, 90)))));
        Do(editor.Execute(new AddRelationKindCommand(new RelationKind("rk-war", "War", new MapColour(190, 70, 50)))));
        Do(editor.Execute(new AddStateRelationCommand(new StateRelation("sr-1", "rk-war", "st-valmere", "st-estval") { Span = new DatedSpan(1060, 1070) })));
        Do(editor.Execute(new AddStateRelationCommand(new StateRelation("sr-2", "rk-alliance", "st-valmere", "st-saltholm") { Span = new DatedSpan(1050, null) })));
        LeagueMember[] members = { new LeagueMember("st-estval"), new LeagueMember("st-saltholm") };
        Do(editor.Execute(new AddLeagueCommand(new League("lg-1", "Sea League", "rk-alliance", members))));
    }

    private static void AddTexts(MapEditor editor)
    {
        const string Crossing = "The Crossing: the fleet of Estval lands on the Goldcoast.\n\u2022 Harold burns the bridges of the Silverrun\n\u2022 Saltholm stays out of the war";
        Do(editor.Execute(new SetHistoryNoteCommand("dt-1066", new RichText(Crossing, new[] { new StyledSpan(4, 8, TextStyle.Bold) }))));
        Do(editor.Execute(new PutPeriodCommand(new TimelinePeriod("tp-1", "The old kingdom", new TimelineDate(940), new TimelineDate(1066)) { Text = "One crown on the island" })));
        Do(editor.Execute(new PutPeriodCommand(new TimelinePeriod("tp-2", "The two crowns", new TimelineDate(1066), new TimelineDate(1204)) { Colour = new MapColour(225, 175, 95) })));
        Do(editor.Execute(new PutEventCommand(new TimelineEvent("te-1", "The Crossing", new TimelineDate(1066, 9, 28)))));
        Do(editor.Execute(new PutEventCommand(new TimelineEvent("te-2", "The long war", new TimelineDate(1060), new TimelineDate(1070)) { Colour = new MapColour(120, 90, 150) })));
        Do(editor.Execute(new SetRulersRowCommand("st-valmere")));
    }

    private static void Set(MapEditor editor, string attributeId, Func<Position, bool> fits, AttributeValue value)
    {
        Do(editor.Execute(new SetAttributeValueCommand(attributeId, Where(editor, fits), value)));
    }
}
