// CharacterBookNames.cs
//
// WHAT: another part of the CharacterBook class ("partial class"): the
// whole name of a person, with the nickname and the dynasty (format 1.35).
//
// WHY IN THE BOOK: only the book knows the name of a person's dynasty. The
// rules of writing are in CharacterNames.cs.

using System;

namespace Worldbuilder.Model.Characters;

/// <summary>The part of the book that writes people's whole names (see the file header).</summary>
public sealed partial class CharacterBook
{
    /// <summary>
    /// The whole name of a person. Example: <c>Charles “The Bold” Karling</c>,
    /// or only <c>Charles</c> for someone without a nickname.
    /// </summary>
    /// <param name="person">The person.</param>
    /// <returns>The text to show, never empty.</returns>
    public string WholeNameOf(Character person)
    {
        ArgumentNullException.ThrowIfNull(person);
        return CharacterNames.Write(person.Name, person.Nickname, FindLineage(person.LineageId)?.Name ?? "");
    }
}
