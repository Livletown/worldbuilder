// CharacterValue.cs
//
// WHAT: one dated value of a character attribute (format 1.16, spec 1.1):
// "from 1080 on, this person's Religion is Catholic". A character keeps a
// list of them (Character.Values):
//   - AttributeId: the character attribute (CharacterBook.CharacterAttributes);
//   - From: the number from which the value holds (on the same scale as
//     births and the history dates' order numbers), or null for "from the
//     start" (the value the person has before any dated change);
//   - Value: the value itself (AttributeValue, subset 1.3: a choice, a
//     number, a text or yes/no, exactly as for provinces).
// A value holds until the next value of the same attribute takes over.
//
// WHY A NUMBER AND NOT A HISTORY DATE: the same reason as for births
// (CharacterDate.cs): thousands of people must not fill the date list.
// The project owner's example (spec 1.1): "a ruler can convert in 1080".
//
// WHY NO "NO VALUE FROM HERE" ENTRY: a value is replaced, never ended
// (inferred, to keep the window simple); removing the entry is how a value
// is taken away.
//
// It is a "record": two entries with the same content count as equal.

using System;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Characters;

/// <summary>
/// One dated value of a character attribute (see the file header).
/// Example: <c>new CharacterValue("at-religion", 1080, AttributeValue.FromChoice("cc-catholic"))</c>.
/// </summary>
public sealed record CharacterValue
{
    /// <summary>Creates a value.</summary>
    /// <param name="attributeId">The character attribute's ID.</param>
    /// <param name="from">The number from which it holds, or null for "from the start".</param>
    /// <param name="value">The value.</param>
    /// <exception cref="ArgumentException">When the ID is empty or the number is not finite.</exception>
    public CharacterValue(string attributeId, double? from, AttributeValue value)
    {
        ArgumentException.ThrowIfNullOrEmpty(attributeId);
        ArgumentNullException.ThrowIfNull(value);
        if (from != null && !double.IsFinite(from.Value))
        {
            throw new ArgumentException("A value's number must be a finite number.", nameof(from));
        }

        AttributeId = attributeId;
        From = from;
        Value = value;
    }

    /// <summary>The character attribute's ID.</summary>
    public string AttributeId { get; }

    /// <summary>The number from which the value holds, or null for "from the start".</summary>
    public double? From { get; }

    /// <summary>The value.</summary>
    public AttributeValue Value { get; }

    /// <summary>Fields written by a newer app version, kept unchanged.</summary>
    public ExtraFields Extras { get; init; } = ExtraFields.None;

    /// <summary>The start in words. Example: "from the start", "from 1080".</summary>
    public string FromInWords
    {
        get { return From == null ? "from the start" : "from " + AttributeColours.FormatNumber(From.Value); }
    }

    /// <summary>True when this entry starts at the same point as another number (both null counts as the same).</summary>
    /// <param name="from">The other start, or null.</param>
    /// <returns>True when they are equal.</returns>
    public bool StartsAt(double? from)
    {
        return From == null ? from == null : from != null && From.Value.Equals(from.Value);
    }

    /// <summary>
    /// True when the entry has begun at a number: always for "from the
    /// start", else when its number is at or before the number looked at.
    /// </summary>
    /// <param name="at">The number looked at (minus infinity for the starting values).</param>
    /// <returns>True when it has begun.</returns>
    public bool HasBegunAt(double at)
    {
        return From == null || From.Value <= at;
    }
}
