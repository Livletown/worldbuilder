// StateValue.cs
//
// WHAT: one dated value of a STATE attribute (format 1.18, spec 2.4):
// "from 1205 on, Runios's Political system is Elective monarchy". The
// book keeps a list of them (CharacterBook.StateValues):
//   - StateId: the state (a PoliticalState of a States attribute, subset
//     1.3), named by its ID only, like a function names its state;
//   - AttributeId: the state attribute (CharacterBook.StateAttributes);
//   - From: the number from which the value holds (on the same scale as
//     births and the history dates' order numbers), or null for "from the
//     start" (the value the state has before any dated change);
//   - Value: the value itself (AttributeValue, subset 1.3: a choice, a
//     number, a text or yes/no, exactly as for provinces).
// A value holds until the next value of the same state and attribute
// takes over.
//
// WHY A NUMBER AND NOT A HISTORY DATE (inferred): the same choice as for
// the character values (CharacterValue.cs) and the functions' holdings:
// one scale for everything about states and people, and a law passed in
// 1205 does not have to add 1205 to the date list.
//
// WHY THE STATE IS NOT CHECKED HERE: a file changed by an older app may
// keep values of a state that app removed. Such values are kept unchanged
// and ignored, never refused (the same rule as for functions).
//
// It is a "record": two entries with the same content count as equal.

using System;
using Worldbuilder.Model.Attributes;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Characters;

/// <summary>
/// One dated value of a state attribute (see the file header).
/// Example: <c>new StateValue("st-runios", "at-system", 1205, AttributeValue.FromChoice("cc-elective"))</c>.
/// </summary>
public sealed record StateValue
{
    /// <summary>Creates a value.</summary>
    /// <param name="stateId">The state's ID.</param>
    /// <param name="attributeId">The state attribute's ID.</param>
    /// <param name="from">The number from which it holds, or null for "from the start".</param>
    /// <param name="value">The value.</param>
    /// <exception cref="ArgumentException">When an ID is empty or the number is not finite.</exception>
    public StateValue(string stateId, string attributeId, double? from, AttributeValue value)
    {
        ArgumentException.ThrowIfNullOrEmpty(stateId);
        ArgumentException.ThrowIfNullOrEmpty(attributeId);
        ArgumentNullException.ThrowIfNull(value);
        if (from != null && !double.IsFinite(from.Value))
        {
            throw new ArgumentException("A value's number must be a finite number.", nameof(from));
        }

        StateId = stateId;
        AttributeId = attributeId;
        From = from;
        Value = value;
    }

    /// <summary>The state's ID.</summary>
    public string StateId { get; }

    /// <summary>The state attribute's ID.</summary>
    public string AttributeId { get; }

    /// <summary>The number from which the value holds, or null for "from the start".</summary>
    public double? From { get; }

    /// <summary>The value.</summary>
    public AttributeValue Value { get; }

    /// <summary>Fields written by a newer app version, kept unchanged.</summary>
    public ExtraFields Extras { get; init; } = ExtraFields.None;

    /// <summary>The start in words. Example: "from the start", "from 1205".</summary>
    public string FromInWords
    {
        get { return From == null ? "from the start" : "from " + AttributeColours.FormatNumber(From.Value); }
    }

    /// <summary>True when this entry is about this state and attribute and starts at this point (both null counts as the same).</summary>
    /// <param name="stateId">The state's ID.</param>
    /// <param name="attributeId">The state attribute's ID.</param>
    /// <param name="from">The start, or null.</param>
    /// <returns>True when all three match.</returns>
    public bool Matches(string stateId, string attributeId, double? from)
    {
        bool sameStart = From == null ? from == null : from != null && From.Value.Equals(from.Value);
        return StateId == stateId && AttributeId == attributeId && sameStart;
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
