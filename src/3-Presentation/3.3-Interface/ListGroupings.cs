// ListGroupings.cs (subset 3.3 Interface)
//
// WHAT: the automatic groupings of the lists ("Group by" lists), for each
// kind of object:
//   characters   by lineage (older lineages around younger ones), by tag,
//                by each character attribute (the value at the date shown)
//   lineages     by older lineage, by label ("Dynasty", "House"), by tag
//   states       by state above, by tag, by each state attribute
//   groups       by larger group, by tag
//   attributes   by kind, by tag
// (functions, leagues, dates and name lists: in FunctionList.cs, LeagueList.cs,
// DateList.cs and NameListBrowser.cs, since only their own list uses them)
// Grouping by the user's own folders is common to all (ObjectTree.ByFolder).
//
// AN OBJECT WITH OTHERS UNDER IT (a state with substates, a lineage with
// branches) stands itself under the heading of its own name, with them: the
// heading "France" holds France, Burgundy and Dijon.
//
// WHY APART FROM THE WINDOWS: plain rules, tested without a window.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Presentation.ObjectLists;

namespace Worldbuilder.Presentation.Interface;

/// <summary>The automatic groupings of each kind of list (see the file header).</summary>
public static class ListGroupings
{
    private static readonly IReadOnlyList<IReadOnlyList<ListStep>> InNoGroup = Array.Empty<IReadOnlyList<ListStep>>();

    /// <summary>The groupings of the characters.</summary>
    /// <param name="book">The characters as they are now.</param>
    /// <param name="at">The number at which attribute values are read (negative infinity: the values from the start).</param>
    /// <param name="showHidden">True to offer hidden attributes too.</param>
    /// <returns>The groupings.</returns>
    public static List<ListGrouping> OfCharacters(CharacterBook book, double at, bool showHidden)
    {
        ArgumentNullException.ThrowIfNull(book);
        List<ListGrouping> groupings = new List<ListGrouping>
        {
            new ListGrouping("Dynasty", row => LineagePath(book, book.Find(row.Id)?.LineageId)),
            ObjectTree.ByTag(),
        };
        AddAttributes(groupings, book.CharacterAttributes, (id, attributeId) => book.Find(id)?.ValueAt(attributeId, at), showHidden);
        return groupings;
    }

    /// <summary>The groupings of the lineages.</summary>
    /// <param name="book">The characters and lineages as they are now.</param>
    /// <returns>The groupings.</returns>
    public static List<ListGrouping> OfLineages(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        return new List<ListGrouping>
        {
            new ListGrouping("Parent dynasty", row =>
            {
                Lineage? lineage = book.FindLineage(row.Id);
                bool hasBranches = lineage != null && book.BranchesOf(row.Id).Count > 0;
                return LineagePath(book, hasBranches ? row.Id : lineage?.FirstParentId);
            }),
            new ListGrouping("Label", row => OneStep(book.FindLineage(row.Id)?.Label ?? "")),
            ObjectTree.ByTag(),
        };
    }

    /// <summary>The groupings of the states of an attribute.</summary>
    /// <param name="attribute">The States attribute, as it is at the date shown.</param>
    /// <param name="book">The characters (they hold the states' values).</param>
    /// <param name="at">The number at which attribute values are read.</param>
    /// <param name="showHidden">True to offer hidden attributes too.</param>
    /// <returns>The groupings.</returns>
    public static List<ListGrouping> OfStates(AttributeDefinition attribute, CharacterBook book, double at, bool showHidden)
    {
        ArgumentNullException.ThrowIfNull(attribute);
        ArgumentNullException.ThrowIfNull(book);
        HashSet<string> uppers = new HashSet<string>(StringComparer.Ordinal);
        foreach (PoliticalState state in attribute.States)
        {
            if (state.UpperId != null)
            {
                uppers.Add(state.UpperId);
            }
        }

        List<ListGrouping> groupings = new List<ListGrouping>
        {
            new ListGrouping("State above", row =>
            {
                List<ListStep> path = new List<ListStep>();
                foreach (PoliticalState state in attribute.UpperChain(row.Id))  // the state itself, then upwards
                {
                    if (state.Id != row.Id || uppers.Contains(row.Id))
                    {
                        path.Insert(0, new ListStep(state.Id, StateListing.NameOf(state)));
                    }
                }

                return path.Count == 0 ? InNoGroup : new[] { path };
            }),
            ObjectTree.ByTag(),
        };
        AddAttributes(groupings, book.StateAttributes, (id, attributeId) => book.StateValueAt(id, attributeId, at), showHidden);
        return groupings;
    }

    /// <summary>The groupings of the groups of one level.</summary>
    /// <returns>The groupings.</returns>
    public static List<ListGrouping> OfGroups()
    {
        return new List<ListGrouping> { new ListGrouping("Larger group", row => OneStep(row.LargerName)), ObjectTree.ByTag() };
    }

    /// <summary>The groupings of the attributes.</summary>
    /// <param name="book">The attributes as they are now.</param>
    /// <returns>The groupings.</returns>
    public static List<ListGrouping> OfAttributes(AttributeBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        return new List<ListGrouping>
        {
            new ListGrouping("Kind", row => OneStep(book.Find(row.Id) is AttributeDefinition attribute ? KindName(attribute.Kind) : "")),
            ObjectTree.ByTag(),
        };
    }

    /// <summary>An attribute kind's name in the lists.</summary>
    /// <param name="kind">The kind.</param>
    /// <returns>For example "Category".</returns>
    public static string KindName(AttributeKind kind)
    {
        return kind switch
        {
            AttributeKind.Category => "Category",
            AttributeKind.Number => "Number",
            AttributeKind.Text => "Text",
            AttributeKind.YesNo => "Yes / no",
            AttributeKind.Groups => "Nested groups",
            AttributeKind.States => "States",
            _ => "From a newer app version",
        };
    }

    // One grouping per attribute. Two attributes of the same name (or one
    // called "Tag") get a number, since a grouping is found again by its name.
    private static void AddAttributes(List<ListGrouping> groupings, IReadOnlyList<AttributeDefinition> attributes,
        Func<string, string, AttributeValue?> valueOf, bool showHidden)
    {
        foreach (AttributeDefinition attribute in attributes)
        {
            if (attribute.Kind == AttributeKind.FromNewerApp || (attribute.Hidden && !showHidden))
            {
                continue;
            }

            string name = attribute.Name.Length > 0 ? attribute.Name : "(no name)";
            string free = name;
            for (int number = 2; groupings.Exists(known => known.Name == free) || free == ObjectListKind.MyFolders || free == ObjectListKind.NoGrouping; number++)
            {
                free = name + " (" + number + ")";
            }

            groupings.Add(new ListGrouping(free, row =>
            {
                AttributeValue? value = valueOf(row.Id, attribute.Id);
                return value == null ? InNoGroup : OneStep(AttributeColours.Describe(attribute, value));
            }));
        }
    }

    // The older lineages (the first parent each time), then the lineage itself.
    private static IReadOnlyList<IReadOnlyList<ListStep>> LineagePath(CharacterBook book, string? lineageId)
    {
        List<ListStep> path = new List<ListStep>();
        for (Lineage? lineage = book.FindLineage(lineageId); lineage != null; lineage = book.FindLineage(lineage.FirstParentId))
        {
            path.Insert(0, new ListStep(lineage.Id, lineage.FullName));
        }

        return path.Count == 0 ? InNoGroup : new[] { path };
    }

    /// <summary>The path of a row that lies under one heading of this name; under none for "".</summary>
    /// <param name="name">The heading's text.</param>
    /// <returns>The paths, for <see cref="ListGrouping"/>.</returns>
    internal static IReadOnlyList<IReadOnlyList<ListStep>> OneStep(string name)
    {
        return name.Length == 0 ? InNoGroup : new[] { new[] { new ListStep(name.ToLowerInvariant(), name) } };
    }
}
