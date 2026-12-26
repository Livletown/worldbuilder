// WikiReader.cs (subset 3.8 Wiki)
//
// WHAT: reads the text of a wiki page (Markdown) into blocks and pieces.
// It knows only the marks the wiki uses:
//   # ## ###          titles
//   - words           a list (one level)
//   1. words          numbered steps
//   | a | b |         a table, with a line |---|---| under its titles
//   ![words](file)    a picture, alone on its line
//   **words**  `words`  <kbd>keys</kbd>  [words](target)
//
// WHY NOT ALL OF MARKDOWN: these marks are enough for the wiki, and short
// code stays readable. Problems() says what a page uses that is not known
// here; a test calls it for every page.
//
// Source of the rules: "GitHub Flavored Markdown Spec", github.github.com/gfm.

using System;
using System.Collections.Generic;
using System.Globalization;

namespace Worldbuilder.Presentation.Wiki;

/// <summary>Reads wiki pages (see the file header).</summary>
public static class WikiReader
{
    private const string KeyStart = "<kbd>";
    private const string KeyEnd = "</kbd>";

    /// <summary>Reads a page.</summary>
    /// <param name="text">The text of the page's file.</param>
    /// <returns>Its blocks, from top to bottom.</returns>
    public static IReadOnlyList<WikiBlock> Read(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        List<WikiBlock> blocks = new List<WikiBlock>();
        List<string> tableLines = new List<string>();
        foreach (string rawLine in text.Split('\n'))
        {
            string line = rawLine.Trim();
            if (line.StartsWith('|'))
            {
                tableLines.Add(line);
                continue;
            }

            if (tableLines.Count > 0)
            {
                blocks.Add(TableOf(tableLines));
                tableLines.Clear();
            }

            if (line.Length > 0)
            {
                blocks.Add(BlockOf(line));
            }
        }

        if (tableLines.Count > 0)
        {
            blocks.Add(TableOf(tableLines));
        }

        return blocks;
    }

    /// <summary>What a page uses that this reader does not know.</summary>
    /// <param name="text">The text of the page's file.</param>
    /// <returns>One sentence per problem; empty when all is well.</returns>
    public static IReadOnlyList<string> Problems(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        List<string> problems = new List<string>();
        bool afterWords = false;  // the line before was a paragraph
        foreach (string line in text.Replace("\r", "", StringComparison.Ordinal).Split('\n'))
        {
            bool isWords = line.Length > 0 && BlockOf(line).Kind == WikiBlockKind.Paragraph && !line.StartsWith('|');
            if (line.StartsWith(' ') || line.StartsWith('>') || line.StartsWith("```", StringComparison.Ordinal) || line.StartsWith("* ", StringComparison.Ordinal) || line.StartsWith("####", StringComparison.Ordinal))
            {
                problems.Add("The start of this line is not known: " + line);
            }

            if (isWords && afterWords)
            {
                // Markdown would join the two lines; this reader would not.
                problems.Add("A paragraph must be on one line: " + line);
            }

            foreach (WikiPiece piece in PiecesOf(line))
            {
                if (piece.Style == WikiStyle.Plain && (piece.Text.Contains("**", StringComparison.Ordinal) || piece.Text.Contains('`') || piece.Text.Contains("](", StringComparison.Ordinal) || piece.Text.Contains('<')))
                {
                    problems.Add("A mark is not closed, or not known: " + line);
                }
            }

            afterWords = isWords;
        }

        return problems;
    }

    /// <summary>Cuts a line into pieces.</summary>
    /// <param name="line">The line, without the mark at its start.</param>
    /// <returns>The pieces, from left to right.</returns>
    public static IReadOnlyList<WikiPiece> PiecesOf(string line)
    {
        ArgumentNullException.ThrowIfNull(line);
        List<WikiPiece> pieces = new List<WikiPiece>();
        int plainStart = 0;
        int at = 0;
        while (at < line.Length)
        {
            WikiPiece? piece = PieceAt(line, at, out int end);
            if (piece == null)
            {
                at++;
                continue;
            }

            if (at > plainStart)
            {
                pieces.Add(new WikiPiece(line.Substring(plainStart, at - plainStart)));
            }

            pieces.Add(piece);
            at = end;
            plainStart = end;
        }

        if (plainStart < line.Length)
        {
            pieces.Add(new WikiPiece(line.Substring(plainStart)));
        }

        return pieces;
    }

    // The marked piece that starts at a place of the line, or null; "end" is the place just after it.
    private static WikiPiece? PieceAt(string line, int at, out int end)
    {
        end = at;
        if (Between(line, at, "**", "**", out string words, out end))
        {
            return new WikiPiece(words, WikiStyle.Bold);
        }

        if (Between(line, at, KeyStart, KeyEnd, out words, out end))
        {
            return new WikiPiece(words, WikiStyle.Key);
        }

        if (Between(line, at, "`", "`", out words, out end))
        {
            return new WikiPiece(words, WikiStyle.Code);
        }

        // A link is two parts side by side: [words](target).
        if (Between(line, at, "[", "]", out words, out int middle) && Between(line, middle, "(", ")", out string target, out end))
        {
            return new WikiPiece(words, WikiStyle.Link, target);
        }

        return null;
    }

    // Reads "start words finish" at a place of the line. Example: "**Save**".
    private static bool Between(string line, int at, string start, string finish, out string words, out int end)
    {
        words = "";
        end = at;
        if (string.CompareOrdinal(line, at, start, 0, start.Length) != 0)
        {
            return false;
        }

        int from = at + start.Length;
        int to = line.IndexOf(finish, from, StringComparison.Ordinal);
        if (to <= from)
        {
            return false;
        }

        words = line.Substring(from, to - from);
        end = to + finish.Length;
        return true;
    }

    private static WikiBlock BlockOf(string line)
    {
        for (int level = 1; level <= 3; level++)
        {
            string mark = new string('#', level) + " ";
            if (line.StartsWith(mark, StringComparison.Ordinal))
            {
                return Words(WikiBlockKind.Heading, line.Substring(mark.Length), level);
            }
        }

        if (line.StartsWith("- ", StringComparison.Ordinal))
        {
            return Words(WikiBlockKind.Bullet, line.Substring(2), 0);
        }

        int dot = line.IndexOf(". ", StringComparison.Ordinal);
        if (dot > 0 && int.TryParse(line.AsSpan(0, dot), NumberStyles.None, CultureInfo.InvariantCulture, out int number))
        {
            return Words(WikiBlockKind.Step, line.Substring(dot + 2), number);
        }

        if (line.StartsWith('!') && Between(line, 1, "[", "]", out string shows, out int middle) && Between(line, middle, "(", ")", out string file, out _))
        {
            return new WikiBlock(WikiBlockKind.Picture, new[] { new WikiPiece(shows) }, 0, NoRows(), file);
        }

        return Words(WikiBlockKind.Paragraph, line, 0);
    }

    private static WikiBlock Words(WikiBlockKind kind, string words, int number)
    {
        return new WikiBlock(kind, PiecesOf(words), number, NoRows(), "");
    }

    private static WikiBlock TableOf(List<string> lines)
    {
        List<IReadOnlyList<IReadOnlyList<WikiPiece>>> rows = new List<IReadOnlyList<IReadOnlyList<WikiPiece>>>();
        foreach (string line in lines)
        {
            if (line.StartsWith("|---", StringComparison.Ordinal))
            {
                continue;  // the line under the titles
            }

            List<IReadOnlyList<WikiPiece>> cells = new List<IReadOnlyList<WikiPiece>>();
            foreach (string cell in line.Trim('|').Split('|'))
            {
                cells.Add(PiecesOf(cell.Trim()));
            }

            rows.Add(cells);
        }

        return new WikiBlock(WikiBlockKind.Table, Array.Empty<WikiPiece>(), 0, rows, "");
    }

    private static IReadOnlyList<IReadOnlyList<IReadOnlyList<WikiPiece>>> NoRows()
    {
        return Array.Empty<IReadOnlyList<IReadOnlyList<WikiPiece>>>();
    }
}
