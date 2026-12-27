// StateNames.cs
//
// WHAT: the short and long names of states (format 1.34, the project
// owner's request of 27 December 2026):
//   - SHORT NAME: the country's name alone, "France", or an abbreviation,
//     "USSR" (PoliticalState.Name);
//   - TITLE: what comes before it, "Kingdom of" (PoliticalState.Title);
//   - LONG NAME: the title and the short name, "Kingdom of France", unless
//     the user wrote one by hand, "Union of Soviet Socialist Republics"
//     (PoliticalState.WrittenLongName).
// It also holds StateNameStyle: which of the two the map writes.
//
// WHY THE SHORT NAME IS THE OLD "Name": before format 1.34 a state had one
// name. It is now the short one, so older files look exactly as before, and
// an older app shows a newer file with its short names.
//
// WHY THE TITLE IS APART from the long name: the project owner may later
// want titles that change through time (a duchy that becomes a kingdom). A
// list of dated titles can then be added beside this one, as was done for
// the links of states (StateLinkChange), and long names follow by themselves.

using System;

namespace Worldbuilder.Model.Attributes;

/// <summary>Which name of a state is written.</summary>
public enum StateNameForm
{
    /// <summary>The short name, such as "France" (the default).</summary>
    Short,

    /// <summary>The long name, such as "Kingdom of France".</summary>
    Long,
}

/// <summary>Which names of states the map writes (part of the map's look, MapLook in subset 1.8).</summary>
public sealed record StateNameStyle
{
    /// <summary>The choices of a new map, and of a map saved before format 1.34: short names everywhere.</summary>
    public static readonly StateNameStyle Default = new StateNameStyle();

    /// <summary>The name of the state itself.</summary>
    public StateNameForm Own { get; init; } = StateNameForm.Short;

    /// <summary>The name of its overlord, in the brackets under it: "(France)" under "Burgundy" (LinkKind.NamedWithUpper).</summary>
    public StateNameForm Overlord { get; init; } = StateNameForm.Short;
}

/// <summary>Makes long names from titles (see the file header).</summary>
public static class StateNames
{
    /// <summary>
    /// The long name of a state. Examples: ("France", "Kingdom of", "")
    /// gives "Kingdom of France"; ("Orléans", "Duché d'", "") gives "Duché
    /// d'Orléans"; a long name written by hand is given back as it is.
    /// </summary>
    /// <param name="shortName">The short name.</param>
    /// <param name="title">The title, or "" for none.</param>
    /// <param name="writtenLongName">The long name written by hand, or "" for none.</param>
    /// <returns>The long name; the short one when there is neither a title nor a written one.</returns>
    public static string LongNameOf(string shortName, string title, string writtenLongName)
    {
        ArgumentNullException.ThrowIfNull(shortName);
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(writtenLongName);
        if (writtenLongName.Trim().Length > 0)
        {
            return writtenLongName;
        }

        // A title alone ("Kingdom of") would say nothing.
        if (title.Trim().Length == 0 || shortName.Trim().Length == 0)
        {
            return shortName;
        }

        return title.Trim() + SpaceAfter(title.Trim()) + shortName;
    }

    /// <summary>
    /// A name without the title it begins with. Example: "Kingdom of France"
    /// with the title "Kingdom of" gives "France". It lets the user give a
    /// title to a state named before titles existed without its long name
    /// becoming "Kingdom of Kingdom of France".
    /// </summary>
    /// <param name="name">The name typed.</param>
    /// <param name="title">The title typed, or "".</param>
    /// <returns>The rest of the name; the whole name when it does not begin with the title, or is nothing else.</returns>
    public static string WithoutTitle(string name, string title)
    {
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(title);
        string start = title.Trim();
        if (start.Length == 0)
        {
            return name;
        }

        start += SpaceAfter(start);
        bool beginsWithTitle = name.StartsWith(start, StringComparison.OrdinalIgnoreCase);
        string rest = beginsWithTitle ? name.Substring(start.Length).Trim() : "";
        return rest.Length > 0 ? rest : name;
    }

    // A space, but none after an apostrophe: French writes "Duché d'Orléans".
    // Both the straight apostrophe and the curved one (U+2019) count.
    private static string SpaceAfter(string title)
    {
        char last = title[title.Length - 1];
        return last == '\'' || last == '\u2019' ? "" : " ";
    }
}
