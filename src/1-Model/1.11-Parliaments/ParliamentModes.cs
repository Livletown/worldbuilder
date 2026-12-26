// ParliamentModes.cs
//
// WHAT: the "PARLIAMENT MODES" (format 1.24): what colours the seats of a
// parliament view, chosen like a map mode. Each has a key, saved in the
// function's look (ParliamentLook.ColourBy, subset 1.9):
//   - "person": each member in their own colour (CharacterColours, the
//     same as on the "Rulers" map mode);
//   - "lineage": each member in their lineage's colour (the house);
//   - "value:<attribute ID>": each member in the colour of their value of
//     a character attribute at the date shown, with the attribute's own
//     colours (the same as on the "Rulers' <attribute>" map modes). This
//     is how a party, a faith or a rank colours a council.
// "" (no choice yet) means: the first character attribute that is shown,
// else the lineages (inferred: a party is usually a character attribute,
// and a council of nobles is told apart by houses).
//
// WHY HERE AND NOT IN THE WINDOW: the window only lists these keys; tests
// check which mode a key gives without opening a window.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Model.Parliaments;

/// <summary>The "parliament modes" (see the file header).</summary>
public static class ParliamentModes
{
    /// <summary>
    /// The modes to offer, in order: "person", "lineage", then one per
    /// character attribute that is not hidden (a hidden one is still listed
    /// when it is the mode chosen, so the list never loses it).
    /// </summary>
    /// <param name="book">The characters and their attributes.</param>
    /// <param name="chosen">The key chosen now, or null.</param>
    /// <returns>A new list of keys.</returns>
    public static List<string> KeysOf(CharacterBook book, string? chosen = null)
    {
        ArgumentNullException.ThrowIfNull(book);
        List<string> keys = new List<string> { ParliamentLook.ByPerson, ParliamentLook.ByLineage };
        foreach (AttributeDefinition attribute in book.CharacterAttributes)
        {
            string key = ParliamentLook.ByValueOf(attribute.Id);
            if (attribute.Kind != AttributeKind.FromNewerApp && (!attribute.Hidden || key == chosen))
            {
                keys.Add(key);
            }
        }

        return keys;
    }

    /// <summary>
    /// The mode really used for a saved key: the key itself when it can be
    /// shown, else the app's choice (see the file header). Example: "" with
    /// a "Faith" attribute gives "value:at-faith"; "value:at-gone" (the
    /// attribute was removed) gives the app's choice too.
    /// </summary>
    /// <param name="book">The characters and their attributes.</param>
    /// <param name="saved">The key saved in the function's look ("" for none).</param>
    /// <returns>"person", "lineage" or "value:...".</returns>
    public static string Resolve(CharacterBook book, string? saved)
    {
        ArgumentNullException.ThrowIfNull(book);
        if (saved == ParliamentLook.ByPerson || saved == ParliamentLook.ByLineage)
        {
            return saved;
        }

        if (AttributeOf(book, saved) != null)
        {
            return saved!;
        }

        foreach (AttributeDefinition attribute in book.CharacterAttributes)
        {
            if (attribute.Kind != AttributeKind.FromNewerApp && !attribute.Hidden)
            {
                return ParliamentLook.ByValueOf(attribute.Id);
            }
        }

        return ParliamentLook.ByLineage;
    }

    /// <summary>The character attribute a "value:..." key shows, or null (another key, an unknown or newer attribute).</summary>
    /// <param name="book">The characters and their attributes.</param>
    /// <param name="key">A mode's key.</param>
    /// <returns>The attribute, or null.</returns>
    public static AttributeDefinition? AttributeOf(CharacterBook book, string? key)
    {
        ArgumentNullException.ThrowIfNull(book);
        string? id = ParliamentLook.AttributeIdOf(key);
        AttributeDefinition? attribute = id == null ? null : book.FindCharacterAttribute(id);
        return attribute == null || attribute.Kind == AttributeKind.FromNewerApp ? null : attribute;
    }

    /// <summary>A mode's name for lists and the legend's title. Examples: "Members", "Lineages", "Faith".</summary>
    /// <param name="book">The characters and their attributes.</param>
    /// <param name="key">A mode's key.</param>
    /// <returns>The name.</returns>
    public static string NameOf(CharacterBook book, string key)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(key);
        if (key == ParliamentLook.ByPerson)
        {
            return "Members";
        }

        if (key == ParliamentLook.ByLineage)
        {
            return "Dynasties";
        }

        AttributeDefinition? attribute = AttributeOf(book, key);
        if (attribute == null)
        {
            return "(attribute)";
        }

        return attribute.Name.Length > 0 ? attribute.Name : "(no name)";
    }
}
