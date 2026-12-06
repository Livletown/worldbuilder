// Marriage.cs
//
// WHAT: one marriage between two characters (spec 1.3), with an optional
// marriage date and an optional divorce date. A character may have any
// number of marriages, one after the other or at once.
//
// WHY ITS OWN OBJECT: if each spouse kept a list of the other's IDs, a
// change on one side could forget the other side. Stored once, the
// marriage cannot disagree with itself. It has its own ID ("mg-...")
// because the same two people may marry twice (divorce, then again).

using System;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Characters;

/// <summary>
/// A marriage (see the file header).
/// Example: <c>new Marriage("mg-1", "ch-1", "ch-2") { Married = new CharacterDate(1055, "") }</c>.
/// </summary>
public sealed record Marriage
{
    /// <summary>Creates a marriage between two characters.</summary>
    /// <param name="id">A unique ID, for example from StableIds.NewMarriageId ("mg-...").</param>
    /// <param name="firstId">One spouse's character ID.</param>
    /// <param name="secondId">The other spouse's character ID.</param>
    /// <exception cref="ArgumentException">When an ID is empty.</exception>
    public Marriage(string id, string firstId, string secondId)
    {
        ArgumentException.ThrowIfNullOrEmpty(id);
        ArgumentException.ThrowIfNullOrEmpty(firstId);
        ArgumentException.ThrowIfNullOrEmpty(secondId);
        Id = id;
        FirstId = firstId;
        SecondId = secondId;
    }

    /// <summary>The marriage's unique ID ("mg-...").</summary>
    public string Id { get; }

    /// <summary>One spouse's character ID.</summary>
    public string FirstId { get; }

    /// <summary>The other spouse's character ID.</summary>
    public string SecondId { get; }

    /// <summary>When they married (unknown when not given).</summary>
    public CharacterDate Married { get; init; } = CharacterDate.Unknown;

    /// <summary>When they divorced (unknown when they never did, or it is not known).</summary>
    public CharacterDate Divorced { get; init; } = CharacterDate.Unknown;

    /// <summary>Fields written by a newer app version, kept unchanged.</summary>
    public ExtraFields Extras { get; init; } = ExtraFields.None;

    /// <summary>True when the given character is one of the two spouses.</summary>
    /// <param name="characterId">The character's ID.</param>
    /// <returns>True for either spouse.</returns>
    public bool Joins(string characterId)
    {
        return FirstId == characterId || SecondId == characterId;
    }

    /// <summary>The other spouse, seen from one of them.</summary>
    /// <param name="characterId">One spouse's ID.</param>
    /// <returns>The other spouse's ID (the second one when the given ID is the first, else the first).</returns>
    public string OtherThan(string characterId)
    {
        return FirstId == characterId ? SecondId : FirstId;
    }
}
