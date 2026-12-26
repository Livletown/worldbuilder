// WikiContentTests.cs (tests of docs/wiki)
//
// WHAT: compares the wiki with the app: every name in bold is written so in
// the app, every button and menu entry is in the wiki, every key is the
// usual one, and every link and picture is there.
// WHY: a wiki that nobody checks is soon wrong. With these tests, whoever
// renames or adds a feature is told which page to change.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text.RegularExpressions;
using Worldbuilder.Presentation.Interface;
using Worldbuilder.Presentation.Tests.RenderingTests;
using Worldbuilder.Presentation.Wiki;
using Xunit;

namespace Worldbuilder.Presentation.Tests.WikiTests;

/// <summary>Compares the wiki with the app (see the file header).</summary>
public sealed class WikiContentTests
{
    // Buttons everyone knows from other programs: the wiki does not explain them.
    private static readonly string[] OrdinaryButtons =
    {
        "OK", "Cancel", "(none)", "Nothing to do here", "Close", "Clear", "Remove", "Save", "Add", "Choose", "Next", "None", "Set", "Set value", "Rename", "Replace", "Create",
        "Import", "Export", "Join", "Save dates", "Add a choice", "Add a group", "Add a larger group", "Remove these", "Show on map", "Show on the map", "Change",
    };

    private static readonly string Folder = Path.Combine(MapImages.RepositoryFolder(), "docs", "wiki");
    private static readonly WikiLibrary Library = ReadFromDisk();

    /// <summary>Every page uses only the marks that the app reads.</summary>
    [Fact]
    public void Every_page_can_be_read_by_the_app()
    {
        foreach (WikiPage page in Library.Pages)
        {
            Assert.Empty(WikiReader.Problems(TextOf(page.Path)));
            Assert.Equal(WikiBlockKind.Heading, page.Blocks[0].Kind);
        }
    }

    /// <summary>Every page is in the list of the home page, once.</summary>
    [Fact]
    public void Every_page_is_listed_once()
    {
        List<string> listed = Library.Parts.SelectMany(part => part.Pages).Select(page => page.Path).ToList();
        Assert.Equal(listed.Distinct(), listed);
        Assert.Equal(Library.Pages.Select(page => page.Path).Where(path => path != WikiLibrary.HomePath).Order(), listed.Order());
    }

    /// <summary>Every link leads to a page, every picture is there and is used.</summary>
    [Fact]
    public void Every_link_and_picture_is_there()
    {
        HashSet<string> pictures = new HashSet<string>();
        foreach (WikiPage page in Library.Pages)
        {
            foreach (WikiPiece link in PiecesOf(page).Where(piece => piece.Style == WikiStyle.Link && !piece.Target.StartsWith("https://", StringComparison.Ordinal)))
            {
                Assert.True(Library.Find(WikiLibrary.PathOf(page.Path, link.Target)) != null, page.Path + " has a link to nowhere: " + link.Target);
            }

            foreach (WikiBlock picture in page.Blocks.Where(block => block.Kind == WikiBlockKind.Picture))
            {
                string path = WikiLibrary.PathOf(page.Path, picture.File);
                Assert.True(File.Exists(Path.Combine(Folder, path)), page.Path + " shows a picture that is not there: " + path);
                pictures.Add(Path.GetFileName(path));
            }
        }

        IEnumerable<string> unused = Directory.GetFiles(Path.Combine(Folder, "pictures")).Select(file => Path.GetFileName(file)).Except(pictures);
        Assert.Empty(unused);
    }

    /// <summary>A name in bold is a name of the app, written the same way.</summary>
    [Fact]
    public void Every_bold_name_is_in_the_app()
    {
        HashSet<string> known = new HashSet<string>(StringComparer.Ordinal);
        foreach (string file in SourceFiles("*.cs").Concat(SourceFiles("*.axaml")))
        {
            foreach (Match text in Regex.Matches(File.ReadAllText(file), "\"((?:[^\"\\\\\n]|\\\\.)*)\""))
            {
                known.Add(NameIn(text.Groups[1].Value));
            }
        }

        List<string> unknown = new List<string>();
        foreach (WikiPage page in Library.Pages)
        {
            unknown.AddRange(PiecesOf(page).Where(piece => piece.Style == WikiStyle.Bold && !known.Contains(NameIn(piece.Text))).Select(piece => page.Path + ": " + piece.Text));
        }

        Assert.True(unknown.Count == 0, "In bold in the wiki, but not in the app:\n" + string.Join("\n", unknown));
    }

    /// <summary>Every button, box, tab and menu entry is named in the wiki.</summary>
    [Fact]
    public void Every_button_and_menu_entry_is_in_the_wiki()
    {
        HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);
        foreach (string file in SourceFiles("*.axaml"))
        {
            AddNames(names, File.ReadAllText(file), "<(?:Button|CheckBox|ToggleButton|RadioButton|MenuItem|TabItem)\\b[^>]*?(?:Content|Header)=\"([^\"{]+)\"");
        }

        foreach (string file in SourceFiles("*.cs"))
        {
            AddNames(names, File.ReadAllText(file), "new (?:Button|CheckBox|ToggleButton|RadioButton|MenuItem) \\{[^}]*?(?:Content|Header) = \"([^\"]+)\"");
        }

        Assert.True(names.Count > 150, "Only " + names.Count + " names were found.");
        string wiki = string.Join("\n", Library.Pages.Select(page => string.Join("\n", page.Lines)));
        IEnumerable<string> missing = names.Where(name => !OrdinaryButtons.Contains(name)
            && !name.StartsWith("Remove ", StringComparison.Ordinal)  // "Remove office", "Remove kind": they say it all
            && !wiki.Contains(name, StringComparison.OrdinalIgnoreCase)).Order();
        Assert.True(!missing.Any(), "In the app, but not in the wiki (docs/wiki-guide.md):\n" + string.Join("\n", missing));
    }

    /// <summary>The keys in the pages are the usual keys of the table of shortcuts, and the page of shortcuts has them all.</summary>
    [Fact]
    public void Every_key_is_the_usual_one()
    {
        HashSet<string> usual = Shortcuts.All.Select(command => KeyText.Describe(command.Keys)).ToHashSet();
        foreach (WikiPage page in Library.Pages)
        {
            foreach (WikiPiece key in PiecesOf(page).Where(piece => piece.Style == WikiStyle.Key))
            {
                Assert.True(usual.Contains(key.Text), page.Path + ": " + key.Text + " is not the usual key of a command");
            }
        }

        IReadOnlyList<string> lines = Library.Find("8-app/shortcuts.md")!.Lines;
        foreach (ShortcutCommand command in Shortcuts.All)
        {
            Assert.Contains(command.Name + ": " + KeyText.Describe(command.Keys), lines);
        }
    }

    private static void AddNames(HashSet<string> names, string source, string pattern)
    {
        foreach (Match found in Regex.Matches(source, pattern))
        {
            string name = NameIn(found.Groups[1].Value);
            if (name.Length > 1)
            {
                names.Add(name);
            }
        }
    }

    // A name without the "_" of its keyboard letter and without the dots at its end.
    private static string NameIn(string written)
    {
        return WebUtility.HtmlDecode(written).Replace("_", "", StringComparison.Ordinal).Trim(' ', '.', ':');
    }

    private static IEnumerable<string> SourceFiles(string pattern)
    {
        string source = Path.Combine(MapImages.RepositoryFolder(), "src");
        return Directory.GetFiles(source, pattern, SearchOption.AllDirectories)
            .Where(file => !file.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar, StringComparison.Ordinal));
    }

    // Every piece of a page: in its blocks and in the cells of its tables.
    private static IEnumerable<WikiPiece> PiecesOf(WikiPage page)
    {
        return page.Blocks.SelectMany(block => block.Pieces.Concat(block.Rows.SelectMany(row => row.SelectMany(cell => cell))));
    }

    private static string TextOf(string path)
    {
        return File.ReadAllText(Path.Combine(Folder, path));
    }

    private static WikiLibrary ReadFromDisk()
    {
        Dictionary<string, string> texts = new Dictionary<string, string>();
        foreach (string file in Directory.GetFiles(Folder, "*.md", SearchOption.AllDirectories))
        {
            texts[Path.GetRelativePath(Folder, file).Replace('\\', '/')] = File.ReadAllText(file);
        }

        return new WikiLibrary(texts);
    }
}
