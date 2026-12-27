// SharedParts.cs
//
// WHAT: the parts of a map that can be given to ANOTHER map ("Export
// characters and states", the project owner's characters-and-states
// spec, section 6): every character, marriage, lineage, character
// attribute, function and holding, every States attribute with its
// states and kinds of link, the states' attributes, relations, leagues
// and flags, and the history dates the dated links between states need.
// Not shared: the shapes, the provinces' values (which states own which
// provinces only makes sense on this map), rivers, cities, the other
// attributes, the background and the look.
//
// LEFTOVERS ARE NOT SHARED: a file changed by an older app may hold
// functions, values, relations or flags of a state that is gone, or a
// holding of a character that is gone (kept and ignored on this map, see
// MapEditorFunctions.cs). They are left out here: in another map, their
// old IDs could name one of ITS states or characters by chance (a friend's
// copy of the same map), since only things that are really shared get new
// IDs on import (SharedPartsFile.cs in subset 2.2). The map itself keeps them.
//
// WHY A MAP DOCUMENT: the shared parts are saved as an ordinary map file
// with no provinces. So the file has the same layout, the same checks and
// the same rules for older and newer versions as every map (no second
// file format to learn or keep), and it even opens as a map.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.TerrainStyles;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Model.MapDocument;

/// <summary>
/// Takes the parts of a map that can go to another map (see the file header).
/// Example: <c>MapDocument shared = SharedParts.Of(editor.ToDocument());</c>.
/// </summary>
public static class SharedParts
{
    /// <summary>The characters and states of a map, as a map with no provinces.</summary>
    /// <param name="map">The map.</param>
    /// <returns>A new map document holding only the shared parts.</returns>
    public static MapDocument Of(MapDocument map)
    {
        ArgumentNullException.ThrowIfNull(map);
        AttributeBook states = AttributeBook.Empty;
        HashSet<string> datesUsed = new HashSet<string>(StringComparer.Ordinal);
        foreach (AttributeDefinition attribute in map.Time.Starting.Attributes)
        {
            if (attribute.Kind != AttributeKind.States)
            {
                continue;
            }

            states = states.WithNewAttribute(attribute);
            foreach (PoliticalState state in attribute.States)
            {
                foreach (StateLinkChange change in state.LinkChanges)
                {
                    datesUsed.Add(change.DateId);
                }
            }
        }

        List<HistoryDate> dates = new List<HistoryDate>();
        foreach (HistoryDate date in map.Time.Timeline.Dates)
        {
            if (datesUsed.Contains(date.Id))
            {
                dates.Add(date);
            }
        }

        return new MapDocument(new List<MapPoint>(), new List<Border>(), new List<BorderRecipe>(), new List<Province>(),
            attributes: states, timeline: Timeline.From(dates), characters: WithoutLeftovers(map.Characters, states));
    }

    // The book without what names a state or a character that is not shared (see the file header).
    private static CharacterBook WithoutLeftovers(CharacterBook book, AttributeBook states)
    {
        HashSet<string> present = new HashSet<string>(StringComparer.Ordinal);
        foreach (AttributeDefinition attribute in states.Attributes)
        {
            foreach (PoliticalState state in attribute.States)
            {
                present.Add(state.Id);
            }
        }

        HashSet<string> gone = new HashSet<string>(StringComparer.Ordinal);
        foreach (StateFunction function in book.Functions)
        {
            gone.Add(function.StateId);
        }

        foreach (StateValue value in book.StateValues)
        {
            gone.Add(value.StateId);
        }

        foreach (StateRelation relation in book.Relations)
        {
            gone.Add(relation.FirstStateId);
            gone.Add(relation.SecondStateId);
        }

        foreach (League league in book.Leagues)
        {
            foreach (LeagueMember member in league.Members)
            {
                gone.Add(member.StateId);
            }
        }

        foreach (StateFlag flag in book.Flags)
        {
            gone.Add(flag.StateId);
        }

        gone.ExceptWith(present);
        CharacterBook result = book;
        if (gone.Count > 0)
        {
            result = result.WithoutFunctionsOfStates(gone).WithoutStateValuesOfStates(gone).WithoutRelationsOfStates(gone)
                .WithoutFlagsOfStates(gone);
        }

        // Holdings of a character or a function that is gone.
        foreach (Holding holding in new List<Holding>(result.Holdings))
        {
            if (result.Find(holding.CharacterId) == null || result.FindFunction(holding.FunctionId) == null)
            {
                result = result.WithoutHolding(holding.Id);
            }
        }

        return result.WithoutLooseClaims();
    }

    /// <summary>True when a map has nothing to share: no character, no lineage, no States attribute...</summary>
    /// <param name="map">The map.</param>
    /// <returns>True when there is nothing to export.</returns>
    public static bool IsEmpty(MapDocument map)
    {
        ArgumentNullException.ThrowIfNull(map);
        foreach (AttributeDefinition attribute in map.Time.Starting.Attributes)
        {
            if (attribute.Kind == AttributeKind.States)
            {
                return false;
            }
        }

        return map.Characters.IsEmpty;
    }
}
