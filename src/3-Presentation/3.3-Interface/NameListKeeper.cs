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
// THE LIST PICKED BY HAND (PickedList): the drop-down list "Names from"
// beside every Generate button (NameListChooser.cs). It is one choice for the
// whole app, kept until the app closes and not saved: at the next start the
// choice is automatic again, so a list picked months ago never surprises.
//
// NOT UNDONE BY CTRL+Z: the lists are app settings, not part of the map;
// the Name lists window saves them when it closes (Close button).

using System;
using Worldbuilder.Model.Generators;
using Worldbuilder.Presentation.ObjectLists;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The name lists of this computer while the app runs (see the file header).</summary>
public sealed class NameListKeeper
{
    private readonly INameListStore store;
    private string pickedName = "";  // the list picked by hand, "" for the automatic choice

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

    /// <summary>How the user left the list of the Name lists window (grouping, order...), kept until the app closes.</summary>
    public ListMemory ListMemory { get; } = new ListMemory();

    /// <summary>The list picked by hand for the Generate buttons, or null for the automatic choice (NameListChoice).</summary>
    public NameList? PickedList
    {
        get { return Library.Find(pickedName); }
    }

    /// <summary>Raised after the lists or the list picked by hand changed (the drop-down lists then follow).</summary>
    public event EventHandler? Changed;

    /// <summary>Picks a list by hand for the Generate buttons.</summary>
    /// <param name="listName">The list's name, or "" for the automatic choice.</param>
    public void Pick(string listName)
    {
        pickedName = listName ?? "";
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Keeps the pick on a list the user renames (called before Replace gives the library with the new name).</summary>
    /// <param name="oldName">The list's name until now.</param>
    /// <param name="newName">Its new name.</param>
    public void FollowRename(string oldName, string newName)
    {
        if (string.Equals(pickedName, oldName, StringComparison.OrdinalIgnoreCase))
        {
            pickedName = newName;
        }
    }

    /// <summary>Why the saved lists could not be read at start, or null.</summary>
    public string? LoadProblem { get; }

    /// <summary>Replaces the lists and saves them.</summary>
    /// <param name="library">The new lists and settings.</param>
    /// <returns>Null when saved; else why saving failed (the lists are still used until the app closes).</returns>
    public string? Replace(NameLibrary library)
    {
        ArgumentNullException.ThrowIfNull(library);
        Library = library;
        if (PickedList == null)
        {
            pickedName = "";  // the list picked was removed: automatic again
        }

        Changed?.Invoke(this, EventArgs.Empty);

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
