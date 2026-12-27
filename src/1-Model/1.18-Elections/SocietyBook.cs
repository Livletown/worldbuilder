// SocietyBook.cs
//
// WHAT: all the societies of a map (format 1.37). Never changed: With and
// Without give a new book, so an undo step only keeps the two books.
//
// FROM NEWER APPS: a society that uses a word this app does not know (a new way
// of voting, for example) is kept as the text of the file and written back
// unchanged. It is not shown: running half of its rules would give false results.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Elections;

/// <summary>The societies of a map (see the file header).</summary>
public sealed class SocietyBook
{
    /// <summary>A book without societies.</summary>
    public static readonly SocietyBook Empty = new SocietyBook(new List<Society>(), new List<string>());

    /// <summary>Creates a book.</summary>
    /// <param name="societies">The societies (the list is copied).</param>
    /// <param name="fromNewerApps">The texts of those only a newer app can read (the list is copied).</param>
    /// <exception cref="ArgumentException">When two societies have the same ID.</exception>
    public SocietyBook(IEnumerable<Society> societies, IEnumerable<string> fromNewerApps)
    {
        ArgumentNullException.ThrowIfNull(societies);
        ArgumentNullException.ThrowIfNull(fromNewerApps);
        Societies = new List<Society>(societies);
        FromNewerApps = new List<string>(fromNewerApps);
        HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (Society society in Societies)
        {
            if (!ids.Add(society.Id))
            {
                throw new ArgumentException("Two societies have the ID '" + society.Id + "'.");
            }
        }
    }

    /// <summary>The societies, in the order they were made.</summary>
    public IReadOnlyList<Society> Societies { get; }

    /// <summary>The societies only a newer app can read, as texts of the file.</summary>
    public IReadOnlyList<string> FromNewerApps { get; }

    /// <summary>True when there is nothing to save.</summary>
    public bool IsEmpty
    {
        get { return Societies.Count == 0 && FromNewerApps.Count == 0; }
    }

    /// <summary>A society by ID.</summary>
    /// <param name="societyId">The ID.</param>
    /// <returns>The society, or null.</returns>
    public Society? Find(string? societyId)
    {
        return new List<Society>(Societies).Find(society => society.Id == societyId);
    }

    /// <summary>A copy with a society added, or changed when its ID is there already.</summary>
    /// <param name="society">The society as it should be.</param>
    /// <returns>The copy.</returns>
    public SocietyBook With(Society society)
    {
        ArgumentNullException.ThrowIfNull(society);
        List<Society> all = new List<Society>(Societies);
        int index = all.FindIndex(one => one.Id == society.Id);
        if (index < 0)
        {
            all.Add(society);
        }
        else
        {
            all[index] = society;
        }

        return new SocietyBook(all, FromNewerApps);
    }

    /// <summary>A copy without a society.</summary>
    /// <param name="societyId">Its ID.</param>
    /// <returns>The copy.</returns>
    public SocietyBook Without(string societyId)
    {
        List<Society> all = new List<Society>(Societies);
        all.RemoveAll(society => society.Id == societyId);
        return new SocietyBook(all, FromNewerApps);
    }

    /// <summary>Makes a new ID.</summary>
    /// <param name="prefix">What it names: "sy" society, "tr" trait, "tv" value, "pa" party, "el" election, "ev" event.</param>
    /// <returns>For example "sy-3f9k2m7q0x1z".</returns>
    public static string NewId(string prefix)
    {
        return StableIds.NewIdLike(prefix);
    }
}
