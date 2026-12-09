// RichText.cs
//
// WHAT: one history text (format 1.25): the plain text the author typed and
// its styled parts (bold, italic, underlined). Bullets are plain "• "
// characters inside the text (BulletEditing.cs), so they need no style.
//
// WHY NEVER CHANGED: like the attribute book (subset 1.3), a text is never
// changed in place; RichTextEditing makes a new one for each change. Undo
// then only has to keep the old object.
//
// WHY THE STYLED PARTS ARE TIDIED HERE: a text may be built from any list
// of parts (read from a file, or made by an edit). The constructor always
// turns it into the same tidy form: parts in order, not overlapping, inside
// the text, two touching parts with the same styles joined into one, and
// overlapping parts mixed (bold over italic gives bold-and-italic). So two
// texts that look the same are always stored the same, and SameAs can
// compare them simply. It is done the plain way: one style per character,
// then the characters read back as parts (a text of a few thousand
// characters takes well under a millisecond).

using System;
using System.Collections.Generic;
using Worldbuilder.Model.Geometry;

namespace Worldbuilder.Model.Chronicle;

/// <summary>
/// A text with bold, italic and underlined parts (see the file header).
/// Example: <c>new RichText("The king died.", new[] { new StyledSpan(4, 4, TextStyle.Bold) })</c>
/// makes "king" bold.
/// </summary>
public sealed class RichText
{
    /// <summary>The empty text.</summary>
    public static readonly RichText Empty = new RichText("");

    /// <summary>Creates a text; the styled parts are tidied (see the file header).</summary>
    /// <param name="text">The plain text; "\n" ends a line (RichTextEditing.WithoutCarriageReturns removes the "\r" of Windows line ends).</param>
    /// <param name="spans">The styled parts, in any order; parts past the end of the text are cut there. Null means none.</param>
    /// <param name="extras">Fields written by a newer app version, kept unchanged (null means none).</param>
    public RichText(string text, IEnumerable<StyledSpan>? spans = null, ExtraFields? extras = null)
    {
        ArgumentNullException.ThrowIfNull(text);
        Text = text;
        Spans = Tidy(StylesFrom(text.Length, spans));
        Extras = extras ?? ExtraFields.None;
    }

    /// <summary>The plain text.</summary>
    public string Text { get; }

    /// <summary>The styled parts: in order, not overlapping, never empty (see the file header).</summary>
    public IReadOnlyList<StyledSpan> Spans { get; }

    /// <summary>Fields written by a newer app version, kept unchanged.</summary>
    public ExtraFields Extras { get; }

    /// <summary>True when there is no text at all (styles alone do not count).</summary>
    public bool IsEmpty => Text.Length == 0;

    /// <summary>True when there is no text and no field of a newer app: nothing to keep.</summary>
    public bool HoldsNothing => Text.Length == 0 && Extras.Count == 0;

    /// <summary>The styles of each character, one per character of <see cref="Text"/>.</summary>
    /// <returns>A new list the caller may change.</returns>
    public TextStyle[] StylesPerCharacter()
    {
        return StylesFrom(Text.Length, Spans);
    }

    /// <summary>The styles of one character.</summary>
    /// <param name="index">The character's position, from 0.</param>
    /// <returns>Its styles; <see cref="TextStyle.None"/> outside the text.</returns>
    public TextStyle StyleAt(int index)
    {
        foreach (StyledSpan span in Spans)
        {
            if (index >= span.Start && index < span.End)
            {
                return span.Style;
            }
        }

        return TextStyle.None;
    }

    /// <summary>A copy with another text and other styles, keeping the newer app's fields.</summary>
    /// <param name="text">The new plain text.</param>
    /// <param name="styles">One style per character of the new text.</param>
    /// <returns>The new text.</returns>
    public RichText With(string text, TextStyle[] styles)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(styles);
        if (styles.Length != text.Length)
        {
            throw new ArgumentException("One style per character is needed.", nameof(styles));
        }

        return new RichText(text, Tidy(styles), Extras);
    }

    /// <summary>True when both have the same text, the same styled parts and the same kept fields.</summary>
    /// <param name="other">The other text.</param>
    /// <returns>True when they are the same.</returns>
    public bool SameAs(RichText other)
    {
        ArgumentNullException.ThrowIfNull(other);
        if (Text != other.Text || Spans.Count != other.Spans.Count || !SameFields(Extras, other.Extras))
        {
            return false;
        }

        for (int i = 0; i < Spans.Count; i++)
        {
            if (Spans[i] != other.Spans[i])
            {
                return false;
            }
        }

        return true;
    }

    // True when both hold the same fields, in the same order.
    private static bool SameFields(ExtraFields first, ExtraFields second)
    {
        if (first.Count != second.Count)
        {
            return false;
        }

        for (int i = 0; i < first.Count; i++)
        {
            if (first.All[i].Key != second.All[i].Key || first.All[i].Value != second.All[i].Value)
            {
                return false;
            }
        }

        return true;
    }

    // One style per character, from parts in any order (overlapping parts mix).
    private static TextStyle[] StylesFrom(int length, IEnumerable<StyledSpan>? spans)
    {
        TextStyle[] styles = new TextStyle[length];
        if (spans == null)
        {
            return styles;
        }

        foreach (StyledSpan span in spans)
        {
            int end = Math.Min(span.End, length);
            for (int i = span.Start; i < end; i++)
            {
                styles[i] |= span.Style;
            }
        }

        return styles;
    }

    // Reads the characters' styles back as parts: a new part starts wherever the style changes.
    private static List<StyledSpan> Tidy(TextStyle[] styles)
    {
        List<StyledSpan> spans = new List<StyledSpan>();
        int start = 0;
        while (start < styles.Length)
        {
            int end = start + 1;
            while (end < styles.Length && styles[end] == styles[start])
            {
                end++;
            }

            if (styles[start] != TextStyle.None)
            {
                spans.Add(new StyledSpan(start, end - start, styles[start]));
            }

            start = end;
        }

        return spans;
    }
}
