// CharacterAttributeCommands.cs
//
// WHAT: the commands that create, change and remove character attributes
// (format 1.16, subset 1.9, such as "Religion") and set the dated values
// people have, each ONE undo step:
//   - AddCharacterAttributeCommand: a new attribute (category, number,
//     text or yes/no);
//   - ChangeCharacterAttributeCommand: its name, choices, colours, tags,
//     "hidden"; a removed choice is taken from the people who had it, in
//     the same step (as for provinces), so Ctrl+Z brings both back;
//   - RemoveCharacterAttributeCommand: the attribute and every value of it;
//   - SetCharacterValueCommand: one person's value from one number on
//     (or from the start), or clearing that entry;
//   - HideCharacterAttributesByTagCommand: hides or shows every character
//     attribute with a tag (the character side of HideByTagCommand), and
//     every state attribute with it (format 1.18, same book).
// The state attributes' own commands are in StateAttributeCommands.cs.
// Every refusal says why in plain words, from CharacterAttributeRules.

using System;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Characters;

namespace Worldbuilder.Model.MapDocument;

/// <summary>Adds one character attribute. Example: <c>new AddCharacterAttributeCommand(AttributeDefinition.MakeText(StableIds.NewAttributeId(), "Title"))</c>.</summary>
public sealed class AddCharacterAttributeCommand : ICharacterCommand
{
    private readonly AttributeDefinition attribute;

    /// <summary>Creates the command.</summary>
    /// <param name="attribute">The new attribute (a new ID; category, number, text or yes/no).</param>
    public AddCharacterAttributeCommand(AttributeDefinition attribute)
    {
        ArgumentNullException.ThrowIfNull(attribute);
        this.attribute = attribute;
    }

    /// <inheritdoc />
    public string Name
    {
        get { return "Add character attribute"; }
    }

    /// <inheritdoc />
    public CharacterEdit Apply(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        if (book.FindCharacterAttribute(attribute.Id) != null)
        {
            return CharacterEdit.Refused("A character attribute with this ID already exists.");
        }

        if (!CharacterAttributeRules.IsAllowedKind(attribute.Kind) || attribute.Kind == AttributeKind.FromNewerApp)
        {
            return CharacterEdit.Refused("Only categories, numbers, texts and yes/no can describe people.");
        }

        return CharacterEdit.Try(() => book.WithCharacterAttribute(attribute));
    }
}

/// <summary>Changes one character attribute. Example: <c>new ChangeCharacterAttributeCommand(religion.WithName("Faith"))</c>.</summary>
public sealed class ChangeCharacterAttributeCommand : ICharacterCommand
{
    private readonly AttributeDefinition attribute;

    /// <summary>Creates the command.</summary>
    /// <param name="attribute">The attribute as it should be (same ID and kind as an existing one).</param>
    public ChangeCharacterAttributeCommand(AttributeDefinition attribute)
    {
        ArgumentNullException.ThrowIfNull(attribute);
        this.attribute = attribute;
    }

    /// <inheritdoc />
    public string Name
    {
        get { return "Change character attribute"; }
    }

    /// <inheritdoc />
    public CharacterEdit Apply(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        AttributeDefinition? old = book.FindCharacterAttribute(attribute.Id);
        if (old == null)
        {
            return CharacterEdit.Refused("This character attribute no longer exists.");
        }

        if (old.SameAs(attribute))
        {
            return CharacterEdit.Done(book);  // the editor reports "Nothing changed."
        }

        if (old.Kind != attribute.Kind)
        {
            return CharacterEdit.Refused("An attribute cannot change its kind (its values would no longer fit).");
        }

        return CharacterEdit.Try(() => book.WithCharacterAttributeChanged(attribute));
    }
}

/// <summary>Removes one character attribute and every value of it. Example: <c>new RemoveCharacterAttributeCommand("at-1")</c>.</summary>
public sealed class RemoveCharacterAttributeCommand : ICharacterCommand
{
    private readonly string attributeId;

    /// <summary>Creates the command.</summary>
    /// <param name="attributeId">The attribute's ID.</param>
    public RemoveCharacterAttributeCommand(string attributeId)
    {
        ArgumentException.ThrowIfNullOrEmpty(attributeId);
        this.attributeId = attributeId;
    }

    /// <inheritdoc />
    public string Name
    {
        get { return "Remove character attribute"; }
    }

    /// <inheritdoc />
    public CharacterEdit Apply(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        if (book.FindCharacterAttribute(attributeId) == null)
        {
            return CharacterEdit.Refused("This character attribute no longer exists.");
        }

        return CharacterEdit.Try(() => book.WithoutCharacterAttribute(attributeId));
    }
}

/// <summary>
/// Sets (or clears) one person's value of a character attribute from a number on.
/// Example: <c>new SetCharacterValueCommand("ch-1", "at-religion", 1080, AttributeValue.FromChoice("cc-2"))</c>.
/// </summary>
public sealed class SetCharacterValueCommand : ICharacterCommand
{
    private readonly string characterId;
    private readonly string attributeId;
    private readonly double? from;
    private readonly AttributeValue? value;

    /// <summary>Creates the command.</summary>
    /// <param name="characterId">The person's ID.</param>
    /// <param name="attributeId">The character attribute's ID.</param>
    /// <param name="from">The number from which the value holds, or null for "from the start".</param>
    /// <param name="value">The value, or null to remove the entry that starts at this number.</param>
    public SetCharacterValueCommand(string characterId, string attributeId, double? from, AttributeValue? value)
    {
        ArgumentException.ThrowIfNullOrEmpty(characterId);
        ArgumentException.ThrowIfNullOrEmpty(attributeId);
        this.characterId = characterId;
        this.attributeId = attributeId;
        this.from = from;
        this.value = value;
    }

    /// <inheritdoc />
    public string Name
    {
        get { return value == null ? "Clear character value" : "Set character value"; }
    }

    /// <inheritdoc />
    public CharacterEdit Apply(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        Character? person = book.Find(characterId);
        if (person == null)
        {
            return CharacterEdit.Refused("This character no longer exists.");
        }

        AttributeDefinition? attribute = book.FindCharacterAttribute(attributeId);
        if (attribute == null)
        {
            return CharacterEdit.Refused("This character attribute no longer exists.");
        }

        if (from != null && !double.IsFinite(from.Value))
        {
            return CharacterEdit.Refused("The start must be a number such as 1080 (or empty for \"from the start\").");
        }

        if (value != null && !value.Fits(attribute))
        {
            return CharacterEdit.Refused("This value does not fit the attribute '" + attribute.Name + "'.");
        }

        CharacterValue? existing = FindEntry(person);
        if ((existing == null && value == null) || (existing != null && Equals(existing.Value, value)))
        {
            return CharacterEdit.Done(book);  // nothing to change: the editor reports "Nothing changed."
        }

        return CharacterEdit.Try(() => book.WithCharacterValue(characterId, attributeId, from, value));
    }

    private CharacterValue? FindEntry(Character person)
    {
        foreach (CharacterValue entry in person.Values)
        {
            if (entry.AttributeId == attributeId && entry.StartsAt(from))
            {
                return entry;
            }
        }

        return null;
    }
}

/// <summary>Hides or shows every character attribute and state attribute (format 1.18) with a tag. Example: <c>new HideCharacterAttributesByTagCommand("draft", true)</c>.</summary>
public sealed class HideCharacterAttributesByTagCommand : ICharacterCommand
{
    private readonly string tag;
    private readonly bool hidden;

    /// <summary>Creates the command.</summary>
    /// <param name="tag">The tag (capitals ignored).</param>
    /// <param name="hidden">True to hide, false to show again.</param>
    public HideCharacterAttributesByTagCommand(string tag, bool hidden)
    {
        ArgumentNullException.ThrowIfNull(tag);
        this.tag = tag;
        this.hidden = hidden;
    }

    /// <inheritdoc />
    public string Name
    {
        get { return hidden ? "Hide tag (character attributes)" : "Show tag (character attributes)"; }
    }

    /// <inheritdoc />
    public CharacterEdit Apply(CharacterBook book)
    {
        ArgumentNullException.ThrowIfNull(book);
        CharacterBook result = book;
        foreach (AttributeDefinition attribute in book.CharacterAttributes)
        {
            if (TagList.Has(attribute.Tags, tag) && attribute.Hidden != hidden)
            {
                result = result.WithCharacterAttributeChanged(attribute.WithLabels(attribute.Tags, hidden));
            }
        }

        // The state attributes (format 1.18) live in the same book, so they follow in the same step.
        foreach (AttributeDefinition attribute in book.StateAttributes)
        {
            if (TagList.Has(attribute.Tags, tag) && attribute.Hidden != hidden)
            {
                result = result.WithStateAttributeChanged(attribute.WithLabels(attribute.Tags, hidden));
            }
        }

        return ReferenceEquals(result, book)
            ? CharacterEdit.Refused("No character or state attribute has the tag '" + tag.Trim() + "', or they are already " + (hidden ? "hidden." : "shown."))
            : CharacterEdit.Done(result);
    }
}
