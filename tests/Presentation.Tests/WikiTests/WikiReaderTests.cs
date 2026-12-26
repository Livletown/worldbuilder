// WikiReaderTests.cs (tests of subset 3.8 Wiki)
//
// WHAT: checks the reading of pages, the links between them and the search,
// on small invented pages.

using System.Collections.Generic;
using System.Linq;
using Worldbuilder.Presentation.Wiki;
using Xunit;

namespace Worldbuilder.Presentation.Tests.WikiTests;

/// <summary>Tests of the reader and the library (see the file header).</summary>
public sealed class WikiReaderTests
{
    /// <summary>Each kind of line becomes its kind of block.</summary>
    [Fact]
    public void Lines_become_blocks()
    {
        IReadOnlyList<WikiBlock> blocks = WikiReader.Read("# Title\r\n\r\nWords.\n\n- One\n- Two\n\n12. Step\n\n![A map](pictures/map.jpg)\n\n| A | B |\n|---|---|\n| 1 | **2** |\n| | 4 |");
        Assert.Equal(
            new[] { WikiBlockKind.Heading, WikiBlockKind.Paragraph, WikiBlockKind.Bullet, WikiBlockKind.Bullet, WikiBlockKind.Step, WikiBlockKind.Picture, WikiBlockKind.Table },
            blocks.Select(block => block.Kind));
        Assert.Equal(1, blocks[0].Number);
        Assert.Equal(12, blocks[4].Number);
        Assert.Equal("pictures/map.jpg", blocks[5].File);
        Assert.Equal(3, blocks[6].Rows.Count);
        Assert.Equal(WikiStyle.Bold, blocks[6].Rows[1][1][0].Style);
        Assert.Equal(2, blocks[6].Rows[2].Count);
        Assert.Empty(blocks[6].Rows[2][0]);
    }

    /// <summary>A line is cut at its marks; marks that are not closed stay ordinary letters.</summary>
    [Fact]
    public void Marks_become_pieces()
    {
        IReadOnlyList<WikiPiece> pieces = WikiReader.PiecesOf("Press <kbd>S</kbd> in **View**, see [Dates](../4-time/dates.md) or `x`.");
        Assert.Equal(
            new[]
            {
                new WikiPiece("Press "), new WikiPiece("S", WikiStyle.Key), new WikiPiece(" in "), new WikiPiece("View", WikiStyle.Bold), new WikiPiece(", see "),
                new WikiPiece("Dates", WikiStyle.Link, "../4-time/dates.md"), new WikiPiece(" or "), new WikiPiece("x", WikiStyle.Code), new WikiPiece("."),
            },
            pieces);
        Assert.Equal(new[] { new WikiPiece("2 ** 3 [no] (link)") }, WikiReader.PiecesOf("2 ** 3 [no] (link)"));
    }

    /// <summary>Marks the app does not read are told.</summary>
    /// <param name="text">A page that uses one.</param>
    [Theory]
    [InlineData("Words\nthat go on")]
    [InlineData("- One\n  - Inside")]
    [InlineData("> A quote")]
    [InlineData("A **bold that never ends")]
    [InlineData("Some <b>HTML</b>")]
    public void Unknown_marks_are_told(string text)
    {
        Assert.NotEmpty(WikiReader.Problems(text));
        Assert.Empty(WikiReader.Problems("# Title\n\nWords.\n\n- One\n- Two\n\n| A |\n|---|\n| 1 |\n"));
    }

    /// <summary>Links are followed from the folder of their page.</summary>
    [Fact]
    public void Links_are_followed()
    {
        Assert.Equal("4-time/dates.md", WikiLibrary.PathOf("5-world/states.md", "../4-time/dates.md"));
        Assert.Equal("5-world/offices.md", WikiLibrary.PathOf("5-world/states.md", "offices.md"));
        Assert.Equal("5-world/states.md", WikiLibrary.PathOf("README.md", "5-world/states.md"));
    }

    /// <summary>The search wants every word, titles first, and shows the line that has them.</summary>
    [Fact]
    public void Search_finds_pages()
    {
        WikiLibrary library = new WikiLibrary(new Dictionary<string, string>
        {
            ["README.md"] = "# Home\n\n### Part\n\n- [A](a.md)\n- [B](b.md)\n",
            ["a.md"] = "# Rivers\n\nThey flow.\n\n| Colour | Blue |\n",
            ["b.md"] = "# Colours\n\nNothing about rivers.\n",
        });
        Assert.Equal(new[] { "Rivers", "Colours" }, library.Parts.Single().Pages.Select(page => page.Title));
        Assert.Equal(new[] { new WikiFound(library.Find("b.md")!, ""), new WikiFound(library.Find("a.md")!, "Colour: Blue") }, library.Search("CÓLOUR"));
        Assert.Equal("Nothing about rivers.", library.Search("nothing rivers").Single().Line);
        Assert.Empty(library.Search("  "));
        Assert.Empty(library.Search("castle"));
    }
}
