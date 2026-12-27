// Claim.cs
//
// WHAT: a character who CLAIMS an office without holding it, between two numbers
// (format 1.38): the heir of a king driven out, the loser of a disputed
// succession. After a seizure of power there are then two lines: those who
// really rule (Holding.cs, "de facto") and those who say they should.
//   - IsLawful: true when the law of succession is on their side ("de jure"),
//     false for a pretender who wanted the office against the law.
//
// WHY NOT A HOLDING WITH A MARK: everything that asks "who rules in 1100?" (map
// modes, seats, the card of a state, succession risks) reads the holdings. A
// claim among them would have to be left out in each of those places, and one
// place forgotten would show two kings.
//
// A claim whose character or office no longer exists is kept in the file and
// ignored, like a holding.

using System;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Characters;

/// <summary>
/// A character who claims an office (see the file header).
/// Example: <c>new Claim("cl-1", "ch-hugh", "fn-king") { Start = 1100, End = 1130, IsLawful = true }</c>.
/// </summary>
public sealed record Claim
{
    private readonly double? start;
    private readonly double? end;

    /// <summary>Creates a claim without numbers; set the other fields with an initializer.</summary>
    /// <param name="id">A unique ID, for example from StableIds.NewClaimId ("cl-...").</param>
    /// <param name="characterId">The ID of the person who claims the office.</param>
    /// <param name="functionId">The office's ID.</param>
    /// <exception cref="ArgumentException">When an ID is empty.</exception>
    public Claim(string id, string characterId, string functionId)
    {
        ArgumentException.ThrowIfNullOrEmpty(id);
        ArgumentException.ThrowIfNullOrEmpty(characterId);
        ArgumentException.ThrowIfNullOrEmpty(functionId);
        Id = id;
        CharacterId = characterId;
        FunctionId = functionId;
    }

    /// <summary>The claim's unique ID ("cl-...").</summary>
    public string Id { get; }

    /// <summary>The ID of the person who claims the office.</summary>
    public string CharacterId { get; }

    /// <summary>The office's ID.</summary>
    public string FunctionId { get; }

    /// <summary>The number it starts at (included), or null when not known.</summary>
    /// <exception cref="ArgumentException">When set to a number that is not finite.</exception>
    public double? Start
    {
        get { return start; }
        init { start = Checked(value); }
    }

    /// <summary>The number it ends at (excluded), or null for "until their death".</summary>
    /// <exception cref="ArgumentException">When set to a number that is not finite.</exception>
    public double? End
    {
        get { return end; }
        init { end = Checked(value); }
    }

    /// <summary>True when the law of succession is on their side.</summary>
    public bool IsLawful { get; init; }

    /// <summary>Fields written by a newer app version, kept unchanged.</summary>
    public ExtraFields Extras { get; init; } = ExtraFields.None;

    /// <summary>
    /// The number at which the claim really ends: its end, or the person's death when that comes first.
    /// </summary>
    /// <param name="claimant">The person.</param>
    /// <returns>The number, or null when neither is known.</returns>
    public double? LastNumber(Character claimant)
    {
        ArgumentNullException.ThrowIfNull(claimant);
        if (end == null || claimant.Death.Number == null)
        {
            return end ?? claimant.Death.Number;
        }

        return Math.Min(end.Value, claimant.Death.Number.Value);
    }

    /// <summary>The years of the claim in words, up to the death of the claimant. Example: "1050 to 1071".</summary>
    /// <param name="claimant">The person.</param>
    /// <returns>The words, written as those of a holding.</returns>
    public string YearsInWords(Character claimant)
    {
        return new Holding("years", CharacterId, FunctionId) { Start = start, End = LastNumber(claimant) }.NumbersInWords;
    }

    private static double? Checked(double? number)
    {
        if (number != null && !double.IsFinite(number.Value))
        {
            throw new ArgumentException("A claim's number must be a finite number.", nameof(number));
        }

        return number;
    }
}
