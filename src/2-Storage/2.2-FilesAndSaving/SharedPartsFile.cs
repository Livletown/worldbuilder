// SharedPartsFile.cs
//
// WHAT: reads a map file (or a file made by "Export characters and
// states") for "Import characters and states" (the project owner's
// characters-and-states spec, section 6). It gives the file's shared
// parts (SharedParts.cs in subset 1.5: characters, lineages, States
// attributes...) with NEW IDs, ready to be added to the open map by
// ImportSharedPartsCommand. Exporting needs nothing special: the shared
// parts are saved as an ordinary map file (MapFileStore).
//
// WHY NEW IDS ("keep both copies", spec, inferred): friends share copies of
// one map, so the file may hold the very characters and states of the open
// map, with the same IDs. Each imported thing therefore gets a new ID of
// the same kind ("ch-" stays "ch-", StableIds.NewIdLike), and every place
// in the file that names it follows.
//
// HOW THE IDS ARE CHANGED (one simple rule, on the file's text): every
// value of a field called "id" is an ID made by the app. The shared parts
// are written as text (the current format, MapJsonWriter), each such ID is
// given a new one, then every text value in the file that equals an old ID
// is replaced by its new one, and the text is read again (MapJsonReader),
// which checks everything. Working on the text means no field can be
// forgotten, even one added by a later version. Known limit: a free text
// (a name, a note) that is exactly an ID, such as "ch-3f9k2m7q0x1z", would
// be changed too; nobody types that.
//
// DATES are the one exception: a date of the file with the same number as
// a date of the open map takes that date's ID, so "1477" stays one date in
// the map instead of two.

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Tasks;

using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Model.Time;
using Worldbuilder.Storage.FormatAndVersions;

namespace Worldbuilder.Storage.FilesAndSaving;

/// <summary>
/// Reads a file's characters and states for an import, with new IDs (see the file header).
/// Example: <c>MapWithImage shared = await SharedPartsFile.LoadForImportAsync(path, editor.Timed.Timeline);</c>.
/// </summary>
public static class SharedPartsFile
{
    /// <summary>Opens a map file and gives its shared parts with new IDs, and its pictures (flags and portraits), named after their content.</summary>
    /// <param name="filePath">The file: a map, or a file made by "Export characters and states".</param>
    /// <param name="target">The open map's dates: a date with the same number takes its ID.</param>
    /// <param name="upgrades">How to upgrade files of older major versions, or null for none.</param>
    /// <returns>The shared parts (a map with no provinces) and the flag pictures found beside the file.</returns>
    /// <exception cref="MapFileException">When the file cannot be read as a map.</exception>
    public static async Task<MapWithImage> LoadForImportAsync(string filePath, Timeline target, MigrationChain? upgrades = null)
    {
        ArgumentNullException.ThrowIfNull(filePath);
        ArgumentNullException.ThrowIfNull(target);
        MapWithImage whole = await MapFileStore.LoadWithImageAsync(filePath, upgrades);
        return await Task.Run(() =>
        {
            Dictionary<string, string> newNames = PictureNames(whole);
            Dictionary<string, byte[]> pictures = new Dictionary<string, byte[]>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, byte[]> picture in whole.PictureBytes)
            {
                pictures[newNames[picture.Key]] = picture.Value;
            }

            return new MapWithImage(WithNewIds(SharedParts.Of(whole.Map), target, newNames), null, null, pictures);
        });
    }

    // The name each picture gets in the open map: the one made from its
    // content. Usually it has it already; a file renamed or changed by hand
    // ("king.png") has not, and the open map may hold another "king.png".
    private static Dictionary<string, string> PictureNames(MapWithImage whole)
    {
        List<string> flags = whole.Map.Characters.FlagFileNames();
        Dictionary<string, string> names = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (KeyValuePair<string, byte[]> picture in whole.PictureBytes)
        {
            string ending = Path.GetExtension(picture.Key);
            names[picture.Key] = flags.Contains(picture.Key)
                ? StateFlag.NameFor(picture.Value, ending)
                : CharacterPortrait.NameFor(picture.Value, ending);
        }

        return names;
    }

    /// <summary>The shared parts of a map with new IDs (see the file header).</summary>
    /// <param name="shared">The shared parts (from <see cref="SharedParts.Of"/>).</param>
    /// <param name="target">The open map's dates: a date with the same number takes its ID.</param>
    /// <param name="pictureNames">Old to new names of the picture files, or null to keep them.</param>
    /// <returns>The same parts, every ID changed (dates: as described in the file header).</returns>
    public static MapDocument WithNewIds(MapDocument shared, Timeline target, IReadOnlyDictionary<string, string>? pictureNames = null)
    {
        ArgumentNullException.ThrowIfNull(shared);
        ArgumentNullException.ThrowIfNull(target);
        JsonDocumentOptions parseOptions = new JsonDocumentOptions { AllowDuplicateProperties = false };
        JsonNode root = JsonNode.Parse(MapJsonWriter.Write(shared), null, parseOptions)!;
        Dictionary<string, string> newIds = new Dictionary<string, string>(pictureNames ?? new Dictionary<string, string>(), StringComparer.Ordinal);
        foreach (HistoryDate date in shared.Time.Timeline.Dates)
        {
            newIds[date.Id] = target.FindByOrder(date.Order)?.Id ?? StableIds.NewIdLike(date.Id);
        }

        CollectIds(root, newIds);
        root = Replaced(root, newIds);
        return MapJsonReader.Read(root.ToJsonString(), MigrationChain.WithoutUpgrades());
    }

    // Gives a new ID to the value of every "id" field in the tree that has none yet.
    private static void CollectIds(JsonNode? node, Dictionary<string, string> newIds)
    {
        if (node is JsonObject item)
        {
            foreach (KeyValuePair<string, JsonNode?> field in item)
            {
                if (field.Key == FieldNames.Id && field.Value is JsonValue value && value.TryGetValue(out string? id)
                    && !newIds.ContainsKey(id))
                {
                    newIds.Add(id, StableIds.NewIdLike(id));
                }

                CollectIds(field.Value, newIds);
            }
        }
        else if (node is JsonArray list)
        {
            foreach (JsonNode? element in list)
            {
                CollectIds(element, newIds);
            }
        }
    }

    // The tree with every text value that is an old ID replaced by its new
    // ID (a node cannot simply be changed in place while it is being walked
    // through, so changed values are swapped in after the walk of each level).
    private static JsonNode Replaced(JsonNode node, Dictionary<string, string> newIds)
    {
        if (node is JsonValue value && value.TryGetValue(out string? text) && newIds.TryGetValue(text, out string? newId))
        {
            return JsonValue.Create(newId);
        }

        if (node is JsonObject item)
        {
            List<string> keys = new List<string>();
            foreach (KeyValuePair<string, JsonNode?> field in item)
            {
                keys.Add(field.Key);
            }

            foreach (string key in keys)
            {
                JsonNode? child = item[key];
                if (child != null)
                {
                    JsonNode changed = Replaced(child, newIds);
                    if (!ReferenceEquals(changed, child))
                    {
                        item[key] = changed;
                    }
                }
            }
        }
        else if (node is JsonArray list)
        {
            for (int i = 0; i < list.Count; i++)
            {
                JsonNode? child = list[i];
                if (child != null)
                {
                    JsonNode changed = Replaced(child, newIds);
                    if (!ReferenceEquals(changed, child))
                    {
                        list[i] = changed;
                    }
                }
            }
        }

        return node;
    }
}
