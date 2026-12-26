// ExampleWorld.cs
//
// WHAT: builds the small invented world of File > Demo map: two islands,
// terrain, cultures, dates, states with their people, a timeline, and old-map
// drawings. The pictures of the wiki show the same world. This file has the
// order of the work and the tools; the other files each add one part.
//
// WHY IN CODE and not a map file: every line says what it adds, and the world
// always follows the app as it is now. It is made only with commands, the
// same ones the windows use, so it also shows how they work together.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Model.Examples;

/// <summary>The example world (see the file header).</summary>
public static partial class ExampleWorld
{
    /// <summary>The ID of the attribute that says which state owns a province: the map mode to show first.</summary>
    public const string StatesId = "at-states";

    /// <summary>The ID of the date with the most to see.</summary>
    public const string BestDateId = "dt-1066";

    private const double SnapDistance = 6;

    // The flag of Valmere, drawn for this world.
    private const string FlagDrawing = "<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 30 20\">"
        + "<rect width=\"30\" height=\"20\" fill=\"#f2c200\"/><path d=\"M12,0 h6 v20 h-6 z M0,7 h30 v6 h-30 z\" fill=\"#c8102e\"/></svg>";

    /// <summary>The middle of the large island.</summary>
    public static readonly Position Middle = new Position(620, 480);

    /// <summary>The bytes of the only flag, an SVG picture: whoever opens the world adds it to the open map's flags.</summary>
    public static readonly IReadOnlyList<byte> Flag = Encoding.UTF8.GetBytes(FlagDrawing);

    private static string FlagName
    {
        get { return StateFlag.NameFor(Flag.ToArray(), ".svg"); }
    }

    /// <summary>The whole world as a map just opened: nothing to undo, drawings of the Cartography layer included.</summary>
    /// <returns>A new map. Example: <c>MapEditor world = ExampleWorld.Build();</c>.</returns>
    public static MapEditor Build()
    {
        MapEditor editor = new MapEditor();
        Fill(editor);
        Decorate(editor);
        return new MapEditor(editor.ToDocument());
    }

    /// <summary>Fills an empty map with the world, without the drawings of the Cartography layer.</summary>
    /// <param name="editor">The map.</param>
    public static void Fill(MapEditor editor)
    {
        ArgumentNullException.ThrowIfNull(editor);
        AddLand(editor);
        AddRiverAndCities(editor);
        AddDates(editor);
        AddTerrain(editor);
        AddCulture(editor);
        AddPopulation(editor);
        AddRegions(editor);
        AddStates(editor);
        AddStateValues(editor);
        AddDynasties(editor);
        AddFaiths(editor);
        AddFamily(editor);
        AddMarriages(editor);
        AddOffices(editor);
        AddCouncil(editor);
        AddRelations(editor);
        AddTexts(editor);
    }

    /// <summary>The provinces whose middle fits a test.</summary>
    /// <param name="editor">The map.</param>
    /// <param name="fits">The test on the middle of a province.</param>
    /// <returns>Their IDs.</returns>
    public static List<string> Where(MapEditor editor, Func<Position, bool> fits)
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

    // The middle of the box round a province.
    private static Position CentreOf(MapEditor editor, Province province)
    {
        IEnumerable<Position> outline = province.Rings[0].Steps.SelectMany(step => editor.Map.FullLine(editor.Map.GetBorder(step.BorderId)));
        BoundingBox box = BoundingBox.Around(outline);
        return new Position((box.MinX + box.MaxX) / 2, (box.MinY + box.MaxY) / 2);
    }

    // Runs one command. A refusal is a fault of these files, so it stops everything.
    private static void Do(CommandResult result)
    {
        if (!result.WasDone)
        {
            throw new InvalidOperationException("The example world is wrong: " + result.CommandName + " refused: " + result.RefusalReason);
        }
    }

    private static void Set(MapEditor editor, string attributeId, Func<Position, bool> fits, AttributeValue value)
    {
        Do(editor.Execute(new SetAttributeValueCommand(attributeId, Where(editor, fits), value)));
    }
}
