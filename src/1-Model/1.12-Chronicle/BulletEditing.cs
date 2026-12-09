// BulletEditing.cs
//
// WHAT: the automatic bullets of the history editor (format 1.25), as in a
// word processor (the project owner asked for "automatic bullets", like Word):
//   - typing "- " or "* " at the start of a line makes it a bullet line;
//   - Enter on a bullet line starts the next bullet line; Enter on an
//     EMPTY bullet line ends the list (or, when the line is indented,
//     moves it one step back to the left first);
//   - Backspace just after a bullet takes the bullet away;
//   - Tab and Shift+Tab on a bullet line move it one step right or left
//     (a step is four spaces), for bullets inside bullets;
//   - the bullet button puts bullets on the selected lines, or takes them
//     away when they all have one.
//
// HOW A BULLET IS STORED: a line made of some spaces (its indent), then
// "• " (a bullet and a space), then the text. Plain characters, so the
// text reads well anywhere, even in the file itself.
//
// WHY CHANGES AND NOT ACTIONS: every method only WORKS OUT a change
// (TextChange.cs) or says "nothing special here" (null), so the editor
// keeps its normal behaviour everywhere else, and tests need no screen.
// Known limit: a bullet's text that wraps onto a second screen line starts
// at the left edge, not under the text (the editor wraps plain text).

using System;
using System.Collections.Generic;

namespace Worldbuilder.Model.Chronicle;

/// <summary>Automatic bullets (see the file header).</summary>
public static class BulletEditing
{
    /// <summary>The bullet and its space, as written in the text.</summary>
    public const string Bullet = "• ";

    /// <summary>One step of indent (Tab on a bullet line).</summary>
    public const string IndentStep = "    ";

    /// <summary>The position where the line holding a position starts.</summary>
    /// <param name="text">The text.</param>
    /// <param name="offset">A position, from 0 to the text's length.</param>
    /// <returns>The position just after the "\n" before it, or 0.</returns>
    public static int LineStart(string text, int offset)
    {
        ArgumentNullException.ThrowIfNull(text);
        int start = offset;
        while (start > 0 && text[start - 1] != '\n')
        {
            start--;
        }

        return start;
    }

    /// <summary>The position where the line holding a position ends (its "\n", or the text's end).</summary>
    /// <param name="text">The text.</param>
    /// <param name="offset">A position, from 0 to the text's length.</param>
    /// <returns>The end of the line.</returns>
    public static int LineEnd(string text, int offset)
    {
        ArgumentNullException.ThrowIfNull(text);
        int end = offset;
        while (end < text.Length && text[end] != '\n')
        {
            end++;
        }

        return end;
    }

    /// <summary>How many spaces start a line, and whether a bullet follows them.</summary>
    /// <param name="text">The text.</param>
    /// <param name="lineStart">Where the line starts.</param>
    /// <returns>The indent's length, and true when "• " follows it.</returns>
    public static (int Indent, bool HasBullet) ReadLine(string text, int lineStart)
    {
        ArgumentNullException.ThrowIfNull(text);
        int indent = 0;
        while (lineStart + indent < text.Length && text[lineStart + indent] == ' ')
        {
            indent++;
        }

        bool hasBullet = string.CompareOrdinal(text, lineStart + indent, Bullet, 0, Bullet.Length) == 0;
        return (indent, hasBullet);
    }

    /// <summary>What Enter does on a bullet line (see the file header); null elsewhere, or when the cursor is inside the bullet itself.</summary>
    /// <param name="text">The text.</param>
    /// <param name="caret">The cursor's position (no selection).</param>
    /// <returns>The change to make, or null for an ordinary Enter.</returns>
    public static TextChange? OnEnter(string text, int caret)
    {
        int lineStart = LineStart(text, caret);
        (int indent, bool hasBullet) = ReadLine(text, lineStart);
        int textStart = lineStart + indent + Bullet.Length;
        if (!hasBullet || caret < textStart)
        {
            return null;
        }

        bool emptyItem = LineEnd(text, caret) == textStart;
        if (emptyItem && indent >= IndentStep.Length)
        {
            // An empty bullet inside a bullet: one step back to the left.
            return new TextChange(lineStart, IndentStep.Length, "", caret - IndentStep.Length);
        }

        if (emptyItem)
        {
            // An empty bullet: the list ends, the line becomes an ordinary empty line.
            return new TextChange(lineStart, indent + Bullet.Length, "", lineStart);
        }

        string next = "\n" + new string(' ', indent) + Bullet;
        return new TextChange(caret, 0, next, caret + next.Length);
    }

    /// <summary>After a space was typed: "- " or "* " at the start of a line becomes a bullet.</summary>
    /// <param name="text">The text, with the space already in it.</param>
    /// <param name="caret">The cursor's position, just after the space.</param>
    /// <returns>The change to make, or null when nothing changes.</returns>
    public static TextChange? AfterSpaceTyped(string text, int caret)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (caret < 2 || text[caret - 1] != ' ' || (text[caret - 2] != '-' && text[caret - 2] != '*'))
        {
            return null;
        }

        int lineStart = LineStart(text, caret);
        for (int i = lineStart; i < caret - 2; i++)
        {
            if (text[i] != ' ')
            {
                return null;  // the dash is not at the line's start: an ordinary dash
            }
        }

        return new TextChange(caret - 2, 2, Bullet, caret);
    }

    /// <summary>What Backspace does just after a bullet: the bullet goes (the indent stays); null elsewhere.</summary>
    /// <param name="text">The text.</param>
    /// <param name="caret">The cursor's position (no selection).</param>
    /// <returns>The change to make, or null for an ordinary Backspace.</returns>
    public static TextChange? OnBackspace(string text, int caret)
    {
        int lineStart = LineStart(text, caret);
        (int indent, bool hasBullet) = ReadLine(text, lineStart);
        int bulletStart = lineStart + indent;
        if (!hasBullet || caret != bulletStart + Bullet.Length)
        {
            return null;
        }

        return new TextChange(bulletStart, Bullet.Length, "", bulletStart);
    }

    /// <summary>What Tab (or Shift+Tab) does on a bullet line: one step right (or left); null elsewhere.</summary>
    /// <param name="text">The text.</param>
    /// <param name="caret">The cursor's position (no selection).</param>
    /// <param name="back">True for Shift+Tab (to the left).</param>
    /// <returns>The change to make, or null for an ordinary Tab.</returns>
    public static TextChange? OnTab(string text, int caret, bool back)
    {
        int lineStart = LineStart(text, caret);
        (int indent, bool hasBullet) = ReadLine(text, lineStart);
        if (!hasBullet)
        {
            return null;
        }

        if (!back)
        {
            return new TextChange(lineStart, 0, IndentStep, caret + IndentStep.Length);
        }

        int removed = Math.Min(indent, IndentStep.Length);
        // Nothing to remove: the change is "nothing", but Tab is still used up.
        return new TextChange(lineStart, removed, "", Math.Max(lineStart, caret - removed));
    }

    /// <summary>
    /// The bullet button: bullets for every line from <paramref name="start"/> to
    /// <paramref name="end"/>, or none when they all have one. Empty lines are
    /// skipped, except when the cursor is on one empty line alone.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="start">The selection's start (or the cursor).</param>
    /// <param name="end">The selection's end (the same as start for no selection).</param>
    /// <returns>The changes, LAST line first, so each one's position is still right when it is made.</returns>
    public static List<TextChange> ToggleBullets(string text, int start, int end)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (end > start && text[end - 1] == '\n')
        {
            end--;  // a selection that stops at the start of a line does not take that line
        }

        List<int> lineStarts = new List<int>();
        int line = LineStart(text, start);
        while (true)
        {
            lineStarts.Add(line);
            int lineEnd = LineEnd(text, line);
            if (lineEnd >= end || lineEnd >= text.Length)
            {
                break;
            }

            line = lineEnd + 1;
        }

        bool alone = lineStarts.Count == 1;
        bool allHaveBullets = true;
        List<int> used = new List<int>();
        foreach (int lineStart in lineStarts)
        {
            bool empty = LineEnd(text, lineStart) == lineStart;
            if (empty && !alone)
            {
                continue;
            }

            used.Add(lineStart);
            allHaveBullets &= ReadLine(text, lineStart).HasBullet;
        }

        List<TextChange> changes = new List<TextChange>();
        for (int i = used.Count - 1; i >= 0; i--)
        {
            (int indent, bool hasBullet) = ReadLine(text, used[i]);
            int at = used[i] + indent;
            if (allHaveBullets)
            {
                changes.Add(new TextChange(at, Bullet.Length, "", at));
            }
            else if (!hasBullet)
            {
                changes.Add(new TextChange(at, 0, Bullet, at + Bullet.Length));
            }
        }

        return changes;
    }
}
