// StateAttributeCommands.cs
//
// WHAT: the commands that create, change and remove STATE attributes
// (format 1.18, spec 2.4, such as "Political system" or "Serfdom") and
// set the dated values states have, each ONE undo step:
//   - AddStateAttributeCommand: a new attribute (category, number, text
//     or yes/no);
//   - ChangeStateAttributeCommand: its name, choices, colours, tags,
//     "hidden"; a removed choice is taken from the states that had it, in
//     the same step (as for provinces), so Ctrl+Z brings both back;
//   - RemoveStateAttributeCommand: the attribute and every value of it;
//   - SetStateValueCommand: one state's value from one number on (or from
//     the start), or clearing that entry.
// Hiding by tag reaches state attributes through
// HideCharacterAttributesByTagCommand (CharacterAttributeCommands.cs),
// because they live in the same book.
//
// WHY "CHARACTER" COMMANDS (ICharacterCommand): the state attributes live
// in the book of characters, next to the functions of states
// (CharacterBookStates.cs says why), and that book's commands are these.

using System;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Model.MapDocument;

/// <summary>Adds one state attribute. Example: <c>new AddStateAttributeCommand(AttributeDefinition.MakeText(StableIds.NewAttributeId(), "Capital"))</c>.</summary>
public sealed class AddStateAttributeCommand : ICharacterCommand
{
    private readonly AttributeDefinition attribute;

    /// <summary>Creates the command.</summary>
    /// <param name="attribute">The new attribute (a new ID; category, number, text or yes/no).</param>
    public AddStateAttributeCommand(AttributeDefinition attribute)
    {
        ArgumentNullException.ThrowIfNull(attribute);
        this.attribute = attribute;
    }

    /// <inheritdoc />
    public string Name
    {
        get { return "Add state attribute"; }
    }

    /// <inheritdoc />
    public CharacterEdit Apply(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        if (book.FindStateAttribute(attribute.Id) != null)
        {
            return CharacterEdit.Refused("A state attribute with this ID already exists.");
        }

        if (!CharacterAttributeRules.IsAllowedKind(attribute.Kind) || attribute.Kind == AttributeKind.FromNewerApp)
        {
            return CharacterEdit.Refused("Only categories, numbers, texts and yes/no can describe states.");
        }

        return CharacterEdit.Try(() => book.WithStateAttribute(attribute));
    }
}

/// <summary>Changes one state attribute. Example: <c>new ChangeStateAttributeCommand(system.WithName("Government"))</c>.</summary>
public sealed class ChangeStateAttributeCommand : ICharacterCommand
{
    private readonly AttributeDefinition attribute;

    /// <summary>Creates the command.</summary>
    /// <param name="attribute">The attribute as it should be (same ID and kind as an existing one).</param>
    public ChangeStateAttributeCommand(AttributeDefinition attribute)
    {
        ArgumentNullException.ThrowIfNull(attribute);
        this.attribute = attribute;
    }

    /// <inheritdoc />
    public string Name
    {
        get { return "Change state attribute"; }
    }

    /// <inheritdoc />
    public CharacterEdit Apply(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        AttributeDefinition? old = book.FindStateAttribute(attribute.Id);
        if (old == null)
        {
            return CharacterEdit.Refused("This state attribute no longer exists.");
        }

        if (old.SameAs(attribute))
        {
            return CharacterEdit.Done(book);  // the editor reports "Nothing changed."
        }

        if (old.Kind != attribute.Kind)
        {
            return CharacterEdit.Refused("An attribute cannot change its kind (its values would no longer fit).");
        }

        return CharacterEdit.Try(() => book.WithStateAttributeChanged(attribute));
    }
}

/// <summary>Removes one state attribute and every value of it. Example: <c>new RemoveStateAttributeCommand("at-1")</c>.</summary>
public sealed class RemoveStateAttributeCommand : ICharacterCommand
{
    private readonly string attributeId;

    /// <summary>Creates the command.</summary>
    /// <param name="attributeId">The attribute's ID.</param>
    public RemoveStateAttributeCommand(string attributeId)
    {
        ArgumentException.ThrowIfNullOrEmpty(attributeId);
        this.attributeId = attributeId;
    }

    /// <inheritdoc />
    public string Name
    {
        get { return "Remove state attribute"; }
    }

    /// <inheritdoc />
    public CharacterEdit Apply(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        if (book.FindStateAttribute(attributeId) == null)
        {
            return CharacterEdit.Refused("This state attribute no longer exists.");
        }

        return CharacterEdit.Try(() => book.WithoutStateAttribute(attributeId));
    }
}

/// <summary>
/// Sets (or clears) one state's value of a state attribute from a number on.
/// Example: <c>new SetStateValueCommand("st-runios", "at-system", 1300, AttributeValue.FromChoice("cc-republic"))</c>.
/// </summary>
public sealed class SetStateValueCommand : ICharacterCommand
{
    private readonly string stateId;
    private readonly string attributeId;
    private readonly double? from;
    private readonly AttributeValue? value;

    /// <summary>Creates the command.</summary>
    /// <param name="stateId">The state's ID (a state of a States attribute).</param>
    /// <param name="attributeId">The state attribute's ID.</param>
    /// <param name="from">The number from which the value holds, or null for "from the start".</param>
    /// <param name="value">The value, or null to remove the entry that starts at this number.</param>
    public SetStateValueCommand(string stateId, string attributeId, double? from, AttributeValue? value)
    {
        ArgumentException.ThrowIfNullOrEmpty(stateId);
        ArgumentException.ThrowIfNullOrEmpty(attributeId);
        this.stateId = stateId;
        this.attributeId = attributeId;
        this.from = from;
        this.value = value;
    }

    /// <inheritdoc />
    public string Name
    {
        get { return value == null ? "Clear state value" : "Set state value"; }
    }

    /// <inheritdoc />
    public CharacterEdit Apply(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        AttributeDefinition? attribute = book.FindStateAttribute(attributeId);
        if (attribute == null)
        {
            return CharacterEdit.Refused("This state attribute no longer exists.");
        }

        if (from != null && !double.IsFinite(from.Value))
        {
            return CharacterEdit.Refused("The start must be a number such as 1300 (or empty for \"from the start\").");
        }

        if (value != null && !value.Fits(attribute))
        {
            return CharacterEdit.Refused("This value does not fit the attribute '" + attribute.Name + "'.");
        }

        StateValue? existing = null;
        foreach (StateValue entry in book.StateValues)
        {
            if (entry.Matches(stateId, attributeId, from))
            {
                existing = entry;
            }
        }

        if ((existing == null && value == null) || (existing != null && Equals(existing.Value, value)))
        {
            return CharacterEdit.Done(book);  // nothing to change: the editor reports "Nothing changed."
        }

        return CharacterEdit.Try(() => book.WithStateValue(stateId, attributeId, from, value));
    }
}
