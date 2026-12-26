// MainWindowSharing.cs (subset 3.3 Interface)
//
// WHAT: another part of the MainWindow class ("partial class"): the last
// part of the project owner's characters-and-states spec (section 6):
//   - Map > Make states from a category...: one state per choice of a
//     category attribute such as "Owner", with the same provinces at every
//     date (MakeStatesCommand, subset 1.5);
//   - File > Export characters and states...: saves the map's characters
//     and states (SharedParts, subset 1.5) as a small map file with no
//     provinces, flag pictures beside it;
//   - File > Import characters and states...: adds the characters and
//     states of such a file, or of any map file, to the open map, each with
//     a new ID ("keep both copies"), in one undo step
//     (ImportSharedPartsCommand).
//
// WHY THE WORK IS IN PUBLIC METHODS (MakeStates, ExportSharedPartsAsync,
// ReadForImportAsync, ImportSharedParts): the menu handlers only ask the
// questions (file pickers, PickOneDialog); tests call the methods directly.

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.MapDocument;
using Worldbuilder.Presentation.Look;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Make states, export and import of characters and states (see the file header).</summary>
public sealed partial class MainWindow
{
    /// <summary>
    /// Makes one state per choice of a category attribute (one undo step).
    /// Example: <c>window.MakeStates("at-owner", null)</c> makes a new States attribute "Owner (states)".
    /// </summary>
    /// <param name="categoryId">The category attribute, such as "Owner".</param>
    /// <param name="targetStatesId">An existing States attribute to add the states to, or null for a new one.</param>
    /// <returns>True when done; false with a message in the window when not.</returns>
    public bool MakeStates(string categoryId, string? targetStatesId)
    {
        ArgumentNullException.ThrowIfNull(categoryId);
        if (session == null)
        {
            return false;
        }

        AttributeDefinition? category = session.Editor.Timed.Starting.Find(categoryId);
        string newName = (category?.Name ?? "Category") + " (states)";
        CommandResult result = session.Editor.Execute(new MakeStatesCommand(categoryId, targetStatesId, StableIds.NewAttributeId(), newName));
        MessageText.Text = result.WasDone
            ? "Made " + CountWords.Of(category!.Choices.Count, "state") + " from \"" + category.Name + "\". The category stays until you delete it."
            : "No states were made: " + result.RefusalReason;
        return result.WasDone;
    }

    /// <summary>Saves the map's characters and states to a file (a map file with no provinces).</summary>
    /// <param name="path">The file to create or replace.</param>
    /// <returns>True when saved; false with a message in the window when not.</returns>
    public async Task<bool> ExportSharedPartsAsync(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        if (files == null || session == null)
        {
            return false;
        }

        MapDocument shared = SharedParts.Of(session.Editor.ToDocument());
        if (SharedParts.IsEmpty(shared))
        {
            MessageText.Text = "This map has no characters and no states to export.";
            return false;
        }

        try
        {
            await files.SaveAsync(new MapWithImage(shared, null, null, session.PictureBytes()), path);
        }
        catch (Exception problem)
        {
            MessageText.Text = "The characters and states could not be exported. " + problem.Message;
            return false;
        }

        MessageText.Text = "Exported " + CountWords.Of(shared.Characters.Characters.Count, "character") + " and " + CountWords.Of(CountStates(shared.Attributes), "state")
            + " to " + Path.GetFileName(path) + ".";
        return true;
    }

    /// <summary>Reads a file's characters and states for an import, each with a new ID.</summary>
    /// <param name="path">A file made by Export characters and states, or any map file.</param>
    /// <returns>The shared parts, or null with a message in the window when the file cannot be read.</returns>
    public async Task<MapWithImage?> ReadForImportAsync(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        if (files == null || session == null)
        {
            return null;
        }

        try
        {
            return await files.OpenForImportAsync(path, session.Editor.Timed.Timeline);
        }
        catch (Exception problem)
        {
            MessageText.Text = "The file could not be read. " + problem.Message;
            return null;
        }
    }

    /// <summary>Adds the characters and states read by <see cref="ReadForImportAsync"/> to the map (one undo step).</summary>
    /// <param name="shared">What was read.</param>
    /// <param name="targetStatesId">A States attribute of this map for every imported state, or null to add the file's States attributes as new ones.</param>
    /// <returns>True when done; false with a message in the window when not.</returns>
    public bool ImportSharedParts(MapWithImage shared, string? targetStatesId)
    {
        ArgumentNullException.ThrowIfNull(shared);
        if (session == null)
        {
            return false;
        }

        CommandResult result = session.Editor.Execute(new ImportSharedPartsCommand(shared.Map, targetStatesId));
        if (!result.WasDone)
        {
            MessageText.Text = "Nothing was imported: " + result.RefusalReason;
            return false;
        }

        // The flags' pictures and the portraits, saved beside this map at the next save.
        session.KeepPictures(shared.Map.Characters, shared.PictureBytes);
        MessageText.Text = "Imported " + CountWords.Of(shared.Map.Characters.Characters.Count, "character") + " and " + CountWords.Of(CountStates(shared.Map.Attributes), "state")
            + (targetStatesId == null ? "" : " into the chosen States attribute (kinds of link with the same name are shared)")
            + ". They own no province here yet: paint them in. Undo takes the import back.";
        return true;
    }

    // A map file's name without its ending: "my.world.map.json.gz" gives "my.world".
    private static string MapNameOf(string fileName)
    {
        foreach (string ending in new[] { ".map.json.gz", ".map.json", ".json.gz", ".json", ".gz" })
        {
            if (fileName.EndsWith(ending, StringComparison.OrdinalIgnoreCase))
            {
                return fileName.Substring(0, fileName.Length - ending.Length);
            }
        }

        return fileName;
    }

    // Every state of every States attribute of a book.
    private static int CountStates(AttributeBook book)
    {
        int count = 0;
        foreach (AttributeDefinition attribute in book.Attributes)
        {
            count += attribute.Kind == AttributeKind.States ? attribute.States.Count : 0;
        }

        return count;
    }

    // The map's attributes of one kind, in the user's order.
    private List<AttributeDefinition> AttributesOfKind(AttributeKind kind)
    {
        List<AttributeDefinition> found = new List<AttributeDefinition>();
        foreach (AttributeDefinition attribute in session!.Editor.Timed.Starting.Attributes)
        {
            if (attribute.Kind == kind)
            {
                found.Add(attribute);
            }
        }

        return found;
    }

    // Asks where states go: Cancelled when the user cancelled; TargetId null for a new attribute, else an existing States attribute's ID.
    private async Task<(bool Cancelled, string? TargetId)> AskStatesTargetAsync(string title, string newEntry, string okText)
    {
        List<AttributeDefinition> statesAttributes = AttributesOfKind(AttributeKind.States);
        if (statesAttributes.Count == 0)
        {
            return (false, null);
        }

        List<string> entries = new List<string> { newEntry };
        foreach (AttributeDefinition attribute in statesAttributes)
        {
            entries.Add("Add them to \"" + attribute.Name + "\"");
        }

        int picked = await PickOneDialog.AskAsync(this, title, "Where do the states go?", entries, okText);
        if (picked < 0)
        {
            return (true, null);
        }

        return (false, picked == 0 ? null : statesAttributes[picked - 1].Id);
    }

    private async void OnMakeStatesClick(object? sender, RoutedEventArgs e)
    {
        if (session == null)
        {
            return;
        }

        List<AttributeDefinition> categories = AttributesOfKind(AttributeKind.Category);
        if (categories.Count == 0)
        {
            MessageText.Text = "The map has no category attribute (such as \"Owner\") to make states from.";
            return;
        }

        List<string> names = new List<string>();
        foreach (AttributeDefinition category in categories)
        {
            names.Add(category.Name + " (" + CountWords.Of(category.Choices.Count, "value") + ")");
        }

        int picked = await PickOneDialog.AskAsync(this, "Make states", "Which category becomes states?", names, "Next",
            "Each value of the category becomes a state with the same name, colour and provinces, at every date. The category itself stays until you delete it.");
        if (picked < 0)
        {
            return;
        }

        (bool cancelled, string? targetId) = await AskStatesTargetAsync("Make states",
            "A new States attribute (in an existing one, the provinces of this category lose their states there; running it twice makes the states twice)", "Make states");
        if (!cancelled)
        {
            MakeStates(categories[picked].Id, targetId);
        }
    }

    private async void OnExportSharedClick(object? sender, RoutedEventArgs e)
    {
        if (files == null || session == null)
        {
            return;
        }

        string mapName = currentPath == null ? "My map" : MapNameOf(Path.GetFileName(currentPath));
        FilePickerSaveOptions options = new FilePickerSaveOptions
        {
            Title = "Export characters and states",
            SuggestedFileName = mapName + " - characters and states.map.json",
            DefaultExtension = "map.json",
            FileTypeChoices = new List<FilePickerFileType> { PlainMapType },
            ShowOverwritePrompt = true,
        };
        IStorageFile? file = await StorageProvider.SaveFilePickerAsync(options);
        string? path = file?.TryGetLocalPath();
        if (path != null)
        {
            await ExportSharedPartsAsync(WithMapEnding(path, false));
        }
    }

    private async void OnImportSharedClick(object? sender, RoutedEventArgs e)
    {
        if (files == null || session == null)
        {
            return;
        }

        FilePickerOpenOptions options = new FilePickerOpenOptions
        {
            Title = "Import characters and states from a file or another map",
            AllowMultiple = false,
            FileTypeFilter = new List<FilePickerFileType> { PlainMapType, CompressedMapType, FilePickerFileTypes.All },
        };
        IReadOnlyList<IStorageFile> picked = await StorageProvider.OpenFilePickerAsync(options);
        string? path = picked.Count == 0 ? null : picked[0].TryGetLocalPath();
        MapWithImage? shared = path == null ? null : await ReadForImportAsync(path);
        if (shared == null)
        {
            return;
        }

        // The dates were matched with this map's dates when the file was read;
        // the question below is modal, so they cannot change in between (if
        // they did, the command would refuse rather than add a second date).
        string? targetId = null;
        if (CountStates(shared.Map.Attributes) > 0)
        {
            bool cancelled;
            (cancelled, targetId) = await AskStatesTargetAsync("Import characters and states", "As new States attributes, as in the file", "Import");
            if (cancelled)
            {
                return;
            }
        }

        ImportSharedParts(shared, targetId);
    }
}
