// FoldersJson.cs
//
// WHAT: reads and writes the folders of the lists of objects (format 1.30,
// subset 1.13): the optional top-level "listFolders" list. Example:
//   "listFolders": [
//     { "id": "fd-1", "list": "characters", "name": "France", "objects": ["ch-4"] },
//     { "id": "fd-2", "list": "characters", "name": "Exiled nobles", "parent": "fd-1",
//       "hidden": true, "objects": ["ch-1", "ch-2"] } ]
// "id" and "list" are required ("list" is a key of FolderLists.cs).
// "parent" is the folder it lies in; "hidden" is written only when true;
// "objects" lists the IDs of the objects in it, sorted, so the same map
// always gives the same file.
//
// WHY THESE RULES (the project owner's file rules, CLAUDE.md, step 12):
//   - unknown fields inside a folder are KEPT (Extras);
//   - a folder of a list this app does not know (a newer app's list) is
//     kept and not shown;
//   - an object that no longer exists is kept in its folder and not used
//     (FolderBook.cs says why);
//   - an object written in two folders counts in the first one;
//   - a folder in a folder that does not exist, or in itself, refuses the
//     file with the reason, like every other wrong field.
//
// OLDER APPS: an app of format 1.29 keeps "listFolders" as an unknown
// top-level field and writes it back unchanged.

using System;
using System.Collections.Generic;
using System.Text.Json;
using Worldbuilder.Model.ListFolders;

namespace Worldbuilder.Storage.FormatAndVersions;

/// <summary>Reads and writes the folders of the lists (see the file header).</summary>
internal static class FoldersJson
{
    private const string ListField = "list";
    private const string Parent = "parent";
    private const string Objects = "objects";

    private static readonly string[] KnownInFolder = { FieldNames.Id, FieldNames.Name, ListField, Parent, FieldNames.Hidden, Objects };

    /// <summary>Writes the list (left out when there is no folder).</summary>
    /// <param name="writer">The JSON writer, inside the top object.</param>
    /// <param name="book">The folders.</param>
    public static void Write(Utf8JsonWriter writer, FolderBook book)
    {
        if (book.Folders.Count == 0)
        {
            return;
        }

        // The objects of each folder, gathered in one pass.
        Dictionary<string, List<string>> objects = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        foreach (ListFolder folder in book.Folders)
        {
            objects.Add(folder.Id, new List<string>());
        }

        foreach (KeyValuePair<string, string> place in book.Places)
        {
            objects[place.Value].Add(place.Key);
        }

        writer.WriteStartArray(FieldNames.ListFolders);
        foreach (ListFolder folder in book.Folders)
        {
            List<string> inside = objects[folder.Id];
            inside.Sort(StringComparer.Ordinal);
            WriteFolder(writer, folder, inside);
        }

        writer.WriteEndArray();
    }

    /// <summary>Reads the list (no folders when absent).</summary>
    /// <param name="top">The top of the file.</param>
    /// <param name="problems">Where problems are added (the file is then refused).</param>
    /// <returns>The folders read.</returns>
    public static FolderBook Read(JsonFieldReader top, List<string> problems)
    {
        int before = problems.Count;
        List<ListFolder> folders = new List<ListFolder>();
        Dictionary<string, string> places = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (JsonFieldReader item in CharactersJson.Items(top, FieldNames.ListFolders, problems))
        {
            string id = CharactersJson.RequiredId(item, problems);
            string list = item.Text(ListField);
            string? parent = CharactersJson.ReadOptionalId(item, Parent, problems);
            bool hidden = item.Has(FieldNames.Hidden) && item.TrueOrFalse(FieldNames.Hidden);
            List<string> objects = CharactersJson.ReadTexts(item, Objects, problems);
            if (item.Has(ListField) && list.Length == 0)
            {
                problems.Add(JsonFieldReader.Join(item.Path, ListField) + ": must name the list the folder belongs to");
            }

            if (id.Length == 0 || list.Length == 0)
            {
                continue;  // already a problem: the file is refused, nothing is lost
            }

            folders.Add(new ListFolder(id, list, CharactersJson.OptionalText(item, FieldNames.Name))
            {
                ParentId = parent,
                Hidden = hidden,
                Extras = item.Extras(KnownInFolder),
            });
            foreach (string objectId in objects)
            {
                places.TryAdd(objectId, id);  // the first folder counts
            }
        }

        if (problems.Count > before)
        {
            return FolderBook.Empty;  // the file is refused anyway; avoid follow-on messages
        }

        foreach (string problem in FolderBook.FindProblems(folders))
        {
            problems.Add(FieldNames.ListFolders + ": " + problem);
        }

        return problems.Count > before ? FolderBook.Empty : new FolderBook(folders, places);
    }

    private static void WriteFolder(Utf8JsonWriter writer, ListFolder folder, List<string> objectIds)
    {
        writer.WriteStartObject();
        writer.WriteString(FieldNames.Id, folder.Id);
        writer.WriteString(ListField, folder.ListKey);
        CharactersJson.WriteOptionalText(writer, FieldNames.Name, folder.Name.Length > 0 ? folder.Name : null);
        CharactersJson.WriteOptionalText(writer, Parent, folder.ParentId);
        if (folder.Hidden)
        {
            writer.WriteBoolean(FieldNames.Hidden, true);
        }

        if (objectIds.Count > 0)
        {
            writer.WriteStartArray(Objects);
            foreach (string objectId in objectIds)
            {
                writer.WriteStringValue(objectId);
            }

            writer.WriteEndArray();
        }

        MapJsonWriter.WriteExtras(writer, folder.Extras);
        writer.WriteEndObject();
    }
}
