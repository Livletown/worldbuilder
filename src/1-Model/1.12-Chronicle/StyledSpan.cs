// StyledSpan.cs
//
// WHAT: one styled part of a history text: where it starts, how many
// characters it covers, and its styles (format 1.25).
//
// WHY POSITIONS COUNT C# CHARACTERS: a text's positions are those of C#'s
// string (UTF-16 code units, the same as the text editor uses). A letter
// outside the basic range, such as an emoji, counts as two; this is only
// a detail of the file, which only this app writes and reads.

using System;

namespace Worldbuilder.Model.Chronicle;

/// <summary>
/// A styled part of a text (see the file header).
/// Example: <c>new StyledSpan(0, 5, TextStyle.Bold)</c> makes the first five characters bold.
/// </summary>
public sealed record StyledSpan
{
    /// <summary>Creates a styled part.</summary>
    /// <param name="start">The position of its first character, from 0.</param>
    /// <param name="length">How many characters it covers; at least 1.</param>
    /// <param name="style">Its styles; not <see cref="TextStyle.None"/>.</param>
    /// <exception cref="ArgumentException">A negative start, a length under 1, or no style.</exception>
    public StyledSpan(int start, int length, TextStyle style)
    {
        if (start < 0)
        {
            throw new ArgumentException("A styled part cannot start before the text.", nameof(start));
        }

        if (length < 1)
        {
            throw new ArgumentException("A styled part covers at least one character.", nameof(length));
        }

        if (style == TextStyle.None)
        {
            throw new ArgumentException("A styled part needs a style.", nameof(style));
        }

        Start = start;
        Length = length;
        Style = style;
    }

    /// <summary>The position of the first character.</summary>
    public int Start { get; }

    /// <summary>How many characters it covers.</summary>
    public int Length { get; }

    /// <summary>The position just after the last character (Start + Length).</summary>
    public int End => Start + Length;

    /// <summary>Its styles.</summary>
    public TextStyle Style { get; }
}
