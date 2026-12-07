// MapEditorFunctions.cs
//
// WHAT: another part of the MapEditor class ("partial class"): keeps the
// functions of states (format 1.15, subset 1.9) in step with the states
// (subset 1.3). When an attribute step removes a state (Remove state, or
// removing a whole States attribute), the functions of that state and
// their holdings are removed IN THE SAME UNDO STEP, and so are the
// state's attribute values (format 1.18), its relations with other states
// and its stays in leagues (format 1.19), and its flags (format 1.20);
// Ctrl+Z brings the state, its functions, its values, its relations and
// its flags back together.
//
// WHY ONLY STATES THE STEP REMOVED: a file changed by an older app may
// hold functions of states that are already gone (the older app kept the
// functions unchanged). Those are kept as they are and ignored
// (FunctionRules.cs): the app never deletes data it did not remove itself.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Model.MapDocument;

/// <summary>Functions follow the states (see the file header).</summary>
public sealed partial class MapEditor
{
    // The characters without the functions of the states that are in
    // "before" but not in "after"; the same book when there are none.
    private CharacterBook WithoutFunctionsOfRemovedStates(AttributeBook before, AttributeBook after)
    {
        bool nothingNamesStates = Characters.Functions.Count == 0 && Characters.StateValues.Count == 0
            && Characters.Relations.Count == 0 && Characters.Leagues.Count == 0 && Characters.Flags.Count == 0;
        if (nothingNamesStates || ReferenceEquals(before, after))
        {
            return Characters;
        }

        HashSet<string> removed = StateIdsOf(before);
        removed.ExceptWith(StateIdsOf(after));
        if (removed.Count == 0)
        {
            return Characters;
        }

        return Characters.WithoutFunctionsOfStates(removed).WithoutStateValuesOfStates(removed).WithoutRelationsOfStates(removed)
            .WithoutFlagsOfStates(removed);
    }

    // Every state of every States attribute of a book.
    private static HashSet<string> StateIdsOf(AttributeBook book)
    {
        HashSet<string> ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (AttributeDefinition attribute in book.Attributes)
        {
            if (attribute.Kind == AttributeKind.States)
            {
                foreach (PoliticalState state in attribute.States)
                {
                    ids.Add(state.Id);
                }
            }
        }

        return ids;
    }
}
