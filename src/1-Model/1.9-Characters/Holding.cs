// Holding.cs
//
// WHAT: "this character holds this function from this number to that
// one" (spec section 3, format 1.15). Example: Robert holds "King of
// Runios" from 1000 to 1050.
//   - Id: "hd-..." (StableIds), never changes;
//   - CharacterId, FunctionId: who and what;
//   - Start, End: numbers on the same scale as the history dates' numbers
//     (like a birth, CharacterDate.cs); either may be missing;
//   - RegnalNumber (format 1.38): the number set by hand for the holder's name, 2
//     for "Harold II", 0 for none; null when the app counts (RegnalNumbers.cs).
//
// THE RULES OF TIME (the same as LifeSpan.cs, so the app is consistent):
//   - held from Start (included) until End (excluded): a king whose
//     holding ends in 1050 no longer holds it at 1050, so his successor
//     can start at 1050;
//   - no Start: held at every number before End; no End: held from Start on;
//   - a holder who is dead (or not yet born) does not hold anything: a
//     king who dies in 1050 stops ruling in 1050 even when no End was
//     typed (inferred: typing every end twice would be tedious).
//
// WHY NUMBERS AND NOT CHARACTER DATES WITH A TEXT: the spec asks for
// "start and end numbers"; the rows of holders stay narrow enough to
// edit in the States window. A text ("c. 1000") can be added later as a
// new optional field without breaking files.
//
// A holding whose character or function no longer exists (an older app
// removed the character and kept this list unchanged) is kept and ignored.

using System;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Characters;

/// <summary>
/// A character holding a function between two numbers (see the file header).
/// Example: <c>new Holding("hd-1", "ch-robert", "fn-king") { Start = 1000, End = 1050 }</c>.
/// </summary>
public sealed record Holding
{
    private readonly double? start;
    private readonly double? end;
    private readonly int? regnalNumber;

    /// <summary>Creates a holding with no numbers; set Start and End with an initializer.</summary>
    /// <param name="id">A unique ID, for example from StableIds.NewHoldingId ("hd-...").</param>
    /// <param name="characterId">The holder's ID.</param>
    /// <param name="functionId">The function's ID.</param>
    /// <exception cref="ArgumentException">When an ID is empty.</exception>
    public Holding(string id, string characterId, string functionId)
    {
        ArgumentException.ThrowIfNullOrEmpty(id);
        ArgumentException.ThrowIfNullOrEmpty(characterId);
        ArgumentException.ThrowIfNullOrEmpty(functionId);
        Id = id;
        CharacterId = characterId;
        FunctionId = functionId;
    }

    /// <summary>The holding's unique ID ("hd-...").</summary>
    public string Id { get; }

    /// <summary>The holder's ID.</summary>
    public string CharacterId { get; }

    /// <summary>The function's ID.</summary>
    public string FunctionId { get; }

    /// <summary>The number it starts at (included), or null when not known.</summary>
    /// <exception cref="ArgumentException">When set to a number that is not finite.</exception>
    public double? Start
    {
        get { return start; }
        init { start = Checked(value); }
    }

    /// <summary>The number it ends at (excluded), or null when not known (still held).</summary>
    /// <exception cref="ArgumentException">When set to a number that is not finite.</exception>
    public double? End
    {
        get { return end; }
        init { end = Checked(value); }
    }

    /// <summary>The number set by hand for the holder's name (2 for "Harold II", 0 for no number), or null when the app counts.</summary>
    /// <exception cref="ArgumentOutOfRangeException">When set below 0 or above RomanNumbers.Largest.</exception>
    public int? RegnalNumber
    {
        get
        {
            return regnalNumber;
        }

        init
        {
            if (value < 0 || value > RomanNumbers.Largest)
            {
                throw new ArgumentOutOfRangeException(nameof(value), "The number of a holder goes from 0 (none) to " + RomanNumbers.Largest + ".");
            }

            regnalNumber = value;
        }
    }

    /// <summary>Fields written by a newer app version, kept unchanged.</summary>
    public ExtraFields Extras { get; init; } = ExtraFields.None;

    /// <summary>
    /// Whether the numbers alone cover a number (the holder's life is not looked at here).
    /// Example: Start 1000, End 1050: true at 1000 and 1049, false at 1050.
    /// </summary>
    /// <param name="at">The number, on the history's scale.</param>
    /// <returns>True when Start ≤ at &lt; End (a missing number is no limit).</returns>
    public bool CoversNumber(double at)
    {
        bool started = start == null || start.Value <= at;
        bool notEnded = end == null || at < end.Value;
        return started && notEnded;
    }

    /// <summary>
    /// The numbers in words, for lists. Examples: "1000 to 1050", "from 1000",
    /// "until 1050", "no dates".
    /// </summary>
    public string NumbersInWords
    {
        get
        {
            if (start != null && end != null)
            {
                return CharacterDate.NumberText(start.Value) + " to " + CharacterDate.NumberText(end.Value);
            }

            if (start != null)
            {
                return "from " + CharacterDate.NumberText(start.Value);
            }

            return end != null ? "until " + CharacterDate.NumberText(end.Value) : "no dates";
        }
    }

    /// <summary>
    /// The number at which the office is really left: the end, or the
    /// holder's death when that comes first or no end was typed.
    /// Example: End 1100 and a death in 1050: 1050.
    /// </summary>
    /// <param name="holder">The holder.</param>
    /// <returns>The number, or null when neither is known (still held).</returns>
    public double? LastNumber(Character holder)
    {
        ArgumentNullException.ThrowIfNull(holder);
        if (end == null || holder.Death.Number == null)
        {
            return end ?? holder.Death.Number;
        }

        return Math.Min(end.Value, holder.Death.Number.Value);
    }

    private static double? Checked(double? number)
    {
        if (number != null && !double.IsFinite(number.Value))
        {
            throw new ArgumentException("A holding's number must be a finite number.", nameof(number));
        }

        return number;
    }
}
