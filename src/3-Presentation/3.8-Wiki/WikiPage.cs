// WikiPage.cs (subset 3.8 Wiki)
//
// WHAT: one page of the wiki: its place, its title and its blocks, and its
// words as plain lines for the search.
//
// WHY THE PLACE IS THE FILE'S PATH ("5-world/states.md"): links between
// pages are written with it, so GitHub can follow them too.

using System;
using System.Collections.Generic;
using System.Text;

namespace Worldbuilder.Presentation.Wiki;

/// <summary>One page (see the file header).</summary>
public sealed class WikiPage
{
    /// <summary>Reads a page.</summary>
    /// <param name="path">Its path inside docs/wiki, with "/". Example: "5-world/states.md".</param>
    /// <param name="text">The text of its file.</param>
    public WikiPage(string path, string text)
    {
        ArgumentNullException.ThrowIfNull(path);
        Path = path;
        Blocks = WikiReader.Read(text);
        Title = path;
        List<string> lines = new List<string>();
        foreach (WikiBlock block in Blocks)
        {
            if (block.Kind == WikiBlockKind.Heading && block.Number == 1)
            {
                Title = PlainText(block.Pieces);
                continue;
            }

            if (block.Kind != WikiBlockKind.Table)
            {
                lines.Add(PlainText(block.Pieces));
            }

            foreach (IReadOnlyList<IReadOnlyList<WikiPiece>> row in block.Rows)
            {
                lines.Add(PlainText(row));
            }
        }

        Lines = lines;
    }

    /// <summary>Its path inside docs/wiki.</summary>
    public string Path { get; }

    /// <summary>Its title: its first line.</summary>
    public string Title { get; }

    /// <summary>What it holds, from top to bottom.</summary>
    public IReadOnlyList<WikiBlock> Blocks { get; }

    /// <summary>Its words without marks, one line per block or row of a table; the title is left out.</summary>
    public IReadOnlyList<string> Lines { get; }

    private static string PlainText(IReadOnlyList<WikiPiece> pieces)
    {
        StringBuilder words = new StringBuilder();
        foreach (WikiPiece piece in pieces)
        {
            words.Append(piece.Text);
        }

        return words.ToString();
    }

    private static string PlainText(IReadOnlyList<IReadOnlyList<WikiPiece>> row)
    {
        List<string> cells = new List<string>();
        foreach (IReadOnlyList<WikiPiece> cell in row)
        {
            string words = PlainText(cell);
            if (words.Length > 0)
            {
                cells.Add(words);
            }
        }

        return string.Join(": ", cells);
    }
}
