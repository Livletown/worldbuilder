// WikiLibrary.cs (subset 3.8 Wiki)
//
// WHAT: all the pages of the wiki: their order and their parts, the page a
// link leads to, and the search.
//
// WHY THE ORDER COMES FROM THE HOME PAGE: the home page lists every page,
// under the title of its part. Reading that list means it is written once.

using System;
using System.Collections.Generic;
using System.Globalization;

namespace Worldbuilder.Presentation.Wiki;

/// <summary>A part of the wiki. Example: "2. Provinces" and its eight pages.</summary>
/// <param name="Name">Its title in the home page.</param>
/// <param name="Pages">Its pages, in order.</param>
public sealed record WikiPart(string Name, IReadOnlyList<WikiPage> Pages);

/// <summary>A page found by the search.</summary>
/// <param name="Page">The page.</param>
/// <param name="Line">Its first line that has what was looked for, or "" when only the title has it.</param>
public sealed record WikiFound(WikiPage Page, string Line);

/// <summary>All the pages (see the file header).</summary>
public sealed class WikiLibrary
{
    /// <summary>The path of the home page.</summary>
    public const string HomePath = "README.md";

    private readonly Dictionary<string, WikiPage> pages = new Dictionary<string, WikiPage>(StringComparer.Ordinal);

    /// <summary>Reads the pages.</summary>
    /// <param name="texts">The text of each page's file, by its path inside docs/wiki; the home page must be there.</param>
    public WikiLibrary(IReadOnlyDictionary<string, string> texts)
    {
        ArgumentNullException.ThrowIfNull(texts);
        foreach (KeyValuePair<string, string> text in texts)
        {
            pages[text.Key] = new WikiPage(text.Key, text.Value);
        }

        Home = pages[HomePath];
        Parts = PartsOf(Home);
    }

    /// <summary>The home page.</summary>
    public WikiPage Home { get; }

    /// <summary>The parts, in the order of the home page.</summary>
    public IReadOnlyList<WikiPart> Parts { get; }

    /// <summary>Every page, the home page too.</summary>
    public IReadOnlyCollection<WikiPage> Pages
    {
        get { return pages.Values; }
    }

    /// <summary>The page of a path.</summary>
    /// <param name="path">The path inside docs/wiki.</param>
    /// <returns>The page, or null when there is none.</returns>
    public WikiPage? Find(string path)
    {
        return pages.TryGetValue(path, out WikiPage? page) ? page : null;
    }

    /// <summary>
    /// The path a link or a picture of a page leads to.
    /// Example: from "5-world/states.md", "../4-time/dates.md" leads to "4-time/dates.md".
    /// </summary>
    /// <param name="fromPath">The path of the page the link is in.</param>
    /// <param name="target">What the link says.</param>
    /// <returns>The path inside docs/wiki.</returns>
    public static string PathOf(string fromPath, string target)
    {
        ArgumentNullException.ThrowIfNull(fromPath);
        ArgumentNullException.ThrowIfNull(target);
        List<string> folders = new List<string>(fromPath.Split('/'));
        folders.RemoveAt(folders.Count - 1);  // the page itself: what is left is its folder
        foreach (string step in target.Split('/'))
        {
            if (step == ".." && folders.Count > 0)
            {
                folders.RemoveAt(folders.Count - 1);
            }
            else
            {
                folders.Add(step);
            }
        }

        return string.Join("/", folders);
    }

    /// <summary>The pages that have every word typed: first those that have them all in their title.</summary>
    /// <param name="typed">What was typed. Capitals and accents do not count.</param>
    /// <returns>The pages found, in the order of the wiki; none when nothing was typed.</returns>
    public IReadOnlyList<WikiFound> Search(string typed)
    {
        ArgumentNullException.ThrowIfNull(typed);
        string[] words = typed.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        List<WikiFound> byTitle = new List<WikiFound>();
        List<WikiFound> others = new List<WikiFound>();
        if (words.Length == 0)
        {
            return byTitle;
        }

        foreach (WikiPart part in Parts)
        {
            foreach (WikiPage page in part.Pages)
            {
                if (HasAll(page.Title, words))
                {
                    byTitle.Add(new WikiFound(page, ""));
                }
                else if (HasAll(page.Title + "\n" + string.Join("\n", page.Lines), words))
                {
                    others.Add(new WikiFound(page, BestLine(page, words)));
                }
            }
        }

        byTitle.AddRange(others);
        return byTitle;
    }

    // The first line that has all the words, else the first that has one of them.
    private static string BestLine(WikiPage page, string[] words)
    {
        string withOne = "";
        foreach (string line in page.Lines)
        {
            if (HasAll(line, words))
            {
                return line;
            }

            foreach (string word in words)
            {
                if (withOne.Length == 0 && Has(line, word))
                {
                    withOne = line;
                }
            }
        }

        return withOne;
    }

    // Capitals and accents do not count, as in the other lists of the app.
    private static bool Has(string text, string word)
    {
        return CultureInfo.InvariantCulture.CompareInfo.IndexOf(text, word, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;
    }

    private static bool HasAll(string text, string[] words)
    {
        foreach (string word in words)
        {
            if (!Has(text, word))
            {
                return false;
            }
        }

        return true;
    }

    // A part is a small title of the home page ("### 2. Provinces") and the first link of each line under it.
    private List<WikiPart> PartsOf(WikiPage home)
    {
        List<WikiPart> parts = new List<WikiPart>();
        List<WikiPage> inPart = new List<WikiPage>();
        foreach (WikiBlock block in home.Blocks)
        {
            if (block.Kind == WikiBlockKind.Heading)
            {
                inPart = new List<WikiPage>();
                if (block.Number == 3)
                {
                    parts.Add(new WikiPart(block.Pieces[0].Text, inPart));
                }
            }
            else if (block.Kind == WikiBlockKind.Bullet && block.Pieces[0].Style == WikiStyle.Link)
            {
                WikiPage? page = Find(block.Pieces[0].Target);
                if (page != null)
                {
                    inPart.Add(page);
                }
            }
        }

        return parts;
    }
}
