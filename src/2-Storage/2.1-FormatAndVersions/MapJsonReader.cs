// MapJsonReader.cs
//
// WHAT: turns the text of a map file into a MapDocument.
//
// HOW, in order:
//   1. Parse the text as JSON (refuse text that is not JSON).
//   2. Check the "format" marker and the "formatVersion".
//   3. Refuse a NEWER major version (this app would misread it); upgrade an
//      OLDER major version through the migration chain.
//   4. Read points, borders (with recipes), provinces, (format 1.2)
//      attributes with the provinces' values, (format 1.4) rivers and
//      cities (FeaturesJson.cs) and (format 1.5) the history's dates and
//      each province's dated values (HistoryJson.cs), (format 1.6) custom
//      border styles (CustomStylesJson.cs), (format 1.7) the cities' values
//      (read with the provinces' values), (format 1.10) the look of names
//      and borders (LookJson.cs), (format 1.13) the characters and
//      marriages (CharactersJson.cs), noting every missing or wrong
//      field. Unknown fields are kept (ExtraFields).
//   5. Check the map's consistency with MapValidator (IDs exist, rings close...).
//   6. If anything went wrong, throw ONE MapFileException listing every problem.
//      Problems come in two rounds: if step 4 found any, the file is refused
//      before step 5, because consistency checks on half-read data would
//      give confusing messages. Fixing the first round may reveal a second.
//
// WHY THE JSON TREE ("JsonNode") INSTEAD OF AUTOMATIC CONVERSION: reading
// field by field is longer, but every check and every error message is
// visible here, and unknown fields are easy to keep. Memory note (inferred):
// the tree takes several times the file's size in memory; to be measured with
// the 5,000-province benchmark in step 3.

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Nodes;

using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Cartography;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Chronicle;
using Worldbuilder.Model.Elections;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.ListFolders;
using Worldbuilder.Model.Labels;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.TerrainStyles;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Storage.FormatAndVersions;

/// <summary>Reads map files. Example: <c>MapDocument map = MapJsonReader.Read(text);</c>.</summary>
public static class MapJsonReader
{
    /// <summary>Reads a map of this app's major version (no upgrade of older majors: see the other Read).</summary>
    /// <param name="text">The whole content of a map file.</param>
    /// <returns>The map.</returns>
    /// <exception cref="MapFileException">The file is not a valid map; Problems lists why.</exception>
    public static MapDocument Read(string text)
    {
        return Read(text, MigrationChain.WithoutUpgrades());
    }

    /// <summary>Reads a map with a given migration chain (used by tests).</summary>
    /// <param name="text">The whole content of a map file.</param>
    /// <param name="migrations">Upgrades older files; its target is the newest major version accepted.</param>
    /// <returns>The map.</returns>
    /// <exception cref="MapFileException">The file is not a valid map; Problems lists why.</exception>
    public static MapDocument Read(string text, MigrationChain migrations)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(migrations);

        JsonObject root = ParseRoot(text);
        CheckFormatAndUpgrade(root, migrations);

        List<string> problems = new List<string>();
        JsonFieldReader top = new JsonFieldReader(root, "", problems);

        List<MapPoint> points = new List<MapPoint>();
        foreach (JsonFieldReader item in ObjectsInList(top, FieldNames.Points, problems))
        {
            points.Add(ReadPoint(item));
        }

        List<Border> borders = new List<Border>();
        List<BorderRecipe> recipes = new List<BorderRecipe>();
        foreach (JsonFieldReader item in ObjectsInList(top, FieldNames.Borders, problems))
        {
            borders.Add(ReadBorder(item, recipes, problems));
        }

        // Two borders with the same ID would make the MapDocument refuse their
        // recipes with a programmer's error. Dropping the second recipe is safe:
        // the duplicate ID itself is reported by MapValidator, so the file is
        // refused anyway, with a clear message.
        recipes = KeepFirstRecipePerBorder(recipes);

        List<Province> provinces = new List<Province>();
        List<FoundValues> foundValues = new List<FoundValues>();
        List<FoundValues> foundHistory = new List<FoundValues>();
        foreach (JsonFieldReader item in ObjectsInList(top, FieldNames.Provinces, problems))
        {
            provinces.Add(ReadProvince(item, foundValues, foundHistory, problems));
        }

        // Since format 1.7 cities have values too. Their problems are
        // forgiven: a wrong city value is left out (CityValuesJson.cs says why).
        List<FoundValues> cityValues = new List<FoundValues>();
        List<FoundValues> cityHistory = new List<FoundValues>();
        MapFeatures features = FeaturesJson.Read(top, cityValues, cityHistory, problems);
        AttributeBook attributes = AttributesJson.Read(top, problems);
        attributes = ProvinceValuesJson.ReadAll(attributes, foundValues, problems);
        Timeline timeline = HistoryJson.ReadDates(top, problems);
        attributes = AttributesJson.DropMovesAtUnknownDates(attributes, timeline);  // format 1.11
        attributes = TimedAttributes.WithStateCirclesCut(attributes, timeline);  // format 1.12: a file edited by hand still opens
        ChangeLog changes = HistoryJson.ReadAll(attributes, timeline, foundHistory, problems);
        (attributes, changes) = CityValuesJson.ReadAll(attributes, timeline, changes, cityValues, cityHistory);
        BackgroundImage? background = BackgroundJson.Read(top, problems);
        List<BackgroundImage> otherBackgrounds = BackgroundJson.ReadOthers(top, problems);
        if (background == null && otherBackgrounds.Count > 0)
        {
            // A 1.7 app removed the shown image but kept the list it does not
            // know: the first kept image is shown instead (nothing is lost).
            background = otherBackgrounds[0];
            otherBackgrounds.RemoveAt(0);
        }

        (background, otherBackgrounds) = BackgroundAnglesJson.Read(top, background, otherBackgrounds, problems);  // format 1.23
        MapLook look = LookJson.Read(top, problems);
        CharacterBook characters = CharactersJson.Read(top, problems);  // format 1.13
        HistoryNotes notes = NotesJson.Read(top, problems);  // format 1.25
        TimelineBook timelineBook = TimelineJson.Read(top, problems);  // format 1.26
        bool viewMode = top.Has(FieldNames.ViewMode) && top.TrueOrFalse(FieldNames.ViewMode);  // format 1.27, missing = false
        FolderBook folders = FoldersJson.Read(top, problems);  // format 1.30
        CartographyBook cartography = CartographyJson.Read(top, problems);  // format 1.31
        SocietyBook societies = SocietiesJson.Read(top, problems);  // format 1.37
        ExtraFields mapExtras = top.Extras(FieldNames.KnownAtTop);

        if (problems.Count > 0)
        {
            throw new MapFileException(problems);
        }

        MapDocument map;
        try
        {
            map = new MapDocument(points, borders, recipes, provinces, mapExtras, background, attributes, features,
                timeline, changes, otherBackgrounds, look, characters, notes, timelineBook, viewMode, folders, cartography, societies);
        }
        catch (ArgumentException broken)
        {
            // A rule only the whole history can check, such as links
            // between states going round in a circle at one date (format 1.12).
            throw new MapFileException(new List<string> { broken.Message });
        }

        List<string> consistencyProblems = MapValidator.FindProblems(map);
        if (consistencyProblems.Count > 0)
        {
            throw new MapFileException(consistencyProblems);
        }

        return map;
    }

    private static List<BorderRecipe> KeepFirstRecipePerBorder(List<BorderRecipe> recipes)
    {
        HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
        List<BorderRecipe> kept = new List<BorderRecipe>();
        foreach (BorderRecipe recipe in recipes)
        {
            if (seen.Add(recipe.BorderId))
            {
                kept.Add(recipe);
            }
        }

        return kept;
    }

    private static JsonObject ParseRoot(string text)
    {
        // A field written twice in one object ({"x": 1, "x": 2}) is refused
        // while parsing: otherwise it would only fail later, deep inside
        // reading, with an unclear error.
        JsonDocumentOptions parseOptions = new JsonDocumentOptions { AllowDuplicateProperties = false };
        JsonNode? root;
        try
        {
            root = JsonNode.Parse(text, nodeOptions: null, documentOptions: parseOptions);
        }
        catch (JsonException error)
        {
            // The parser's message gives the line and position of the mistake.
            throw new MapFileException(new[] { "The file is not valid JSON text: " + error.Message });
        }

        if (root == null || root.GetValueKind() != JsonValueKind.Object)
        {
            throw new MapFileException(new[] { "The file must start with '{': it is not a map file." });
        }

        return root.AsObject();
    }

    // Steps 2 and 3 of the header. Problems here stop reading at once: with a
    // wrong marker or version, the rest of the file cannot be trusted.
    private static void CheckFormatAndUpgrade(JsonObject root, MigrationChain migrations)
    {
        List<string> problems = new List<string>();
        JsonFieldReader top = new JsonFieldReader(root, "", problems);
        string marker = top.Text(FieldNames.Format);
        string versionText = top.Text(FieldNames.FormatVersion);
        if (problems.Count > 0)
        {
            throw new MapFileException(problems);
        }

        if (marker != FieldNames.FormatMarker)
        {
            throw new MapFileException(new[] { "format: is '" + marker + "', expected '" + FieldNames.FormatMarker + "'. This is not a map file of this app." });
        }

        if (!FormatVersion.TryParse(versionText, out FormatVersion version))
        {
            throw new MapFileException(new[] { "formatVersion: '" + versionText + "' is not a version like \"1.0\"." });
        }

        if (version.Major > migrations.TargetMajor)
        {
            throw new MapFileException(new[]
            {
                "This map uses file format " + version + ", made by a newer version of the app. "
                + "This app reads formats up to " + migrations.TargetMajor + ".x. Please install an app version that reads format " + version.Major + ".x.",
            });
        }

        migrations.Upgrade(root, version);
    }

    // Goes through a list field whose items must all be objects, giving one
    // JsonFieldReader per item (items that are not objects become problems).
    private static List<JsonFieldReader> ObjectsInList(JsonFieldReader parent, string listName, List<string> problems)
    {
        List<JsonFieldReader> items = new List<JsonFieldReader>();
        JsonArray list = parent.List(listName);
        for (int i = 0; i < list.Count; i++)
        {
            string path = JsonFieldReader.Join(parent.Path, listName) + "[" + i + "]";
            JsonNode? node = list[i];
            if (node == null || node.GetValueKind() != JsonValueKind.Object)
            {
                problems.Add(path + ": must be an object in curly brackets { }");
                continue;
            }

            items.Add(new JsonFieldReader(node.AsObject(), path, problems));
        }

        return items;
    }

    private static MapPoint ReadPoint(JsonFieldReader item)
    {
        string id = item.Text(FieldNames.Id);
        Position position = new Position(item.Number(FieldNames.X), item.Number(FieldNames.Y));
        ExtraFields extras = item.Extras(FieldNames.KnownInPoint);
        return new MapPoint(id, position, extras);
    }

    // Reads a border; if it has a recipe, the recipe is added to "recipes".
    private static Border ReadBorder(JsonFieldReader item, List<BorderRecipe> recipes, List<string> problems)
    {
        string id = item.Text(FieldNames.Id);
        string start = item.Text(FieldNames.Start);
        string end = item.Text(FieldNames.End);
        List<Position> line = item.Positions(FieldNames.Line);
        ExtraFields extras = item.Extras(FieldNames.KnownInBorder);

        BorderRecipe? recipe = RecipeJson.Read(item, id, problems);
        if (recipe != null)
        {
            recipes.Add(recipe);
        }

        return new Border(id, start, end, line, extras);
    }

    // Reads a province; its "values" (format 1.2) and "history" (format
    // 1.5) are noted, to be read once every attribute and date is known.
    private static Province ReadProvince(JsonFieldReader item, List<FoundValues> foundValues, List<FoundValues> foundHistory,
        List<string> problems)
    {
        string id = item.Text(FieldNames.Id);
        JsonObject? values = item.OptionalObject(FieldNames.Values);
        if (values != null)
        {
            foundValues.Add(new FoundValues(id, values, JsonFieldReader.Join(item.Path, FieldNames.Values)));
        }

        JsonObject? history = item.OptionalObject(FieldNames.History);
        if (history != null)
        {
            foundHistory.Add(new FoundValues(id, history, JsonFieldReader.Join(item.Path, FieldNames.History)));
        }

        string name = item.Text(FieldNames.Name);
        List<ProvinceRing> rings = new List<ProvinceRing>();
        JsonArray ringList = item.List(FieldNames.Rings);
        for (int r = 0; r < ringList.Count; r++)
        {
            string ringPath = JsonFieldReader.Join(item.Path, FieldNames.Rings) + "[" + r + "]";
            JsonNode? ringNode = ringList[r];
            if (ringNode == null || ringNode.GetValueKind() != JsonValueKind.Array)
            {
                problems.Add(ringPath + ": must be a list in square brackets [ ]");
                continue;
            }

            rings.Add(ReadRing(ringNode.AsArray(), ringPath, problems));
        }

        ExtraFields extras = item.Extras(FieldNames.KnownInProvince);
        return new Province(id, name, rings, extras);
    }

    // A ring is a list of steps {"border": "bd-...", "reversed": false}.
    // Steps may NOT carry extra fields (see docs/file-format.md): an unknown
    // field inside a step is reported as a problem rather than silently lost.
    private static ProvinceRing ReadRing(JsonArray stepList, string ringPath, List<string> problems)
    {
        List<BorderStep> steps = new List<BorderStep>();
        for (int s = 0; s < stepList.Count; s++)
        {
            string stepPath = ringPath + "[" + s + "]";
            JsonNode? stepNode = stepList[s];
            if (stepNode == null || stepNode.GetValueKind() != JsonValueKind.Object)
            {
                problems.Add(stepPath + ": must be an object like {\"border\": \"bd-...\", \"reversed\": false}");
                continue;
            }

            JsonFieldReader step = new JsonFieldReader(stepNode.AsObject(), stepPath, problems);
            steps.Add(new BorderStep(step.Text(FieldNames.Border), step.TrueOrFalse(FieldNames.Reversed)));
            foreach (KeyValuePair<string, string> unknown in step.Extras(new[] { FieldNames.Border, FieldNames.Reversed }).All)
            {
                problems.Add(JsonFieldReader.Join(stepPath, unknown.Key) + ": ring steps cannot hold other fields");
            }
        }

        return new ProvinceRing(steps);
    }
}
