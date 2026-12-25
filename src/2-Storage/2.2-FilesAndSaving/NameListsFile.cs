// NameListsFile.cs
//
// WHAT: the file of name lists (spec 5.3): the app's own settings file of
// lists on this computer, and the files made by "Export" to give lists to
// friends or another computer (the same layout). Example:
//   {
//     "format": "worldbuilder-names",
//     "formatVersion": "1.2",
//     "defaultList": "Runian names",
//     "ancestorShare": 30, "parentShare": 10, "grandparentShare": 20,
//     "lists": [
//       { "name": "Runian names",
//         "maleFirstNames": ["Aldric", "Edwin"], "femaleFirstNames": ["Matilda"],
//         "lineageNames": ["Edwinings"], "stateNames": ["Westmarch"],
//         "provinceNames": ["Lakeland"] } ],
//     "folders": [
//       { "id": "fd-1", "name": "North", "parent": "fd-2", "hidden": true,
//         "lists": ["Runian names"] } ]
//   }
//
// WHY NOT IN THE MAP FILE: the project owner wants the lists in every map
// of this computer (his correction of 6 December 2026, 19:38Z); the map
// only names a list (format 1.17).
//
// LAYOUT 1.1 (0.52.0) has two shares, "parentShare" and "grandparentShare".
// "ancestorShare", their sum, is still written because an app of layout 1.0
// reads only that one. A 1.0 file has only "ancestorShare": it is split so
// that the shares stay as before when a child's grandparents are known
// (NameLibrary.SplitOldShare).
//
// LAYOUT 1.2 (0.59.0) adds the optional "folders" of the Name lists window
// (NameLibrary.Folders). When they do not hold together (edited by hand),
// they are left out: a folder only arranges the lists, which are all kept.
//
// WHY THESE RULES: a list file is small and only holds names, so reading
// is lenient: a field this app does not know is ignored (a newer app may
// add one), a name that is not text is skipped. Since such fields would
// be lost when this app saves, IsNewerThanThisApp lets the settings
// (subset 4.3) keep a copy of a newer app's file before replacing it. A file of another kind,
// or of a newer MAJOR version, is refused with the reason, so a wrong
// file never silently empties the user's lists. Saving goes through
// SafeFileWriter, so a crash while saving never damages the old file.

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using Worldbuilder.Model.Generators;
using Worldbuilder.Model.ListFolders;

namespace Worldbuilder.Storage.FilesAndSaving;

/// <summary>Reads and writes files of name lists (see the file header).</summary>
public static class NameListsFile
{
    /// <summary>The marker written in every file of name lists.</summary>
    public const string FormatMarker = "worldbuilder-names";

    /// <summary>The layout version this app writes ("major.minor"; a newer major is refused).</summary>
    public const string CurrentVersion = "1.2";

    private const int CurrentMajor = 1;
    private const int CurrentMinor = 2;

    // Each part of a list and the name of its field in the file.
    private static readonly (NameKind Kind, string Field)[] Parts =
    {
        (NameKind.MaleFirstName, "maleFirstNames"),
        (NameKind.FemaleFirstName, "femaleFirstNames"),
        (NameKind.LineageName, "lineageNames"),
        (NameKind.StateName, "stateNames"),
        (NameKind.ProvinceName, "provinceNames"),
    };

    /// <summary>Writes a library as text.</summary>
    /// <param name="library">The lists and settings.</param>
    /// <returns>The JSON text (UTF-8 when saved, "\n" line ends).</returns>
    public static string ToText(NameLibrary library)
    {
        ArgumentNullException.ThrowIfNull(library);
        JsonWriterOptions options = new JsonWriterOptions
        {
            Indented = true,
            NewLine = "\n",
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,  // keeps "Île" readable (as in map files)
        };
        using MemoryStream buffer = new MemoryStream();
        using (Utf8JsonWriter writer = new Utf8JsonWriter(buffer, options))
        {
            writer.WriteStartObject();
            writer.WriteString("format", FormatMarker);
            writer.WriteString("formatVersion", CurrentVersion);
            writer.WriteString("defaultList", library.DefaultListName);
            writer.WriteNumber("ancestorShare", library.ParentSharePercent + library.GrandparentSharePercent);
            writer.WriteNumber("parentShare", library.ParentSharePercent);
            writer.WriteNumber("grandparentShare", library.GrandparentSharePercent);
            writer.WriteStartArray("lists");
            foreach (NameList list in library.Lists)
            {
                writer.WriteStartObject();
                writer.WriteString("name", list.Name);
                foreach ((NameKind kind, string field) in Parts)
                {
                    writer.WriteStartArray(field);
                    foreach (string name in list.Names(kind))
                    {
                        writer.WriteStringValue(name);
                    }

                    writer.WriteEndArray();
                }

                writer.WriteEndObject();
            }

            writer.WriteEndArray();
            WriteFolders(writer, library.Folders);
            writer.WriteEndObject();
        }

        return Encoding.UTF8.GetString(buffer.ToArray());
    }

    /// <summary>Reads a library from text.</summary>
    /// <param name="text">The file's text.</param>
    /// <returns>The library (lists with the same name are kept both, see NameLibrary.From).</returns>
    /// <exception cref="InvalidDataException">When the text is not a file of name lists this app can read; the message says why.</exception>
    public static NameLibrary FromText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        JsonObject root = ParseRoot(text);
        if (TextOf(root["format"]) != FormatMarker)
        {
            throw new InvalidDataException("This is not a file of name lists (it has no \"format\": \"" + FormatMarker + "\").");
        }

        CheckVersion(TextOf(root["formatVersion"]));
        List<NameList> lists = new List<NameList>();
        if (root["lists"] is JsonArray items)
        {
            foreach (JsonNode? item in items)
            {
                NameList? list = ReadList(item as JsonObject);
                if (list != null)
                {
                    lists.Add(list);
                }
            }
        }

        int oldShare = NumberOf(root["ancestorShare"], NameLibrary.DefaultParentShare + NameLibrary.DefaultGrandparentShare);
        (int parentStart, int grandparentStart) = NameLibrary.SplitOldShare(oldShare);
        int parent = NumberOf(root["parentShare"], parentStart);
        int grandparent = NumberOf(root["grandparentShare"], grandparentStart);
        return NameLibrary.From(lists, TextOf(root["defaultList"]) ?? "", parent, grandparent).WithFolders(ReadFolders(root["folders"] as JsonArray));
    }

    /// <summary>Reads a file of name lists; a missing file gives an empty library.</summary>
    /// <param name="path">The file's path.</param>
    /// <returns>The library.</returns>
    /// <exception cref="InvalidDataException">When the file is not a file of name lists this app can read.</exception>
    /// <exception cref="IOException">When the file exists but cannot be read.</exception>
    public static NameLibrary Load(string path)
    {
        if (!File.Exists(path))
        {
            return NameLibrary.Empty;
        }

        return FromText(File.ReadAllText(path, Encoding.UTF8));
    }

    /// <summary>Saves a library safely (a crash while saving leaves the old file whole).</summary>
    /// <param name="path">The file to create or replace; its folder is created when missing.</param>
    /// <param name="library">The lists and settings.</param>
    /// <exception cref="IOException">When the file cannot be written.</exception>
    public static void Save(string path, NameLibrary library)
    {
        string? folder = Path.GetDirectoryName(Path.GetFullPath(path));
        if (!string.IsNullOrEmpty(folder))
        {
            Directory.CreateDirectory(folder);
        }

        byte[] bytes = Encoding.UTF8.GetBytes(ToText(library));
        SafeFileWriter.Write(path, stream => stream.Write(bytes, 0, bytes.Length));
    }

    /// <summary>True when the text is a file of name lists of a NEWER layout than this app writes (its unknown fields would be lost by saving).</summary>
    /// <param name="text">The file's text.</param>
    /// <returns>True for a newer version such as "1.3"; false otherwise, also for text that is not such a file.</returns>
    public static bool IsNewerThanThisApp(string text)
    {
        try
        {
            string[] parts = (TextOf(ParseRoot(text)["formatVersion"]) ?? "").Split('.');
            if (parts.Length != 2 || !int.TryParse(parts[0], out int major) || !int.TryParse(parts[1], out int minor))
            {
                return false;
            }

            return major > CurrentMajor || (major == CurrentMajor && minor > CurrentMinor);
        }
        catch (InvalidDataException)
        {
            return false;
        }
    }

    // The "folders" list, left out when there is no folder.
    private static void WriteFolders(Utf8JsonWriter writer, FolderBook book)
    {
        if (book.Folders.Count == 0)
        {
            return;
        }

        writer.WriteStartArray("folders");
        foreach (ListFolder folder in book.Folders)
        {
            writer.WriteStartObject();
            writer.WriteString("id", folder.Id);
            writer.WriteString("name", folder.Name);
            if (folder.ParentId != null)
            {
                writer.WriteString("parent", folder.ParentId);
            }

            if (folder.Hidden)
            {
                writer.WriteBoolean("hidden", true);
            }

            writer.WriteStartArray("lists");
            foreach (KeyValuePair<string, string> place in book.Places)
            {
                if (place.Value == folder.Id)
                {
                    writer.WriteStringValue(place.Key);
                }
            }

            writer.WriteEndArray();
            writer.WriteEndObject();
        }

        writer.WriteEndArray();
    }

    // The folders; none when they do not hold together (see the file header).
    private static FolderBook ReadFolders(JsonArray? items)
    {
        List<ListFolder> folders = new List<ListFolder>();
        Dictionary<string, string> places = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (JsonNode? node in items ?? new JsonArray())
        {
            string id = TextOf((node as JsonObject)?["id"]) ?? "";
            if (node is not JsonObject item || id.Length == 0)
            {
                continue;
            }

            folders.Add(new ListFolder(id, FolderLists.NameLists, TextOf(item["name"]) ?? "")
            {
                ParentId = TextOf(item["parent"]),
                Hidden = item["hidden"]?.GetValueKind() == JsonValueKind.True,
            });
            foreach (JsonNode? entry in item["lists"] as JsonArray ?? new JsonArray())
            {
                string? name = TextOf(entry);
                if (name != null)
                {
                    places.TryAdd(name, id);  // the first folder counts
                }
            }
        }

        return FolderBook.FindProblems(folders).Count > 0 ? FolderBook.Empty : new FolderBook(folders, places);
    }

    private static JsonObject ParseRoot(string text)
    {
        JsonDocumentOptions parseOptions = new JsonDocumentOptions { AllowDuplicateProperties = false };
        JsonNode? root;
        try
        {
            root = JsonNode.Parse(text, nodeOptions: null, documentOptions: parseOptions);
        }
        catch (JsonException error)
        {
            throw new InvalidDataException("The file is not valid JSON text: " + error.Message);
        }

        if (root == null || root.GetValueKind() != JsonValueKind.Object)
        {
            throw new InvalidDataException("This is not a file of name lists (it must start with '{').");
        }

        return root.AsObject();
    }

    private static void CheckVersion(string? version)
    {
        string[] parts = (version ?? "").Split('.');
        if (parts.Length != 2 || !int.TryParse(parts[0], out int major))
        {
            throw new InvalidDataException("The file's \"formatVersion\" is missing or not like \"1.0\".");
        }

        if (major > CurrentMajor)
        {
            throw new InvalidDataException("This file of name lists was made by a newer version of Worldbuilder (layout " + version + "): update the app to read it.");
        }
    }

    // One list; null for a list without a usable name (skipped, see the file header).
    private static NameList? ReadList(JsonObject? item)
    {
        string? name = item == null ? null : TextOf(item["name"]);
        if (item == null || name == null || name.Trim().Length == 0)
        {
            return null;
        }

        NameList list = NameList.Empty(name);
        foreach ((NameKind kind, string field) in Parts)
        {
            List<string> names = new List<string>();
            if (item[field] is JsonArray array)
            {
                foreach (JsonNode? entry in array)
                {
                    string? text = TextOf(entry);
                    if (text != null)
                    {
                        names.Add(text);
                    }
                }
            }

            list = list.With(kind, names);
        }

        return list;
    }

    // The whole number of a JSON value, or the fallback when missing or not a whole number.
    private static int NumberOf(JsonNode? node, int fallback)
    {
        if (node != null && node.GetValueKind() == JsonValueKind.Number && node.AsValue().TryGetValue(out int read))
        {
            return read;
        }

        return fallback;
    }

    // The text of a JSON string, or null for anything else (a number, a list, nothing).
    private static string? TextOf(JsonNode? node)
    {
        if (node == null || node.GetValueKind() != JsonValueKind.String)
        {
            return null;
        }

        return node.GetValue<string>();
    }
}
