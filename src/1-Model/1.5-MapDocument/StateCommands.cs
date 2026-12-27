// StateCommands.cs
//
// WHAT: three commands on the states of a States attribute (format 1.12,
// StateFamily.cs in subset 1.3):
//   - AddStateCommand: adds a new state and, if provinces (or cities) are
//     given, puts them in it, in the same undo step (the side panel's box
//     "New state...": type a name, press Enter);
//   - ChangeStateCommand: changes a state's name, colour, star, tags or
//     "hidden" (never its links: SetStateLinkCommand does that);
//   - RemoveStateCommand: removes a state. Its provinces go to the state
//     it lies under, or to none (the same rule as removing a
//     group, AttributeBook.Refitted); states that lay under it lie under
//     none from then on (their links to it are dropped).
// Putting provinces in an EXISTING state needs no command of its own: it
// is an ordinary value, set by SetAttributeValueCommand (side panel, Paint).
//
// WHY ATTRIBUTE COMMANDS: they change the attribute and the values at the
// date shown, like every other attribute edit; undo puts the old book back.

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.MapDocument;

/// <summary>
/// Adds a state, and perhaps puts provinces in it (see the file header).
/// Example: <c>new AddStateCommand("at-1", new PoliticalState(StableIds.NewStateId(), "Burgundy", colour, null, null), selected)</c>.
/// </summary>
public sealed class AddStateCommand : IAttributeCommand
{
    private readonly string attributeId;
    private readonly PoliticalState newState;
    private readonly List<string> provinceIds;
    private readonly MapFeatures? features;

    /// <summary>Creates the command.</summary>
    /// <param name="attributeId">The States attribute.</param>
    /// <param name="newState">The new state; it must lie under no state (links are set with SetStateLinkCommand).</param>
    /// <param name="provinceIds">Provinces (or cities) to put in it; may be empty.</param>
    /// <param name="features">The map's cities, when cities may be among the IDs; otherwise null.</param>
    public AddStateCommand(string attributeId, PoliticalState newState, IEnumerable<string>? provinceIds = null, MapFeatures? features = null)
    {
        ArgumentNullException.ThrowIfNull(attributeId);
        ArgumentNullException.ThrowIfNull(newState);
        this.attributeId = attributeId;
        this.newState = newState;
        this.provinceIds = provinceIds == null ? new List<string>() : new List<string>(provinceIds);
        this.features = features;
        if (newState.UpperId != null || newState.LinkChanges.Count > 0)
        {
            throw new ArgumentException("A new state starts under no state.", nameof(newState));
        }
    }

    /// <inheritdoc/>
    public string Name
    {
        get { return "New state"; }
    }

    /// <inheritdoc/>
    public AttributeEdit Apply(AttributeBook book, ProvinceMap map)
    {
        ArgumentNullException.ThrowIfNull(book);
        ArgumentNullException.ThrowIfNull(map);
        AttributeDefinition? attribute = book.Find(attributeId);
        if (attribute == null || attribute.Kind != AttributeKind.States)
        {
            return AttributeEdit.Refused("This States attribute no longer exists.");
        }

        if (attribute.FindState(newState.Id) != null)
        {
            return AttributeEdit.Refused("A state with this ID already exists.");
        }

        foreach (string provinceId in provinceIds)
        {
            if (!map.HasProvince(provinceId) && features?.FindCity(provinceId) == null)
            {
                return AttributeEdit.Refused("A selected province or city no longer exists.");
            }
        }

        // Used now when provinces go in at once, so it heads the "recent" list.
        PoliticalState added = provinceIds.Count > 0 ? newState.WithLastUsed(attribute.NextStateLastUsed()) : newState;
        List<PoliticalState> states = new List<PoliticalState>(attribute.States);
        states.Add(added);
        AttributeBook result = book.WithChangedAttribute(attribute.WithStates(attribute.LinkKinds, states));
        AttributeValue value = AttributeValue.FromState(added.Id);
        foreach (string provinceId in provinceIds)
        {
            result = result.WithValue(attributeId, provinceId, value);
        }

        return AttributeEdit.Done(result);
    }
}

/// <summary>
/// Changes a state's names, colour, star, tags or "hidden" (see the file header).
/// Example: <c>new ChangeStateCommand("at-1", state.WithName("Bourgogne"), "Rename state")</c>.
/// </summary>
public sealed class ChangeStateCommand : IAttributeCommand
{
    private readonly string attributeId;
    private readonly PoliticalState changed;

    /// <summary>Creates the command.</summary>
    /// <param name="attributeId">The States attribute.</param>
    /// <param name="changed">The state as it should be; its links are ignored (the stored ones stay).</param>
    /// <param name="name">The name shown in the undo list, such as "Rename state".</param>
    public ChangeStateCommand(string attributeId, PoliticalState changed, string name = "Change state")
    {
        ArgumentNullException.ThrowIfNull(attributeId);
        ArgumentNullException.ThrowIfNull(changed);
        ArgumentNullException.ThrowIfNull(name);
        this.attributeId = attributeId;
        this.changed = changed;
        Name = name;
    }

    /// <inheritdoc/>
    public string Name { get; }

    /// <inheritdoc/>
    public AttributeEdit Apply(AttributeBook book, ProvinceMap map)
    {
        ArgumentNullException.ThrowIfNull(book);
        AttributeDefinition? attribute = book.Find(attributeId);
        PoliticalState? current = attribute?.FindState(changed.Id);
        if (attribute == null || current == null)
        {
            return AttributeEdit.Refused("This state no longer exists.");
        }

        PoliticalState result = current.WithNames(changed.Name, changed.Title, changed.WrittenLongName).WithColour(changed.Colour).WithFavourite(changed.Favourite)
            .WithLabels(changed.Tags, changed.Hidden);
        if (result.SameAs(current))
        {
            return AttributeEdit.Refused("Nothing changes.");
        }

        List<PoliticalState> states = new List<PoliticalState>();
        foreach (PoliticalState state in attribute.States)
        {
            states.Add(state.Id == result.Id ? result : state);
        }

        return AttributeEdit.Done(book.WithChangedAttribute(attribute.WithStates(attribute.LinkKinds, states)));
    }
}

/// <summary>
/// Removes a state (see the file header). Example: <c>new RemoveStateCommand("at-1", "st-burgundy")</c>.
/// </summary>
public sealed class RemoveStateCommand : IAttributeCommand
{
    private readonly string attributeId;
    private readonly string stateId;

    /// <summary>Creates the command.</summary>
    /// <param name="attributeId">The States attribute.</param>
    /// <param name="stateId">The state to remove.</param>
    public RemoveStateCommand(string attributeId, string stateId)
    {
        ArgumentNullException.ThrowIfNull(attributeId);
        ArgumentNullException.ThrowIfNull(stateId);
        this.attributeId = attributeId;
        this.stateId = stateId;
    }

    /// <inheritdoc/>
    public string Name
    {
        get { return "Remove state"; }
    }

    /// <inheritdoc/>
    public AttributeEdit Apply(AttributeBook book, ProvinceMap map)
    {
        ArgumentNullException.ThrowIfNull(book);
        AttributeDefinition? attribute = book.Find(attributeId);
        if (attribute == null || attribute.FindState(stateId) == null)
        {
            return AttributeEdit.Refused("This state no longer exists.");
        }

        List<PoliticalState> states = new List<PoliticalState>(attribute.States);
        states.RemoveAll(state => state.Id == stateId);

        // WithChangedAttribute moves the provinces to the nearest state left
        // above (AttributeBook.Refitted); the cleaning drops links to it.
        return AttributeEdit.Done(book.WithChangedAttribute(attribute.WithStatesCleaned(attribute.LinkKinds, states)));
    }
}
