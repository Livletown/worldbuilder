// RichTextEditing.cs
//
// WHAT: the text arithmetic of the history panel's editor (format 1.25):
//   - Replace: the text after typing, deleting or pasting, with the styles
//     moved along (the new characters get the typing style);
//   - TypingStyle: the style new characters get, as in a word processor:
//     the style of the character just before the cursor;
//   - Toggle: Bold, Italic or Underline on a selected part, as the B, I
//     and U buttons (and Ctrl+B, Ctrl+I, Ctrl+U) do in a word processor;
//   - WithoutCarriageReturns: Windows line ends ("\r\n") made plain "\n".
//
// WHY HERE AND NOT IN THE PANEL: the rules can be tested without a screen,
// and the panel stays short. Every method gives a NEW RichText.
//
// HOW: the plain way, one style per character (RichText.StylesPerCharacter),
// changed like the text itself, then tidied back into parts by RichText.

using System;
using System.Collections.Generic;
using System.Text;

namespace Worldbuilder.Model.Chronicle;

/// <summary>Text arithmetic for the history editor (see the file header).</summary>
public static class RichTextEditing
{
    /// <summary>
    /// The text after removing some characters and putting others in their place.
    /// Example: Replace("ab", 1, 0, "X", Bold) gives "aXb" with X bold.
    /// </summary>
    /// <param name="rich">The text before.</param>
    /// <param name="offset">Where the change starts, from 0.</param>
    /// <param name="removedLength">How many characters are removed there.</param>
    /// <param name="inserted">The characters put in their place.</param>
    /// <param name="style">The style of the new characters.</param>
    /// <returns>The changed text; styles before and after the change stay on their characters.</returns>
    /// <exception cref="ArgumentOutOfRangeException">When the change goes outside the text.</exception>
    public static RichText Replace(RichText rich, int offset, int removedLength, string inserted, TextStyle style)
    {
        ArgumentNullException.ThrowIfNull(rich);
        ArgumentNullException.ThrowIfNull(inserted);
        if (offset < 0 || removedLength < 0 || offset + removedLength > rich.Text.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(offset), "The change goes outside the text.");
        }

        TextStyle[] before = rich.StylesPerCharacter();
        TextStyle[] after = new TextStyle[before.Length - removedLength + inserted.Length];
        Array.Copy(before, 0, after, 0, offset);
        for (int i = 0; i < inserted.Length; i++)
        {
            after[offset + i] = style;
        }

        int tail = before.Length - offset - removedLength;
        Array.Copy(before, offset + removedLength, after, offset + inserted.Length, tail);
        string text = rich.Text.Substring(0, offset) + inserted + rich.Text.Substring(offset + removedLength);
        return rich.With(text, after);
    }

    /// <summary>The style that newly typed characters get: that of the character before the cursor (the first one at the very start).</summary>
    /// <param name="rich">The text.</param>
    /// <param name="caret">The cursor's position, from 0 to the text's length.</param>
    /// <returns>The style; <see cref="TextStyle.None"/> in an empty text.</returns>
    public static TextStyle TypingStyle(RichText rich, int caret)
    {
        ArgumentNullException.ThrowIfNull(rich);
        return caret > 0 ? rich.StyleAt(caret - 1) : rich.StyleAt(0);
    }

    /// <summary>True when every character of a part has a style (false for an empty part).</summary>
    /// <param name="rich">The text.</param>
    /// <param name="start">The part's first position.</param>
    /// <param name="length">The part's length.</param>
    /// <param name="style">One style, such as <see cref="TextStyle.Bold"/>.</param>
    /// <returns>True when the whole part has it.</returns>
    public static bool HasStyleEverywhere(RichText rich, int start, int length, TextStyle style)
    {
        ArgumentNullException.ThrowIfNull(rich);
        if (length <= 0)
        {
            return false;
        }

        TextStyle[] styles = rich.StylesPerCharacter();
        int end = Math.Min(start + length, styles.Length);
        for (int i = Math.Max(start, 0); i < end; i++)
        {
            if ((styles[i] & style) == 0)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Switches a style on a part, as a word processor's B button does: when
    /// the whole part has it, it is taken off; otherwise the whole part gets it.
    /// </summary>
    /// <param name="rich">The text.</param>
    /// <param name="start">The part's first position.</param>
    /// <param name="length">The part's length (0 changes nothing).</param>
    /// <param name="style">One style, such as <see cref="TextStyle.Italic"/>.</param>
    /// <returns>The changed text.</returns>
    public static RichText Toggle(RichText rich, int start, int length, TextStyle style)
    {
        ArgumentNullException.ThrowIfNull(rich);
        if (length <= 0)
        {
            return rich;
        }

        bool takeOff = HasStyleEverywhere(rich, start, length, style);
        TextStyle[] styles = rich.StylesPerCharacter();
        int end = Math.Min(start + length, styles.Length);
        for (int i = Math.Max(start, 0); i < end; i++)
        {
            styles[i] = takeOff ? styles[i] & ~style : styles[i] | style;
        }

        return rich.With(rich.Text, styles);
    }

    /// <summary>The text without "\r" characters (Windows line ends "\r\n" become "\n"; a lone "\r" becomes "\n").</summary>
    /// <param name="rich">The text.</param>
    /// <returns>The same text when it has no "\r"; otherwise the cleaned text with its styles kept.</returns>
    public static RichText WithoutCarriageReturns(RichText rich)
    {
        ArgumentNullException.ThrowIfNull(rich);
        if (!rich.Text.Contains('\r'))
        {
            return rich;
        }

        TextStyle[] styles = rich.StylesPerCharacter();
        StringBuilder text = new StringBuilder();
        List<TextStyle> kept = new List<TextStyle>();
        for (int i = 0; i < rich.Text.Length; i++)
        {
            char letter = rich.Text[i];
            if (letter == '\r')
            {
                bool partOfWindowsEnd = i + 1 < rich.Text.Length && rich.Text[i + 1] == '\n';
                if (partOfWindowsEnd)
                {
                    continue;  // the "\n" that follows ends the line
                }

                letter = '\n';
            }

            text.Append(letter);
            kept.Add(styles[i]);
        }

        return rich.With(text.ToString(), kept.ToArray());
    }
}
