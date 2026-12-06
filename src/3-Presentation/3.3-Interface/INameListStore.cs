// INameListStore.cs
//
// WHAT: what the windows need to keep name lists (spec 5.3): read and
// save the lists of this computer, and export or import a file of lists.
// Only the description (an "interface"); the app host (subset 4.3) does
// the work with the storage set.
//
// WHY AN INTERFACE: the interface set (3) never uses storage (2), as for
// map files (IMapFiles.cs); tests use a pretend store in memory.

using Worldbuilder.Model.Generators;

namespace Worldbuilder.Presentation.Interface;

/// <summary>Keeps the name lists of this computer (see the file header).</summary>
public interface INameListStore
{
    /// <summary>Reads the lists of this computer.</summary>
    /// <param name="problem">Set to the reason, in words, when the saved lists could not be read (an empty library is returned then); null otherwise.</param>
    /// <returns>The library (empty on a new computer).</returns>
    NameLibrary Load(out string? problem);

    /// <summary>Saves the lists of this computer.</summary>
    /// <param name="library">The lists and settings.</param>
    /// <exception cref="System.Exception">When the file cannot be written; the message says why.</exception>
    void Save(NameLibrary library);

    /// <summary>Writes lists to a file to give to someone.</summary>
    /// <param name="path">The file to create or replace.</param>
    /// <param name="lists">The lists to give (a library holding only them).</param>
    /// <exception cref="System.Exception">When the file cannot be written; the message says why.</exception>
    void Export(string path, NameLibrary lists);

    /// <summary>Reads lists from a file someone gave.</summary>
    /// <param name="path">The file.</param>
    /// <returns>The lists in it (its settings are not used).</returns>
    /// <exception cref="System.Exception">When the file cannot be read or is not a file of name lists; the message says why.</exception>
    NameLibrary Import(string path);
}

/// <summary>A store in memory only: lists last until the app closes (tests, and an app without settings).</summary>
public sealed class NameListsInMemory : INameListStore
{
    private NameLibrary saved;

    /// <summary>Starts with some lists.</summary>
    /// <param name="start">The lists at first, or null for none.</param>
    public NameListsInMemory(NameLibrary? start = null)
    {
        saved = start ?? NameLibrary.Empty;
    }

    /// <inheritdoc/>
    public NameLibrary Load(out string? problem)
    {
        problem = null;
        return saved;
    }

    /// <inheritdoc/>
    public void Save(NameLibrary library)
    {
        saved = library;
    }

    /// <inheritdoc/>
    public void Export(string path, NameLibrary lists)
    {
        throw new System.NotSupportedException("Export needs the app's settings (this app was started without them).");
    }

    /// <inheritdoc/>
    public NameLibrary Import(string path)
    {
        throw new System.NotSupportedException("Import needs the app's settings (this app was started without them).");
    }
}
