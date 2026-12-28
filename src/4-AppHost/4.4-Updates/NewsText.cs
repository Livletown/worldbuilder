// NewsText.cs (subset 4.4 Updates)
//
// WHAT: reads what each version changed. The text is written once, in the
// wiki page docs/wiki/8-app/whats-new.md; the "Release" workflow puts its
// first parts at the top of the release page, where the app reads them.
// Example:
//   ## 0.98.0
//
//   - When a new version is available, the app shows what it changes
//
// WHY SEVERAL VERSIONS IN ONE PAGE: people skip versions, and some versions
// are never published. Someone going from 0.92.0 to 0.98.0 must read all
// that changed in between.

using System;
using System.Collections.Generic;
using Worldbuilder.Presentation.Interface;

namespace Worldbuilder.AppHost.Updates;

/// <summary>Reads the list of changes of the versions (see the file header).</summary>
public static class NewsText
{
    private const string TitleMark = "## ";
    private const string ChangeMark = "- ";

    /// <summary>Reads the versions between two others.</summary>
    /// <param name="text">The text of a release page or of the wiki page.</param>
    /// <param name="after">Only versions newer than this one.</param>
    /// <param name="upTo">Only versions up to this one, itself included.</param>
    /// <returns>The versions in the order of the text, each with its changes; empty when the text has none.</returns>
    public static IReadOnlyList<VersionNews> Read(string text, Version after, Version upTo)
    {
        ArgumentNullException.ThrowIfNull(text);
        List<VersionNews> news = new List<VersionNews>();
        List<string>? changes = null;  // those of the version being read; null outside a wanted version
        foreach (string rawLine in text.Split('\n'))
        {
            string line = rawLine.Trim();
            if (line.StartsWith('#'))
            {
                // Any other title, such as the install guide's, ends the version.
                changes = null;
                Version? version = line.StartsWith(TitleMark, StringComparison.Ordinal) ? VersionOf(line.Substring(TitleMark.Length)) : null;
                if (version != null && version > after && version <= upTo)
                {
                    changes = new List<string>();
                    news.Add(new VersionNews(version.ToString(), changes));
                }
            }
            else if (changes != null && line.StartsWith(ChangeMark, StringComparison.Ordinal))
            {
                changes.Add(line.Substring(ChangeMark.Length));
            }
        }

        return news;
    }

    /// <summary>Reads a version number with exactly three parts.</summary>
    /// <param name="words">For example "0.98.0".</param>
    /// <returns>The number, or null for anything else.</returns>
    public static Version? VersionOf(string words)
    {
        return Version.TryParse(words, out Version? version) && version.Build >= 0 && version.Revision < 0 ? version : null;
    }
}
