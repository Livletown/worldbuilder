// ManyObjectsCommands.cs
//
// WHAT: the commands that change several objects of a list at once (0.58.0),
// each ONE undo step:
//   - TagInCharacterBookCommand: gives a tag to characters or lineages, or
//     takes it away;
//   - TagInAttributeBookCommand: the same for attributes, states and groups;
//   - RemoveLineagesCommand, RemoveStatesCommand, DeleteAttributesCommand:
//     what the commands for one object do, for several.
// (Several characters are removed by RemoveCharactersCommand.)
//
// WHY ONE TAG COMMAND PER BOOK: IDs are unique in a whole map, so the
// command finds by itself what each ID is.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.MapDocument;

/// <summary>Gives or takes a tag of characters and lineages. Example: <c>new TagInCharacterBookCommand(ids, "exiled", true)</c>.</summary>
public sealed class TagInCharacterBookCommand : ICharacterCommand
{
    private readonly HashSet<string> ids;
    private readonly string tag;
    private readonly bool has;

    /// <summary>Creates the command.</summary>
    /// <param name="ids">The objects' IDs (copied).</param>
    /// <param name="tag">The tag.</param>
    /// <param name="has">True to give it, false to take it away.</param>
    public TagInCharacterBookCommand(IEnumerable<string> ids, string tag, bool has)
    {
        ArgumentNullException.ThrowIfNull(ids);
        ArgumentNullException.ThrowIfNull(tag);
        this.ids = new HashSet<string>(ids, StringComparer.Ordinal);
        this.tag = tag;
        this.has = has;
    }

    /// <inheritdoc />
    public string Name => has ? "Add tag" : "Take tag away";

    /// <inheritdoc />
    public CharacterEdit Apply(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        return CharacterEdit.Try(() => book.WithTag(ids, tag, has));
    }
}

/// <summary>Gives or takes a tag of attributes, states and groups. Example: <c>new TagInAttributeBookCommand(ids, "draft", false)</c>.</summary>
public sealed class TagInAttributeBookCommand : IAttributeCommand
{
    private readonly HashSet<string> ids;
    private readonly string tag;
    private readonly bool has;

    /// <summary>Creates the command.</summary>
    /// <param name="ids">The objects' IDs (copied).</param>
    /// <param name="tag">The tag.</param>
    /// <param name="has">True to give it, false to take it away.</param>
    public TagInAttributeBookCommand(IEnumerable<string> ids, string tag, bool has)
    {
        ArgumentNullException.ThrowIfNull(ids);
        ArgumentNullException.ThrowIfNull(tag);
        this.ids = new HashSet<string>(ids, StringComparer.Ordinal);
        this.tag = tag;
        this.has = has;
    }

    /// <inheritdoc />
    public string Name => has ? "Add tag" : "Take tag away";

    /// <inheritdoc />
    public AttributeEdit Apply(AttributeBook book, ProvinceMap map)
    {
        ArgumentNullException.ThrowIfNull(book);
        AttributeBook result = book;
        foreach (AttributeDefinition attribute in book.Attributes)
        {
            AttributeDefinition changed = WithTaggedParts(attribute);
            if (Changes(attribute.Id, attribute.Tags))
            {
                changed = changed.WithLabels(TagList.WithTag(attribute.Tags, tag, has), attribute.Hidden);
            }

            if (!ReferenceEquals(changed, attribute))
            {
                result = result.WithChangedAttribute(changed);
            }
        }

        return ReferenceEquals(result, book) ? AttributeEdit.Refused("Nothing changes.") : AttributeEdit.Done(result);
    }

    private bool Changes(string id, IReadOnlyList<string> tags)
    {
        return ids.Contains(id) && !ReferenceEquals(TagList.WithTag(tags, tag, has), tags);
    }

    // The attribute with the tag changed on its states or groups; the same object when none changes.
    private AttributeDefinition WithTaggedParts(AttributeDefinition attribute)
    {
        bool any = false;
        List<PoliticalState> states = new List<PoliticalState>();
        foreach (PoliticalState state in attribute.States)
        {
            bool changes = Changes(state.Id, state.Tags);
            states.Add(changes ? state.WithLabels(TagList.WithTag(state.Tags, tag, has), state.Hidden) : state);
            any = any || changes;
        }

        List<ProvinceGroup> groups = new List<ProvinceGroup>();
        foreach (ProvinceGroup group in attribute.Groups)
        {
            bool changes = Changes(group.Id, group.Tags);
            groups.Add(changes ? group.WithLabels(TagList.WithTag(group.Tags, tag, has), group.Hidden) : group);
            any = any || changes;
        }

        if (!any)
        {
            return attribute;
        }

        return attribute.Kind == AttributeKind.States ? attribute.WithStates(attribute.LinkKinds, states) : attribute.WithFamily(attribute.Levels, groups);
    }
}

/// <summary>Removes several lineages; their members belong to none any more. Example: <c>new RemoveLineagesCommand(ids)</c>.</summary>
public sealed class RemoveLineagesCommand : ICharacterCommand
{
    private readonly List<string> lineageIds;

    /// <summary>Creates the command.</summary>
    /// <param name="lineageIds">The lineages' IDs (copied). Those already gone are passed over.</param>
    public RemoveLineagesCommand(IEnumerable<string> lineageIds)
    {
        ArgumentNullException.ThrowIfNull(lineageIds);
        this.lineageIds = new List<string>(lineageIds);
    }

    /// <inheritdoc />
    public string Name => lineageIds.Count == 1 ? "Remove lineage" : "Remove " + lineageIds.Count + " lineages";

    /// <inheritdoc />
    public CharacterEdit Apply(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        return CharacterEdit.Try(() =>
        {
            CharacterBook changed = book;
            foreach (string lineageId in lineageIds)
            {
                changed = changed.WithoutLineage(lineageId);
            }

            return changed;
        });
    }
}

/// <summary>Removes several states, as RemoveStateCommand does for one. Example: <c>new RemoveStatesCommand("at-1", ids)</c>.</summary>
public sealed class RemoveStatesCommand : IAttributeCommand
{
    private readonly string attributeId;
    private readonly HashSet<string> stateIds;

    /// <summary>Creates the command.</summary>
    /// <param name="attributeId">The States attribute.</param>
    /// <param name="stateIds">The states' IDs (copied). Those already gone are passed over.</param>
    public RemoveStatesCommand(string attributeId, IEnumerable<string> stateIds)
    {
        ArgumentNullException.ThrowIfNull(attributeId);
        ArgumentNullException.ThrowIfNull(stateIds);
        this.attributeId = attributeId;
        this.stateIds = new HashSet<string>(stateIds, StringComparer.Ordinal);
    }

    /// <inheritdoc />
    public string Name => stateIds.Count == 1 ? "Remove state" : "Remove " + stateIds.Count + " states";

    /// <inheritdoc />
    public AttributeEdit Apply(AttributeBook book, ProvinceMap map)
    {
        ArgumentNullException.ThrowIfNull(book);
        AttributeDefinition? attribute = book.Find(attributeId);
        List<PoliticalState> states = new List<PoliticalState>(attribute?.States ?? new List<PoliticalState>());
        if (attribute == null || states.RemoveAll(state => stateIds.Contains(state.Id)) == 0)
        {
            return AttributeEdit.Refused("These states no longer exist.");
        }

        // The provinces go to the nearest state left above (AttributeBook.Refitted).
        return AttributeEdit.Done(book.WithChangedAttribute(attribute.WithStatesCleaned(attribute.LinkKinds, states)));
    }
}

/// <summary>Deletes several attributes with all their values. Example: <c>new DeleteAttributesCommand(ids)</c>.</summary>
public sealed class DeleteAttributesCommand : IAttributeCommand
{
    private readonly List<string> attributeIds;

    /// <summary>Creates the command.</summary>
    /// <param name="attributeIds">The attributes' IDs (copied). Those already gone are passed over.</param>
    public DeleteAttributesCommand(IEnumerable<string> attributeIds)
    {
        ArgumentNullException.ThrowIfNull(attributeIds);
        this.attributeIds = new List<string>(attributeIds);
    }

    /// <inheritdoc />
    public string Name => attributeIds.Count == 1 ? "Delete attribute" : "Delete " + attributeIds.Count + " attributes";

    /// <inheritdoc />
    public AttributeEdit Apply(AttributeBook book, ProvinceMap map)
    {
        ArgumentNullException.ThrowIfNull(book);
        AttributeBook result = book;
        foreach (string attributeId in attributeIds)
        {
            result = result.Find(attributeId) == null ? result : result.WithoutAttribute(attributeId);
        }

        return ReferenceEquals(result, book) ? AttributeEdit.Refused("These attributes no longer exist.") : AttributeEdit.Done(result);
    }
}
