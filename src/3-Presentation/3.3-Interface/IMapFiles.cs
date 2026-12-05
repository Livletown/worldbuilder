// IMapFiles.cs
//
// WHAT: what the window needs from "files": open a map, save a map,
// autosave it, and find maps left by a crash. Only the description (an
// "interface" in C#); the real work is done by the storage set (2), and
// the app host (4.1) connects the two (MapFilesConnector).
//
// WHY AN INTERFACE: the architecture rule says the interface (set 3) never
// uses storage (set 2), so that how files work can change without touching
// the window, and the window can be tested with pretend files.

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using Worldbuilder.Model.MapDocument;

namespace Worldbuilder.Presentation.Interface;

/// <summary>A map left behind by an app that did not close normally.</summary>
/// <param name="Id">An ID the files service understands.</param>
/// <param name="OriginalPath">The user's own file for this map, or null when it was never saved.</param>
/// <param name="SavedAt">When it was autosaved (local time).</param>
public sealed record RecoverableMap(string Id, string? OriginalPath, DateTime SavedAt);

/// <summary>Opening, saving and autosaving maps (see the file header).</summary>
public interface IMapFiles
{
    /// <summary>Opens a map file and the background image beside it.</summary>
    /// <param name="path">The file's path.</param>
    /// <returns>The map and its image (bytes null when the image file is missing).</returns>
    /// <exception cref="Exception">The file cannot be read or is not a valid map; the message says why, in plain words.</exception>
    Task<MapWithImage> OpenAsync(string path);

    /// <summary>Saves a map (compressed when the path ends with ".gz") and its image beside it.</summary>
    /// <param name="content">The map (a read-only snapshot) and its image's bytes.</param>
    /// <param name="path">The file to create or replace.</param>
    /// <returns>A task that ends when everything is written.</returns>
    /// <exception cref="Exception">The file could not be written; the old one is unchanged.</exception>
    Task SaveAsync(MapWithImage content, string path);

    /// <summary>Copies the map to the private recovery folder (never over the user's file).</summary>
    /// <param name="content">The map (a read-only snapshot) and its image's bytes.</param>
    /// <param name="originalPath">The user's own file for this map, or null.</param>
    /// <returns>A task that ends when the copy is written.</returns>
    Task AutosaveAsync(MapWithImage content, string? originalPath);

    /// <summary>Deletes this app's autosaved copy (after saving, or when closing normally).</summary>
    void ForgetAutosave();

    /// <summary>Lists maps left by apps that did not close normally, newest first.</summary>
    /// <returns>The maps (usually none).</returns>
    IReadOnlyList<RecoverableMap> FindRecoverable();

    /// <summary>Opens a left-over map.</summary>
    /// <param name="map">One of FindRecoverable's maps.</param>
    /// <returns>The map and its image.</returns>
    Task<MapWithImage> RecoverAsync(RecoverableMap map);

    /// <summary>Deletes a left-over map (recovered and saved again, or refused).</summary>
    /// <param name="map">One of FindRecoverable's maps.</param>
    void DiscardRecoverable(RecoverableMap map);
}
