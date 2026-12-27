// ObjectRow.cs (subset 3.5 Object lists)
//
// WHAT: one object (a character, a state, a date...)
// as a list shows it: its name and a few words, plus what the list needs
// to search, sort and group it.
//
// WHY ONE SHAPE FOR EVERY KIND: the list control then works the same way
// for all of them. What a kind does not have (a colour, a star...) stays
// empty.

using System;
using System.Collections.Generic;

namespace Worldbuilder.Presentation.ObjectLists;

/// <summary>
/// One object of a list. Example: <c>new ObjectRow("ch-1", "Robert", "1032 – 1080", "alive, 34", "")</c>.
/// </summary>
/// <param name="Id">The object's ID.</param>
/// <param name="Name">The name to show ("(no name)" for none).</param>
/// <param name="Detail">A detail shown in brackets, for example the years of birth and death; "" for none.</param>
/// <param name="Note">How the object is now, shown last, for example "alive, 34" or "12 members"; "" for none.</param>
/// <param name="SearchText">Extra text the search also looks in (the notes).</param>
public sealed record ObjectRow(string Id, string Name, string Detail, string Note, string SearchText)
{
    private readonly string? sortName;

    /// <summary>
    /// The name it is sorted by; the shown name unless given. Rulers give
    /// "Harold 9" for Harold IX, so that he comes after Harold V.
    /// </summary>
    public string SortName
    {
        get { return sortName ?? Name; }
        init { sortName = value; }
    }

    /// <summary>The object's colour, "#rrggbb", or "" when it has none.</summary>
    public string ColourText { get; init; } = "";

    /// <summary>The name of what it lies in (a larger group, a state above), or "".</summary>
    public string LargerName { get; init; } = "";

    /// <summary>True when starred: favourites come first.</summary>
    public bool Favourite { get; init; }

    /// <summary>When it was last used (bigger is more recent, 0 = never).</summary>
    public int LastUsed { get; init; }

    /// <summary>The number it is sorted by "by date": a birth, a founding; null when unknown.</summary>
    public double? Date { get; init; }

    /// <summary>True when the object itself is hidden from the lists (format 1.11).</summary>
    public bool Hidden { get; init; }

    /// <summary>Its tags.</summary>
    public IReadOnlyList<string> Tags { get; init; } = Array.Empty<string>();

    /// <summary>The line shown in a list, for example "Robert (1032 – 1080) · alive, 34".</summary>
    public string Shown
    {
        get
        {
            string text = Detail.Length > 0 ? Name + " (" + Detail + ")" : Name;
            text = Hidden ? text + " (hidden)" : text;
            return Note.Length > 0 ? text + " · " + Note : text;
        }
    }
}
