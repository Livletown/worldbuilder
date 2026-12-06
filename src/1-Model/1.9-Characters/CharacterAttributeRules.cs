// CharacterAttributeRules.cs
//
// WHAT: the rules of the character attributes (format 1.16), written in
// one place:
//   1. every character attribute ID is unique;
//   2. a character attribute is a category, a number, a text or yes/no
//      (or a kind from a newer app, kept unchanged); group families and
//      states group provinces, not people, so they are refused;
//   3. every value of a person names an existing character attribute and
//      fits it (same kind; for a category, an existing choice);
//   4. a person has at most one value of an attribute per start number
//      (two values "from 1080" could not say which one holds).
//
// WHY ONE PLACE: the book's constructor (every change) and the file reader
// (subset 2.1, a file edited by hand) use the very same rules, so a book the
// app accepts is always one it can save and open again.

using System;
using System.Collections.Generic;
using System.Globalization;
using Worldbuilder.Model.Attributes;

namespace Worldbuilder.Model.Characters;

/// <summary>The rules of the character attributes (see the file header).</summary>
public static class CharacterAttributeRules
{
    /// <summary>True when a kind can be a character attribute (category, number, text, yes/no, or a newer app's kind).</summary>
    /// <param name="kind">The kind.</param>
    /// <returns>True when allowed.</returns>
    public static bool IsAllowedKind(AttributeKind kind)
    {
        return kind == AttributeKind.Category || kind == AttributeKind.Number || kind == AttributeKind.Text || kind == AttributeKind.YesNo
            || kind == AttributeKind.FromNewerApp;
    }

    /// <summary>Adds one plain sentence per broken rule.</summary>
    /// <param name="attributes">The character attributes.</param>
    /// <param name="characters">The characters, with their values.</param>
    /// <param name="problems">Where the sentences are added.</param>
    public static void AddProblems(IReadOnlyList<AttributeDefinition> attributes, IReadOnlyList<Character> characters, List<string> problems)
    {
        ArgumentNullException.ThrowIfNull(attributes);
        ArgumentNullException.ThrowIfNull(characters);
        ArgumentNullException.ThrowIfNull(problems);
        Dictionary<string, AttributeDefinition> byId = new Dictionary<string, AttributeDefinition>(StringComparer.Ordinal);
        foreach (AttributeDefinition attribute in attributes)
        {
            if (!byId.TryAdd(attribute.Id, attribute))
            {
                problems.Add("Two character attributes share the ID '" + attribute.Id + "'.");
            }

            if (!IsAllowedKind(attribute.Kind))
            {
                problems.Add("The character attribute '" + attribute.Name + "' is a " + attribute.Kind
                    + "; only categories, numbers, texts and yes/no can describe people.");
            }
        }

        foreach (Character person in characters)
        {
            AddValueProblems(person, byId, problems);
        }
    }

    // Rules 3 and 4 for one person.
    private static void AddValueProblems(Character person, Dictionary<string, AttributeDefinition> byId, List<string> problems)
    {
        HashSet<string> starts = new HashSet<string>(StringComparer.Ordinal);
        foreach (CharacterValue value in person.Values)
        {
            if (!byId.TryGetValue(value.AttributeId, out AttributeDefinition? attribute))
            {
                problems.Add(person.ShownName + " has a value of '" + value.AttributeId + "', which is not a character attribute.");
                continue;
            }

            if (!value.Value.Fits(attribute))
            {
                problems.Add(person.ShownName + "'s value of '" + attribute.Name + "' (" + value.FromInWords + ") does not fit it.");
            }

            // The start written as text, so "from the start" and each number are told apart.
            string start = value.AttributeId + "|" + (value.From == null ? "start" : value.From.Value.ToString("R", CultureInfo.InvariantCulture));
            if (!starts.Add(start))
            {
                problems.Add(person.ShownName + " has two values of '" + attribute.Name + "' " + value.FromInWords + ".");
            }
        }
    }
}
