// NameListKeeper.cs
//
// WHAT: the name lists of this computer while the app runs (spec 5.3):
// the library read at start, replaced and saved when the user changes it
// in the Name lists window, and given to every Generate button.
//
// WHY ONE OBJECT: the lists belong to the app, not to a map, so the main
// window keeps one keeper for all the maps it opens and hands it to each
// editing session (EditingSession.Names).
//
// NOT UNDONE BY CTRL+Z: the lists are app settings, not part of the map;
// the Name lists window saves them when it closes (Close button).

using System;
using Worldbuilder.Model.Generators;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The name lists of this computer while the app runs (see the file header).</summary>
public sealed class NameListKeeper
{
    private readonly INameListStore store;

    /// <summary>Reads the lists from a store.</summary>
    /// <param name="store">Where the lists are kept; null keeps them in memory only.</param>
    public NameListKeeper(INameListStore? store = null)
    {
        this.store = store ?? new NameListsInMemory();
        Library = this.store.Load(out string? problem);
        LoadProblem = problem;
    }

    /// <summary>The lists and settings now.</summary>
    public NameLibrary Library { get; private set; }

    /// <summary>Why the saved lists could not be read at start, or null.</summary>
    public string? LoadProblem { get; }

    /// <summary>Replaces the lists and saves them.</summary>
    /// <param name="library">The new lists and settings.</param>
    /// <returns>Null when saved; else why saving failed (the lists are still used until the app closes).</returns>
    public string? Replace(NameLibrary library)
    {
        ArgumentNullException.ThrowIfNull(library);
        Library = library;

        // The saved lists could not be read at start and the user made no
        // list since: nothing is written over the file (it may still be
        // recovered), however often the window is opened and closed.
        if (LoadProblem != null && library.Lists.Count == 0)
        {
            return LoadProblem;
        }

        try
        {
            store.Save(library);
            return null;
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            return "The name lists could not be saved: " + error.Message;
        }
    }

    /// <summary>Exports lists to a file.</summary>
    /// <param name="path">The file.</param>
    /// <param name="lists">The lists to give.</param>
    /// <returns>Null when written; else why not.</returns>
    public string? Export(string path, NameLibrary lists)
    {
        try
        {
            store.Export(path, lists);
            return null;
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            return "The lists could not be exported: " + error.Message;
        }
    }

    /// <summary>Reads lists from a file (they are not added yet: see NameLibrary.WithImported).</summary>
    /// <param name="path">The file.</param>
    /// <param name="problem">Why the file could not be read, or null.</param>
    /// <returns>The lists read, or null when the file could not be read.</returns>
    public NameLibrary? Import(string path, out string? problem)
    {
        try
        {
            problem = null;
            return store.Import(path);
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            problem = "The lists could not be imported: " + error.Message;
            return null;
        }
    }
}
