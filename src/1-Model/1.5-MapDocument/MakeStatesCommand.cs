// MakeStatesCommand.cs
//
// WHAT: "Make states" (the project owner's characters-and-states spec,
// section 6): turns a category attribute such as "Owner" (one value per
// province: "Kingdom of Runios", "Westmarch"...) into STATES. Each choice
// of the category becomes one state with the same name and colour; every
// province and city gets that state wherever it had that choice, at the
// start AND at every history date, so the states' map looks exactly like
// the category's map at every date. The category itself stays, unchanged,
// until the user deletes it.
//
// WHERE THE STATES GO: into a new States attribute (named by the caller,
// usually after the category), or into an existing one. In an existing
// one, each province or city that has the category (at the start or at any
// date) takes the category's whole history in the States attribute: what
// it had there before is replaced (the window says so). Provinces without
// the category keep their states untouched.
//
// WHY A TIME COMMAND: the values of every date change at once, which only
// the whole history (TimedAttributes, subset 1.4) holds. One undo step
// takes everything back, the new attribute or states included.
//
// Running it twice makes the states twice (inferred: "one state per
// choice", the spec's words); the first copies are left with no province.
// The window says so. A choice's star is kept, its tags are not (a
// category's choices have none).
//
// The new states lie under no other state: links between them, such as
// "Westmarch is a vassal of Runios", are the user's to set afterwards.

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;
using Worldbuilder.Model.Time;

namespace Worldbuilder.Model.MapDocument;

/// <summary>
/// Makes one state per choice of a category attribute, with the same provinces at every date (see the file header).
/// Example: <c>new MakeStatesCommand("at-owner", null, StableIds.NewAttributeId(), "States")</c> makes a new States attribute.
/// </summary>
public sealed class MakeStatesCommand : ITimeCommand
{
    private readonly string categoryId;
    private readonly string? targetId;
    private readonly string newAttributeId;
    private readonly string newAttributeName;

    /// <summary>Creates the command.</summary>
    /// <param name="categoryId">The category attribute to copy, such as "Owner".</param>
    /// <param name="targetId">An existing States attribute to put the states in, or null for a new one.</param>
    /// <param name="newAttributeId">The ID of the new States attribute (used only when <paramref name="targetId"/> is null).</param>
    /// <param name="newAttributeName">The name of the new States attribute (used only when <paramref name="targetId"/> is null).</param>
    public MakeStatesCommand(string categoryId, string? targetId, string newAttributeId, string newAttributeName)
    {
        ArgumentNullException.ThrowIfNull(categoryId);
        ArgumentNullException.ThrowIfNull(newAttributeId);
        ArgumentNullException.ThrowIfNull(newAttributeName);
        this.categoryId = categoryId;
        this.targetId = targetId;
        this.newAttributeId = newAttributeId;
        this.newAttributeName = newAttributeName;
    }

    /// <inheritdoc/>
    public string Name
    {
        get { return "Make states"; }
    }

    /// <inheritdoc/>
    public TimeEdit Apply(TimedAttributes history)
    {
        ArgumentNullException.ThrowIfNull(history);
        AttributeDefinition? category = history.Starting.Find(categoryId);
        if (category == null || category.Kind != AttributeKind.Category)
        {
            return TimeEdit.Refused("This category attribute no longer exists.");
        }

        if (category.Choices.Count == 0)
        {
            return TimeEdit.Refused("The category has no values to turn into states.");
        }

        AttributeDefinition? target = FindOrMakeTarget(history.Starting, out string? refusal);
        if (target == null)
        {
            return TimeEdit.Refused(refusal!);
        }

        // One new state per choice, in the choices' order: choice ID -> state ID.
        Dictionary<string, string> stateOfChoice = new Dictionary<string, string>(StringComparer.Ordinal);
        List<PoliticalState> states = new List<PoliticalState>(target.States);
        foreach (CategoryChoice choice in category.Choices)
        {
            string stateId = StableIds.NewStateId();
            stateOfChoice.Add(choice.Id, stateId);
            states.Add(new PoliticalState(stateId, choice.Name, choice.Colour, null, null, favourite: choice.Favourite));
        }

        AttributeDefinition withStates = target.WithStates(target.LinkKinds, states);
        AttributeBook starting = history.Starting.Find(target.Id) == null
            ? history.Starting.WithNewAttribute(withStates)
            : history.Starting.WithChangedAttribute(withStates);
        ChangeLog log = history.Log;
        List<KeyValuePair<string, AttributeValue?>> startValues = new List<KeyValuePair<string, AttributeValue?>>();
        foreach (string itemId in ItemsWithCategory(history))
        {
            startValues.Add(new KeyValuePair<string, AttributeValue?>(itemId,
                StateValue(history.Starting.ValueOf(categoryId, itemId), stateOfChoice)));
            log = log.WithList(target.Id, itemId, StateChanges(history.Log.ChangesOf(categoryId, itemId), stateOfChoice));
        }

        // All starting values at once (faster than one by one on a large map).
        starting = starting.WithValues(target.Id, startValues);

        return TimeEdit.Done(new TimedAttributes(starting, history.Timeline, log));
    }

    // The existing States attribute, or a new empty one; null with a reason when neither can be used.
    private AttributeDefinition? FindOrMakeTarget(AttributeBook starting, out string? refusal)
    {
        refusal = null;
        if (targetId == null)
        {
            if (starting.Find(newAttributeId) != null)
            {
                refusal = "An attribute with this ID already exists.";
                return null;
            }

            return AttributeDefinition.MakeStates(newAttributeId, newAttributeName, new LinkKind[0], new PoliticalState[0]);
        }

        AttributeDefinition? target = starting.Find(targetId);
        if (target == null || target.Kind != AttributeKind.States)
        {
            refusal = "This States attribute no longer exists.";
            return null;
        }

        return target;
    }

    // Every province or city that has the category at the start or at any date.
    private List<string> ItemsWithCategory(TimedAttributes history)
    {
        SortedSet<string> items = new SortedSet<string>(StringComparer.Ordinal);
        foreach (string itemId in history.Starting.ValuesOf(categoryId).Keys)
        {
            items.Add(itemId);
        }

        foreach (string itemId in history.Log.ChangesOf(categoryId).Keys)
        {
            items.Add(itemId);
        }

        return new List<string>(items);
    }

    // The state value for a category value: its choice's new state, or none.
    private static AttributeValue? StateValue(AttributeValue? categoryValue, Dictionary<string, string> stateOfChoice)
    {
        if (categoryValue?.ChoiceId == null || !stateOfChoice.TryGetValue(categoryValue.ChoiceId, out string? stateId))
        {
            return null;
        }

        return AttributeValue.FromState(stateId);
    }

    // The category's dated changes, each turned into the same change of state.
    private static ImmutableList<ValueChange> StateChanges(IReadOnlyList<ValueChange> changes, Dictionary<string, string> stateOfChoice)
    {
        ImmutableList<ValueChange> result = ImmutableList<ValueChange>.Empty;
        foreach (ValueChange change in changes)
        {
            result = result.Add(new ValueChange(change.DateId, StateValue(change.Value, stateOfChoice)));
        }

        return result;
    }
}
