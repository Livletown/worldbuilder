// AttributeCopies.cs
//
// WHAT: makes a copy of an attribute, for "Copy" and "Paste" in the list of
// attributes (0.58.0): the same choices, levels, groups, kinds of link,
// states, colours, tags and dated moves, under new IDs. The provinces'
// values are not part of an attribute, so they are not copied.
//
// WHY EVERY ID IS NEW: an ID must be unique in the whole map file
// (docs/file-format.md), so a copied choice or state cannot keep its own.
// Links inside the attribute (a group in its larger group, a state under
// another) follow the new IDs.
//
// DATED MOVES at a date the target map does not have are left out: the
// attribute may be pasted into another map.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Attributes;

/// <summary>Copies attributes (see the file header). Example: <c>AttributeCopies.Make(culture, "Culture (copy)", id => true)</c>.</summary>
public static class AttributeCopies
{
    /// <summary>A copy with new IDs.</summary>
    /// <param name="source">The attribute, as stored (with its dated moves).</param>
    /// <param name="name">The copy's name.</param>
    /// <param name="hasDate">Tells whether the target map has a history date (by ID).</param>
    /// <returns>The copy.</returns>
    /// <exception cref="ArgumentException">When the attribute was made by a newer app: its IDs cannot be found.</exception>
    public static AttributeDefinition Make(AttributeDefinition source, string name, Func<string, bool> hasDate)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(name);
        ArgumentNullException.ThrowIfNull(hasDate);
        string id = StableIds.NewAttributeId();
        AttributeDefinition copy;
        switch (source.Kind)
        {
            case AttributeKind.Category:
                copy = AttributeDefinition.MakeCategory(id, name, CopyChoices(source.Choices), source.Extras);
                break;
            case AttributeKind.Number:
                copy = AttributeDefinition.MakeNumber(id, name, source.Scale!, source.Extras);
                break;
            case AttributeKind.Text:
                copy = AttributeDefinition.MakeText(id, name, source.Extras);
                break;
            case AttributeKind.YesNo:
                copy = AttributeDefinition.MakeYesNo(id, name, source.YesColour, source.NoColour, source.Extras);
                break;
            case AttributeKind.Groups:
                copy = CopyFamily(source, id, name, hasDate);
                break;
            case AttributeKind.States:
                copy = CopyStates(source, id, name, hasDate);
                break;
            default:
                throw new ArgumentException("The attribute '" + source.Name + "' was made by a newer version of the app and cannot be copied here.");
        }

        return copy.WithLabels(source.Tags, source.Hidden);
    }

    private static List<CategoryChoice> CopyChoices(IReadOnlyList<CategoryChoice> choices)
    {
        List<CategoryChoice> copies = new List<CategoryChoice>();
        foreach (CategoryChoice choice in choices)
        {
            copies.Add(new CategoryChoice(StableIds.NewIdLike(choice.Id), choice.Name, choice.Colour, choice.Extras, choice.Favourite, choice.NameList));
        }

        return copies;
    }

    private static AttributeDefinition CopyFamily(AttributeDefinition source, string id, string name, Func<string, bool> hasDate)
    {
        Dictionary<string, string> newIds = new Dictionary<string, string>(StringComparer.Ordinal);
        List<GroupLevel> levels = new List<GroupLevel>();
        foreach (GroupLevel level in source.Levels)
        {
            newIds[level.Id] = StableIds.NewIdLike(level.Id);
            levels.Add(new GroupLevel(newIds[level.Id], level.Name, level.Extras));
        }

        foreach (ProvinceGroup group in source.Groups)
        {
            newIds[group.Id] = StableIds.NewIdLike(group.Id);
        }

        List<ProvinceGroup> groups = new List<ProvinceGroup>();
        foreach (ProvinceGroup group in source.Groups)
        {
            List<ParentChange> moves = new List<ParentChange>();
            foreach (ParentChange move in group.ParentChanges)
            {
                if (hasDate(move.DateId))
                {
                    moves.Add(new ParentChange(move.DateId, NewIdOf(move.ParentId, newIds), NewIdsOf(move.OtherParentIds, newIds), move.Extras));
                }
            }

            groups.Add(new ProvinceGroup(newIds[group.Id], group.Name, group.Colour, newIds[group.LevelId], NewIdOf(group.ParentId, newIds), group.Extras,
                group.Favourite, 0, NewIdsOf(group.OtherParentIds, newIds), group.Tags, group.Hidden, moves));
        }

        return AttributeDefinition.MakeGroups(id, name, levels, groups, source.Extras, source.GroupsMayOverlap);
    }

    private static AttributeDefinition CopyStates(AttributeDefinition source, string id, string name, Func<string, bool> hasDate)
    {
        Dictionary<string, string> newIds = new Dictionary<string, string>(StringComparer.Ordinal);
        List<LinkKind> kinds = new List<LinkKind>();
        foreach (LinkKind kind in source.LinkKinds)
        {
            newIds[kind.Id] = StableIds.NewIdLike(kind.Id);
            kinds.Add(new LinkKind(newIds[kind.Id], kind.Name, kind.Colouring, kind.NamedWithUpper, kind.Extras));
        }

        foreach (PoliticalState state in source.States)
        {
            newIds[state.Id] = StableIds.NewIdLike(state.Id);
        }

        List<PoliticalState> states = new List<PoliticalState>();
        foreach (PoliticalState state in source.States)
        {
            List<StateLinkChange> changes = new List<StateLinkChange>();
            foreach (StateLinkChange change in state.LinkChanges)
            {
                if (hasDate(change.DateId))
                {
                    changes.Add(new StateLinkChange(change.DateId, NewIdOf(change.UpperId, newIds), NewIdOf(change.KindId, newIds), change.Extras));
                }
            }

            states.Add(new PoliticalState(newIds[state.Id], state.Name, state.Colour, NewIdOf(state.UpperId, newIds), NewIdOf(state.KindId, newIds),
                state.Extras, state.Favourite, 0, state.Tags, state.Hidden, changes, state.Title, state.WrittenLongName));
        }

        return AttributeDefinition.MakeStates(id, name, kinds, states, source.Extras);
    }

    private static string? NewIdOf(string? oldId, Dictionary<string, string> newIds)
    {
        return oldId == null ? null : newIds[oldId];
    }

    private static List<string> NewIdsOf(IReadOnlyList<string> oldIds, Dictionary<string, string> newIds)
    {
        List<string> ids = new List<string>();
        foreach (string oldId in oldIds)
        {
            ids.Add(newIds[oldId]);
        }

        return ids;
    }
}
