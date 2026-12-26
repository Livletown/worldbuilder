// WikiBlock.cs (subset 3.8 Wiki)
//
// WHAT: one block of a wiki page: a heading, a paragraph, a line of a list,
// a table or a picture.
//
// WHY ONE RECORD for all kinds: a page is then a plain list of blocks, read
// from top to bottom. Each kind fills only the parts it needs.

using System.Collections.Generic;

namespace Worldbuilder.Presentation.Wiki;

/// <summary>The kinds of blocks.</summary>
public enum WikiBlockKind
{
    /// <summary>A title: "# Title", "## Part" or "### Smaller part".</summary>
    Heading,

    /// <summary>A paragraph.</summary>
    Paragraph,

    /// <summary>A line of a list: "- words".</summary>
    Bullet,

    /// <summary>A step of a numbered list: "1. words".</summary>
    Step,

    /// <summary>A table; its first row holds the titles of the columns.</summary>
    Table,

    /// <summary>A picture: "![what it shows](file)".</summary>
    Picture,
}

/// <summary>One block (see the file header).</summary>
/// <param name="Kind">Its kind.</param>
/// <param name="Pieces">Its words. For a picture, what it shows. Empty for a table.</param>
/// <param name="Number">For a heading, 1 to 3 (1 is the page's title); for a step, its number; else 0.</param>
/// <param name="Rows">For a table, its rows; each row has cells, each cell has pieces. Else empty.</param>
/// <param name="File">For a picture, its file as written in the page; else "".</param>
public sealed record WikiBlock(
    WikiBlockKind Kind,
    IReadOnlyList<WikiPiece> Pieces,
    int Number,
    IReadOnlyList<IReadOnlyList<IReadOnlyList<WikiPiece>>> Rows,
    string File);
