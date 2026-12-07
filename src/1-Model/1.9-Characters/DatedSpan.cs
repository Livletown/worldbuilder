// DatedSpan.cs
//
// WHAT: a stretch of time between two numbers (format 1.19), used by the
// relations between states (StateRelation.cs) and the members of leagues
// (League.cs): "from 1200 to 1250", "from 1200", "until 1250", or "always"
// when neither number is known. The start is INCLUDED and the end is
// EXCLUDED, exactly like a holding of a function (Holding.cs): an alliance
// from 1200 to 1250 holds in 1249 but no longer in 1250, so a new one can
// start in 1250 without the two overlapping.
//
// WHY NUMBERS, NOT HISTORY DATES: the same choice as for births, holdings
// and the states' values: one scale for everything about states and
// people, and an alliance signed in 1203 does not add 1203 to the date list.
//
// It is a "record struct": a small value, two spans with the same numbers
// are equal.

using System;

namespace Worldbuilder.Model.Characters;

/// <summary>
/// A stretch of time between two numbers, start included and end excluded (see the file header).
/// Example: <c>new DatedSpan(1200, 1250).Covers(1249)</c> is true, <c>.Covers(1250)</c> is false.
/// </summary>
/// <param name="Start">The first number covered, or null when not known (no limit).</param>
/// <param name="End">The first number no longer covered, or null when not known (still going).</param>
public readonly record struct DatedSpan(double? Start, double? End)
{
    /// <summary>A span with no numbers: it covers every number.</summary>
    public static readonly DatedSpan Always = new DatedSpan(null, null);

    /// <summary>True when the span covers a number: Start ≤ at &lt; End (a missing number is no limit).</summary>
    /// <param name="at">The number looked at (minus infinity for the starting values).</param>
    /// <returns>True when covered.</returns>
    public bool Covers(double at)
    {
        bool started = Start == null || Start.Value <= at;
        bool notEnded = End == null || at < End.Value;
        return started && notEnded;
    }

    /// <summary>
    /// True when both numbers are known and the end is not after the start:
    /// the span then covers no number at all (1200 to 1200 is empty, since
    /// the end is excluded), which is always a typing mistake.
    /// </summary>
    public bool CoversNothing
    {
        get { return Start != null && End != null && End.Value <= Start.Value; }
    }

    /// <summary>True when both numbers are finite or missing (a span must never hold infinity or "not a number").</summary>
    public bool HasFiniteNumbers
    {
        get { return (Start == null || double.IsFinite(Start.Value)) && (End == null || double.IsFinite(End.Value)); }
    }

    /// <summary>
    /// True when two spans share at least one number. Example: 1200 to 1250
    /// and 1250 to 1300 do NOT overlap (the end is excluded); 1200 to 1250
    /// and 1240 (no end) do.
    /// </summary>
    /// <param name="other">The other span.</param>
    /// <returns>True when they overlap.</returns>
    public bool Overlaps(DatedSpan other)
    {
        double thisStart = Start ?? double.NegativeInfinity;
        double thisEnd = End ?? double.PositiveInfinity;
        double otherStart = other.Start ?? double.NegativeInfinity;
        double otherEnd = other.End ?? double.PositiveInfinity;

        // Two stretches [a, b) and [c, d) share a number when each starts before the other ends.
        return thisStart < otherEnd && otherStart < thisEnd;
    }

    /// <summary>The numbers in words, for lists. Examples: "1200 to 1250", "from 1200", "until 1250", "always".</summary>
    public string InWords
    {
        get
        {
            if (Start != null && End != null)
            {
                return CharacterDate.NumberText(Start.Value) + " to " + CharacterDate.NumberText(End.Value);
            }

            if (Start != null)
            {
                return "from " + CharacterDate.NumberText(Start.Value);
            }

            return End != null ? "until " + CharacterDate.NumberText(End.Value) : "always";
        }
    }
}
