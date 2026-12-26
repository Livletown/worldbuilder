// ExampleWorldLand.cs
//
// WHAT: the land of the example world: islands, a river, cities, dates,
// terrain, culture, population, and regions made of counties.
// WHY APART: to keep each file short (ExampleWorld.cs explains the whole).

using System;
using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.Islands;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Model.Examples;

/// <summary>The land.</summary>
public static partial class ExampleWorld
{
    // The large island and a small one, each province with a name.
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
    }

    private static void AddRiverAndCities(MapEditor editor)
    {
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

    // The terrain of each province.
    private static void AddTerrain(MapEditor editor)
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
    }

    private static void AddCulture(MapEditor editor)
    {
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
    }

    // More people near Valmere, the largest city.
    private static void AddPopulation(MapEditor editor)
    {
        NumberScale scale = new NumberScale(0, 60000, new MapColour(245, 235, 200), new MapColour(160, 60, 30));
        Do(editor.Execute(new CreateAttributeCommand(AttributeDefinition.MakeNumber("at-population", "Population", scale))));
        foreach (Province province in editor.Map.Provinces.ToList())
        {
            Position centre = CentreOf(editor, province);
            double people = Math.Round(Math.Max(2000, 60000 - (120 * Math.Sqrt(Math.Pow(centre.X - 520, 2) + Math.Pow(centre.Y - 450, 2)))) / 500) * 500;
            Do(editor.Execute(new SetAttributeValueCommand("at-population", new[] { province.Id }, AttributeValue.FromNumber(people))));
        }
    }

    // Nested groups: two regions, four counties.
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
}
